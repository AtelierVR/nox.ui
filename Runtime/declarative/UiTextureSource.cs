using System;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Feeds a <see cref="RawImage"/> from a live texture: either a <see cref="Texture"/> handed over
	/// once, or a provider polled every frame (a video decoder writing into the same buffer, for
	/// instance). The graphic is disabled while no texture is available so an empty white quad is
	/// never drawn.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiTextureSource : MonoBehaviour {
		public RawImage Raw;
		public object Source;
		public bool RatioFit;

		/// <summary>Ken Burns: the texture fills the quad, cropped to keep its aspect.</summary>
		public bool Cover;

		private AspectRatioFitter _fitter;

		public void Refresh() {
			if (!Raw)
				return;

			var texture = Resolve();

			if (Raw.texture != texture)
				Raw.texture = texture;

			var shown = texture != null;
			if (Raw.enabled != shown)
				Raw.enabled = shown;

			if (Cover)
				ApplyCover(texture);

			if (!RatioFit || !texture || texture.height <= 0)
				return;

			if (!_fitter) {
				_fitter = GetComponent<AspectRatioFitter>();

				if (!_fitter)
					_fitter = gameObject.AddComponent<AspectRatioFitter>();

				_fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
			}

			var ratio = (float)texture.width / texture.height;

			if (!Mathf.Approximately(_fitter.aspectRatio, ratio))
				_fitter.aspectRatio = ratio;
		}

		/// <summary>Crops the texture so it covers the quad without distortion.</summary>
		private void ApplyCover(Texture texture) {
			if (!texture || texture.height <= 0)
				return;

			var size = ((RectTransform)transform).rect.size;

			if (size.x <= 0f || size.y <= 0f)
				return;

			var textureAspect = (float)texture.width / texture.height;
			var rectAspect    = size.x / size.y;

			Raw.uvRect = rectAspect > textureAspect
				? new Rect(0f, (1f - textureAspect / rectAspect) * 0.5f, 1f, textureAspect / rectAspect)
				: new Rect((1f - rectAspect / textureAspect) * 0.5f, 0f, rectAspect / textureAspect, 1f);
		}

		private Texture Resolve()
			=> Source switch {
				Func<Texture> provider => provider(),
				Texture texture => texture,
				_ => null
			};

		private void OnEnable()
			=> Refresh();

		/// <summary>
		/// The quad was laid out: the crop of a covering texture depends on its size, which is not known yet
		/// when the element is built (the cover kept the whole texture until the next layout).
		/// </summary>
		private void OnRectTransformDimensionsChange()
			=> Refresh();
	}
}
