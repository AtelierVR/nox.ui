using System;
using System.Collections.Generic;
using Nox.UI.Runtime;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	public static class UiAssets {
		public const string CanvasFolder = "ui:canvas/";
		public const string UxmlFolder = "ui:uxml/";

		public static bool UsePrefabs = false;

		private static readonly Dictionary<string, GameObject> Prefabs = new(StringComparer.OrdinalIgnoreCase);
		private static readonly HashSet<string> Missing = new(StringComparer.OrdinalIgnoreCase);
		private static readonly Dictionary<string, GameObject> PathPrefabs = new(StringComparer.OrdinalIgnoreCase);
		private static readonly HashSet<string> MissingPaths = new(StringComparer.OrdinalIgnoreCase);

		public static string CanvasPath(string tag)
			=> CanvasFolder + tag + ".prefab";

		public static string UxmlPath(string tag)
			=> UxmlFolder + tag + ".uxml";

		public static string NormalizePath(string path)
			=> path.StartsWith("ui:", StringComparison.OrdinalIgnoreCase)
				|| path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
					? path
					: "ui:" + path;

		public static GameObject GetPrefab(string tag) {
			if (string.IsNullOrEmpty(tag) || Missing.Contains(tag))
				return null;

			if (Prefabs.TryGetValue(tag, out var cached))
				return cached;

			if (!TryLoad(tag, out var prefab))
				return null;

			if (!prefab) {
				Missing.Add(tag);
				return null;
			}

			Prefabs[tag] = prefab;
			return prefab;
		}

		public static bool HasPrefab(string tag)
			=> GetPrefab(tag) != null;

		public static GameObject GetPrefabAt(string path) {
			if (string.IsNullOrEmpty(path) || MissingPaths.Contains(path))
				return null;

			if (PathPrefabs.TryGetValue(path, out var cached))
				return cached;

			try {
				var api = PageManager.GetCoreAPI()?.AssetAPI;
				if (api == null)
					return null;

				var prefab = api.GetAsset<GameObject>(NormalizePath(path));

				if (!prefab) {
					MissingPaths.Add(path);
					return null;
				}

				PathPrefabs[path] = prefab;
				return prefab;
			} catch (Exception exception) {
				Logger.LogDebug($"Prefab '{path}' not found: {exception.Message}", tag: nameof(UiAssets));
				MissingPaths.Add(path);
				return null;
			}
		}

		public static void Clear() {
			Prefabs.Clear();
			Missing.Clear();
			PathPrefabs.Clear();
			MissingPaths.Clear();
		}

		private static bool TryLoad(string tag, out GameObject prefab) {
			prefab = null;

			try {
				var api = PageManager.GetCoreAPI()?.AssetAPI;
				if (api == null)
					return false;

				prefab = api.GetAsset<GameObject>(CanvasPath(tag));
				return true;
			} catch (Exception exception) {
				Logger.LogDebug($"No canvas prefab for '{tag}': {exception.Message}", tag: nameof(UiAssets));
				return true;
			}
		}

#if UNITY_EDITOR
		public static string EditorCanvasPath(string tag)
			=> "Packages/nox.ui/Assets/ui/canvas/" + tag + ".prefab";

		public static string EditorUxmlPath(string tag)
			=> "Packages/nox.ui/Assets/ui/uxml/" + tag + ".uxml";

		public static GameObject LoadEditorPrefab(string tag)
			=> UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(EditorCanvasPath(tag));

		public static UnityEngine.UIElements.VisualTreeAsset LoadEditorTemplate(string tag)
			=> UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(EditorUxmlPath(tag));
#endif
	}
}
