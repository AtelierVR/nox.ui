#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TextCore.LowLevel;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Runtime {
	/// <summary>
	/// Scripts the glyphs the theme cannot draw (kanji, kana, emoji) as TMP font assets. The fonts are not
	/// versioned: they are downloaded by the editor entrypoint of the mod and the assets are rebuilt when
	/// they are missing.
	/// </summary>
	public static class UiFontInstaller {
		private const string NOTO_SANS_JP = "https://raw.githubusercontent.com/google/fonts/main/ofl/notosansjp/NotoSansJP%5Bwght%5D.ttf";
		private const string NOTO_EMOJI = "https://raw.githubusercontent.com/google/fonts/main/ofl/notoemoji/NotoEmoji%5Bwght%5D.ttf";

		private const int SAMPLING = 64;
		private const int PADDING = 8;
		private const int ATLAS = 2048;

		private static readonly (string Name, string Url, int Sampling, int Padding, int Atlas)[] _sources = {
			("noto_sans_jp", NOTO_SANS_JP, SAMPLING, PADDING, ATLAS),
			("noto_emoji", NOTO_EMOJI, 90, 9, 1024),
		};

		private static readonly Queue<(string Ttf, string Asset)> _pending = new();

		private static UnityWebRequest _request;
		private static string _ttf;
		private static string _asset;
		private static string _folder;
		private static bool _running;

		[MenuItem("Nox/UI/Install Fonts")]
		public static void Install() {
			if (_running)
				return;

			_folder = Folder();

			if (_folder == null) {
				Logger.LogWarning("The assets folder of the mod is unknown, fonts are not installed.", tag: nameof(UiFontInstaller));
				return;
			}

			Directory.CreateDirectory(_folder);

			_pending.Clear();

			foreach (var (name, _, _, _, atlas) in _sources) {
				var ttf = Path.Combine(_folder, name + ".ttf");
				var asset = Path.Combine(_folder, name + ".asset");

				if (!File.Exists(asset) || Outdated(Relative(asset), atlas))
					_pending.Enqueue((ttf, asset));
			}

			if (_pending.Count == 0) {
				EnsureAssets();
				return;
			}

			_running = true;
			EditorApplication.update += Update;
			Next();
		}

		/// <summary>Assets folder of the mod, as the loader exposes it.</summary>
		private static string Folder() {
			try {
				var assets = PageManager.GetCoreAPI()?.ModAPI?.GetSelf()?.GetData<string>("assets");
				return string.IsNullOrEmpty(assets)
					? null
					: Path.Combine(assets, "ui/fonts");
			} catch {
				return null;
			}
		}

		/// <summary>The loader gives an absolute path, the AssetDatabase only takes project relative ones.</summary>
		private static string Relative(string path) {
			var project = Path.GetDirectoryName(Application.dataPath);
			var full    = Path.GetFullPath(path);

			if (string.IsNullOrEmpty(project) || !full.StartsWith(project, StringComparison.OrdinalIgnoreCase))
				return path;

			return full.Substring(project.Length + 1).Replace('\\', '/');
		}

		private static void Next() {
			while (_pending.Count > 0) {
				var (ttf, asset) = _pending.Dequeue();

				_ttf = ttf;
				_asset = asset;

				if (File.Exists(ttf)) {
					Build(ttf, asset);
					continue;
				}

				_request = UnityWebRequest.Get(SourceOf(ttf));
				_request.downloadHandler = new DownloadHandlerFile(ttf);
				_request.SendWebRequest();
				return;
			}

			Finish();
		}

		private static string SourceOf(string ttf) {
			var name = Path.GetFileNameWithoutExtension(ttf);

			foreach (var (source, url, _, _, _) in _sources)
				if (source == name)
					return url;

			return null;
		}

		private static (int Sampling, int Padding, int Atlas) SettingsOf(string name) {
			foreach (var source in _sources)
				if (source.Name == name)
					return (source.Sampling, source.Padding, source.Atlas);

			return (SAMPLING, PADDING, ATLAS);
		}

		private static void Update() {
			if (_request == null || !_request.isDone)
				return;

			if (_request.result != UnityWebRequest.Result.Success) {
				Logger.LogWarning($"Font download failed: {_request.error} ({_request.url})", tag: nameof(UiFontInstaller));
				File.Delete(_ttf);
				_request.Dispose();
				_request = null;
				Next();
				return;
			}

			_request.Dispose();
			_request = null;

			AssetDatabase.Refresh();
			Build(_ttf, _asset);
			Next();
		}

		private static void Finish() {
			_running = false;
			EditorApplication.update -= Update;
			AssetDatabase.SaveAssets();
			EnsureAssets();
		}

		private static void Build(string ttf, string path) {
			var source = Relative(ttf);
			var target = Relative(path);
			var (sampling, padding, atlas) = SettingsOf(Path.GetFileNameWithoutExtension(path));

			if (File.Exists(path) && !Outdated(target, atlas))
				return;

			AssetDatabase.ImportAsset(source, ImportAssetOptions.ForceSynchronousImport);

			var font = AssetDatabase.LoadAssetAtPath<Font>(source);
			if (font == null) {
				Logger.LogWarning($"Font '{ttf}' could not be imported.", tag: nameof(UiFontInstaller));
				return;
			}

			if (File.Exists(path))
				AssetDatabase.DeleteAsset(target);

			var asset = TMP_FontAsset.CreateFontAsset(
				font,
				sampling,
				padding,
				GlyphRenderMode.SDFAA,
				atlas,
				atlas,
				AtlasPopulationMode.Dynamic,
				true
			);

			if (asset == null) {
				Logger.LogWarning($"Font asset for '{ttf}' could not be created.", tag: nameof(UiFontInstaller));
				return;
			}

			asset.name = Path.GetFileNameWithoutExtension(path);

			AssetDatabase.CreateAsset(asset, target);

			for (var i = 0; i < asset.atlasTextures.Length; i++) {
				var texture = asset.atlasTextures[i];
				if (texture == null)
					continue;

				texture.name = asset.name + "_atlas_" + i;
				AssetDatabase.AddObjectToAsset(texture, asset);
			}

			if (asset.material != null) {
				asset.material.name = asset.name + "_material";
				AssetDatabase.AddObjectToAsset(asset.material, asset);
			}

			EditorUtility.SetDirty(asset);
		}

		private static void EnsureAssets() {
			foreach (var (name, _, _, _, _) in _sources) {
				var ttf = Path.Combine(_folder, name + ".ttf");
				var asset = Path.Combine(_folder, name + ".asset");

				if (File.Exists(ttf))
					Build(ttf, asset);
			}
		}

		/// <summary>
		/// An atlas of the expected size holds a few hundred glyphs; the smaller one a previous build produced stops
		/// accepting new ones without reporting it, and TMP then drops the labels made of them.
		/// </summary>
		private static bool Outdated(string target, int atlas) {
			var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target);

			if (asset == null || asset.atlasTextures == null || asset.atlasTextures.Length == 0)
				return true;

			var texture = asset.atlasTextures[0];

			return texture == null || texture.width < atlas;
		}
	}

	internal sealed class UiFontBuildHook : IPreprocessBuildWithReport {
		public int callbackOrder
			=> -1000;

		public void OnPreprocessBuild(BuildReport report)
			=> UiFontInstaller.Install();
	}
}
#endif
