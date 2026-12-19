using System.Collections.Generic;
using Nox.CCK.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	public static class UiDepth {
		public const float LAYER = 1f;

		public const string BACKGROUND_LAYER = "[background]";
		public const string FLUID_LAYER = "[fluid]";
		public const string BORDER_LAYER = "[border]";

		private const string CULL_PROPERTY = "_Cull";
		private const string DEPTH_PROPERTY = "_ZWrite";
		private const string TEST_PROPERTY = "_ZTest";
		private const string GUI_TEST_PROPERTY = "unity_GUIZTestMode";
		private const string FLUID_COLOR_PROPERTY = "_Color1";
		private const string CUTOFF_PROPERTY = "_Cutoff";
		private const string ALPHACLIP_KEYWORD = "UNITY_UI_ALPHACLIP";
		private const string CONTENT_ROOT = "[ui]";
		private const string TEXT_CULL_PROPERTY = "_CullMode";

		private static readonly Dictionary<int, Material> _materials = new();
		private static readonly HashSet<int> _owned = new();
		private static Material _surface;
		private static Material _border;
		private static Material _logo;
		private static Material _solid;
		private static Material _soft;
		private static Material _overlay;
		private static Material _panel;
		private static Material _content;

		public static Material Surface() {
			if (_surface)
				return _surface;

			_surface = Own(Shader.Find("Nox/UI Face"), "Nox UI Surface");
			return _surface;
		}

		/// <summary>
		/// Logo drawn on the back of a menu: only its back face is rendered, so the panel it decorates hides it from the
		/// side the content is on.
		/// </summary>
		public static Material Logo() {
			if (_logo)
				return _logo;

			_logo = Own(Shader.Find("Nox/UI Face"), "Nox UI Logo", 1f, 0.5f);
			return _logo;
		}

		public static Material Overlay(Material source) {
			if (source && _owned.Contains(source.GetId()))
				return source;

			if (!source || !source.HasProperty(CULL_PROPERTY))
				return Overlay();

			var key = source.GetId() * 397 ^ 8;

			if (_materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(source, source.name + " (overlay)", 2f);

			if (!material)
				return Overlay();

			_materials[key] = material;

			if (material.HasProperty(TEST_PROPERTY))
				material.SetFloat(TEST_PROPERTY, 8f);

			if (material.HasProperty(GUI_TEST_PROPERTY))
				material.SetFloat(GUI_TEST_PROPERTY, 8f);

			return material;
		}

		public static Material Overlay() {
			if (_overlay)
				return _overlay;

			_overlay = Own(Shader.Find("Nox/UI Face"), "Nox UI Overlay", 2f);

			if (_overlay && _overlay.HasProperty(TEST_PROPERTY))
				_overlay.SetFloat(TEST_PROPERTY, 8f);

			return _overlay;
		}

		/// <summary>
		/// Dresses the graphics of the tree for the depth of the canvas. The draw priority is the hierarchy order of the
		/// canvas: the renderer never writes the z of a layout, it only gives the graphics the material their role needs
		/// (panel, border, solid, text).
		/// </summary>
		public static void Order(RectTransform root) {
			if (!root || IsOverlay(root))
				return;

			Dress(root);
		}

		/// <summary>
		/// A screen-space overlay canvas is drawn after the cameras, over a depth buffer that still holds
		/// the scene: the depth of an element cannot order the UI there, so the overlay keeps the plain UI
		/// rendering (draw order) instead of the depth layers below.
		/// </summary>
		public static bool IsOverlay(Transform target) {
			var canvas = target
				? target.GetComponentInParent<Canvas>()
				: null;
			return canvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
		}

		private static void Dress(Transform parent) {
			foreach (var child in parent) {
				if (child is not RectTransform rect)
					continue;

				if (rect.name == BACKGROUND_LAYER || rect.name == FLUID_LAYER || rect.name == BORDER_LAYER) {
					Dress(rect);
					continue;
				}

				if (rect.TryGetComponent(out Graphic graphic)) {
					if (HasLayers(rect))
						Panel(graphic);
					else
						Solid(graphic);
				}

				Dress(rect);
			}
		}

		private static bool HasLayers(Transform element) {
			return element.Find(BACKGROUND_LAYER) || element.Find(FLUID_LAYER) || element.Find(BORDER_LAYER);
		}

		private static bool Cullable(Material material)
			=> material.HasProperty(CULL_PROPERTY) || material.HasProperty(TEXT_CULL_PROPERTY);

		private static void Panel(Graphic graphic) {
			if (graphic is not Image && graphic is not RawImage)
				return;

			var material = PanelOf(graphic.material);

			if (material && graphic.material != material)
				graphic.material = material;
		}

		private static Material PanelOf(Material source) {
			if (source && _owned.Contains(source.GetId()))
				return source;

			if (!source || !source.HasProperty(CULL_PROPERTY))
				return Panel();

			var key = source.GetId() * 397 ^ 6;

			if (_materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(source, source.name + " (panel)");

			_materials[key] = material;
			return material;
		}

		private static Material Panel() {
			if (_panel)
				return _panel;

			_panel = Own(Shader.Find("Nox/UI Face"), "Nox UI Panel");
			return _panel;
		}

		private static void Solid(Graphic graphic) {
			if (graphic is TMP_Text text) {
				var font = text.fontSharedMaterial;

				if (!font || !Cullable(font) || _owned.Contains(font.GetId()))
					return;

				var key = font.GetId() * 397 ^ 3;

				if (!_materials.TryGetValue(key, out var culled) || !culled) {
					culled = Own(font, font.name + " (text)", 2f);
					_materials[key] = culled;
				}

				if (culled && text.fontSharedMaterial != culled)
					text.fontSharedMaterial = culled;

				return;
			}

			if (graphic is not Image && graphic is not RawImage)
				return;

			var source = graphic.material;

			if (source && (_owned.Contains(source.GetId()) || source.HasProperty(FLUID_COLOR_PROPERTY)))
				return;

			var opaque = graphic.color.a > 0.99f;
			var material = SolidOf(source, opaque);

			if (material && graphic.material != material)
				graphic.material = material;
		}

		private static Material SolidOf(Material source, bool opaque) {
			if (source && _owned.Contains(source.GetId()))
				return source;

			if (!source || !source.HasProperty(CULL_PROPERTY))
				return Solid(opaque);

			var key = source.GetId() * 397 ^ (opaque ? 4 : 5);

			if (_materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(source, source.name + (opaque ? " (solid)" : " (soft)"), 2f);

			_materials[key] = material;
			return material;
		}

		private static Material Solid(bool opaque) {
			if (opaque)
				return _solid ??= Own(Shader.Find("Nox/UI Face"), "Nox UI Solid", 2f);

			return _soft ??= Own(Shader.Find("Nox/UI Face"), "Nox UI Soft", 2f);
		}

		public static void Apply(RectTransform layer, bool border = false) {
			if (!layer || IsOverlay(layer))
				return;

			var outer = Outer(layer);

			if (outer) {
				var position = layer.localPosition;

				if (!Mathf.Approximately(position.z, LAYER))
					layer.localPosition = new Vector3(position.x, position.y, LAYER);
			}

			if (!layer.TryGetComponent(out Image image))
				return;

			var material = border || outer
				? MaterialOf(image.material, border)
				: ContentOf(image.material);

			if (material && image.material != material)
				image.material = material;
		}

		private static bool Outer(Transform layer) {
			var element = layer.parent;

			for (var current = element ? element.parent : null; current; current = current.parent) {
				if (current.name == CONTENT_ROOT)
					return true;

				if (current.name.Length == 0 || current.name[0] == '[')
					continue;

				if (current.Find(BACKGROUND_LAYER) || current.Find(FLUID_LAYER))
					return false;
			}

			return true;
		}

		private static Material ContentOf(Material source) {
			if (source && _owned.Contains(source.GetId()))
				return source;

			if (!source || !source.HasProperty(CULL_PROPERTY))
				return Content();

			var key = source.GetId() * 397 ^ 2;

			if (_materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(source, source.name + " (content)", 2f);

			_materials[key] = material;
			return material;
		}

		private static Material Content() {
			if (_content)
				return _content;

			_content = Own(Shader.Find("Nox/UI Face"), "Nox UI Content", 2f);
			return _content;
		}

		private static Material MaterialOf(Material source, bool border) {
			if (border)
				return Border();

			if (!source)
				return Surface();

			var id = source.GetId();

			if (_owned.Contains(id))
				return source;

			if (!source.HasProperty(CULL_PROPERTY))
				return Surface();

			var key = id * 397;

			if (_materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(source, source.name + " (surface)");

			_materials[key] = material;
			return material;
		}

		private static Material Border() {
			if (_border)
				return _border;

			_border = Own(Shader.Find("Nox/UI Border"), "Nox UI Border");
			return _border;
		}

		private static Material Own(Object source, string name, float cull = 0f, float cutoff = 0f) {
			if (!source)
				return null;

			var material = source is Shader shader
				? new Material(shader)
				: new Material((Material)source);

			material.name = name;
			material.hideFlags = HideFlags.DontSave;
			material.enableInstancing = true;

			if (material.HasProperty(CULL_PROPERTY))
				material.SetFloat(CULL_PROPERTY, cull);

			if (material.HasProperty(TEXT_CULL_PROPERTY))
				material.SetFloat(TEXT_CULL_PROPERTY, cull);

			// No graphic writes depth: the canvas draws the tree in order, so the priority of an element is its place
			// in the hierarchy. A plate that wrote depth would cut the content drawn after it.
			if (material.HasProperty(DEPTH_PROPERTY))
				material.SetFloat(DEPTH_PROPERTY, 0f);

			if (cutoff > 0f && material.HasProperty(CUTOFF_PROPERTY)) {
				material.SetFloat(CUTOFF_PROPERTY, cutoff);
				material.EnableKeyword(ALPHACLIP_KEYWORD);
			}

			_owned.Add(material.GetId());
			return material;
		}
	}
}
