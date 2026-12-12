using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Nox.CCK.Utils;
using Nox.CCK.Sources;
using Nox.UI.Declarative.Layouts;
using UnityEngine;

namespace Nox.UI.Declarative {
	public static class Ui {
		public static UiProps Props(params (string Key, object Value)[] values)
			=> UiProps.Of(values);

		/// <summary>
		/// A Markdown document: its front matter dropped, its sections held by their own label, its rules drawn as
		/// separators, its tables as a bordered grid and its pictures as images. <paramref name="text"/> styles every
		/// label (size, wrap, links...) and carries the height of the pictures through <c>image-height</c>.
		/// </summary>
		public static UiNode Document(string markdown, UiProps text = null) {
			var parts = new List<UiNode>();
			var labels = text?.Clone() ?? new UiProps();
			var height = labels["image-height"] ?? 220f;

			labels.Remove("image-height");

			foreach (var block in RichText.Blocks(markdown)) {
				switch (block.Kind) {
					case RichText.MarkdownBlockKind.Rule:
						parts.Add(Column(
							Props(
								("width", "fill"),
								("height", "auto"),
								("padding", new UiEdge(0f, 16f, 0f, 16f))
							),
							UiLayout.Divider("@color/divider-muted")
						));
						break;
					case RichText.MarkdownBlockKind.Image:
						parts.Add(Image(block.Value, Props(
							("width", "fill"),
							("height", height),
							("aspect", true),
							("raycast", false)
						)));
						break;
					case RichText.MarkdownBlockKind.Table:
						parts.Add(Table(block.Rows, labels));
						break;
					default:
						parts.Add(Text(null, labels.Clone().Set("markdown", block.Value)));
						break;
				}
			}

			return Column(
				Props(
					("width", "fill"),
					("height", "auto"),
					("gap", 12)
				),
				parts.ToArray()
			);
		}

		/// <summary>
		/// A Markdown table built from nodes rather than drawn inside a label: a <c>thead</c> holding the header row
		/// and a <c>tbody</c> holding the others, a line between every row and every column, and a frame around the
		/// whole. The columns share the width in proportion of their longest cell; <paramref name="text"/> styles the
		/// cells and carries the thickness of the lines through <c>separator</c>.
		/// </summary>
		public static UiNode Table(string[][] rows, UiProps text = null) {
			var cells = text?.Clone() ?? new UiProps();
			var border = Number(cells["separator"] ?? "@dimen/line", 2f);

			cells.Remove("separator");
			var columns = 0;

			foreach (var row in rows) {
				if (row.Length > columns)
					columns = row.Length;
			}

			var weights = new float[columns];

			for (var column = 0; column < columns; column++) {
				var longest = 0;

				foreach (var row in rows) {
					if (column >= row.Length)
						continue;

					var length = Visible(row[column]).Length;

					if (length > longest)
						longest = length;
				}

				weights[column] = Math.Max(3f, (float)Math.Sqrt(Math.Max(1, longest)));
			}

			var parts = new List<UiNode> { Line("fill", border) };

			for (var line = 0; line < rows.Length; line++) {
				var row = rows[line];
				var entries = new List<UiNode>((columns + 1) * 2);

				for (var column = 0; column < columns; column++) {
					entries.Add(Line(border, "fill"));

					var props = cells.Clone()
						.Set("markdown", column < row.Length ? row[column] : string.Empty)
						.Set("width", "fill")
						.Set("height", "auto");

					if (line == 0)
						props.Set("bold", true);

					entries.Add(Column(
						Props(
							("width", 0f),
							("grow", weights[column]),
							("height", "auto"),
							("padding", new UiEdge(12f, 6f, 12f, 6f))
						),
						Text(null, props)
					));
				}

				entries.Add(Line(border, "fill"));

				parts.Add(Row(
					Props(
						("width", "fill"),
						("height", "auto"),
						("gap", 0),
						("align", "top-left"),
						("background", line == 0 ? "@color/control-inverse" : null)
					),
					entries.ToArray()
				));

				parts.Add(Line("fill", border));
			}

			return Column(
				Props(
					("width", "fill"),
					("height", "auto"),
					("gap", 0)
				),
				parts.ToArray()
			);
		}

