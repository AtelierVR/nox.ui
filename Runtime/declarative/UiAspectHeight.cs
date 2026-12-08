using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiAspectHeight : MonoBehaviour {
		public RectTransform Target;
		public Image         Picture;
		public float         MinRatio    = 0.75f;
		public float         MaxRatio    = 2.5f;
		public float         DefaultRatio = 1.333333f;

		private Sprite _sprite;
		private float  _width  = -1f;
		private float  _height = -1f;

		public void Refresh() {
			if (!Target)
				Target = (RectTransform)transform;

			if (!Picture)
				Picture = FirstPicture();

			var width = Target.rect.width;

			if (width <= 0f)
				return;

			var sprite = Picture ? Picture.sprite : null;
			var ratio  = Ratio(sprite);
			var height = Mathf.Ceil(width / ratio);

			var element = Target.GetComponent<LayoutElement>() ?? Target.gameObject.AddComponent<LayoutElement>();
			var changed = sprite != _sprite
				|| !Mathf.Approximately(width, _width)
				|| !Mathf.Approximately(height, _height)
				|| !Mathf.Approximately(element.preferredHeight, height);

			element.preferredHeight = height;
			element.minHeight       = height;

			if (!changed)
				return;

			_sprite = sprite;
			_width  = width;
			_height = height;

			if (Target.parent is RectTransform parent)
				LayoutRebuilder.MarkLayoutForRebuild(parent);
		}

		private float Ratio(Sprite sprite) {
			var ratio = sprite && sprite.texture && sprite.texture.height > 0
				? sprite.texture.width / (float)sprite.texture.height
				: DefaultRatio;

			return Mathf.Clamp(ratio, Mathf.Min(MinRatio, MaxRatio), Mathf.Max(MinRatio, MaxRatio));
		}

		private Image FirstPicture() {
			for (var i = 0; i < Target.childCount; i++) {
				var image = Target.GetChild(i).GetComponent<Image>();

				if (image)
					return image;
			}

			return null;
		}

		private void OnEnable()
			=> Refresh();

		/// <summary>The rect was laid out again: the height follows its width.</summary>
		private void OnRectTransformDimensionsChange()
			=> Refresh();
	}
}
