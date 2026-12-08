using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Declarative.Layouts {
	public sealed class UiEmbedItem : UiComponent {
		/// <summary>Width of the banner of a wide item: past it the picture stops growing.</summary>
		private const float BANNER_WIDTH = 512f;

		/// <summary>Width of the fade of the right side of the banner, as an alpha mask.</summary>
		private const float BANNER_FADE = 160f;

		public override UiNode Render() {
			var banner    = Props?["banner"];
			var title     = Props?["title"] as string;
			var subtitle  = Props?["subtitle"] as string;
			var thumbnail = Props?["thumbnail"];
			var onPress   = Props?["onPress"] as Action;
			var presence  = Props?["presence"] is Color color ? color : (Color?)null;
			var badges    = Badges(Props?["badges"]);
			var titleColor = Props?["titleColor"];
			var bannerWidth = Props?["bannerWidth"] is float width
				? width
				: BANNER_WIDTH;
			var bannerFade = Props?["bannerFade"] is float fade
				? fade
				: BANNER_FADE;
			var masked = Props?["fade"] is true;

			var heading = new List<UiNode>(1 + badges.Count) {
				Ui.Text(
					title,
					Ui.Props(
						("style", UiLayout.BODY_STYLE),
						("size", 24),
						("width", badges.Count > 0 ? "auto" : "fill"),
						("color", titleColor)
					)
				)
			};

			heading.AddRange(badges);

			var texts = new List<UiNode>(2) {
				badges.Count > 0
					? Ui.Row(
						Ui.Props(
							("width", "fill"),
							("height", "auto"),
							("gap", "@dimen/gap"),
							("align", "middle-left")
						),
						heading.ToArray()
					)
					: heading[0]
			};

			if (!string.IsNullOrEmpty(subtitle))
				texts.Add(
					Ui.Text(
						subtitle,
						Ui.Props(
							("style", UiLayout.CAPTION_STYLE)
						)
					)
				);

			var cells = new List<UiNode>(3) {
				Ui.Column(
					Ui.Props(
						("style", UiLayout.ITEM_LABEL_STYLE),
						("gap", 0),
						("width", "auto"),
						("height", "auto"),
						("align", "middle-left"),
						("padding", "@dimen/edge-item")
					),
					texts.ToArray()
				),
				Ui.Spacer()
			};

			var hasThumbnail = thumbnail is Sprite
				|| (thumbnail is string path && !string.IsNullOrEmpty(path));

			if (hasThumbnail || presence.HasValue)
				cells.Add(UiLayout.Avatar(thumbnail, presence));

			var row = Ui.Element(
				"row",
				Ui.Props(
					("align", "middle-left"),
					("gap", 8),
					("width", "fill"),
					("height", "fill"),
					("padding", "-16,16,16,16")
				),
				cells
			);

			var pictureProps = Ui.Props(
				("width", "fill"),
				("height", "fill"),
				("fit", "cover"),
				("max-width", bannerWidth),
				("raycast", false)
			);

			if (masked)
				pictureProps["fade"] = bannerFade;

			var picture = Picture(banner, pictureProps);

			if (picture != null)
				row = Ui.Element(
					"panel",
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("raycast", false)
					),
					Ui.Element(
						"panel",
						Ui.Props(
							("width", "fill"),
							("height", "fill"),
							("clip", true),
							("raycast", false)
						),
						picture
					),
					row
				);

			return Ui.Button(
				Ui.Props(
					("onPress", onPress),
					("style", UiLayout.ITEM_STYLE),
					("width", "fill")
				),
				row
			);
		}

		private static List<UiNode> Badges(object source) {
			var badges = new List<UiNode>(2);

			switch (source) {
				case null:
					break;
				case UiNode node:
					badges.Add(node);
					break;
				case IEnumerable<UiNode> nodes:
					foreach (var badge in nodes)
						if (badge != null)
							badges.Add(badge);
					break;
			}

			return badges;
		}

		private static UiNode Picture(object source, UiProps props)
			=> source switch {
				Sprite sprite => Ui.Image(sprite, props),
				string path when !string.IsNullOrEmpty(path) => Ui.Image(path, props),
				_ => null
			};
	}
}
