using System;
using System.Collections.Generic;

namespace Nox.UI.Keyboards {
	[Serializable]
	public sealed class KeyboardPage {
		public string Id = "main";
		public string Title = "ABC";

		public KeyboardInputMode[] Modes;

		public List<KeyboardRow> Rows = new();

		public bool Supports(KeyboardInputMode mode)
			=> Modes == null || Modes.Length == 0 || Array.IndexOf(Modes, mode) >= 0;

		public KeyboardPage() {
		}

		public KeyboardPage(string id, string title, params KeyboardRow[] rows) {
			Id    = id;
			Title = title;
			Rows  = rows == null
				? new List<KeyboardRow>()
				: new List<KeyboardRow>(rows);
		}

		public KeyboardPage In(KeyboardInputMode[] modes) {
			Modes = modes;

			return this;
		}

		public KeyboardRow AddRow(params KeyboardKey[] keys) {
			var row = new KeyboardRow(keys);
			Rows ??= new List<KeyboardRow>();
			Rows.Add(row);

			return row;
		}
	}
}
