using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Draws the fade of a scroll view and clips its viewport. It follows the scroll through
	/// <c>ScrollRect.onValueChanged</c> and the size of the content through <see cref="UiRectWatcher"/>:
	/// nothing runs while the list does not move.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiScrollFade : MonoBehaviour {
		public ScrollRect Scroll;
		public RectTransform Top;
		public RectTransform Bottom;

		private bool _bound;

		/// <summary>
		/// Subscribes to the list. The handler calls it once the scroll and its gradients are in place: the
		/// component is enabled before it is handed them, so <c>OnEnable</c> cannot wire anything itself.
		/// </summary>
		public void Bind() {
			if (!Scroll)
				return;

			if (!_bound) {
				_bound = true;
				Scroll.onValueChanged.AddListener(OnScrolled);
				UiScrollEvents.Scrolled.AddListener(OnListScrolled);

				if (Scroll.content)
					UiRectWatcher.Watch(Scroll.content, Refresh);
			}

			Refresh();
		}

		private void OnEnable()
			=> Bind();

		private void OnDisable() {
			if (!_bound || !Scroll)
				return;

			_bound = false;
			Scroll.onValueChanged.RemoveListener(OnScrolled);
			UiScrollEvents.Scrolled.RemoveListener(OnListScrolled);

			if (Scroll.content)
				UiRectWatcher.Unwatch(Scroll.content, Refresh);
		}

		private void OnScrolled(Vector2 _)
			=> Refresh();

		/// <summary>The list was moved by a drag, outside of the <see cref="ScrollRect"/>.</summary>
		private void OnListScrolled(ScrollRect scroll) {
			if (ReferenceEquals(scroll, Scroll))
				Refresh();
		}

		private void Refresh() {
			if (!Scroll || !Scroll.content || !Scroll.viewport)
				return;

			var content = Scroll.content;
			var view    = Scroll.viewport;

			var contentHeight = content.rect.height;
			var viewHeight    = view.rect.height;
			var scrollable    = contentHeight - viewHeight > 1f;

			var offset = Mathf.Clamp(
				content.anchoredPosition.y,
				0f,
				Mathf.Max(0f, contentHeight - viewHeight)
			);

			if (Top)
				Top.gameObject.SetActive(scrollable && offset > 0.5f);

			if (Bottom)
				Bottom.gameObject.SetActive(scrollable && contentHeight - viewHeight - offset > 0.5f);

			Overlay(Top);
			Overlay(Bottom);
			Clip(view);
		}

		// The elements are built and reparented by the declarative pass, so the mask of the viewport may still hold
		// the bounds of a previous layout. Recomputing the clip after each change keeps the cut independent of the z
		// of the children and of the order they were mounted in.
		private static void Clip(RectTransform viewport) {
			if (viewport.TryGetComponent(out RectMask2D mask))
				mask.PerformClipping();
		}

		private static void Overlay(RectTransform rect) {
			if (!rect || UiDepth.IsOverlay(rect) || !rect.TryGetComponent(out Image image))
				return;

			var material = UiDepth.Overlay(image.material);

			if (material && image.material != material)
				image.material = material;
		}
	}
}
