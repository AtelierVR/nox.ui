using System.Threading;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Slides the knob of a <c>switch</c> element to the end matching its value, the way the CCK toggle
	/// prefab animates its own knob. The slide only runs while the knob has somewhere to go.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiSwitchKnob : MonoBehaviour {
		public RectTransform Knob;
		public float Offset = 17f;
		public float Speed = 18f;

		private bool _value;
		private float _x;
		private CancellationTokenSource _slide;

		public bool Value {
			get => _value;
			set {
				if (_value == value)
					return;

				_value = value;
				Slide();
			}
		}

		private void OnEnable() {
			_x = _value ? Offset : -Offset;
			Apply(_x);
		}

		/// <summary>Puts the knob at the end its value calls for, without sliding.</summary>
		public void Bind() {
			_x = _value
				? Offset
				: -Offset;
			Apply(_x);
		}

		private void OnDisable()
			=> UiAnim.Stop(ref _slide);

		private void Slide() {
			if (!isActiveAndEnabled)
				return;

			UiAnim.Run(this, ref _slide, () => {
				var target = _value ? Offset : -Offset;

				_x = Speed > 0f
					? Mathf.Lerp(_x, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime))
					: target;

				if (Mathf.Abs(target - _x) < 0.01f)
					_x = target;

				Apply(_x);

				return !Mathf.Approximately(_x, target);
			});
		}

		private void Apply(float x) {
			if (!Knob)
				return;

			var position = Knob.anchoredPosition;
			position.x = x;
			Knob.anchoredPosition = position;
		}
	}
}
