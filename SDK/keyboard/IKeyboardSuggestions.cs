using System.Collections.Generic;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// Source of the completion words the keyboard offers above its keys. A component on the field, on one of its
	/// parents, or the <c>suggestions</c> property of the keyboard, can implement it: the keyboard then asks it
	/// instead of the built-in dictionaries, which is what lets a page offer its own vocabulary (setting names,
	/// commands, contacts...).
	/// </summary>
	public interface IKeyboardSuggestions {
		/// <summary>
		/// Words to offer for what the player is typing.
		/// </summary>
		/// <param name="word">Word under the caret, already trimmed of what precedes it.</param>
		/// <param name="text">Whole text of the field.</param>
		/// <param name="count">Maximum number of words to return.</param>
		/// <returns>The words, most relevant first, empty when nothing matches.</returns>
		IReadOnlyList<string> Suggest(string word, string text, int count);
	}
}
