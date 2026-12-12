using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Theme;
using Nox.UI.Runtime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiSpriteLoader : MonoBehaviour {
		public string Path;
		public string MaterialPath;
		public bool UseTexture = true;

		private Image _image;
		private CancellationTokenSource _source;
		private CancellationTokenSource _materialSource;
		private Material _material;
		private Material _sourceMaterial;
		private UnityAction<string> _themeChanged;
		private Color _restore;
		private bool _hidden;

		private const int MaxRetries = 5;

		private static readonly int _fluidColor1 = Shader.PropertyToID("_Color1");
		private static readonly int _useTextureId = Shader.PropertyToID("_UseTexture");

		private string _wantedPath;
		private string _wantedMaterial;
		private int _spriteRetries;
		private int _materialRetries;
		private bool _retrying;

		public void Load(string path) {
			if (!_image)
				_image = GetComponent<Image>();

			if (!_image || string.IsNullOrEmpty(path) || Path == path)
				return;

			Restore();
			Path = path;
			_wantedPath = path;
			_spriteRetries = 0;

			_source?.Cancel();
			_source?.Dispose();
			_source = new CancellationTokenSource();

			var sprite = Resolve(path);

			if (sprite) {
				Apply(sprite);
				return;
			}

			_image.sprite = null;
			Hide();

			LoadAsync(path, _source.Token).Forget();
			EnsureRetry();
		}

		/// <summary>
		/// Asks the asset API directly: the asynchronous overload yields a frame per namespace it walks, so a menu
		/// showing a few dozen icons took several frames before the first one appeared. The lookup behind it is a
		/// dictionary or an AssetDatabase query, both cheap enough to run in the same frame.
		/// </summary>
		private static Sprite Resolve(string path) {
			try {
				return PageManager.GetCoreAPI()?.AssetAPI?.GetAsset<Sprite>(path);
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiSpriteLoader));
				return null;
			}
		}

		private void Apply(Sprite sprite) {
			_wantedPath = null;

			if (!_image)
				return;

			_image.sprite = sprite;
			_image.enabled = true;
			Restore();

			if (TryGetComponent(out UiAspectHeight aspect))
				aspect.Refresh();
			if (TryGetComponent(out UiCoverImage cover))
				cover.Refresh();
		}

		private void Hide() {
			if (!_image || _hidden)
				return;

			_hidden = true;
			_image.enabled = false;
		}

		private void Restore() {
			if (!_hidden)
				return;

			_hidden = false;

			if (_image)
				_image.enabled = true;
		}

		/// <summary>
		/// Waits a second between two attempts and stops as soon as nothing is pending, so an image that resolved
		/// costs nothing. A <c>LateUpdate</c> used to poll every image of the menu on every frame.
		/// </summary>
		private void EnsureRetry() {
			if (_retrying)
				return;

			_retrying = true;
			RetryLoop(this.GetCancellationTokenOnDestroy()).Forget();
		}

		private async UniTaskVoid RetryLoop(CancellationToken token) {
			try {
				while (!token.IsCancellationRequested) {
					await UniTask.Delay(TimeSpan.FromSeconds(1), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, token)
						.SuppressCancellationThrow();

					if (token.IsCancellationRequested || !this)
						return;

					if (_hidden && _image) {
						if (_image.sprite)
							Restore();
						else if (_image.enabled)
							_image.enabled = false;
					}

					if (string.IsNullOrEmpty(_wantedPath) && string.IsNullOrEmpty(_wantedMaterial))
						return;

					Retry();
				}
			} finally {
				_retrying = false;
			}
		}

		private void Retry() {
			if (!_image)
				return;

			if (!string.IsNullOrEmpty(_wantedPath) && !_image.sprite) {
				if (++_spriteRetries > MaxRetries) {
					_wantedPath = null;
				} else {
					Path = _wantedPath;

					_source?.Cancel();
					_source?.Dispose();
					_source = new CancellationTokenSource();
					LoadAsync(_wantedPath, _source.Token).Forget();
				}
			}

			if (!string.IsNullOrEmpty(_wantedMaterial) && MaterialPath == null) {
				if (++_materialRetries > MaxRetries) {
					_wantedMaterial = null;
				} else {
					MaterialPath = _wantedMaterial;

					_materialSource?.Cancel();
					_materialSource?.Dispose();
					_materialSource = new CancellationTokenSource();
					LoadMaterialAsync(_wantedMaterial, _materialSource.Token).Forget();
				}
			}
		}

		public void LoadMaterial(string path) {
			if (!_image)
				_image = GetComponent<Image>();

			if (!_image || string.IsNullOrEmpty(path))
				return;

			// Same material asked again (a re-render): only refresh the theme colours of the instance.
			if (MaterialPath == path) {
				ApplyThemeBackground(_material);

				if (_material && _material.HasProperty(_useTextureId))
					_material.SetFloat(_useTextureId, UseTexture ? 1f : 0f);

				return;
			}

			MaterialPath = path;
			_wantedMaterial = path;
			_materialRetries = 0;

			_materialSource?.Cancel();
			_materialSource?.Dispose();
			_materialSource = new CancellationTokenSource();

			var material = ResolveMaterial(path);

			if (material) {
				ApplyMaterial(material);
				return;
			}

			LoadMaterialAsync(path, _materialSource.Token).Forget();
			EnsureRetry();
		}

		private static Material ResolveMaterial(string path) {
			try {
				return PageManager.GetCoreAPI()?.AssetAPI?.GetAsset<Material>(path);
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiSpriteLoader));
				return null;
			}
		}

		public void Clear() {
			Path = null;
			MaterialPath = null;
			_wantedPath = null;
			_wantedMaterial = null;

			Restore();
			UseTexture = true;

			_source?.Cancel();
			_source?.Dispose();
			_source = null;

			_materialSource?.Cancel();
			_materialSource?.Dispose();
			_materialSource = null;

			_sourceMaterial = null;
		}

		private async UniTaskVoid LoadAsync(string path, CancellationToken token) {
			try {
				var sprite = await PageManager.GetAssetAsync<Sprite>(path, token);

				if (token.IsCancellationRequested || !_image)
					return;

				if (!sprite) {
					Logger.LogWarning($"Sprite '{path}' not found, the Image keeps its tinted fallback.", tag: nameof(UiSpriteLoader));
					Path = null;
					_wantedPath = path;
					Restore();
					return;
				}

				Apply(sprite);
			} catch (OperationCanceledException) {
				// Another load took over: it owns the visibility of the image.
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiSpriteLoader));
				Path = null;
				_wantedPath = path;
				Restore();
			}
		}

		private async UniTaskVoid LoadMaterialAsync(string path, CancellationToken token) {
			try {
				var material = await PageManager.GetAssetAsync<Material>(path, token);

				if (token.IsCancellationRequested || !_image)
					return;

				if (!material) {
					Logger.LogWarning($"Material '{path}' not found.", tag: nameof(UiSpriteLoader));
					MaterialPath = null;
					return;
				}

				ApplyMaterial(material);
			} catch (OperationCanceledException) {
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiSpriteLoader));
				MaterialPath = null;
			}
		}

		private void ApplyMaterial(Material material) {
			_wantedMaterial = null;

			if (!_image)
				return;

			ReleaseMaterial();

			var fluid = material.HasProperty(_fluidColor1);

			if (!fluid && (UseTexture || !material.HasProperty(_useTextureId))) {
				_image.material = material;
				return;
			}

			_sourceMaterial = material;

			_material = SharedMaterial(material, UseTexture);
			_image.material = _material;
		}

		/// <summary>
		/// Instances of the fluid background material, shared by every element that asks for the same source
		/// with the same texture mode: the theme colours are global, so cloning the material per element only
		/// added one material (and one pipeline state to compile) per element.
		/// </summary>
		private static readonly Dictionary<(Material source, bool useTexture), Material> _shared = new();

		private static Material SharedMaterial(Material source, bool useTexture) {
			var key = (source, useTexture);

			if (_shared.TryGetValue(key, out var shared) && shared)
				return shared;

			shared = new Material(source) {
				name = $"{source.name}{(useTexture ? "" : " (no texture)")} (ui)",
				hideFlags = HideFlags.DontSave,
			};

			if (!useTexture && shared.HasProperty(_useTextureId))
				shared.SetFloat(_useTextureId, 0f);

			ApplyThemeBackground(shared, source);

			_shared[key] = shared;
			return shared;
		}

		/// <summary>
		/// Applies the fluid colours of the current theme to a background material instance, exactly like the
		/// <c>ThemedBackground</c> of the legacy panels: the shader gradients follow the theme, not the grey defaults.
		/// </summary>
		private void ApplyThemeBackground(Material material)
			=> ApplyThemeBackground(material, _sourceMaterial);

		private static void ApplyThemeBackground(Material material, Material source) {
			if (!material || !material.HasProperty(_fluidColor1))
				return;

			var background = ThemeManager.Current?.background;

			// A theme that names no background draws the material as authored: put the asset values back so
			// the colours of the previous theme do not survive the change.
			if (background == null) {
				if (source)
					material.CopyPropertiesFromMaterial(source);

				if (material.HasProperty(_useTextureId) && material.GetFloat(_useTextureId) < 0.5f)
					material.SetFloat(_useTextureId, 0f);

				return;
			}

			background.Apply(material);
		}

		private void OnThemeChanged(string theme) {
			if (_material)
				ApplyThemeBackground(_material);
		}

		private void Awake() {
			_themeChanged = OnThemeChanged;
			ThemeManager.OnThemeChanged.AddListener(_themeChanged);
		}

		private void ReleaseMaterial() {
			if (!_material)
				return;

			if (!IsShared(_material))
				Destroy(_material);

			_material = null;
		}

		private static bool IsShared(Material material) {
			foreach (var pair in _shared)
				if (ReferenceEquals(pair.Value, material))
					return true;

			return false;
		}

		private void OnDestroy() {
			if (_themeChanged != null) {
				ThemeManager.OnThemeChanged.RemoveListener(_themeChanged);
				_themeChanged = null;
			}

			Clear();
		}
	}
}
