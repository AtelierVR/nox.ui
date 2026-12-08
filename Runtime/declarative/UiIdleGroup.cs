using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Tracks the pointer activity of a page so its chrome can be hidden while nothing happens.
	/// It owns the state (hovered + time of the last movement), <see cref="UiIdleFade"/> reads it.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiIdleGroup : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler {
		/// <summary>Whether at least one pointer (or the mouse) is over the page.</summary>
		public bool Hovered
			=> _pointers > 0 || _mouse;

		/// <summary>Unscaled time of the last pointer activity (enter or move).</summary>
		public float LastActivity { get; private set; }

		/// <summary>Whether a pointer rests on a control of the page (see <see cref="UiIdleHot"/>).</summary>
		public bool Busy
			=> _hot > 0;

		private int  _pointers;
		private int  _hot;
		private bool _mouse;

		private readonly List<UiIdleFade> _fades = new();

		public void OnPointerEnter(PointerEventData eventData) {
			_pointers++;
			LastActivity = Time.unscaledTime;
			Notify();
		}

		public void OnPointerExit(PointerEventData eventData) {
			_pointers = Mathf.Max(0, _pointers - 1);
			Notify();
		}

		public void OnPointerMove(PointerEventData eventData) {
			LastActivity = Time.unscaledTime;
			Notify();
		}

		/// <summary>
		/// A control of the page announced that a pointer is on it (or left it): the chrome must stay
		/// visible while it is the case, and the idle delay restarts on both edges.
		/// </summary>
		public void Hot(bool inside) {
			_hot = Mathf.Max(0, _hot + (inside ? 1 : -1));
			LastActivity = Time.unscaledTime;
			Notify();
		}

		internal void Register(UiIdleFade fade) {
			if (!fade || _fades.Contains(fade))
				return;

			_fades.Add(fade);
		}

		internal void Unregister(UiIdleFade fade)
			=> _fades.Remove(fade);

		private void Notify() {
			for (var i = _fades.Count - 1; i >= 0; i--) {
				var fade = _fades[i];

				if (fade)
					fade.OnIdleChanged();
				else
					_fades.RemoveAt(i);
			}
		}

		private void Update() {
			var over = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

			if (over == _mouse)
				return;

			_mouse = over;

			if (over)
				LastActivity = Time.unscaledTime;

			Notify();
		}

		public static UiIdleGroup Find(Transform from)
			=> from ? from.GetComponentInParent<UiIdleGroup>() : null;
	}
}
