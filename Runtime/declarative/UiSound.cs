using Nox.UI.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler {
		public AudioMenuTrigger Hover;
		public AudioMenuTrigger Click;

		public void OnPointerEnter(PointerEventData eventData)
			=> Hover?.OnAction();

		public void OnPointerDown(PointerEventData eventData) {
			if (eventData.button != PointerEventData.InputButton.Left)
				return;

			Click?.OnAction();
		}
	}
}
