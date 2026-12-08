using System;
using System.Collections.Generic;
using System.Globalization;
using Nox.CCK.Language;
using Nox.CCK.Theme;

namespace Nox.UI.Declarative {
	public static class UiStyles {
		public const char PREFIX = '@';

		public const string LOCALIZED_PREFIX = "localizations/";

		public const string LEGACY_LOCALIZED_PREFIX = "string/";

		public static bool IsReference(object value)
			=> value is string text && text.Length > 1 && text[0] == PREFIX && text[1] != PREFIX;

		public static bool IsLocalized(string key)
			=> key != null
			   && (key.StartsWith(LOCALIZED_PREFIX, StringComparison.OrdinalIgnoreCase)
			       || key.StartsWith(LEGACY_LOCALIZED_PREFIX, StringComparison.OrdinalIgnoreCase));

		public static string LanguageKey(string key) {
			if (key == null)
				return null;

			if (key.StartsWith(LOCALIZED_PREFIX, StringComparison.OrdinalIgnoreCase))
				return key.Substring(LOCALIZED_PREFIX.Length);

			return key.StartsWith(LEGACY_LOCALIZED_PREFIX, StringComparison.OrdinalIgnoreCase)
				? key.Substring(LEGACY_LOCALIZED_PREFIX.Length)
				: key;
		}

		public static bool TryResolve(string reference, out object value)
			=> TryResolve(null, reference, out value);

		/// <summary>
		/// Resolves a reference through <paramref name="sheet"/> first, then through the theme. The
		/// caller hands over the stylesheet of the nearest ancestor that declares one.
		/// </summary>
		public static bool TryResolve(UiStyleSheet sheet, string reference, out object value) {
			value = null;

			if (string.IsNullOrEmpty(reference) || reference.Length < 2 || reference[0] != PREFIX)
				return false;

			if (reference[1] == PREFIX) {
				value = reference.Substring(1);
				return true;
			}

			var body = reference.Substring(1);
			var key = body;
			string[] arguments = null;

			var open = body.IndexOf('(');
			if (open > 0 && body.Length > open + 1 && body[body.Length - 1] == ')') {
				key       = body.Substring(0, open).Trim();
				arguments = SplitArguments(body.Substring(open + 1, body.Length - open - 2));
			}

			if (arguments == null || arguments.Length == 0)
				return TryResolveKey(sheet, key, out value);

			var resolved = ResolveArguments(sheet, arguments);

			if (TryGetStyleValue(sheet, key, out var styled)) {
				switch (styled.kind) {
					case UiStyleKind.Localized:
						value = LanguageManager.Get(styled.text, resolved);
						return true;
					case UiStyleKind.String:
						value = Format(styled.text, resolved);
						return true;
					default:
						value = styled.Value;
						return value != null;
				}
			}

			if (IsLocalized(key)) {
				value = LanguageManager.Get(LanguageKey(key), resolved);
				return true;
			}

			return TryResolveKey(sheet, key, out value);
		}

		private static bool TryResolveKey(UiStyleSheet sheet, string key, out object value) {
			if (TryGetStyleValue(sheet, key, out var styled)) {
				value = styled.Value;
				return value != null;
			}

			if (ThemeManager.TryGetStyle(key, out value))
				return true;

			if (IsLocalized(key)) {
				value = LanguageManager.Get(LanguageKey(key));
				return true;
			}

			return false;
		}

		private static bool TryGetStyleValue(UiStyleSheet sheet, string key, out UiStyleValue value) {
			if (sheet != null && sheet.TryGet(key, out value))
				return true;

			return ThemeManager.TryGetStyleValue(key, out value);
		}

		private static object[] ResolveArguments(UiStyleSheet sheet, string[] arguments) {
			var values = new object[arguments.Length];

			for (var i = 0; i < arguments.Length; i++) {
				var argument = Unquote(arguments[i].Trim());

				if (argument.Length > 1 && argument[0] == PREFIX && TryResolve(sheet, argument, out var nested) && nested != null) {
					values[i] = nested;
					continue;
				}

				values[i] = TryNumber(argument, out var number) ? number : argument;
			}

			return values;
		}

		private static bool TryNumber(string text, out object value) {
			value = null;

			if (string.IsNullOrEmpty(text))
				return false;

			if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) {
				value = integer;
				return true;
			}

