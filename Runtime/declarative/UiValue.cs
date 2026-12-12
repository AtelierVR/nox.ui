using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Nox.UI.Declarative {
	internal static class UiValue {
		private static readonly Dictionary<string, Color> NamedColors = new(StringComparer.OrdinalIgnoreCase) {
			["transparent"] = new(0f, 0f, 0f, 0f),
			["clear"] = new(0f, 0f, 0f, 0f),
			["white"] = Color.white,
			["black"] = Color.black,
			["red"] = new(1f, 0f, 0f),
			["green"] = new(0f, 1f, 0f),
			["blue"] = new(0f, 0f, 1f),
			["yellow"] = new(1f, 0.92f, 0.02f),
			["orange"] = new(1f, 0.5f, 0f),
			["purple"] = new(0.5f, 0f, 0.5f),
			["gray"] = new(0.5f, 0.5f, 0.5f),
			["grey"] = new(0.5f, 0.5f, 0.5f)
		};

		public static object Resolve(object raw, UiApp app)
			=> app == null ? raw : Resolve(raw, app.ResolvePath);

		public static object Resolve(object raw, Func<string, object> resolve) {
			if (!(raw is string text) || text.IndexOf('{') < 0)
				return raw;

			var open = text.IndexOf('{');
			var close = text.IndexOf('}', open + 1);

			if (open == 0 && close == text.Length - 1 && text.IndexOf('{', open + 1) < 0 && resolve != null)
				return resolve(text.Substring(1, text.Length - 2).Trim());

			var builder = new StringBuilder(text.Length);
			for (var i = 0; i < text.Length; i++) {
				if (text[i] != '{') {
					builder.Append(text[i]);
					continue;
				}

				var end = text.IndexOf('}', i + 1);
				if (end < 0) {
					builder.Append(text[i]);
					continue;
				}

				var path = text.Substring(i + 1, end - i - 1).Trim();
				builder.Append(ToString(resolve?.Invoke(path), string.Empty));
				i = end;
			}

			return builder.ToString();
		}

		public static object ResolvePath(object root, string path) {
			if (root == null || string.IsNullOrEmpty(path))
				return null;

			var current = root;
			var start = 0;

			while (start <= path.Length) {
				var end = path.IndexOf('.', start);
				if (end < 0)
					end = path.Length;

				var segment = path.Substring(start, end - start).Trim();
				if (segment.Length > 0)
					current = Dig(current, segment);

				if (end >= path.Length)
					break;

				start = end + 1;
			}

			return current;
		}

		private static object Dig(object container, string key) {
			switch (container) {
				case null:
					return null;
				case IDictionary<string, object> generic when generic.TryGetValue(key, out var value):
					return value;
				case IDictionary dictionary:
					return dictionary.Contains(key) ? dictionary[key] : null;
			}

			const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;

			var type = container.GetType();
			var property = type.GetProperty(key, flags);
			if (property != null && property.CanRead)
				return property.GetValue(container);

			var field = type.GetField(key, flags);
			return field?.GetValue(container);
		}

		public static string ToString(object value, string fallback = null) {
			if (value == null)
				return fallback;
			if (value is string text)
				return text;
			if (value is bool flag)
				return flag ? "true" : "false";
			if (value is IFormattable formattable)
				return formattable.ToString(null, CultureInfo.InvariantCulture);
			return value.ToString();
		}

		public static float ToFloat(object value, float fallback = 0f) {
			switch (value) {
				case null:
					return fallback;
				case float f:
					return f;
				case int i:
					return i;
				case double d:
					return (float)d;
				case long l:
					return l;
				case bool b:
					return b ? 1f : 0f;
				case string s:
					return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;
				default:
					return fallback;
			}
		}

		public static int ToInt(object value, int fallback = 0)
			=> value switch {
				null => fallback,
				int i => i,
				long l => (int)l,
				short s => s,
				byte b => b,
				uint u => (int)u,
				ulong ul => (int)ul,
				float f => Mathf.RoundToInt(f),
				double d => (int)Math.Round(d),
				_ => Mathf.RoundToInt(ToFloat(value, fallback)),
			};

		public static bool ToBool(object value, bool fallback = false) {
			switch (value) {
				case null:
					return fallback;
				case bool b:
					return b;
				case float f:
					return !Mathf.Approximately(f, 0f);
				case int i:
					return i != 0;
				case string s:
					if (string.IsNullOrWhiteSpace(s))
						return fallback;
					s = s.Trim().ToLowerInvariant();
					return s != "false" && s != "0" && s != "no" && s != "off" && s != "null";
				default:
					return fallback;
			}
		}

		public static bool TryColor(object value, out Color color) {
			color = default;

			switch (value) {
				case null:
					return false;
				case Color c:
					color = c;
					return true;
				case Color32 c32:
					color = c32;
					return true;
			}

			var text = value.ToString();
			if (string.IsNullOrWhiteSpace(text))
				return false;

			text = text.Trim();

			if (NamedColors.TryGetValue(text, out color))
				return true;

			if (!text.StartsWith("#"))
				text = "#" + text;

			return ColorUtility.TryParseHtmlString(text, out color);
		}

		public static Vector2 ToVector2(object value, Vector2 fallback) {
			if (value == null)
				return fallback;
			if (value is Vector2 vector)
				return vector;
			if (value is Vector3 vector3)
				return vector3;

			var text = value.ToString();
			if (string.IsNullOrWhiteSpace(text))
				return fallback;

			var parts = text.Split(new[] { ',', ' ', 'x' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length == 1 && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var square))
				return new Vector2(square, square);

			return parts.Length >= 2
				? new Vector2(ToFloat(parts[0], fallback.x), ToFloat(parts[1], fallback.y))
				: fallback;
		}

		public static TextAnchor ToTextAnchor(object value, TextAnchor fallback) {
			if (value == null)
				return fallback;
			if (value is TextAnchor anchor)
				return anchor;

			var text = value.ToString();
			if (string.IsNullOrWhiteSpace(text))
				return fallback;

			text = text.Trim().ToLowerInvariant().Replace("-", string.Empty).Replace("_", string.Empty);

			var horizontal = -1;
			var vertical = -1;

			if (text.Contains("left") || text.Contains("start"))
				horizontal = 0;
			else if (text.Contains("right") || text.Contains("end"))
				horizontal = 2;
			else if (text.Contains("center") || text.Contains("middle") || text.Contains("centre"))
				horizontal = 1;

			if (text.Contains("top") || text.Contains("upper"))
				vertical = 0;
			else if (text.Contains("bottom") || text.Contains("lower"))
				vertical = 2;
			else if (text.Contains("middle") || text.Contains("center") || text.Contains("centre"))
				vertical = 1;

			if (horizontal < 0 && vertical < 0)
				return fallback;

			if (horizontal < 0)
				horizontal = (int)fallback % 3;
			if (vertical < 0)
				vertical = (int)fallback / 3;

			return (TextAnchor)(vertical * 3 + horizontal);
		}

		public static Delegate ToDelegate(object value, UiApp app) {
			switch (value) {
				case null:
					return null;
				case Delegate handler:
					return handler;
			}

			var name = value as string;
			if (string.IsNullOrEmpty(name) || app == null)
				return null;

			return app.Handlers.TryGetValue(name, out var registered) ? registered : null;
		}
	}
}
