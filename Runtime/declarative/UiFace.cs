using System.Collections.Generic;
using Nox.CCK.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	public static class UiFace {
		public const string BackgroundLayer = "[background]";
		public const string FluidLayer = "[fluid]";
		public const string BorderLayer = "[border]";

		private const string CullProperty = "_Cull";
		private const string TextCullProperty = "_CullMode";
		private const string DepthProperty = "_ZWrite";
		private const string PlainShader = "UI/Default";

		private const float DoubleSided = 0f;
		private const float SingleSided = 2f;
		private const float MinPanel = 12f;

		private static readonly Dictionary<int, Material> Materials = new();
		private static readonly Dictionary<int, Material> Origin = new();
		private static readonly HashSet<int> Owned = new();
		private static Material _surface;
		private static Material _content;
		private static Material _depth;

		public static void Apply(RectTransform root) {
			if (!root || UiDepth.IsOverlay(root))
				return;

			foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
				Dress(graphic);
		}

		public static Material Depth() {
			if (_depth)
				return _depth;

			_depth = Own(Shader.Find("Nox/UI Face"), "Nox UI Logo", DoubleSided, 1f);
			return _depth;
		}

		public static void Dress(Graphic graphic) {
			if (!graphic)
				return;

			if (graphic is TMP_Text text) {
				ApplyText(text);
				return;
			}

			if (graphic is not Image && graphic is not RawImage)
				return;

			var source = graphic.material;

			if (source && Owned.Contains(source.GetId()))
				source = Origin.TryGetValue(source.GetId(), out var origin)
					? origin
					: null;

			var surface = IsSurface(graphic.transform) || IsPanel(graphic as Image);
			var material = Cached(source, surface);

			if (material && graphic.material != material)
				graphic.material = material;
		}

		private static void ApplyText(TMP_Text text) {
			var font = text.fontSharedMaterial;

			if (!font || !font.HasProperty(TextCullProperty))
				return;

			if (Owned.Contains(font.GetId()))
				font = Origin.TryGetValue(font.GetId(), out var origin)
					? origin
					: null;

			if (!font)
				return;

			var surface = IsSurface(text.transform);
			var key = font.GetId() * 397 ^ (surface ? 1 : 0);

			if (!Materials.TryGetValue(key, out var material) || !material) {
				material = Own(font, font.name + " (text)", surface ? DoubleSided : SingleSided, 0f, TextCullProperty);
				Materials[key] = material;
			}

			if (material && text.fontSharedMaterial != material)
				text.fontSharedMaterial = material;
		}

		private static bool IsSurface(Transform target) {
			for (var current = target; current; current = current.parent) {
				if (current.name == BackgroundLayer || current.name == FluidLayer || current.name == BorderLayer)
					return !Pressable(current.parent) && !Thin(current.parent as RectTransform);

				if (current.name.Length > 0 && current.name[0] == '[')
					return false;
			}

			return false;
		}

		private static bool IsPanel(Image image) {
			if (!image || !image.sprite || image.type != Image.Type.Sliced || image.sprite.border.sqrMagnitude <= 0f)
				return false;

			return !Pressable(image.transform) && !Thin(image.rectTransform);
		}

		private static bool Pressable(Transform element)
			=> element && element.GetComponent<Button>();

		private static bool Thin(RectTransform rect) {
			if (!rect)
				return false;

			var size = rect.rect.size;
			return size.x < MinPanel || size.y < MinPanel;
		}

		private static Material Cached(Material source, bool surface) {
			if (!source)
				return surface ? Surface() : Content();

			if (!source.HasProperty(CullProperty))
				return source.shader && source.shader.name == PlainShader
					? surface ? Surface() : Content()
					: source;

			var key = source.GetId() * 397 ^ (surface ? 1 : 0);

			if (Materials.TryGetValue(key, out var cached) && cached)
				return cached;

			var material = Own(
				source,
				source.name + (surface ? " (surface)" : " (content)"),
				surface ? DoubleSided : SingleSided,
				0f
			);

			Materials[key] = material;
			return material;
		}

		private static Material Surface() {
			if (_surface)
				return _surface;

			_surface = Own(Shader.Find("Nox/UI Face"), "Nox UI Surface", DoubleSided, 0f);
			return _surface;
		}

		private static Material Content() {
			if (_content)
				return _content;

			_content = Own(Shader.Find("Nox/UI Face"), "Nox UI Content", SingleSided, 0f);
			return _content;
		}

		private static Material Own(Object source, string name, float cull, float depth, string property = CullProperty) {
			if (!source)
				return null;

			var material = source is Shader shader
				? new Material(shader)
				: new Material((Material)source);

			material.name = name;
			material.hideFlags = HideFlags.DontSave;

			if (material.HasProperty(property))
				material.SetFloat(property, cull);

			if (material.HasProperty(DepthProperty))
				material.SetFloat(DepthProperty, depth);

			Owned.Add(material.GetId());
			Origin[material.GetId()] = source as Material;

			return material;
		}
	}
}
