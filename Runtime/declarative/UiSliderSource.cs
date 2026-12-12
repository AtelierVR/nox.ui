using System;
using System.Linq;
using Nox.CCK.Language;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Drives a <see cref="Slider"/> from a value handed over once or from a <see cref="IUiValue"/> that tells when
	/// it changed (a playback progress, a setting a page can reset on its own), without notifying the listeners,
	/// and writes the value it now holds into the label of the element: the text of a slider follows the drag, it
	/// is not rebuilt. The changes made by the user are forwarded to the bound action.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiSliderSource : MonoBehaviour {
		public Slider  Slider;
		public object  Source;
		public Delegate Changed;

		/// <summary>Localized label of the value, at the left end of the bar.</summary>
		public TextLanguage Value;

		/// <summary>Localized label of the type, at the right end of the bar.</summary>
		public TextLanguage Unit;

		public void Refresh() {
			if (!Slider)
				return;

			var raw = Source is IUiValue watched
				? watched.Value
				: Source;

			var value = Mathf.Clamp(
				UiValue.ToFloat(raw, Slider.value),
				Slider.minValue,
				Slider.maxValue
			);

			if (!Mathf.Approximately(Slider.value, value))
				Slider.SetValueWithoutNotify(value);

			Show(Slider.value);
		}

		/// <summary>Writes the value into the labels of the element, the way the element declared them.</summary>
		public void Show(float value) {
			var arguments = Arguments(value);

			Apply(Value, arguments);
			Apply(Unit, arguments);
		}

		private static void Apply(TextLanguage language, string[] arguments) {
			if (!language)
				return;

			language.arguments = arguments;
			language.UpdateText();
		}

		/// <summary>
		/// The six forms a value may be read in, so the entry the row names decides how it shows: whole, two
		/// decimals, both as a percentage, binary and hexadecimal.
		/// </summary>
		public static string[] Arguments(float value) {
			var bytes = BitConverter.GetBytes(value);

			return new[] {
				value.ToString("0"),
				value.ToString("0.00"),
				(value * 100f).ToString("0"),
				(value * 100f).ToString("0.00"),
				string.Concat(bytes.Select(byteValue => Convert.ToString(byteValue, 2).PadLeft(8, '0'))),
				string.Concat(bytes.Select(byteValue => byteValue.ToString("X2"))),
			};
		}

		private void OnEnable() {
			if (!Slider)
				Slider = GetComponent<Slider>();

			if (!Slider)
				return;

			Slider.onValueChanged.RemoveListener(OnValue);
			Slider.onValueChanged.AddListener(OnValue);

			if (Source is IUiValue watched) {
				watched.Changed.AddListener(Refresh);
				watched.Bind();
			}
		}

		private void OnDisable() {
			if (Slider)
				Slider.onValueChanged.RemoveListener(OnValue);

			if (Source is IUiValue watched) {
				watched.Changed.RemoveListener(Refresh);
				watched.Unbind();
			}
		}

		private void OnValue(float value) {
			Show(value);

			switch (Changed) {
				case Action<float> action:
					action(value);
					break;
				case Action<double> action:
					action(value);
					break;
			}
		}
	}
}
