using System;
using System.Collections.Generic;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;

namespace Nox.UI.Keyboards {
	public static class KeyboardGenerator {
		public static float ContentHeight(KeyboardState state, KeyboardOptions options, int suggestions, int rows = 0) {
			options ??= new KeyboardOptions();

			var layout = state?.Layout;

			if (layout)
				rows = layout.RowCount;

			rows = Mathf.Max(1, rows);

			var grid = rows * options.Height + Mathf.Max(0, rows - 1) * options.Gap;

			if (!options.ShowHeader)
				return grid;

			var header = options.HeaderHeight
				+ options.Gap
				+ options.SuggestionHeight;

			return header + options.Gap + grid;
		}

		public static UiNode Build(KeyboardState state, KeyboardOptions options, Action<KeyboardKey> onPress, string layoutLabel = null, string modeLabel = null, string text = null, IReadOnlyList<string> suggestions = null, string placeholder = null, int caret = -1) {
			if (state?.Layout == null)
				return Ui.Column();

			options ??= new KeyboardOptions();

			var layout  = state.Layout;
			var page    = layout.PageFor(state.Mode, state.Page);
			var next    = layout.NextPage(state.Mode, state.Page);
			var rows    = Mathf.Max(1, layout.RowCount);
			var rowsInPage = page?.Rows?.Count ?? 0;
			var first   = Mathf.Max(0, rows - rowsInPage);

			var units = UnitsOf(layout, state.Mode);

			var cell    = (options.Width - options.Gap * (units - 1f)) / units;
			var width   = options.Width;
			var height  = rows * options.Height + options.Gap * (rows - 1f);

			var children = new List<UiNode>((int)(units * rows));
			var rowIndex = 0;

			foreach (var row in page?.Rows ?? new List<KeyboardRow>()) {
				if (row?.Keys == null) {
					rowIndex++;
					continue;
				}

				var rowUnits = row.Units;
				var scale    = rowUnits > 0.001f ? units / rowUnits : 1f;
				var x        = row.PadLeft;

				for (var i = 0; i < row.Keys.Count; i++) {
					var key = row.Keys[i];

					if (key == null || !key.IsAvailable(state.Mode))
						continue;

					var w = Mathf.Max(0.05f, key.Units);
					var h = Mathf.Max(0.25f, key.Height);

					if (key.Kind == KeyboardKeyKind.Spacer) {
						x += w;
						continue;
					}

					var x0 = x * scale;
					var px = x0 * (cell + options.Gap);
					var py = (first + rowIndex) * (options.Height + options.Gap);
					var pw = w * scale * (cell + options.Gap) - options.Gap;
					var ph = h * options.Height + (h - 1f) * options.Gap;

					children.Add(
						Cell(
							state,
							options,
							key,
							onPress,
							layoutLabel,
							modeLabel,
							next != null ? next.Title : null,
							rowIndex + ":" + i,
							pw,
							ph,
							new Vector2(px + pw * 0.5f - width * 0.5f, height * 0.5f - (py + ph * 0.5f))
						)
					);

					x += w;
				}

				rowIndex++;
			}

			var grid = Ui.Panel(
				Ui.Props(
					("width", width),
					("height", height),
					("raycast", false)
				),
				children.ToArray()
			);

			var header = Header(options, onPress, text, suggestions, placeholder, caret);

			return header == null
				? grid
				: Ui.Column(
					Ui.Props(("width", "fill"), ("height", "auto"), ("gap", options.Gap)),
					header,
					grid
				);
		}

