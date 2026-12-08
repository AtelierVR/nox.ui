using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// Suggestion source carried by the field itself. The keyboard looks for a source on the field, then on its
	/// parents (see <c>UiKeyboard.ReadSuggestions</c>): a page assembled at runtime, whose fields are not its
	/// children, puts this on the input so the keyboard finds the words where it looks for them.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class KeyboardSuggestionSource : MonoBehaviour, IKeyboardSuggestions {
		public IKeyboardSuggestions Source;

		public IReadOnlyList<string> Suggest(string word, string text, int count)
			=> Source != null
				? Source.Suggest(word, text, count)
				: Array.Empty<string>();
	}
}