			if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) {
				value = number;
				return true;
			}

			return false;
		}

		private static string Format(string template, object[] arguments) {
			if (string.IsNullOrEmpty(template))
				return template;

			try {
				return string.Format(template, arguments);
			} catch (FormatException) {
				return template;
			}
		}

		private static string[] SplitArguments(string body) {
			if (string.IsNullOrWhiteSpace(body))
				return Array.Empty<string>();

			var parts = new List<string>();
			var depth = 0;
			var quote = '\0';
			var start = 0;

			for (var i = 0; i < body.Length; i++) {
				var character = body[i];

				if (quote != '\0') {
					if (character == quote)
						quote = '\0';
					continue;
				}

				switch (character) {
					case '"':
					case '\'':
						quote = character;
						break;
					case '(':
						depth++;
						break;
					case ')':
						depth--;
						break;
					case ',' when depth == 0:
						parts.Add(body.Substring(start, i - start));
						start = i + 1;
						break;
				}
			}

			parts.Add(body.Substring(start));
			return parts.ToArray();
		}

		private static string Unquote(string value) {
			if (value.Length < 2)
				return value;

			var first = value[0];
			if ((first != '"' && first != '\'') || value[value.Length - 1] != first)
				return value;

			return value.Substring(1, value.Length - 2);
		}

		public static object Resolve(object value, object[] arguments = null)
			=> Resolve(null, value, arguments);

		public static object Resolve(UiStyleSheet sheet, object value, object[] arguments = null) {
			if (!(value is string text) || text.Length < 2 || text[0] != PREFIX)
				return value;

			var resolved = TryResolve(sheet, text, out var reference) ? reference : text;

			return HasInlineArguments(text) ? resolved : Format(resolved, arguments);
		}

		private static bool HasInlineArguments(string reference) {
			var open = reference.IndexOf('(');
			return open > 0 && reference.Length > open + 1 && reference[reference.Length - 1] == ')';
		}

		private static object Format(object value, object[] arguments) {
			if (arguments == null || arguments.Length == 0 || !(value is string text) || string.IsNullOrEmpty(text))
				return value;

			try {
				return string.Format(text, arguments);
			} catch (FormatException) {
				return text;
			}
		}

		public static bool TryResolveStyle(string reference, out List<UiStyleProperty> properties)
			=> TryResolveStyle(null, reference, out properties);

		public static bool TryResolveStyle(UiStyleSheet sheet, string reference, out List<UiStyleProperty> properties) {
			properties = null;

			if (string.IsNullOrEmpty(reference))
				return false;

			var key = reference[0] == PREFIX ? reference.Substring(1) : reference;

			if (!TryGetStyleValue(sheet, key, out var value) || !(value.Value is List<UiStyleProperty> list))
				return false;

			properties = list;
			return true;
		}

		public static UiProps Apply(UiProps props)
			=> Apply(props, null);

		public static UiProps Apply(UiProps props, UiStyleSheet sheet) {
			if (props == null)
				return null;

			var style = props["style"] as string;
			if (string.IsNullOrEmpty(style))
				return props;

			var merged = new UiProps(props.Count + 4);

			foreach (var reference in style.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)) {
				if (!TryResolveStyle(sheet, reference, out var properties))
					continue;

				foreach (var property in properties) {
					if (property == null || string.IsNullOrEmpty(property.key) || merged.Has(property.key))
						continue;

					merged[property.key] = property.value;
				}
			}

			foreach (var pair in props)
				merged[pair.Key] = pair.Value;

			return merged;
		}

		public static UiNode Merge(UiNode node)
			=> Merge(node, node?.Sheet);

		public static UiNode Merge(UiNode node, UiStyleSheet sheet) {
			if (node?.Props == null || !node.Props.Has("style"))
				return node;

			var merged = Apply(node.Props, sheet);
			if (ReferenceEquals(merged, node.Props))
				return node;

			return new UiNode {
				Kind         = node.Kind,
				Tag          = node.Tag,
				Text         = node.Text,
				ComponentKey = node.ComponentKey,
				Children     = node.Children,
				Props        = merged,
				Sheet        = node.Sheet
			};
		}
	}
}
