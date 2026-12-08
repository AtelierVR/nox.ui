#if UNITY_EDITOR
using System.Linq;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Initializers;
using Nox.CCK.Utils;
using UnityEditor;
using UnityEngine;

namespace Nox.UI.Runtime {
	public class Editor : IEditorModInitializer {
		internal static IEditorModCoreAPI CoreAPI;

		public void OnInitializeEditor(IEditorModCoreAPI api) {
			CoreAPI                            =  api;

			EditorApplication.hierarchyChanged += OnHierarchyChanged;
			UiFontInstaller.Install();

			OnHierarchyChanged();
		}

		public void OnDisposeEditor() {
			EditorApplication.hierarchyChanged -= OnHierarchyChanged;
		}

		private void OnHierarchyChanged() {
			if (EditorApplication.isPlaying) return;
			var canvas = Object.FindObjectsByType<Canvas>();
			foreach (var c in canvas.Where(e => e.gameObject.activeInHierarchy))
				UpdateLayout.UpdateImmediate(c.gameObject);
		}
	}
}
#endif
