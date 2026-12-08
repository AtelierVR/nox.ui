using UnityEngine;
using UnityEngine.EventSystems;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Marks a control of an idle-tracked page (<c>idle-hot</c>): while a pointer rests on it, the chrome
	/// bound to the page (<see cref="UiIdleFade"/>) stays visible instead of fading out.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiIdleHot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
		private UiIdleGroup _group;
		private bool _inside;

		private UiIdleGroup Group {
			get {
				if (!_group)
					_group = UiIdleGroup.Find(transform.parent) ?? UiIdleGroup.Find(transform);

				return _group;
			}
		}

		public void OnPointerEnter(PointerEventData eventData) {
			if (_inside)
				return;

			_inside = true;
			Group?.Hot(true);
		}

		public void OnPointerExit(PointerEventData eventData) {
			if (!_inside)
				return;

			_inside = false;
			Group?.Hot(false);
		}

		private void OnDisable() {
			if (!_inside)
				return;

			_inside = false;
			Group?.Hot(false);
		}
	}
}