		/// <summary>One line of a table: a horizontal one spans the width, a vertical one the height of its row.</summary>
		private static UiNode Line(object width, object height)
			=> Panel(Props(
				("width", width),
				("height", height),
				("background", "@color/divider-muted"),
				("raycast", false)
			));

		/// <summary>A number of the props, resolved through the stylesheet when it is a <c>@number/...</c> reference.</summary>
		private static float Number(object raw, float fallback) {
			switch (raw) {
				case float value:
					return value;
				case double value:
					return (float)value;
				case int value:
					return value;
			}

			if (raw is string reference && UiStyles.TryResolve(reference, out var resolved))
				return Number(resolved, fallback);

			return raw != null && float.TryParse(
				raw.ToString(),
				NumberStyles.Float,
				CultureInfo.InvariantCulture,
				out var parsed
			) ? parsed
				: fallback;
		}

		/// <summary>The text a cell shows, without the markup that takes room in the source but not on screen.</summary>
		private static string Visible(string cell) {
			if (string.IsNullOrEmpty(cell))
				return string.Empty;

			var text = new StringBuilder(cell.Length);
			var tag = false;

			foreach (var character in cell) {
				switch (character) {
					case '<':
						tag = true;
						continue;
					case '>' when tag:
						tag = false;
						continue;
					case '*' or '`':
						continue;
				}

				if (!tag)
					text.Append(character);
			}

			return text.ToString();
		}

		/// <summary>
		/// Scopes the tokens and the styles of <paramref name="node"/> and of its whole subtree
		/// to <paramref name="sheet"/>: they are resolved through it first, then through the
		/// sheets of the ancestors, then through the theme.
		/// </summary>
		public static UiNode Styled(Nox.CCK.Theme.UiStyleSheet sheet, UiNode node) {
			if (node != null)
				node.Sheet = sheet;

			return node;
		}

		public static UiNode Element(string tag, UiProps props, IEnumerable<UiNode> children)
			=> UiNode.Element(tag, props, children);

		public static UiNode Element(string tag, UiProps props, params UiNode[] children)
			=> UiNode.Element(tag, props, children);

		public static UiNode Fragment(params UiNode[] children)
			=> UiNode.FragmentNode(children);

		public static UiNode Fragment(IEnumerable<UiNode> children)
			=> UiNode.FragmentNode(children);

		public static UiNode Screen(params UiNode[] children)
			=> UiNode.Element("screen", null, children);

		public static UiNode Screen(UiProps props, params UiNode[] children)
			=> UiNode.Element("screen", props, children);

		public static UiNode Column(params UiNode[] children)
			=> UiNode.Element("column", null, children);

		public static UiNode Column(UiProps props, params UiNode[] children)
			=> UiNode.Element("column", props, children);

		public static UiNode Row(params UiNode[] children)
			=> UiNode.Element("row", null, children);

		public static UiNode Row(UiProps props, params UiNode[] children)
			=> UiNode.Element("row", props, children);

		public static UiNode Grid(params UiNode[] children)
			=> UiNode.Element("grid", null, children);

		public static UiNode Grid(UiProps props, params UiNode[] children)
			=> UiNode.Element("grid", props, children);

		public static UiNode Panel(params UiNode[] children)
			=> UiNode.Element("panel", null, children);

		public static UiNode Panel(UiProps props, params UiNode[] children)
			=> UiNode.Element("panel", props, children);

		public static UiNode Scroll(params UiNode[] children)
			=> UiNode.Element("scroll", null, children);

		public static UiNode Scroll(UiProps props, params UiNode[] children)
			=> UiNode.Element("scroll", props, children);

		public static UiNode Spacer()
			=> UiNode.Element("spacer", null, null);

		public static UiNode Spacer(UiProps props)
			=> UiNode.Element("spacer", props, null);

		public static UiNode Text(string value)
			=> Text(value, null, null);

		public static UiNode Text(string value, UiProps props)
			=> Text(value, props, null);

		public static UiNode Text(string value, params object[] args)
			=> Text(value, null, args);

		public static UiNode Label(string value)
			=> Label(value, null, null);

		public static UiNode Label(string value, UiProps props)
			=> Label(value, props, null);

		public static UiNode Label(string value, params object[] args)
			=> Label(value, null, args);

