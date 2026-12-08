using System;
using System.Collections.Generic;
using Nox.CCK.Language;
using UnityEngine;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Card shared by the widgets: a cover that fills the tile, a scrim, then the title and the subtitle at the
	/// bottom left, like the tiles of the home page. The extra nodes are stacked over the cover.
	/// </summary>
	public static class UiWidgetCard {
		/// <summary>Cover of a tile: the image fills the card, cropped to keep its aspect.</summary>
		public static UiNode Cover(string url)
			=> Cover(
				url,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("raycast", false)
				)
			);

		/// <summary>Image of a tile with the given style: a thumbnail, an avatar...</summary>
		public static UiNode Cover(string url, string style)
			=> Cover(url, Ui.Props(("style", style), ("raycast", false)));

		private static UiNode Cover(string url, UiProps props)
			=> string.IsNullOrEmpty(url) ? null : Ui.Image(url, props);

		/// <summary>
		/// Large tile: a clickable plate whose face is the card itself (so the cover is clipped by it), with the
		/// scrim, the title at the bottom left and an optional badge (a thumbnail) above it.
		/// </summary>
		public static UiNode Tile(
			UiNode cover,
			Language title,
			Action onPress,
			UiNode badge = null,
			string icon = null
		) {
			var parts = new List<UiNode>(4);

			if (cover != null)
				parts.Add(cover);

			parts.Add(Scrim());

			if (!string.IsNullOrEmpty(icon))
				parts.Add(Icon(icon));

			parts.Add(Texts(title, default, badge));

			return Ui.Button(Surface(onPress), parts.ToArray());
		}

		private static UiNode Icon(string icon)
			=> Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("gap", 0),
					("align", "top-left"),
					("padding", "16,16,16,0"),
					("raycast", false)
				),
				Ui.Image(
					icon,
					Ui.Props(
						("width", "@number/size-icon-sm"),
						("height", "@number/size-icon-sm"),
						("aspect", true),
						("color", "@color/text"),
						("raycast", false)
					)
				)
			);

		/// <summary>Surface of a widget: the plate of the embed items, without their padding.</summary>
		public static UiProps Surface(Action onPress = null) {
			var props = Ui.Props(
				("style", Layouts.UiLayout.ACTION_TILE_STYLE),
				("ppu", "@number/ppu-md"),
				("width", "fill"),
				("height", "fill"),
				("padding", 0),
				("gap", 0),
				("align", "top-left")
			);

			if (onPress != null)
				props["onPress"] = onPress;

			return props;
		}

		public static UiNode Card(
			UiNode cover,
			Language title,
			Language subtitle = default,
			string icon = null,
			params UiNode[] content
		) {
			var props = Surface();

			var parts = new List<UiNode>(4 + content.Length);

			if (cover != null)
				parts.Add(cover);

			parts.Add(Scrim());

			if (!string.IsNullOrEmpty(icon))
				parts.Add(Icon(icon));

			parts.Add(Texts(title, subtitle));

			foreach (var node in content)
				if (node != null)
					parts.Add(node);

			return Ui.Panel(props, parts.ToArray());
		}

		/// <summary>Tile of an action: the icon centred in a card that fills the whole widget, with an optional title.</summary>
		public static UiNode Action(
			string icon,
			Action onPress,
			bool disabled = false,
			Color? background = null,
			Language title = default
		) {
			var props = Surface(onPress);

			props["disabled"] = disabled;

			if (background.HasValue)
				props["background"] = background.Value;

			var children = new List<UiNode>(2) {
				Ui.Image(
					icon,
					Ui.Props(
						("width", "@number/size-icon-tile"),
						("height", "@number/size-icon-tile"),
						("aspect", true),
						("align", "middle-center"),
						("color", disabled ? "@color/text-disabled" : "@color/text"),
						("raycast", false)
					)
				)
			};

			if (!title.IsEmpty)
				children.Add(
					Ui.Text(
						title.Resolve(),
						Ui.Props(
							("style", Layouts.UiLayout.TITLE_STYLE),
							("size", "@number/size-tile-title"),
							("align", "middle-center"),
							("overflow", "ellipsis"),
							("color", disabled ? "@color/text-disabled" : "@color/text")
						)
					)
				);

			return Ui.Button(
				props,
				Ui.Column(
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("gap", "@dimen/gap-sm"),
						("align", "middle-center"),
						("padding", 0)
					),
					children.ToArray()
				)
			);
		}

		private static UiNode Scrim()
			=> Ui.Element(
				"panel",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("background", new Color(0f, 0f, 0f, 0.35f)),
					("raycast", false)
				)
			);

		private static UiNode Texts(
			Language title,
			Language subtitle,
			UiNode badge = null
		) {
			var parts = new List<UiNode>(3);

			if (!title.IsEmpty)
				parts.Add(
					Ui.Text(
						title,
						Ui.Props(
							("style", Layouts.UiLayout.TITLE_STYLE),
							("size", "@number/size-tile-title"),
							("overflow", "ellipsis")
						)
					)
				);

			if (!subtitle.IsEmpty)
				parts.Add(
					Ui.Text(
						subtitle,
						Ui.Props(
							("style", Layouts.UiLayout.CAPTION_STYLE),
							("size", "@number/size-caption"),
							("overflow", "ellipsis")
						)
					)
				);

			var label = Ui.Column(
				Ui.Props(
					("style", Layouts.UiLayout.ITEM_LABEL_STYLE),
					("width", "auto"),
					("height", "auto"),
					("gap", 0),
					("align", "middle-left"),
					("padding", "16,8,16,32"),
					("raycast", false)
				),
				parts.ToArray()
			);

			var children = new List<UiNode>(2);

			if (badge != null)
				children.Add(badge);

			children.Add(
				Ui.Column(
					Ui.Props(
						("width", "fill"),
						("height", "auto"),
						("gap", 0),
						("align", "bottom-left"),
						("padding", "0,0,0,-16"),
						("raycast", false)
					),
					label
				)
			);

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("gap", "@dimen/gap-sm"),
					("align", "bottom-left"),
					("padding", "16,24,16,0"),
					("raycast", false)
				),
				children.ToArray()
			);
		}
	}
}
