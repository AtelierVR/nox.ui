using Nox.CCK.Network;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiCoverImage : MonoBehaviour {
		public Image Image;

		/// <summary>
		/// Bleed applied on the four sides. Negative values grow the image past its
		/// parent so the clipped edges never show the texture seams Unity leaves
		/// when the cover fit rounds the size.
		/// </summary>
		public UiEdge Inset = UiEdge.Zero;

		/// <summary>Width of the alpha mask on one side of the picture; 0 disables it.</summary>
		public float Fade;

		/// <summary>Fade the right edge instead of the left one.</summary>
		public bool FadeRight = true;

		/// <summary>Width past which the picture stops growing; 0 means the whole band. It is
		/// anchored on the left of the band so a narrow band still shows the whole picture.</summary>
		public float MaxWidth;

		private RectTransform _rect;
		private Vector2 _area = new Vector2(-1f, -1f);
		private UiEdge _inset = UiEdge.Zero;
		private Texture _texture;
		private UiAlphaFade _fade;
		private Texture _fadeTexture;
		private NetworkImage _network;
		private bool _bound;
		private float _maxWidth = -1f;

		public void Refresh() {
			if (!Image)
				Image = GetComponent<Image>();

			Bind();
			ApplyFade(Image ? Image.sprite : null);

			if (!Image)
				return;

			var sprite = Image.sprite;

			if (!sprite || !sprite.texture)
				return;

			if (!_rect)
				_rect = (RectTransform)transform;

			if (_rect.parent is not RectTransform parent)
				return;

			var area = parent.rect.size + new Vector2(
				-(Inset.Left + Inset.Right),
				-(Inset.Top + Inset.Bottom)
			);

			if (area.x <= 0f || area.y <= 0f)
				return;

			var band = area.x;

			if (MaxWidth > 0f && area.x > MaxWidth)
				area.x = MaxWidth;

			var aspect = sprite.texture.width / (float)sprite.texture.height;

			var size = area.x / area.y > aspect
				? new Vector2(area.x, area.x / aspect)
				: new Vector2(area.y * aspect, area.y);

			var offset = new Vector2(
				(Inset.Right - Inset.Left) * 0.5f,
				(Inset.Top - Inset.Bottom) * 0.5f
			);

			offset.x -= (band - area.x) * 0.5f;

			var upToDate = area == _area
				&& Mathf.Approximately(MaxWidth, _maxWidth)
				&& Inset.Equals(_inset)
				&& sprite.texture == _texture
				&& _rect.sizeDelta == size
				&& _rect.anchoredPosition == offset
				&& _rect.anchorMin == new Vector2(0.5f, 0.5f)
				&& _rect.anchorMax == new Vector2(0.5f, 0.5f);

			if (upToDate)
				return;

			_area = area;
			_maxWidth = MaxWidth;
			_inset = Inset;
			_texture = sprite.texture;

			_rect.anchorMin = new Vector2(0.5f, 0.5f);
			_rect.anchorMax = new Vector2(0.5f, 0.5f);
			_rect.pivot = new Vector2(0.5f, 0.5f);
			_rect.sizeDelta = size;
			_rect.anchoredPosition = offset;
		}

		private void OnEnable()
			=> Refresh();

		private void OnDestroy() {
			if (!_bound || !_network)
				return;

			_bound = false;
			_network.OnSuccess.RemoveListener(OnLoaded);
		}

		/// <summary>
		/// A picture loaded from a URL arrives late: the network component announces it, so the crop is
		/// computed on the texture instead of being polled every frame.
		/// </summary>
		private void Bind() {
			if (_bound)
				return;

			if (!_network)
				_network = GetComponent<NetworkImage>();

			if (!_network)
				return;

			_bound = true;
			_network.OnSuccess.AddListener(OnLoaded);
		}

		private void OnLoaded(Texture2D texture)
			=> Refresh();


		/// <summary>
		/// Keeps the alpha mask of the picture in sync: the element is updated on every render, so the
		/// mask is re-armed there instead of in a hook that only runs once.
		/// </summary>
		private void ApplyFade(Sprite sprite) {
			if (!_fade)
				_fade = GetComponent<UiAlphaFade>();

			if (Fade <= 0f) {
				if (_fade && _fade.enabled)
					_fade.enabled = false;

				return;
			}

			if (!_fade)
				_fade = gameObject.AddComponent<UiAlphaFade>();

			var changed = _fade.Width != Fade
				|| _fade.Right != FadeRight;

			if (changed) {
				_fade.Width = Fade;
				_fade.Right = FadeRight;
			}

			_fade.enabled = true;

			var texture = sprite
				? sprite.texture
				: null;

			if (changed || texture != _fadeTexture) {
				_fadeTexture = texture;
				_fade.Refresh();
			}
		}

		/// <summary>The rect was laid out again: the crop depends on its size.</summary>
		private void OnRectTransformDimensionsChange()
			=> Refresh();
	}
}
