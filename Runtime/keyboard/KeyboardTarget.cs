using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nox.UI.Keyboards {
	public static class KeyboardTargets {
		public static IKeyboardTarget From(object source)
			=> source switch {
				null => null,
				IKeyboardTarget target => target,
				TMP_InputField tmp => new TmpKeyboardTarget(tmp),
				InputField legacy => new LegacyKeyboardTarget(legacy),
				GameObject gameObject => From(gameObject),
				Component component => From(component.gameObject),
				System.Func<IKeyboardTarget> provider => provider(),
				System.Func<TMP_InputField> tmpProvider => new TmpKeyboardTarget(tmpProvider()),
				_ => null,
			};

		public static IKeyboardTarget From(GameObject source) {
			if (!source)
				return null;

			var target = source.GetComponent<IKeyboardTarget>();

			if (target != null)
				return target;

			var tmp = source.GetComponent<TMP_InputField>();

			if (tmp)
				return new TmpKeyboardTarget(tmp);

			var legacy = source.GetComponent<InputField>();

			return legacy
				? new LegacyKeyboardTarget(legacy)
				: null;
		}

		public static IKeyboardTarget From(TMP_InputField field)
			=> field
				? new TmpKeyboardTarget(field)
				: null;

		public static bool Alive(IKeyboardTarget target)
			=> target != null && (target is not Object value || value);

		public static IKeyboardTarget From(InputField field)
			=> field
				? new LegacyKeyboardTarget(field)
				: null;

		public static IKeyboardTarget Selected() {
			var system = EventSystem.current;

			return system && system.currentSelectedGameObject
				? From(system.currentSelectedGameObject)
				: null;
		}
	}

	public sealed class TmpKeyboardTarget : IKeyboardTarget {
		private readonly TMP_InputField _field;

		public TmpKeyboardTarget(TMP_InputField field)
			=> _field = field;

		public TMP_InputField Field
			=> _field;

		public GameObject Host
			=> _field
				? _field.gameObject
				: null;

		public Transform Anchor
			=> KeyboardAnchor.Of(_field ? _field.transform : null);

		public bool IsUsable
			=> _field && _field.isActiveAndEnabled && _field.interactable;

		public bool IsFocused
			=> _field && _field.isFocused;

		public bool IsMultiline
			=> _field && _field.lineType != TMP_InputField.LineType.SingleLine;

		public KeyboardInputMode Mode {
			get {
				if (!_field)
					return KeyboardInputMode.Text;

				return _field.contentType switch {
					TMP_InputField.ContentType.Password
						=> KeyboardInputMode.Password,
					TMP_InputField.ContentType.IntegerNumber or TMP_InputField.ContentType.Pin
						=> KeyboardInputMode.Number,
					TMP_InputField.ContentType.DecimalNumber
						=> KeyboardInputMode.Decimal,
					TMP_InputField.ContentType.EmailAddress
						=> KeyboardInputMode.Email,
					_ => IsMultiline
						? KeyboardInputMode.Multiline
						: KeyboardInputMode.Text,
				};
			}
		}

		public string Text {
			get {
				return _field
					? _field.text
					: string.Empty;
			}
			set {
				if (!_field || _field.text == value)
					return;

				_field.text = value;
			}
		}

		public string Placeholder
			=> _field && _field.placeholder is TMP_Text placeholder
				? placeholder.text
				: null;

		public int Caret {
			get {
				return _field
					? _field.caretPosition
					: 0;
			}
			set {
				if (!_field)
					return;

				var caret = Mathf.Clamp(value, 0, _field.text.Length);

				_field.caretPosition           = caret;
				_field.selectionAnchorPosition = caret;
				_field.selectionFocusPosition  = caret;
				_field.stringPosition          = caret;
			}
		}

		public void Refresh() {
			if (_field)
				_field.ForceLabelUpdate();
		}
	}

	public sealed class LegacyKeyboardTarget : IKeyboardTarget {
		private readonly InputField _field;

		public LegacyKeyboardTarget(InputField field)
			=> _field = field;

		public InputField Field
			=> _field;

		public GameObject Host
			=> _field
			? _field.gameObject
			: null;

		public Transform Anchor
			=> KeyboardAnchor.Of(_field ? _field.transform : null);

		public bool IsUsable
			=> _field && _field.isActiveAndEnabled && _field.interactable;

		public bool IsFocused
			=> _field && _field.isFocused;

		public bool IsMultiline
			=> _field && _field.lineType != InputField.LineType.SingleLine;

		public KeyboardInputMode Mode {
			get {
				if (!_field)
					return KeyboardInputMode.Text;

				return _field.contentType switch {
					InputField.ContentType.Password
						=> KeyboardInputMode.Password,
					InputField.ContentType.IntegerNumber
						=> KeyboardInputMode.Number,
					InputField.ContentType.DecimalNumber
						=> KeyboardInputMode.Decimal,
					InputField.ContentType.EmailAddress
						=> KeyboardInputMode.Email,
					_ => _field.lineType == InputField.LineType.SingleLine
						? KeyboardInputMode.Text
						: KeyboardInputMode.Multiline,
				};
			}
		}

		public string Text {
			get {
				return _field
					? _field.text
					: string.Empty;
			}
			set {
				if (!_field || _field.text == value)
					return;

				_field.text = value;
			}
		}

		public string Placeholder
			=> _field && _field.placeholder is Text placeholder
				? placeholder.text
				: null;

		public int Caret {
			get {
				return _field
					? _field.caretPosition
					: 0;
			}
			set {
				if (!_field)
					return;

				var caret = Mathf.Clamp(value, 0, _field.text.Length);

				_field.caretPosition           = caret;
				_field.selectionAnchorPosition = caret;
				_field.selectionFocusPosition  = caret;
			}
		}

		public void Refresh() {
			if (_field)
				_field.ForceLabelUpdate();
		}
	}
}
