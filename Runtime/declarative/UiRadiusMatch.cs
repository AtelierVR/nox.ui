using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiRadiusMatch : MonoBehaviour {
		public RectTransform Target;

		private RectTransform _resolved;
		private Image _own;
		private Image _target;

		public void Refresh() {
			if (!Target)
				Target = FirstContent(transform);

			if (Target != _resolved) {
				_resolved = Target;
				_own      = null;
				_target   = null;
			}

			if (!Target)
				return;

			if (!_own)
				_own = ShapeOf(gameObject);

			if (!_target)
				_target = ShapeOf(Target.gameObject);

			if (!_own || !_target || !_own.sprite || !_target.sprite)
				return;

			var ppu = _target.pixelsPerUnitMultiplier * CornerRatio(_target.sprite);

			if (ppu < 0.1f || Mathf.Approximately(_own.pixelsPerUnitMultiplier, ppu))
				return;

			_own.pixelsPerUnitMultiplier = ppu;
		}

		private static RectTransform FirstContent(Transform root) {
			for (var i = 0; i < root.childCount; i++) {
				var child = root.GetChild(i);

				if (child.name.Length > 0 && child.name[0] == '[')
					continue;

				return child as RectTransform;
			}

			return null;
		}

		private static float CornerRatio(Sprite sprite) {
			var border = Mathf.Max(sprite.border.x, sprite.border.w);

			if (border <= 0f)
				return 1f;

			return Mathf.Clamp(CornerRadius(sprite) / border, 0.1f, 1f);
		}

		public static float CornerRadius(Sprite sprite) {
			if (Measured.TryGetValue(sprite.name, out var known))
				return known;

			var radius = Measure(sprite);
			Measured[sprite.name] = radius;

			return radius;
		}

		private static float Measure(Sprite sprite) {
			var texture = sprite.texture;
			var border  = Mathf.Max(sprite.border.x, sprite.border.w);

			if (!texture || !texture.isReadable || border <= 0f)
				return border;

			try {
				var origin = Vector2Int.RoundToInt(sprite.rect.position);
				var row    = Mathf.Clamp(origin.y, 0, texture.height - 1);
				var limit  = Mathf.Min(Mathf.RoundToInt(border), Mathf.RoundToInt(sprite.rect.width));
				var pixels = texture.GetPixels32();
				var step   = Mathf.Max(1, limit / 64);

				for (var x = 0; x <= limit; x += step) {
					var column = origin.x + x;

					if (column >= texture.width)
						break;

					if (pixels[row * texture.width + column].a > 127)
						return Mathf.Max(1f, x);
				}
			} catch {
				return border;
			}

			return border;
		}

		private void OnEnable()
			=> Refresh();

		/// <summary>The rect was laid out again: the radius follows its size.</summary>
		private void OnRectTransformDimensionsChange()
			=> Refresh();

		private static Image ShapeOf(GameObject target) {
			if (target.TryGetComponent(out Mask mask) && mask.graphic is Image masked)
				return masked;

			if (target.TryGetComponent(out Image image))
				return image;

			var background = target.transform.Find(BACKGROUND_LAYER);

			return background
				? background.GetComponent<Image>()
				: null;
		}

		private static readonly Dictionary<string, float> Measured = new() {
			{ "large_background", 172f },
			{ "normal_background", 117f },
		};

		private const string BACKGROUND_LAYER = "[background]";
	}
}