		private static UiNode Header(
			KeyboardOptions options,
			Action<KeyboardKey> onPress,
			string text,
			IReadOnlyList<string> suggestions,
			string placeholder = null,
			int caret = -1
		) {
			if (!options.ShowHeader)
				return null;

			var ghost   = options.HeaderButtonWidth;
			var inset   = new UiEdge(16f, 0f, 8f, 0f);
			var bar     = options.Width - options.HeaderHeight - options.Gap;
			var content = bar - inset.Left - inset.Right - ghost - options.Gap;

			var typed = !string.IsNullOrEmpty(text);

			var label = Ui.Text(
				typed
					? text
					: (string.IsNullOrEmpty(placeholder)
						? options.HeaderPlaceholder
						: placeholder),
				Ui.Props(
					("width", content),
					("height", "fill"),
					("size", options.HeaderFontSize),
					("color", typed ? options.KeyColor : options.PlaceholderColor),
					("align", "middle-left"),
					("wrap", false),
					("overflow", "ellipsis"),
					("raycast", false)
				)
			);

			var parts = new List<UiNode>(3) { label };

			if (typed && caret >= 0) {
				parts.Add(
					Ui.Element(
						"caret",
						Ui.Props(
							("key", "header:caret"),
							("index", (float)caret),
							("color", options.CaretColor),
							("caret-width", options.CaretWidth)
						)
					)
				);
			}

			parts.Add(HeaderButton(KeyboardKeyKind.Clear, KeyboardIcons.Clear, options, onPress, ghost: true));

			var preview = Ui.Row(
				Ui.Props(
					("key", "header:preview"),
					("width", bar),
					("height", options.HeaderHeight),
					("style", UiLayout.INPUT_STYLE),
					("src", options.Plate),
					("slice", true),
					("ppu", options.Ppu),
					("background", options.FieldBackground),
					("gap", options.Gap),
					("padding", inset)
				),
				parts.ToArray()
			);

			var textRow = Ui.Row(
				Ui.Props(("width", "fill"), ("height", options.HeaderHeight), ("gap", options.Gap), ("align", "middle-left")),
				preview,
				HeaderButton(KeyboardKeyKind.Close, KeyboardIcons.Close, options, onPress)
			);

			var cells = new List<UiNode>(4);

			if (suggestions != null)
				foreach (var word in suggestions)
					cells.Add(SuggestionKey(word, options, onPress));

			var suggestionRow = Ui.Row(
				Ui.Props(("width", "fill"), ("height", options.SuggestionHeight), ("gap", options.Gap), ("align", "middle-left")),
				cells.ToArray()
			);

			return Ui.Column(
				Ui.Props(("width", "fill"), ("height", "auto"), ("gap", options.Gap)),
				textRow,
				suggestionRow
			);
		}

		private static UiNode HeaderButton(KeyboardKeyKind kind, string icon, KeyboardOptions options, Action<KeyboardKey> onPress, bool ghost = false) {
			var size = ghost ? options.HeaderButtonWidth : options.HeaderHeight;

			var props = Ui.Props(
				("key", "header:" + kind),
				("width", size),
				("height", size),
				("style", ghost ? UiLayout.INPUT_STYLE : UiLayout.ICON_BUTTON_STYLE),
				("src", options.Plate),
				("slice", true),
				("ppu", options.Ppu),
				("icon", icon),
				("icon-size", options.IconSize),
				("padding", 0f),
				("onPress", (Action)(() => onPress(new KeyboardKey { Kind = kind })))
			);

			if (ghost) {
				props["background"] = "transparent";
				props["hover"]     = "@color/control-hover";
				props["pressed"]   = "@color/control-pressed";
			}

			return Ui.Button(props);
		}

		private static UiNode SuggestionKey(string word, KeyboardOptions options, Action<KeyboardKey> onPress)
			=> Ui.Button(
				word,
				() => onPress(new KeyboardKey { Kind = KeyboardKeyKind.Suggestion, Value = word, Label = word }),
				Ui.Props(
					("key", "suggestion:" + word),
					("width", "auto"),
					("height", "fill"),
					("style", UiLayout.GHOST_STYLE),
					("src", options.Plate),
					("slice", true),
					("ppu", options.Ppu),
					("size", options.HeaderFontSize),
					("color", options.KeyColor),
					("padding", new UiEdge(18f, 6f, 18f, 6f))
				)
			);

		public static float UnitsOf(KeyboardLayout layout, KeyboardInputMode mode) {
			var units = 1f;

			foreach (var page in layout.PagesFor(mode)) {
				if (page?.Rows == null)
					continue;

				foreach (var row in page.Rows)
					units = Mathf.Max(units, row?.Units ?? 0f);
			}

			return units;
		}