		private static UiNode Text(string value, UiProps props, object[] args)
			=> Textual("text", value, props, args);

		private static UiNode Label(string value, UiProps props, object[] args)
			=> Textual("label", value, props, args);

		private static UiNode Textual(string tag, string value, UiProps props, object[] args) {
			props ??= new UiProps();

			if (UiStyles.IsReference(value)) {
				props["text"] = value;

				if (args != null && args.Length > 0)
					props["args"] = args;
			} else {
				props["text"] = Format(value, args);
			}

			return UiNode.Element(tag, props, null);
		}

		private static string Format(string format, object[] args) {
			if (args == null || args.Length == 0 || string.IsNullOrEmpty(format))
				return format;

			try {
				return string.Format(format, args);
			} catch (FormatException) {
				return format;
			}
		}

		public static UiNode Input(string placeholder = null, UiProps props = null) {
			props ??= new UiProps();
			if (placeholder != null)
				props["placeholder"] = placeholder;
			return UiNode.Element("input", props, null);
		}

		public static UiNode Slider(float value = 0f, Action<float> onChanged = null, UiProps props = null) {
			props ??= new UiProps();
			props["value"] = value;
			if (onChanged != null)
				props["onChanged"] = onChanged;
			return UiNode.Element("slider", props, null);
		}

		public static UiNode Image(Sprite sprite, UiProps props = null) {
			props ??= new UiProps();
			props["src"] = sprite;
			return UiNode.Element("image", props, null);
		}

		public static UiNode Image(string source, UiProps props = null) {
			props ??= new UiProps();

			if (IsRemote(source))
				props["url"] = source;
			else
				props["src"] = source;

			return UiNode.Element("image", props, null);
		}

		public static UiNode Image(ResourceTextureSource source, UiProps props = null) {
			props ??= new UiProps();
			props["src"] = source;
			return UiNode.Element("image", props, null);
		}

		private static bool IsRemote(string source)
			=> !string.IsNullOrEmpty(source)
				&& (source.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
					|| source.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

		public static UiNode Prefab(string path, UiProps props = null, params UiNode[] children) {
			props ??= new UiProps();
			props["src"] = path;
			return UiNode.Element("prefab", props, children);
		}

		public static UiNode Button(string label, Action onPress = null, UiProps props = null) {
			props ??= new UiProps();
			props["text"] = label;
			if (onPress != null)
				props["onPress"] = onPress;
			return UiNode.Element("button", props, null);
		}

		public static UiNode Button(UiProps props, params UiNode[] children)
			=> UiNode.Element("button", props, children);

		public static UiNode Toggle(string label, bool value, Action<bool> onChanged = null, UiProps props = null) {
			props ??= new UiProps();
			props["text"] = label;
			props["value"] = value;
			if (onChanged != null)
				props["onChanged"] = onChanged;
			return UiNode.Element("toggle", props, null);
		}

		/// <summary>
		/// Settings switch: a standalone track and knob, laid out like the CCK toggle prefab.
		/// </summary>
		public static UiNode Switch(bool value, Action<bool> onChanged = null, UiProps props = null) {
			props ??= new UiProps();
			props["value"] = value;
			if (onChanged != null)
				props["onChanged"] = onChanged;
			return UiNode.Element("switch", props, null);
		}

		/// <summary>
		/// Notification-style block: an icon, a title and a body. Keys are resolved like any other text
		/// (<c>@localizations/...</c>), extra children (an action) are laid out under the body.
		/// </summary>
		public static UiNode Tip(string text, string title = null, string icon = null, UiProps props = null, params UiNode[] children) {
			props ??= new UiProps();
			props["style"] = props["style"] ?? UiLayout.TIP_STYLE;

			if (text != null)
				props["text"] = text;
			if (title != null)
				props["title"] = title;
			if (icon != null)
				props["icon"] = icon;

			return UiNode.Element("tip", props, children);
		}

		public static UiNode Component<T>(UiProps props = null)
			=> UiNode.ComponentNode(typeof(T), props, null);

		public static UiNode Component(Type type, UiProps props = null)
			=> UiNode.ComponentNode(type, props, null);

		public static UiNode Func(Func<UiProps, UiNode> render, UiProps props = null)
			=> UiNode.ComponentNode(render, props, null);
	}
}
