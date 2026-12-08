using System;
using System.Collections.Generic;
using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.UI.Keyboards {
	public sealed class UiKeyboard : UiComponent {
		private KeyboardController _controller;
		private KeyboardOptions _options;
		private IKeyboardTarget _target;
		private Action<string> _onText;
		private Action<string> _onSubmit;
		private Action _onClose;
		private Action<KeyboardKey> _onKey;
		private bool _syncing;

		public KeyboardController Controller
			=> _controller;

		public override UiNode Render() {
			var props = Props;

			_options = props?["options"] as KeyboardOptions ?? new KeyboardOptions();

			_onText   = props?["onText"] as Action<string>;
			_onSubmit = props?["onSubmit"] as Action<string>;
			_onClose  = props?["onClose"] as Action;
			_onKey    = props?["onKey"] as Action<KeyboardKey>;

			_syncing = true;

			try {
				Sync(props);
			} finally {
				_syncing = false;
			}

			var next = _controller.NextLayoutOf(_controller.State.Layout);

			var text = _controller.State.Mode.IsSecret()
				? _controller.State.Mode.Mask(_controller.Text)
				: _controller.Text;

			if (!string.IsNullOrEmpty(_controller.Pending))
				text += _controller.Pending;

			var caret = text.Length > 0
				? _controller.Caret
				: -1;

			return KeyboardGenerator.Build(
				_controller.State,
				_options,
				Press,
				next ? next.Title : null,
				ModeLabel(_controller.State.Mode),
				text,
				_controller.Suggestions(3),
				TargetField()?.Placeholder,
				caret
			);
		}

		public override void OnUnmount() {
			if (_controller == null)
				return;

			_controller.Changed     -= OnChanged;
			_controller.TextChanged -= OnTextChanged;
			_controller.Submitted   -= OnSubmitted;
			_controller.Closed      -= OnClosed;

			_controller = null;
		}

		private void Sync(UiProps props) {
			var mode    = ReadMode(props);
			var layout  = ReadLayout(props);
			var layouts = ReadLayouts(props);
			var text    = ReadText(props);

			var target   = ReadTarget(props) ?? _target;
			var switched = !ReferenceEquals(target, _target);

			_target = target;

			if (_controller == null) {
				_controller = new KeyboardController(layout ?? KeyboardLayouts.For(mode), mode, layouts, _options, text);

				_controller.Changed     += OnChanged;
				_controller.TextChanged += OnTextChanged;
				_controller.Submitted   += OnSubmitted;
				_controller.Closed      += OnClosed;
				_controller.Source       = ReadSuggestions(props);

				return;
			}

			_controller.Options = _options;
			_controller.Source  = ReadSuggestions(props);

			if (switched && target != null)
				_controller.SetText(target.Text, target.Caret);

			if (layouts != null)
				_controller.SetLayouts(layouts);

			if (mode != _controller.State.Mode)
				_controller.SetMode(mode);

			if (layout != null && layout != _controller.State.Layout)
				_controller.SetLayout(layout);
		}

		private void Press(KeyboardKey key) {
			if (key == null)
				return;

			_onKey?.Invoke(key);

			var field = TargetField();

			if (field != null)
				Adopt(field);

			// The target takes the keys that mean something to it (the history of a terminal, its completion,
			// an interrupt) before they are typed.
			if (field != null && field.Press(key.Kind, key.Value, _controller.State.Ctrl, _controller.State.Shift)) {
				Adopt(field);
				Refresh();
				return;
			}

			_controller.Press(key);

			Refresh();
		}

		private void Adopt(IKeyboardTarget field) {
			if (field.Text == _controller.Text)
				return;

			_syncing = true;

			try {
				_controller.SetText(field.Text, field.Caret);
			} finally {
				_syncing = false;
			}
		}

		private void OnChanged() {
			if (_syncing)
				return;

			PushCaret();
			Refresh();
		}

		/// <summary>
		/// Writes the caret of the controller back to the field when only the caret moved (arrows, home, end).
		/// Without it the caret of the field stayed where the last character left it.
		/// </summary>
		private void PushCaret() {
			var field = TargetField();

			if (field == null || field.Text != _controller.Text || field.Caret == _controller.Caret)
				return;

			field.Caret = _controller.Caret;
			field.Refresh();
		}

		private void OnTextChanged(string text) {
			if (_syncing)
				return;

			Push(text);
			_onText?.Invoke(text);

			Refresh();
		}

		/// <summary>
		/// Renders the keyboard again. The hooks cannot do it from here - <c>ForceUpdate</c> only knows the
		/// component being rendered, and these callbacks come from a press or from the field - so the instance is
		/// invalidated directly.
		/// </summary>
		private void Refresh() {
			if (Instance != null)
				UiScheduler.Invalidate(Instance);
		}

		private void OnSubmitted(string text)
			=> _onSubmit?.Invoke(text);

		private void OnClosed()
			=> _onClose?.Invoke();

		private void Push(string text) {
			var field = TargetField();

			if (field == null)
				return;

			field.Text  = text;
			field.Caret = _controller.Caret;
			field.Refresh();
		}

		private IKeyboardTarget TargetField()
			=> KeyboardTargets.Alive(_target) && _target.IsUsable
				? _target
				: KeyboardTargets.Selected();

		private static KeyboardInputMode ReadMode(UiProps props) {
			var raw = props?["mode"];

			return raw switch {
				KeyboardInputMode mode => mode,
				string text when Enum.TryParse<KeyboardInputMode>(text, true, out var parsed) => parsed,
				_ => KeyboardInputMode.Text
			};
		}

		private static KeyboardLayout ReadLayout(UiProps props) {
			var raw = props?["layout"];

			return raw switch {
				KeyboardLayout layout => layout,
				string id => KeyboardLayouts.Find(id),
				_ => null
			};
		}

		private static KeyboardLayout[] ReadLayouts(UiProps props) {
			var raw = props?["layouts"];

			return raw switch {
				KeyboardLayout[] array => array,
				IEnumerable<KeyboardLayout> list => new List<KeyboardLayout>(list).ToArray(),
				_ => null
			};
		}

		private static string ReadText(UiProps props) {
			var raw = props?["text"];

			return raw as string;
		}

		private static IKeyboardTarget ReadTarget(UiProps props)
			=> KeyboardTargets.From(props?["field"]);

		private static IKeyboardSuggestions ReadSuggestions(UiProps props) {
			if (props?["suggestions"] is IKeyboardSuggestions provided)
				return provided;

			var raw  = props?["field"];
			var host = raw switch {
				IKeyboardTarget target => target.Host,
				Component component => component.gameObject,
				GameObject gameObject => gameObject,
				_ => null
			};

			if (!host)
				return null;

			return host.GetComponent<IKeyboardSuggestions>()
				?? host.GetComponentInParent<IKeyboardSuggestions>();
		}

		private static string ModeLabel(KeyboardInputMode mode)
			=> mode switch {
				KeyboardInputMode.Number   => "123",
				KeyboardInputMode.Decimal  => "1.2",
				KeyboardInputMode.Phone    => "Tel",
				KeyboardInputMode.Email    => "@",
				KeyboardInputMode.Url      => "URL",
				KeyboardInputMode.Password => "***",
				KeyboardInputMode.Multiline => "ABC",
				_                          => "ABC"
			};
	}
}