		private static UiNode Cell(KeyboardState state, KeyboardOptions options, KeyboardKey key, Action<KeyboardKey> onPress, string layoutLabel, string modeLabel, string pageLabel, string id, float width, float height, Vector2 offset) {
			var active = state.IsActive(key);
			var confirm = key.Kind == KeyboardKeyKind.Enter;
			var modifier = IsModifier(key.Kind);

			var props = Ui.Props(
				("key", id),
				("width", width),
				("height", height),
				("offset", offset),
				("padding", 0f),
				("size", key.Size > 0f ? key.Size : options.FontSize),
				("align", "middle-center"),
				("style", ResolveStyle(key, options, confirm)),
				("src", options.Plate),
				("slice", true),
				("ppu", options.Ppu),
				("onPress", (Action)(() => onPress?.Invoke(key)))
			);

			ApplyColors(props, key, options, active, confirm, modifier);

			if (!string.IsNullOrEmpty(options.Font))
				props["font"] = options.Font;

			if (!string.IsNullOrEmpty(key.Icon)) {
				props["icon"] = key.Icon;
				props["icon-size"] = options.IconSize;
				props["icon-color"] = props["color"];
			} else {
				props["text"] = ResolveLabel(state, key, layoutLabel, modeLabel, pageLabel);
			}

			return Ui.Button(props, Alternates(key, options));
		}

		private static UiNode[] Alternates(KeyboardKey key, KeyboardOptions options) {
			var shift = key.AlternateShift;
			var alt = key.AlternateAlt;

			if (string.IsNullOrEmpty(shift) && string.IsNullOrEmpty(alt))
				return Array.Empty<UiNode>();

			var nodes = new List<UiNode>(2);

			if (!string.IsNullOrEmpty(shift))
				nodes.Add(Alternate(shift, options, "upper-left"));

			if (!string.IsNullOrEmpty(alt))
				nodes.Add(Alternate(alt, options, "lower-right"));

			return nodes.ToArray();
		}

		private static UiNode Alternate(string text, KeyboardOptions options, string align)
			=> Ui.Text(
				text,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("margin", new UiEdge(8f, 7f, 8f, 7f)),
					("align", align),
					("size", options.AlternateSize),
					("color", options.AlternateColor),
					("wrap", false),
					("raycast", false)
				)
			);

		private static string ResolveStyle(KeyboardKey key, KeyboardOptions options, bool confirm) {
			if (!string.IsNullOrEmpty(key.Style))
				return key.Style;

			return confirm
				? options.ConfirmStyle
				: options.KeyStyle;
		}

		private static void ApplyColors(UiProps props, KeyboardKey key, KeyboardOptions options, bool active, bool confirm, bool modifier) {
			if (active) {
				props["background"] = options.ActiveBackground;
				props["color"] = options.ActiveColor;
				props["hover"] = options.ActiveBackground;
				props["pressed"] = options.ActiveBackground;
				return;
			}

			if (confirm) {
				if (!string.IsNullOrEmpty(options.ConfirmBackground))
					props["background"] = options.ConfirmBackground;

				props["color"] = options.ConfirmColor;

				return;
			}

			if (modifier) {
				props["background"] = options.ModifierBackground;
				props["color"] = options.ModifierColor;
				props["hover"] = options.KeyHover;
				props["pressed"] = options.ActiveBackground;

				return;
			}

			props["background"] = options.KeyBackground;
			props["color"] = options.KeyColor;
			props["hover"] = options.KeyHover;
			props["pressed"] = options.ActiveBackground;
		}

		private static string ResolveLabel(KeyboardState state, KeyboardKey key, string layoutLabel, string modeLabel, string pageLabel) {
			if (key.Kind == KeyboardKeyKind.Layout && !string.IsNullOrEmpty(layoutLabel))
				return layoutLabel;

			if (key.Kind == KeyboardKeyKind.Page && !string.IsNullOrEmpty(pageLabel))
				return pageLabel;

			if (key.Kind == KeyboardKeyKind.Mode && !string.IsNullOrEmpty(modeLabel))
				return modeLabel;

			return key.ResolveLabel(state.IsShifted(key));
		}

		public static bool IsModifier(KeyboardKeyKind kind)
			=> kind is KeyboardKeyKind.Shift
				or KeyboardKeyKind.CapsLock
				or KeyboardKeyKind.Backspace
				or KeyboardKeyKind.Delete
				or KeyboardKeyKind.Tab
				or KeyboardKeyKind.Clear
				or KeyboardKeyKind.Settings
				or KeyboardKeyKind.Layout
				or KeyboardKeyKind.Page
				or KeyboardKeyKind.Mode
				or KeyboardKeyKind.Close
				or KeyboardKeyKind.Toggle;
	}
}
