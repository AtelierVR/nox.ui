#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nox.CCK.Utils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Nox.UI.Declarative {
	public static class UiEditorTools {
		internal const string CanvasFolder = "Packages/nox.ui/Assets/ui/canvas";
		private const string UxmlFolder = "Packages/nox.ui/Assets/ui/uxml";

		private static readonly string[] Aliases = { "stack", "label" };

		[MenuItem("Nox/UI/Reload Prefab Cache", priority = 1200)]
		public static void ReloadCache() {
			UiAssets.Clear();
			Debug.Log("[Nox.UI] Prefab cache cleared.");
		}

		[MenuItem("Nox/UI/Generate Element Prefabs", priority = 1201)]
		public static void GeneratePrefabs()
			=> GeneratePrefabs(false);

		public static void GenerateMissingPrefabs()
			=> GeneratePrefabs(true);

		private static void GeneratePrefabs(bool onlyMissing) {
			EnsureFolder(CanvasFolder);

			var generated = 0;

			foreach (var tag in Tags()) {
				if (onlyMissing && File.Exists(CanvasFolder + "/" + tag + ".prefab"))
					continue;

				var handler = UiElements.GetBuiltin(tag);
				if (handler == null)
					continue;

				var root = BuildPreview(handler, tag);
				if (!root)
					continue;

				Decorate(root, tag);
				PrefabUtility.SaveAsPrefabAsset(root, CanvasFolder + "/" + tag + ".prefab");
				root.DestroyImmediate();
				generated++;
			}

			if (generated == 0)
				return;

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			UiAssets.Clear();
			Debug.Log($"[Nox.UI] Generated {generated} element prefab(s) in {CanvasFolder}.");
		}

		[MenuItem("Nox/UI/Generate Element UXML", priority = 1202)]
		public static void GenerateUxml() {
			EnsureFolder(UxmlFolder);

			foreach (var tag in Tags()) {
				var path = UxmlFolder + "/" + tag + ".uxml";
				File.WriteAllText(path, BuildUxml(tag));
			}

			AssetDatabase.Refresh();
			Debug.Log($"[Nox.UI] Generated UXML templates in {UxmlFolder}.");
		}

		private static IEnumerable<string> Tags()
			=> UiElements.Tags
				.Where(tag => !Aliases.Contains(tag, StringComparer.OrdinalIgnoreCase))
				.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase);

		private static GameObject BuildPreview(UiElementHandler handler, string tag) {
			var node = UiNode.Element(tag, new UiProps(), null);
			var instance = new UiInstance { Node = node, Children = new List<UiInstance>() };
			var context = new UiBuildContext(instance, null);

			var root = handler.Create(context);
			if (!root)
				return null;

			instance.Go = root;
			instance.Container = handler.Content(root);

			UiStyle.Apply(context, handler.DefaultWidth, handler.DefaultHeight);
			handler.Update(context);
			return root;
		}

		private static void Decorate(GameObject root, string tag) {
			switch (tag.ToLowerInvariant()) {
				case "text":
					Mark(root, "text");
					break;
				case "image":
					Mark(root, "icon");
					break;
				case "button":
					if (root.TryGetComponent(out UiButtonBinding button)) {
						Mark(root, "background");
						Mark(button.Label ? button.Label.gameObject : null, "text");
						Mark(button.Content ? button.Content.gameObject : null, "content");
					}

					break;
				case "scroll":
					if (root.TryGetComponent(out UiScrollBinding scroll)) {
						Mark(scroll.Viewport ? scroll.Viewport.gameObject : null, "viewport");
						Mark(scroll.Content ? scroll.Content.gameObject : null, "content");
					}

					break;
				case "toggle":
					if (root.TryGetComponent(out UiToggleBinding toggle)) {
						Mark(root, "background");
						Mark(toggle.Label ? toggle.Label.gameObject : null, "text");
					}

					break;
				case "slider":
					if (root.TryGetComponent(out UiPrefabBinding slider)) {
						Mark(root, "background");
						Mark(slider.Fill ? slider.Fill.gameObject : null, "fill");
						Mark(slider.Handle ? slider.Handle.gameObject : null, "handle");
					}

					break;
				case "input":
					if (root.TryGetComponent(out UiPrefabBinding input)) {
						Mark(root, "background");
						Mark(input.Text ? input.Text.gameObject : null, "text");
						if (input.Input && input.Input.placeholder is Component placeholder)
							Mark(placeholder.gameObject, "placeholder");
					}

					break;
			}
		}

		private static void Mark(GameObject target, string key) {
			if (!target)
				return;

			var reference = target.AddComponent<Reference>();
			reference.Key = key;
		}

		private static void EnsureFolder(string path) {
			if (Directory.Exists(path))
				return;

			Directory.CreateDirectory(path);
			AssetDatabase.Refresh();
		}

		public static string BuildUxml(string tag) {
			const string header = "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\" editor-extension-mode=\"False\">";

			var body = tag.ToLowerInvariant() switch {
				"column" => "    <ui:VisualElement name=\"column\" class=\"ui-column\" style=\"flex-direction: column;\" />",
				"row" => "    <ui:VisualElement name=\"row\" class=\"ui-row\" style=\"flex-direction: row;\" />",
				"grid" => "    <ui:VisualElement name=\"grid\" class=\"ui-grid\" style=\"flex-direction: row; flex-wrap: wrap;\" />",
				"panel" => "    <ui:VisualElement name=\"panel\" class=\"ui-panel\" />",
				"screen" => "    <ui:VisualElement name=\"screen\" class=\"ui-screen\" style=\"flex-grow: 1;\" />",
				"spacer" => "    <ui:VisualElement name=\"spacer\" class=\"ui-spacer\" style=\"flex-grow: 1;\" />",
				"text" => "    <ui:Label name=\"text\" class=\"ui-text\" text=\"Text\" />",
				"image" => "    <ui:Image name=\"icon\" class=\"ui-image\" />",
				"button" => "    <ui:Button name=\"button\" class=\"ui-button\" text=\"Button\" />",
				"toggle" => "    <ui:Toggle name=\"toggle\" class=\"ui-toggle\" label=\"Toggle\" />",
				"slider" => "    <ui:Slider name=\"slider\" class=\"ui-slider\" />",
				"input" => "    <ui:TextField name=\"input\" class=\"ui-input\" />",
				"scroll" => "    <ui:ScrollView name=\"scroll\" class=\"ui-scroll\" mode=\"Vertical\" />",
				_ => $"    <ui:VisualElement name=\"{tag}\" class=\"ui-{tag}\" />"
			};

			return header + Environment.NewLine + body + Environment.NewLine + "</ui:UXML>" + Environment.NewLine;
		}
	}

	/// <summary>
	/// Builds the canvas prefabs of the built-in elements the first time the editor loads, so
	/// <c>Assets/ui/canvas/&lt;tag&gt;.prefab</c> exists without running a menu. It never overwrites an existing
	/// prefab: regenerating is the explicit menu entry.
	/// </summary>
	[InitializeOnLoad]
	internal static class UiPrefabBootstrap {
		static UiPrefabBootstrap()
			=> EditorApplication.delayCall += Ensure;

		private static void Ensure() {
			try {
				if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
					return;

				var folder = UiEditorTools.CanvasFolder;
				if (Directory.Exists(folder) && Directory.GetFiles(folder, "*.prefab").Length > 0)
					return;

				UiEditorTools.GenerateMissingPrefabs();
			} catch (Exception exception) {
				Debug.LogWarning($"[Nox.UI] Canvas prefab bootstrap skipped: {exception.Message}");
			}
		}
	}

	public sealed class UiPlaygroundWindow : EditorWindow {
		private string _markup = "<column padding=\"16\" gap=\"8\" background=\"#20202c\">" + Environment.NewLine +
		                         "  <row gap=\"8\">" + Environment.NewLine +
		                         "    <text size=\"20\" bold=\"true\">Playground</text>" + Environment.NewLine +
		                         "    <spacer/>" + Environment.NewLine +
		                         "    <button text=\"Bouton\"/>" + Environment.NewLine +
		                         "  </row>" + Environment.NewLine +
		                         "  <toggle text=\"Option\" value=\"true\"/>" + Environment.NewLine +
		                         "  <slider value=\"0.4\"/>" + Environment.NewLine +
		                         "  <input placeholder=\"Saisir un nom\"/>" + Environment.NewLine +
		                         "</column>";

		private TextField _editor;
		private VisualElement _preview;

		[MenuItem("Nox/UI/Declarative Playground", priority = 1210)]
		public static void Open()
			=> GetWindow<UiPlaygroundWindow>("UI Playground");

		private void CreateGUI() {
			rootVisualElement.style.flexDirection = FlexDirection.Row;
			rootVisualElement.style.paddingLeft  = 6;
			rootVisualElement.style.paddingRight = 6;

			var side = new VisualElement();
			side.style.width = 340;
			side.style.marginRight = 8;
			side.style.flexDirection = FlexDirection.Column;

			_editor = new TextField { multiline = true, value = _markup };
			_editor.style.flexGrow = 1;
			_editor.RegisterValueChangedCallback(evt => _markup = evt.newValue);

			var render = new Button(Render) { text = "Render" };
			render.style.height = 24;

			side.Add(_editor);
			side.Add(render);

			_preview = new VisualElement { name = "preview" };
			_preview.style.flexGrow = 1;
			_preview.style.backgroundColor = new Color(0.1f, 0.1f, 0.13f);
			_preview.style.paddingLeft = 8;
			_preview.style.paddingRight = 8;
			_preview.style.paddingTop = 8;
			_preview.style.paddingBottom = 8;

			rootVisualElement.Add(side);
			rootVisualElement.Add(_preview);

			Render();
		}

		private void Render() {
			try {
				var node = UiMarkup.Parse(_markup);
				UiToolkit.Render(_preview, node, new UiToolkitContext {
					Data = new Dictionary<string, object>(),
					Handlers = new Dictionary<string, Delegate>()
				});
			} catch (Exception exception) {
				Debug.LogException(exception);
			}
		}
	}
}
#endif
