using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Keyboards {
	public static class KeyboardLayouts {
		private const float ACTION = 2f;
		private const float WIDE = 3f;

		private static KeyboardLayout _qwerty;
		private static KeyboardLayout _azerty;
		private static KeyboardLayout _numeric;
		private static KeyboardLayout[] _all;

		public static KeyboardLayout Qwerty
			=> _qwerty ? _qwerty : _qwerty = BuildQwerty();

		public static KeyboardLayout Azerty
			=> _azerty ? _azerty : _azerty = BuildAzerty();

		public static KeyboardLayout Numeric
			=> _numeric ? _numeric : _numeric = BuildNumeric();

		public static KeyboardLayout[] All
			=> _all ??= new[] { Qwerty, Azerty, Numeric };

		public static IEnumerable<KeyboardLayout> Textual() {
			yield return Qwerty;
			yield return Azerty;
		}

		public static KeyboardLayout Find(string id) {
			if (string.IsNullOrEmpty(id))
				return null;

			foreach (var layout in All) {
				if (string.Equals(layout.Id, id, System.StringComparison.OrdinalIgnoreCase))
					return layout;
			}

			return null;
		}

		public static KeyboardLayout For(KeyboardInputMode mode)
			=> mode.IsNumeric()
				? Numeric
				: Qwerty;

		private static KeyboardLayout BuildQwerty() {
			var layout = KeyboardLayout.Create(
				"en",
				"QWERTY",
				Row(
					Tab(ACTION),
					Chars("`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "="),
					Suppr(1f),
					Settings(1f)
				),
				Row(
					SpacerKey(ACTION),
					Chars("q", "w", "e", "r", "t", "y", "u", "i", "o", "p", "[", "]", "\\"),
					Backspace(ACTION)
				),
				Row(
					Caps(ACTION),
					Chars("a", "s", "d", "f", "g", "h", "j", "k", "l", ";", "'"),
					Up(1f),
					C("?"),
					SpacerKey(ACTION)
				),
				Row(
					Shift(ACTION),
					Chars("z", "x", "c", "v", "b", "n", "m", ",", "."),
					C("/", "?"),
					Left(1f),
					Down(1f),
					Right(1f),
					Enter(ACTION)
				),
				SpaceRow()
			);

			layout.Pages[0].Id    = "main";
			layout.Pages[0].Title = "ABC";

			layout.AddPage(
				"special",
				"?123",
				Row(
					Tab(ACTION),
					Chars("1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "`"),
					Suppr(1f),
					Settings(1f)
				),
				Row(
					SpacerKey(ACTION),
					Chars("!", "@", "#", "$", "%", "^", "&", "*", "(", ")", "[", "]", "\\"),
					Backspace(ACTION)
				),
				Row(
					Caps(ACTION),
					Chars("-", "_", "=", "+", "{", "}", "|", ":", "\"", "<", ">"),
					Up(1f),
					C("?"),
					SpacerKey(ACTION)
				),
				Row(
					Shift(ACTION),
					Chars("~", "€", "©", "®", "§", "°", "±", "×", "÷", "µ"),
					Left(1f),
					Down(1f),
					Right(1f),
					Enter(ACTION)
				),
				SpaceRow()
			);

			return layout.WithMetrics(56f, 6f);
		}

		private static KeyboardLayout BuildAzerty() {
			var layout = KeyboardLayout.Create(
				"fr",
				"AZERTY",
				Row(
					Tab(ACTION),
					C("²"),
					C("&", "1"),
					C("é", "2", "~"),
					C("\"", "3", "#"),
					C("'", "4", "{"),
					C("(", "5", "["),
					C("-", "6", "|"),
					C("è", "7", "`"),
					C("_", "8", "\\"),
					C("ç", "9", "^"),
					C("à", "0", "@"),
					C(")", "°", "]"),
					C("=", "+", "}"),
					Suppr(1f),
					Settings(1f)
				),
				Row(
					SpacerKey(ACTION),
					C("a", null, "æ"),
					C("z"),
					C("e", null, "€"),
					C("r"),
					C("t"),
					C("y"),
					C("u"),
					C("i"),
					C("o", null, "œ"),
					C("p"),
					C("^", "¨"),
					C("?", "$", "£"),
					C(".", "/", ","),
					Backspace(ACTION)
				),
				Row(
					Caps(ACTION),
					C("q"),
					C("s", null, "ß"),
					C("d"),
					C("f"),
					C("g"),
					C("h"),
					C("j"),
					C("k"),
					C("l"),
					C("m"),
					C("ù", "%"),
					Up(1f),
					C("*", "µ"),
					SpacerKey(ACTION)
				),
				Row(
					Shift(ACTION),
					C("w"),
					C("x"),
					C("c", null, "©"),
					C("v"),
					C("b"),
					C("n"),
					C(",", "?"),
					C(";", "."),
					C(":", "/"),
					C("!", "§"),
					Left(1f),
					Down(1f),
					Right(1f),
					Enter(ACTION)
				),
				SpaceRow()
			);

			layout.Pages[0].Id    = "main";
			layout.Pages[0].Title = "ABC";

			layout.AddPage(
				"special",
				"?123",
				Row(
					Tab(ACTION),
					Chars("1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "°", "+", "`"),
					Suppr(1f),
					Settings(1f)
				),
				Row(
					SpacerKey(ACTION),
					Chars("é", "è", "ê", "à", "ù", "ç", "œ", "«", "»", "$", "€", "£", "¥"),
					Backspace(ACTION)
				),
				Row(
					Caps(ACTION),
					Chars("(", ")", "[", "]", "{", "}", "<", ">", "|", "\\", "@"),
					Up(1f),
					SpacerKey(1f),
					SpacerKey(1f),
					SpacerKey(1f)
				),
				Row(
					Shift(ACTION),
					Chars("%", "&", "#", "§", "~", "^", "µ", "¤", "÷", "×"),
					Left(1f),
					Down(1f),
					Right(1f),
					Enter(ACTION)
				),
				SpaceRow()
			);

			return layout.WithMetrics(56f, 6f);
		}

		private static KeyboardLayout BuildNumeric()
			=> KeyboardLayout.Create(
				"numeric",
				"123",
				Row(C("1"), C("2"), C("3"), Backspace(1.25f)),
				Row(C("4"), C("5"), C("6"), Clear(1.25f)),
				Row(C("7"), C("8"), C("9"), Enter(1.25f)),
				Row(
					Limited(".", KeyboardInputMode.Decimal, KeyboardInputMode.Phone),
					C("0"),
					Limited(",", KeyboardInputMode.Decimal),
					Limited("-", KeyboardInputMode.Phone),
					Limited("+", KeyboardInputMode.Phone)
				)
			).WithMetrics(60f, 6f).AsNumeric();

		private static KeyboardRow SpaceRow()
			=> Row(
				Cut(1f),
				Copy(1f),
				Paste(1f),
				SpacerKey(WIDE),
				Space(5f),
				SpacerKey(ACTION),
				Ctrl(1f),
				AltGrKey(1f),
				Page(ACTION)
			);

		private static KeyboardRow Row(params object[] parts) {
			var keys = new List<KeyboardKey>(parts.Length);

			foreach (var part in parts) {
				switch (part) {
					case KeyboardKey key:
						keys.Add(key);
						break;
					case KeyboardKey[] many:
						keys.AddRange(many);
						break;
				}
			}

			return new KeyboardRow(keys.ToArray());
		}

		private static KeyboardKey[] Chars(params string[] values) {
			var keys = new KeyboardKey[values.Length];

			for (var i = 0; i < values.Length; i++)
				keys[i] = C(values[i]);

			return keys;
		}

		private static KeyboardKey C(string value, string shift = null, string alt = null, float units = 1f)
			=> KeyboardKey.Character(value, shift, alt, units);

		private static KeyboardKey Limited(string value, params KeyboardInputMode[] modes)
			=> new() {
				Kind  = KeyboardKeyKind.Character,
				Label = value,
				Value = value,
				Modes = modes
			};

		private static KeyboardKey SpacerKey(float units)
			=> KeyboardKey.Action(KeyboardKeyKind.Spacer, string.Empty, units);

		private static KeyboardKey Shift(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Shift, KeyboardIcons.Shift, units, toggle: true);

		private static KeyboardKey AltGrKey(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.AltGr, KeyboardIcons.AltGr, units, toggle: true);

		private static KeyboardKey Ctrl(float units)
			=> new() {
				Kind  = KeyboardKeyKind.Control,
				Label = "Ctrl",
				Units = units,
				Size  = 13f
			};

		private static KeyboardKey Caps(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.CapsLock, KeyboardIcons.CapsLock, units, toggle: true);

		private static KeyboardKey Tab(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Tab, KeyboardIcons.Tab, units);

		private static KeyboardKey Backspace(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Backspace, KeyboardIcons.Backspace, units);

		private static KeyboardKey Clear(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Clear, KeyboardIcons.Clear, units);

		private static KeyboardKey Settings(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Settings, KeyboardIcons.Settings, units);

		private static KeyboardKey Suppr(float units)
			=> new() {
				Kind  = KeyboardKeyKind.Delete,
				Label = "Suppr",
				Units = units,
				Size  = 15f
			};

		private static KeyboardKey Enter(float units)
			=> Tall(KeyboardKey.IconKey(KeyboardKeyKind.Enter, KeyboardIcons.Enter, units), 1f);

		private static KeyboardKey Space(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Space, KeyboardIcons.Space, units);

		private static KeyboardKey Page(float units)
			=> KeyboardKey.Action(KeyboardKeyKind.Page, "?123", units);

		private static KeyboardKey Close(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Close, KeyboardIcons.Close, units);

		private static KeyboardKey Cut(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Cut, KeyboardIcons.Cut, units);

		private static KeyboardKey Copy(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Copy, KeyboardIcons.Copy, units);

		private static KeyboardKey Paste(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Paste, KeyboardIcons.Paste, units);

		private static KeyboardKey Up(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Up, KeyboardIcons.Up, units);

		private static KeyboardKey Down(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Down, KeyboardIcons.Down, units);

		private static KeyboardKey Left(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Left, KeyboardIcons.Left, units);

		private static KeyboardKey Right(float units)
			=> KeyboardKey.IconKey(KeyboardKeyKind.Right, KeyboardIcons.Right, units);

		private static KeyboardKey Tall(KeyboardKey key, float height) {
			key.Height = height;

			return key;
		}
	}
}
