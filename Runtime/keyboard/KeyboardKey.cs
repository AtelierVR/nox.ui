using System;
using UnityEngine;

namespace Nox.UI.Keyboards {
	[Serializable]
	public sealed class KeyboardKey {
		public KeyboardKeyKind Kind = KeyboardKeyKind.Character;

		public string Id;
		public string Label;
		public string ShiftLabel;
		public string AltLabel;
		public string Value;
		public string AltValue;

		public float Units = 1f;
		public float Height = 1f;
		public float Size;

		public bool Toggle;

		public string Style;
		public string Icon;

		public KeyboardInputMode[] Modes;

		public bool IsCharacter
			=> Kind == KeyboardKeyKind.Character;

		public bool IsAvailable(KeyboardInputMode mode)
			=> Modes == null || Modes.Length == 0 || Array.IndexOf(Modes, mode) >= 0;

		public string Identifier
			=> string.IsNullOrEmpty(Id)
				? Kind + ":" + (Value ?? Label ?? string.Empty)
				: Id;

		public bool IsLetter {
			get {
				var value = Value ?? Label;

				return !string.IsNullOrEmpty(value) && value.Length == 1 && char.IsLetter(value[0]);
			}
		}

		public string ResolveLabel(bool shifted) {
			if (Kind != KeyboardKeyKind.Character)
				return string.IsNullOrEmpty(Label)
					? DefaultLabel(Kind)
					: Label;

			if (shifted && !string.IsNullOrEmpty(ShiftLabel))
				return ShiftLabel;

			var label = string.IsNullOrEmpty(Label) ? Value : Label;

			return shifted
				? Upper(label)
				: label;
		}

		public string ResolveValue(bool shifted) {
			if (Kind != KeyboardKeyKind.Character)
				return Value;

			var value = string.IsNullOrEmpty(Value) ? Label : Value;

			return shifted
				? Upper(value)
				: value;
		}

		public string ResolveValue(bool shifted, bool alt) {
			if (!alt)
				return ResolveValue(shifted);

			return Kind == KeyboardKeyKind.Character
				? AltValueOf
				: string.Empty;
		}

		public bool HasAlt
			=> Kind == KeyboardKeyKind.Character && !string.IsNullOrEmpty(AltValueOf);

		public string AltValueOf
			=> string.IsNullOrEmpty(AltValue) ? AltLabel : AltValue;

		public string AlternateShift
			=> Kind == KeyboardKeyKind.Character && !IsLetter && !string.IsNullOrEmpty(ShiftLabel)
				? ShiftLabel
				: null;

		public string AlternateAlt
			=> HasAlt
				? AltValueOf
				: null;

		private static string Upper(string value)
			=> string.IsNullOrEmpty(value)
				? value
				: value.Length == 1 && char.IsLetter(value[0])
					? char.ToUpperInvariant(value[0]).ToString()
					: value.Length == 1
						? value
						: value.ToUpperInvariant();

		public static string DefaultLabel(KeyboardKeyKind kind)
			=> kind switch {
				KeyboardKeyKind.Shift     => "Shift",
				KeyboardKeyKind.AltGr     => "AltGr",
				KeyboardKeyKind.Control   => "Ctrl",
				KeyboardKeyKind.CapsLock  => "Caps",
				KeyboardKeyKind.Backspace => "Del",
				KeyboardKeyKind.Delete    => "Del",
				KeyboardKeyKind.Enter     => "Enter",
				KeyboardKeyKind.Space     => string.Empty,
				KeyboardKeyKind.Tab       => "Tab",
				KeyboardKeyKind.Clear     => "Clear",
				KeyboardKeyKind.Layout    => "Layout",
				KeyboardKeyKind.Page      => "More",
				KeyboardKeyKind.Mode      => "Mode",
				KeyboardKeyKind.Close     => "Close",
				KeyboardKeyKind.Left      => "<",
				KeyboardKeyKind.Right     => ">",
				KeyboardKeyKind.Up        => "^",
				KeyboardKeyKind.Down      => "v",
				KeyboardKeyKind.Home      => "Home",
				KeyboardKeyKind.End       => "End",
				_                          => kind.ToString()
			};

		public static KeyboardKey Character(string value, string shift = null, string alt = null, float units = 1f)
			=> new() {
				Kind       = KeyboardKeyKind.Character,
				Label      = value,
				ShiftLabel = shift,
				AltLabel   = alt,
				Value      = value,
				Units      = units
			};

		public static KeyboardKey Action(KeyboardKeyKind kind, string label = null, float units = 1.5f, string style = null, bool toggle = false)
			=> new() {
				Kind   = kind,
				Label  = label,
				Units  = units,
				Style  = style,
				Toggle = toggle
			};

		public static KeyboardKey IconKey(KeyboardKeyKind kind, string icon, float units = 1.5f, string style = null, bool toggle = false)
			=> new() {
				Kind   = kind,
				Icon   = icon,
				Units  = units,
				Style  = style,
				Toggle = toggle
			};
	}
}
