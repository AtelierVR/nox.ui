using System;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Follows the scroll of the <see cref="ScrollRect"/> it sits under and reports its offset: the position
	/// is read when the scroll actually moves, not every frame.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiScrollObserver : MonoBehaviour {
		public Action<float, float> Callback;

		private ScrollRect _scroll;
		private RectTransform _viewport;
		private float _offset = float.NaN;
		private float _height = float.NaN;

		private void OnEnable() {
			_scroll = GetComponentInParent<ScrollRect>();

			if (!_scroll)
				return;

			_viewport = _scroll.viewport ? _scroll.viewport : (RectTransform)_scroll.transform;
			_scroll.onValueChanged.AddListener(OnScrolled);
			UiScrollEvents.Scrolled.AddListener(OnListScrolled);

			if (_scroll.content)
				UiRectWatcher.Watch(_scroll.content, Notify);

			Notify();
		}

		private void OnDisable() {
			if (_scroll) {
				_scroll.onValueChanged.RemoveListener(OnScrolled);
				UiScrollEvents.Scrolled.RemoveListener(OnListScrolled);

				if (_scroll.content)
					UiRectWatcher.Unwatch(_scroll.content, Notify);

				_scroll = null;
			}

			_viewport = null;
		}

		private void OnListScrolled(ScrollRect scroll) {
			if (ReferenceEquals(scroll, _scroll))
				Notify();
		}

		private void OnScrolled(Vector2 _)
			=> Notify();

		private void Notify() {
			if (Callback == null || !_scroll || !_viewport)
				return;

			var content = _scroll.content;

			if (!content)
				return;

			var offset = Mathf.Max(0f, content.anchoredPosition.y);
			var height = _viewport.rect.height;

			if (Mathf.Approximately(offset, _offset) && Mathf.Approximately(height, _height))
				return;

			_offset = offset;
			_height = height;
			Callback(offset, height);
		}
	}
}
