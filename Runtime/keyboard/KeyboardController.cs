using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Keyboards {
	public sealed class KeyboardController {
		private readonly List<KeyboardLayout> _layouts = new();

		public KeyboardOptions Options { get; set; }

		public IKeyboardSuggestions Source { get; set; }

		public KeyboardState State { get; private set; }

		public string Text { get; private set; } = string.Empty;

		public int Caret { get; private set; }

		public string Pending { get; private set; }

		private string _pending;

		public int MaxLength { get; set; }

		public IReadOnlyList<KeyboardLayout> Layouts
			=> _layouts;

		public Action Changed;
		public Action<string> TextChanged;
		public Action<string> Submitted;
		public Action Closed;
		public Action Settings;
		public Action<KeyboardKey> Pressed;

		public KeyboardController(KeyboardLayout layout, KeyboardInputMode mode = KeyboardInputMode.Text, IEnumerable<KeyboardLayout> layouts = null, KeyboardOptions options = null, string text = null) {
			Options = options ?? new KeyboardOptions();
			State   = new KeyboardState(layout ?? KeyboardLayouts.For(mode), mode);

			SetLayouts(layouts);

			Text  = mode.Sanitize(text ?? string.Empty);
			Caret = Text.Length;

			Last = this;
		}

		public static KeyboardController Last { get; private set; }

		public KeyboardPage Page
			=> State.Layout
				? State.Layout.PageFor(State.Mode, State.Page)
				: null;

		public KeyboardPage NextPage
			=> State.Layout
				? State.Layout.NextPage(State.Mode, State.Page)
				: null;

		public IReadOnlyList<string> KeyIds {
			get {
				var ids = new List<string>();
				var page = Page;

				if (page?.Rows == null)
					return ids;

				foreach (var row in page.Rows) {
					if (row?.Keys == null)
						continue;

					foreach (var key in row.Keys) {
						if (key != null && key.IsAvailable(State.Mode))
							ids.Add(key.Identifier);
					}
				}

				return ids;
			}
		}

		public KeyboardKey Find(string key) {
			if (string.IsNullOrEmpty(key))
				return null;

			var page = Page;

			if (page?.Rows == null)
				return null;

			foreach (var row in page.Rows) {
				if (row?.Keys == null)
					continue;

				foreach (var candidate in row.Keys) {
					if (candidate == null || !candidate.IsAvailable(State.Mode))
						continue;

					if (Matches(candidate, key))
						return candidate;
				}
			}

			return null;
		}

		private static bool Matches(KeyboardKey candidate, string key)
			=> string.Equals(candidate.Id, key, StringComparison.OrdinalIgnoreCase)
			   || string.Equals(candidate.Identifier, key, StringComparison.OrdinalIgnoreCase)
			   || string.Equals(candidate.Value, key, StringComparison.OrdinalIgnoreCase)
			   || string.Equals(candidate.Label, key, StringComparison.OrdinalIgnoreCase)
			   || string.Equals(candidate.Kind.ToString(), key, StringComparison.OrdinalIgnoreCase);

		public bool Press(string key) {
			var target = Find(key);

			if (target == null)
				return false;

			Press(target);

			return true;
		}

		public void SetLayouts(IEnumerable<KeyboardLayout> layouts) {
			_layouts.Clear();

			if (layouts != null) {
				foreach (var layout in layouts) {
					if (layout != null && !_layouts.Contains(layout))
						_layouts.Add(layout);
				}
			}

			if (_layouts.Count == 0) {
				_layouts.Add(State?.Layout ?? KeyboardLayouts.Qwerty);
				_layouts.Add(KeyboardLayouts.Azerty);
			}

			if (State != null && !_layouts.Contains(State.Layout))
				_layouts.Add(State.Layout);
		}

		public void SetLayout(KeyboardLayout layout) {
			if (layout == null || layout == State.Layout)
				return;

			State = State.WithLayout(layout);
			Changed?.Invoke();
		}

		public void SetMode(KeyboardInputMode mode) {
			if (mode == State.Mode)
				return;

			State = State
				.WithMode(mode)
				.WithShift(false);

			var sanitized = mode.Sanitize(Text);

			if (sanitized != Text) {
				Text  = sanitized;
				Caret = Math.Min(Caret, Text.Length);
				TextChanged?.Invoke(Text);
			}

			Changed?.Invoke();
		}

		public void NextLayout() {
			if (_layouts.Count <= 1)
				return;

			var index = _layouts.IndexOf(State.Layout);
			SetLayout(_layouts[(index + 1) % _layouts.Count]);
		}

		public KeyboardLayout NextLayoutOf(KeyboardLayout layout) {
			if (_layouts.Count <= 1)
				return layout;

			var index = _layouts.IndexOf(layout ?? State.Layout);

			return _layouts[(index + 1) % _layouts.Count];
		}

		public void SetText(string text, int caret = -1) {
			var sanitized = State.Mode.Sanitize(text ?? string.Empty);

			if (MaxLength > 0 && sanitized.Length > MaxLength)
				sanitized = sanitized.Substring(0, MaxLength);

			Text  = sanitized;
			Caret = caret < 0
				? Text.Length
				: Math.Min(caret, Text.Length);

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		public void Insert(string value) {
			if (string.IsNullOrEmpty(value))
				return;

			var sanitized = State.Mode.Sanitize(value);

			if (sanitized.Length == 0)
				return;

			if (MaxLength > 0) {
				var room = MaxLength - Text.Length;

				if (room <= 0)
					return;

				if (sanitized.Length > room)
					sanitized = sanitized.Substring(0, room);
			}

			Text  = Text.Insert(Caret, sanitized);
			Caret += sanitized.Length;

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		public void Backspace() {
			if (Caret == 0 || Text.Length == 0)
				return;

			Text = Text.Remove(Caret - 1, 1);
			Caret--;

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		public void Delete() {
			if (Caret >= Text.Length)
				return;

			Text = Text.Remove(Caret, 1);

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		public void MoveCaret(int delta) {
			var next = Math.Max(0, Math.Min(Text.Length, Caret + delta));

			if (next == Caret)
				return;

			Caret = next;
			Changed?.Invoke();
		}

		public void Home() {
			if (Caret == 0)
				return;

			Caret = 0;
			Changed?.Invoke();
		}

		public void End() {
			if (Caret == Text.Length)
				return;

			Caret = Text.Length;
			Changed?.Invoke();
		}

		public void Clear() {
			_pending = null;
			Pending  = null;

			if (Text.Length == 0) {
				Changed?.Invoke();
				return;
			}

			Text  = string.Empty;
			Caret = 0;

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		public void Submit() {
			Submitted?.Invoke(Text);
		}

		public void Press(KeyboardKey key) {
			if (key == null)
				return;

			Pressed?.Invoke(key);

			if (!string.IsNullOrEmpty(_pending)) {
				switch (key.Kind) {
					case KeyboardKeyKind.Backspace:
						SetPending(null);
						return;
					case KeyboardKeyKind.Character:
					case KeyboardKeyKind.Shift:
					case KeyboardKeyKind.AltGr:
					case KeyboardKeyKind.Control:
					case KeyboardKeyKind.CapsLock:
					case KeyboardKeyKind.Layout:
					case KeyboardKeyKind.Page:
					case KeyboardKeyKind.Clear:
					case KeyboardKeyKind.Close:
					case KeyboardKeyKind.Cut:
						break;
					default:
						FlushPending();
						break;
				}
			}

			switch (key.Kind) {
				case KeyboardKeyKind.Shift:
					State = State.WithShift(!State.Shift);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.AltGr:
					State = State.WithAltGr(!State.AltGr);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.Control:
					State = State.WithCtrl(!State.Ctrl);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.CapsLock:
					State = State.WithCaps(!State.Caps);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.Toggle:
					State = State.WithToggle(key.Identifier);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.Backspace:
					Backspace();
					return;
				case KeyboardKeyKind.Delete:
					Delete();
					return;
				case KeyboardKeyKind.Left:
					MoveCaret(-1);
					return;
				case KeyboardKeyKind.Right:
					MoveCaret(1);
					return;
				case KeyboardKeyKind.Up:
					Home();
					return;
				case KeyboardKeyKind.Down:
					End();
					return;
				case KeyboardKeyKind.Home:
					Home();
					return;
				case KeyboardKeyKind.End:
					End();
					return;
				case KeyboardKeyKind.Clear:
					Clear();
					return;
				case KeyboardKeyKind.Cut:
					Cut();
					return;
				case KeyboardKeyKind.Copy:
					Copy();
					return;
				case KeyboardKeyKind.Paste:
					Paste();
					return;
				case KeyboardKeyKind.Suggestion:
					ApplySuggestion(key.Value);
					return;
				case KeyboardKeyKind.Spacer:
					return;
				case KeyboardKeyKind.Enter:
					if (State.Mode == KeyboardInputMode.Multiline)
						Insert("\n");
					else
						Submit();

					return;
				case KeyboardKeyKind.Space:
					Insert(" ");
					return;
				case KeyboardKeyKind.Tab:
					Insert(State.Mode == KeyboardInputMode.Multiline ? "\t" : "  ");
					return;
				case KeyboardKeyKind.Layout:
					NextLayout();
					return;
				case KeyboardKeyKind.Page:
					State = State.WithPage(State.Page + 1);
					Changed?.Invoke();
					return;
				case KeyboardKeyKind.Mode:
					CycleMode();
					return;
				case KeyboardKeyKind.Close:
					Closed?.Invoke();
					return;
				case KeyboardKeyKind.Settings:
					Settings?.Invoke();
					return;
			}

			var alt   = State.AltGr;
			var value = key.ResolveValue(State.IsShifted(key), alt);

			if (string.IsNullOrEmpty(value)) {
				if (alt) {
					State = State.WithAltGr(false);
					Changed?.Invoke();
				}

				return;
			}

			PressValue(value);

			if (State.AltGr)
				State = State.WithAltGr(false);
			else if (State.Shift && !State.Caps)
				State = State.WithShift(false);

			Changed?.Invoke();
		}

		private void PressValue(string value) {
			if (!string.IsNullOrEmpty(_pending)) {
				if (value == _pending) {
					var placed = _pending;
					_pending = null;
					Insert(placed);
					return;
				}

				if (KeyboardDeadKeys.TryCombine(_pending, value, out var merged)) {
					_pending = null;
					Insert(merged);
					return;
				}

				var flushed = _pending;
				_pending = null;
				Insert(flushed);
			}

			if (KeyboardDeadKeys.IsDead(value)) {
				SetPending(value);
				return;
			}

			Insert(value);
		}

		private void SetPending(string value) {
			if (_pending == value)
				return;

			_pending = value;
			Pending  = value;

			Changed?.Invoke();
		}

		private void FlushPending() {
			if (string.IsNullOrEmpty(_pending))
				return;

			var pending = _pending;
			_pending = null;
			Pending  = null;

			Insert(pending);
		}

		public void Copy() {
			try {
				GUIUtility.systemCopyBuffer = Text;
			} catch {
				return;
			}
		}

		public void Cut() {
			Copy();
			Clear();
		}

		public void Paste() {
			string clipboard;

			try {
				clipboard = GUIUtility.systemCopyBuffer;
			} catch {
				return;
			}

			Insert(clipboard);
		}

		public void ApplySuggestion(string word) {
			if (string.IsNullOrEmpty(word))
				return;

			var start = Caret;

			while (start > 0 && !char.IsWhiteSpace(Text[start - 1]))
				start--;

			var trailing = Caret < Text.Length && !char.IsWhiteSpace(Text[Caret]) ? " " : string.Empty;

			Text  = Text.Substring(0, start) + word + trailing + Text.Substring(Caret);
			Caret = start + word.Length + trailing.Length;

			TextChanged?.Invoke(Text);
			Changed?.Invoke();
		}

		/// <summary>
		/// Words offered above the keys: only the ones of the source the field provides. The built-in
		/// dictionaries are not used as a fallback - a field that suggests its own vocabulary (setting names,
		/// contacts...) was showing unrelated words whenever its source had nothing for the current word.
		/// </summary>
		public IReadOnlyList<string> Suggestions(int count = 3)
			=> Source != null
				? Source.Suggest(KeyboardSuggestions.CurrentWord(Text), Text, count) ?? Array.Empty<string>()
				: Array.Empty<string>();

		private void CycleMode() {
			var modes = new[] {
				KeyboardInputMode.Text,
				KeyboardInputMode.Number,
				KeyboardInputMode.Email,
				KeyboardInputMode.Url,
				KeyboardInputMode.Password
			};

			var index = Array.IndexOf(modes, State.Mode);

			SetMode(modes[(index + 1) % modes.Length]);
		}
	}
}
