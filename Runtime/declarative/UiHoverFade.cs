using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Marker that stops a hover from reaching the ancestors of its element,
	/// the same way <c>stopPropagation()</c> does in the DOM.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiHoverStop : MonoBehaviour {
	}

	/// <summary>
	/// Raises the enter/exit handlers of an element that is not a button (<c>onEnter</c>, <c>onExit</c>): a box
	/// can react to the pointer like a card does without being pressable.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
		public Delegate Enter;
		public Delegate Exit;

		public void OnPointerEnter(PointerEventData eventData)
			=> Invoke(Enter);

		public void OnPointerExit(PointerEventData eventData)
			=> Invoke(Exit);

		private static void Invoke(Delegate handler) {
			switch (handler) {
				case null:
					return;
				case Action action:
					action();
					break;
				default:
					handler.DynamicInvoke();
					break;
			}
		}
	}

	/// <summary>
	/// Fades a graphic in while the element (or one of its descendants) is hovered.
	/// It sits on the element root so uGUI's pointer enter/exit, which walks the whole
	/// ancestor chain, reaches every container above the hovered graphic.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiHoverFade : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
		public Graphic Target;
		public float Alpha = 0.012f;
		public float Speed = 12f;

		private bool _hovered;
		private float _current;

		public void Bind(Graphic target, float alpha) {
			Target = target;
			Alpha  = alpha;
			Apply();
		}

		private void OnEnable() {
			_hovered = false;
			_current = 0f;
			Apply();
		}

		private void OnDisable() {
			_hovered = false;
			_current = 0f;
			Apply();
		}

		public void OnPointerEnter(PointerEventData eventData) {
			if (Stopped(eventData))
				return;

			_hovered = true;
		}

		public void OnPointerExit(PointerEventData eventData)
			=> _hovered = false;

		private bool Stopped(PointerEventData eventData) {
			var source = eventData?.pointerEnter ? eventData.pointerEnter.transform : null;

			if (!source)
				return false;

			for (var node = source; node && node != transform; node = node.parent) {
				if (node.TryGetComponent(out UiHoverStop stop) && stop.enabled)
					return true;
			}

			return false;
		}

		private void Update() {
			var next = Mathf.MoveTowards(_current, _hovered ? Alpha : 0f, Speed * Time.unscaledDeltaTime);

			if (Mathf.Approximately(next, _current))
				return;

			_current = next;
			Apply();
		}

		private void Apply() {
			var graphic = Target ? Target : GetComponent<Graphic>();

			if (!graphic)
				return;

			var color = graphic.color;
			graphic.color = new Color(color.r, color.g, color.b, _current);
		}
	}
}
