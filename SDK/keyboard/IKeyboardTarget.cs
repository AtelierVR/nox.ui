using UnityEngine;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// What the keyboard can type into. A text field, a scripted page, a terminal: anything that has a text, a
	/// caret and a mode implements it and the keyboard drives it without knowing what it is.
	/// </summary>
	public interface IKeyboardTarget {
		/// <summary>Object the target lives on: the keyboard places itself against it.</summary>
		GameObject Host { get; }

		/// <summary>
		/// Socket of the panel the target lives on, or <c>null</c> when it offers none: the keyboard aligns its
		/// own anchor with it when it opens, so the keys sit where the panel expects them.
		/// </summary>
		Transform Anchor => null;

		/// <summary>Whether the target can take text right now (active, editable).</summary>
		bool IsUsable { get; }

		/// <summary>Whether the target currently holds the input.</summary>
		bool IsFocused { get; }

		/// <summary>Whether the target accepts line breaks.</summary>
		bool IsMultiline { get; }

		/// <summary>Kind of text the target takes: it decides the layout and the masking.</summary>
		KeyboardInputMode Mode { get; }

		/// <summary>Text of the target.</summary>
		string Text { get; set; }

		/// <summary>
		/// Text the target shows while it is empty, or <c>null</c> when it has none: the keyboard puts it in its
		/// preview line instead of a placeholder of its own.
		/// </summary>
		string Placeholder => null;

		/// <summary>Position of the caret in <see cref="Text"/>.</summary>
		int Caret { get; set; }

		/// <summary>
		/// Return key of the keyboard. Returns whether the keyboard may close afterwards: a terminal runs the line
		/// and keeps the keys up, a text field ends its edit.
		/// </summary>
		bool Return() => true;

		/// <summary>
		/// Key pressed on the keyboard, before it is typed. Returning <c>true</c> takes it: the target ran it
		/// itself and the keyboard does nothing else with that key.
		/// </summary>
		bool Press(KeyboardKeyKind kind, string value, bool control, bool shift) => false;

		/// <summary>Redraws the target after the keyboard wrote to it.</summary>
		void Refresh();
	}
}
