using System;
using System.Collections.Generic;
using System.Text;

namespace Nox.UI.Declarative {
	public sealed class UiMarkupException : Exception {
		public int Position { get; }

		public UiMarkupException(string message, int position)
			: base($"{message} (at {position})")
			=> Position = position;
	}

	public static class UiMarkup {
		public static UiNode Parse(string markup) {
			if (string.IsNullOrWhiteSpace(markup))
				return null;

			return new Parser(markup).Parse();
		}

		private sealed class Parser {
			private readonly string _source;
			private int _index;

			public Parser(string source)
				=> _source = source;

			private bool End
				=> _index >= _source.Length;

			private char Peek
				=> _index < _source.Length ? _source[_index] : '\0';

			private char PeekNext
				=> _index + 1 < _source.Length ? _source[_index + 1] : '\0';

			public UiNode Parse() {
				SkipProlog();

				var roots = new List<UiNode>();

				while (true) {
					SkipWhitespace();

					if (End)
						break;

					if (Peek != '<')
						throw Error("Unexpected text outside of any element");

					roots.Add(ParseElement());
				}

				return roots.Count switch {
					0 => null,
					1 => roots[0],
					_ => Ui.Fragment(roots)
				};
			}

			private void SkipProlog() {
				while (true) {
					SkipWhitespace();

					if (Peek == '<' && PeekNext == '?') {
						var end = _source.IndexOf("?>", _index, StringComparison.Ordinal);
						if (end < 0)
							throw Error("Unclosed processing instruction");

						_index = end + 2;
						continue;
					}

					if (StartsWith("<!--")) {
						SkipComment();
						continue;
					}

					break;
				}
			}

			private UiNode ParseElement() {
				Expect('<');

				var name = ReadName();
				if (name.Length == 0)
					throw Error("Expected an element name");

				var props = new UiProps();
				var selfClosing = false;

				while (true) {
					SkipWhitespace();

					if (End)
						throw Error($"Unclosed <{name}>");

					if (Peek == '/') {
						_index++;
						Expect('>');
						selfClosing = true;
						break;
					}

					if (Peek == '>') {
						_index++;
						break;
					}

					var attribute = ReadName();
					if (attribute.Length == 0)
						throw Error("Expected an attribute name");

					SkipWhitespace();

					object value = true;

					if (Peek == '=') {
						_index++;
						SkipWhitespace();
						value = ReadValue();
					}

					if (!props.Has(attribute))
						props[attribute] = value;
				}

				var children = new List<UiNode>();

				if (!selfClosing)
					ReadContent(name, props, children);

				return Ui.Element(name, props, children);
			}

			private void ReadContent(string name, UiProps props, List<UiNode> children) {
				var builder = new StringBuilder();

				while (true) {
					if (End)
						throw Error($"Unclosed <{name}>");

					if (Peek != '<') {
						builder.Append(Peek);
						_index++;
						continue;
					}

					if (PeekNext == '/') {
						_index += 2;

						var close = ReadName();
						SkipWhitespace();
						Expect('>');

						if (!string.Equals(close, name, StringComparison.OrdinalIgnoreCase))
							throw Error($"Expected </{name}> but found </{close}>");

						break;
					}

					if (StartsWith("<!--")) {
						SkipComment();
						continue;
					}

					children.Add(ParseElement());
				}

				var text = Decode(builder.ToString()).Trim();
				if (text.Length > 0 && !props.Has("text"))
					props["text"] = text;
			}

			private object ReadValue() {
				if (Peek == '"' || Peek == '\'') {
					var quote = Peek;
					_index++;

					var start = _index;
					while (!End && Peek != quote)
						_index++;

					if (End)
						throw Error("Unclosed attribute value");

					var value = _source.Substring(start, _index - start);
					_index++;
					return Decode(value);
				}

				var from = _index;
				while (!End && !char.IsWhiteSpace(Peek) && Peek != '>' && Peek != '/')
					_index++;

				return Decode(_source.Substring(from, _index - from));
			}

			private string ReadName() {
				var start = _index;

				while (!End) {
					var c = Peek;

					if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ':' || c == '.' || c == '@') {
						_index++;
						continue;
					}

					break;
				}

				return _source.Substring(start, _index - start);
			}

			private void SkipWhitespace() {
				while (!End && char.IsWhiteSpace(Peek))
					_index++;
			}

			private void SkipComment() {
				var end = _source.IndexOf("-->", _index, StringComparison.Ordinal);
				if (end < 0)
					throw Error("Unclosed comment");

				_index = end + 3;
			}

			private bool StartsWith(string value)
				=> _source.Length - _index >= value.Length &&
				   string.CompareOrdinal(_source, _index, value, 0, value.Length) == 0;

			private void Expect(char expected) {
				if (Peek != expected)
					throw Error($"Expected '{expected}'");

				_index++;
			}

			private static string Decode(string value)
				=> value
					.Replace("&lt;", "<")
					.Replace("&gt;", ">")
					.Replace("&quot;", "\"")
					.Replace("&apos;", "'")
					.Replace("&amp;", "&");

			private UiMarkupException Error(string message)
				=> new(message, _index);
		}
	}
}
