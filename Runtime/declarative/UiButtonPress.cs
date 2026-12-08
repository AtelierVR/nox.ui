using System;
using System.Threading;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using Nox.UI.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiButtonPress : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IUiPressTarget {
		public RectTransform Face;
		public float Depth = -5f;
		public float PressDepth = 2f;
		public float Speed = 18f;
		public RectTransform Fill;
		public float FillSpeed = 10f;
		public AudioMenuTrigger Hover;
		public AudioMenuTrigger Click;

		public Delegate Enter;
		public Delegate Exit;
		public Delegate Down;
		public Delegate Up;
		public Delegate LongPress;
		public float LongPressDelay = 0.5f;

		private bool _hovered;
		private bool _pressed;
		private bool _longFired;
		private float _hold;
		private float _rayPress;
		private float _z;
		private float _fill;
		private CancellationTokenSource _anim;

		private void OnEnable() {
			_pressed   = false;
			_longFired = false;
			_hold      = 0f;
			_rayPress  = 0f;
			_hovered   = false;
			_z         = Depth;
			Apply(_z);

			_fill = 0f;
			ApplyFill();

		}

		private void OnDisable() {

			_pressed   = false;
			_longFired = false;
			_hold      = 0f;
			_rayPress  = 0f;
			_fill      = 0f;
			ApplyFill();

			UiAnim.Stop(ref _anim);
		}

		public void OnPointerEnter(PointerEventData eventData) {
			if (_hovered)
				return;

			_hovered = true;
			Hover?.OnAction();
			Invoke(Enter);
		}

		public void OnPointerExit(PointerEventData eventData) {
			_hovered = false;

			if (_pressed) {
				_pressed   = false;
				_longFired = false;
				_hold      = 0f;
				_rayPress  = 0f;

				Animate();
			}

			Invoke(Exit);
		}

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

		public void OnPointerDown(PointerEventData eventData) {
			_pressed   = true;
			_longFired = false;
			_hold      = 0f;

			Animate();

			Invoke(Down);
		}

		public void OnPointerUp(PointerEventData eventData) {
			_pressed = false;
			_hold    = 0f;

			Animate();

			Invoke(Up);
		}

		/// <summary>True once when the current press turned into a long press, so the click it ends is ignored.</summary>
		public bool ConsumeLongPress() {
			if (!_longFired)
				return false;

			_longFired = false;
			return true;
		}

		public void SetPress(float amount) {
			amount = Mathf.Clamp01(amount);

			if (_rayPress == amount)
				return;

			_rayPress = amount;

			Animate();
		}

		public void OnPointerClick(PointerEventData eventData) {
			if (eventData.button != PointerEventData.InputButton.Left)
				return;

			Click?.OnAction();
		}

		private float Press
			=> Mathf.Max(_pressed ? 1f : 0f, _rayPress);

		/// <summary>Fires the long press of the current hold, once, when the delay is reached.</summary>
		private void Hold() {
			if (!_pressed || _longFired || LongPress == null)
				return;

			_hold += Time.unscaledDeltaTime;

			if (_hold < LongPressDelay)
				return;

			_longFired = true;
			Invoke(LongPress);
		}

		/// <summary>
		/// Animates the press until it settles: the loop stops as soon as the face is at rest and no fill is left, so a
		/// button that is not touched runs nothing.
		/// </summary>
		private void Animate()
			=> UiAnim.Run(this, ref _anim, Step);

		private bool Step() {
			Hold();

			var target = Depth + PressDepth * Press;
			_z = Mathf.MoveTowards(_z, target, Speed * Time.unscaledDeltaTime);
			Apply(_z);

			_fill = Mathf.MoveTowards(_fill, Press, FillSpeed * Time.unscaledDeltaTime);
			ApplyFill();

			return _pressed
			       || _rayPress > 0f
			       || _hold > 0f
			       || !Mathf.Approximately(_z, Depth)
			       || _fill > 0.0001f;
		}

		private void Apply(float z) {
			if (!Face)
				return;

			var position = Face.localPosition;
			Face.localPosition = new Vector3(position.x, position.y, z);
		}

		/// <summary>
		/// Grew by the press, the fill covers the face at full strength: it starts from nothing and takes the size
		/// of the button, so a round plate (a mask) leaves a growing disc instead of a square.
		/// </summary>
		private void ApplyFill() {
			if (!Fill)
				return;

			var shown = _fill > 0.001f;

			if (Fill.gameObject.activeSelf != shown)
				Fill.gameObject.SetActive(shown);

			if (!shown)
				return;

			var size = Fill.parent is RectTransform parent && parent.rect.width > 0f
				? parent.rect.size
				: Vector2.one * 150f;

			Fill.sizeDelta = size * _fill;
		}
	}
}
