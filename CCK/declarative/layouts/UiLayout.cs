using System;
using System.Collections.Generic;
using Nox.CCK.Sources;
using UnityEngine;

namespace Nox.UI.Declarative.Layouts {
	public static class UiLayout {
		public const string SCREEN_STYLE = "@style/screen";
		public const string CARD_STYLE = "@style/card";
		public const string ROW_STYLE = "@style/row";
		public const string TITLE_STYLE = "@style/title";
		public const string BODY_STYLE = "@style/body";
		public const string CAPTION_STYLE = "@style/caption";
		public const string PRIMARY_STYLE = "@style/primary";
		public const string GHOST_STYLE = "@style/ghost";
		public const string ITEM_STYLE = "@style/item";
		public const string INPUT_STYLE = "@style/input";
		public const string TILE_STYLE = "@style/tile";
		public const string BOX_STYLE = "@style/box";
		public const string HEADER_ICON_STYLE = "@style/header-icon";
		public const string AVATAR_STYLE = "@style/avatar";
		public const string THUMBNAIL_STYLE = "@style/thumbnail";
		public const string ITEM_LABEL_STYLE = "@style/item-label";
		public const string HEADER_BUTTON_STYLE = "@style/header-button";
		public const string SPECIAL_STYLE = "@style/special";
		public const string SEARCH_BAR_STYLE = "@style/search-bar";
		public const string SEARCH_CONTROL_STYLE = "@style/search-control";
		public const string LIST_ITEM_STYLE = "@style/list-item";
		public const string INFOBOX_STYLE = "@style/infobox";
		public const string TIPS_STYLE = "@style/tips";
		public const string BOX_HOVER_STYLE = "@style/box-hover";
		public const string ICON_BUTTON_STYLE = "@style/icon-button";
		public const string OPTION_BUTTON_STYLE = "@style/option-button";
		public const string LIST_ICON_STYLE = "@style/list-icon";
		public const string SEARCH_HANDLER_STYLE = "@style/search-handler";
		public const string SEARCH_HANDLER_ACTIVE_STYLE = "@style/search-handler-active";
		public const string STATE_STYLE = "@style/state";
		public const string STATE_ICON_STYLE = "@style/state-icon";
		public const string STATE_LABEL_STYLE = "@style/state-label";
		public const string TILE_TITLE_STYLE = "@style/tile-title";
		public const string TIP_STYLE = "@style/tip";
		public const string SETTING_ROW_STYLE = "@style/setting-row";
		public const string SETTING_GROUP_STYLE = "@style/setting-group";
		public const string SETTING_LABEL_STYLE = "@style/setting-label";
		public const string SETTING_VALUE_STYLE = "@style/setting-value";
		public const string SETTING_SWITCH_STYLE = "@style/setting-switch";
		public const string SETTING_RANGE_STYLE = "@style/setting-range";
		public const string SETTING_BUTTON_STYLE = "@style/setting-button";
		public const string SETTING_DROPDOWN_STYLE = "@style/setting-dropdown";
		public const string SETTING_NAV_STYLE = "@style/setting-nav";
		public const string ACTION_TILE_STYLE = "@style/action-tile";

		public static UiNode Page(params UiNode[] content)
			=> Ui.Screen(
				Ui.Props(("style", SCREEN_STYLE), ("gap", "@dimen/gap-lg")),
				content
			);

		public static UiNode Body(params UiNode[] content)
			=> Ui.Scroll(
				Ui.Props(
					("vertical", true),
					("gap", 0),
					("width", "fill"),
					("height", "fill"),
					("padding", "@dimen/edge-body"),
					("scrollbar", "@color/surface"),
					("gradient", "white")
				),
				content
			);

		public static UiNode Card(string title, params UiNode[] content) {
			var parts = new List<UiNode>(2 + content.Length);

			if (!string.IsNullOrEmpty(title)) {
				parts.Add(Ui.Text(title, Ui.Props(("style", TITLE_STYLE), ("size", "@number/size-subtitle"))));
				parts.Add(Divider());
			}

			parts.AddRange(content);

			return Ui.Element("column", Ui.Props(("style", CARD_STYLE), ("width", "fill"), ("height", "auto")), parts);
		}

		public static UiNode Row(params UiNode[] content)
			=> Ui.Element("row", Ui.Props(("style", ROW_STYLE), ("width", "fill"), ("height", "auto")), content);

		public static UiNode Section(string title, string icon, params UiNode[] content)
			=> Section(title, icon, false, -1f, content);

		public static UiNode Title(string title, string icon, params UiNode[] actions)
			=> Title(title, string.IsNullOrEmpty(icon) ? null : Ui.Image(icon), actions);

		/// <summary>Same header, with the icon handed over as a sprite (an asset living in another bundle).</summary>
		public static UiNode Title(string title, Sprite icon, params UiNode[] actions)
			=> Title(title, icon ? Ui.Image(icon) : null, actions);

		private static UiNode Title(string title, UiNode icon, params UiNode[] actions)
			=> TitleRow(title, icon, actions, "@dimen/edge-title");

		private static UiNode TitleRow(
			string title,
			UiNode icon,
			UiNode[] actions,
			string padding = "@dimen/edge-title"
		)
			=> TitleRow(
				string.IsNullOrEmpty(title)
					? null
					: Ui.Text(title, Ui.Props(("style", TITLE_STYLE))),
				icon,
				actions,
				padding
			);

		private static UiNode TitleRow(
			UiNode title,
			UiNode icon,
			UiNode[] actions,
			string padding = "@dimen/edge-title"
		) {
			var header = new List<UiNode>(4);

			if (icon != null)
				header.Add(
					Ui.Element(
						"panel",
						Ui.Props(
							("style", HEADER_ICON_STYLE),
							("width", "@number/height-control-sm"),
							("height", "@number/height-control-sm"),
							("align", "middle-center")
						),
						WithProps(
							icon,
							("width", "@number/size-icon-sm"),
							("height", "@number/size-icon-sm"),
							("aspect", true),
							("align", "middle-center")
						)
					)
				);

			if (title != null)
				header.Add(title);

			if (actions != null && actions.Length > 0) {
				header.Add(Ui.Spacer());
				header.AddRange(actions);
			}

			return Ui.Element(
				"row",
				Ui.Props(
					("align", "middle-left"),
					("gap", "@dimen/gap"),
					("width", "fill"),
					("height", "auto"),
					("padding", padding)
				),
				header
			);
		}

		/// <summary>
		/// Standard panel header component, copied from <c>header.prefab</c>: 16px above the title, the
		/// separator set 17px below it (the bottom padding of the prefab, whose bar is anchored to the bottom
		/// edge) and inset 16px on each side. Every page opens its content with it.
		/// </summary>
		public static UiNode Header(string title, Sprite icon, params UiNode[] actions)
			=> Header(title, icon != null ? Ui.Image(icon) : null, actions);

		/// <summary>Same header, with the icon handed over as a bundle path.</summary>
		public static UiNode Header(string title, string icon, params UiNode[] actions)
			=> Header(
				string.IsNullOrEmpty(title)
					? null
					: Ui.Text(title, Ui.Props(("style", TITLE_STYLE))),
				string.IsNullOrEmpty(icon) ? null : Ui.Image(icon),
				actions
			);

		public static UiNode Header(UiNode title, string icon, params UiNode[] actions)
			=> Header(title, string.IsNullOrEmpty(icon) ? null : Ui.Image(icon), actions);

		public static UiNode Header(UiNode title, Sprite icon, params UiNode[] actions)
			=> Header(title, icon ? Ui.Image(icon) : null, actions);

		/// <summary>
		/// Same header, without the separator drawn under it: the page then brings its own content straight
		/// under the title row instead of a divider.
		/// </summary>
		public static UiNode Header(UiNode title, Sprite icon, bool divider, params UiNode[] actions)
			=> Header(title, icon ? Ui.Image(icon) : null, actions, divider);

		private static UiNode Header(string title, UiNode icon, UiNode[] actions)
			=> Header(
				string.IsNullOrEmpty(title)
					? null
					: Ui.Text(title, Ui.Props(("style", TITLE_STYLE))),
				icon,
				actions
			);

		private static UiNode Header(UiNode title, UiNode icon, UiNode[] actions, bool divider = true) {
			var children = new List<UiNode>(2) { TitleRow(title, icon, actions, "0") };

			if (divider)
				children.Add(Divider());

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@number/header-gap"),
					("padding", "@dimen/edge-header"),
					("align", "top-left")
				),
				children.ToArray()
			);
		}

		private static UiNode WithProps(UiNode node, params (string Key, object Value)[] values) {
			foreach (var pair in values)
				node.Props[pair.Key] = pair.Value;

			return node;
		}

		public static UiNode HeaderButton(string label, Action onPress)
			=> Ui.Button(
				label,
				onPress,
				Ui.Props(("style", HEADER_BUTTON_STYLE), ("width", "auto"))
			);

		public static UiNode HeaderIconAction(
			string icon,
			Action onPress,
			string size = "@number/height-control-sm",
			string iconSize = "@number/size-icon-sm",
			string padding = "@dimen/gap-sm"
		) {
			var props = Ui.Props(
				("style", HEADER_BUTTON_STYLE),
				("width", size),
				("height", size),
				("padding", padding)
			);

			if (onPress != null)
				props["onPress"] = onPress;

			return Ui.Button(
				props,
				Ui.Image(icon, Ui.Props(
					("width", iconSize),
					("height", iconSize),
					("aspect", true),
					("align", "middle-center")
				))
			);
		}

		/// <summary>Same action, with the icon handed over as a sprite (an asset of the calling mod).</summary>
		public static UiNode HeaderIconAction(
			Sprite icon,
			Action onPress,
			string size = "@number/height-control-sm",
			string iconSize = "@number/size-icon-sm",
			string padding = "@dimen/gap-sm"
		) {
			var props = Ui.Props(
				("style", HEADER_BUTTON_STYLE),
				("width", size),
				("height", size),
				("padding", padding)
			);

			if (onPress != null)
				props["onPress"] = onPress;

			return Ui.Button(
				props,
				Ui.Image(icon, Ui.Props(
					("width", iconSize),
					("height", iconSize),
					("aspect", true),
					("align", "middle-center")
				))
			);
		}

		public static UiProps Surface()
			=> Ui.Props(
				("src", "@drawable/panel"),
				("slice", "true"),
				("ppu", "@number/ppu-lg"),
				("background", "@color/wash"),
				("border", "@color/outline"),
				("raycast", true)
			);

		public static UiProps FluidSurface()
			=> Ui.Props(
				("src", "@drawable/panel"),
				("slice", "true"),
				("ppu", "@number/ppu-lg"),
				("material", "@material/background"),
				("background", "white"),
				("border", "@color/outline"),
				("raycast", true)
			);

		public static UiNode Card(float grow, params UiNode[] content) {
			var props = FluidSurface();
			props["width"] = "fill";
			props["height"] = "fill";
			props["padding"] = 0;
			props["gap"] = 0;
			props["align"] = "top-left";

			if (grow > 0f)
				props["grow"] = grow;

			return Ui.Element("column", props, content);
		}

		public static UiNode Menu(string title, string icon, float grow, params UiNode[] content)
			=> Menu(title, icon, grow, System.Array.Empty<UiNode>(), content);

		public static UiNode Menu(string title, string icon, float grow, UiNode[] actions, params UiNode[] content) {
			var nodes = new List<UiNode>(1 + content.Length) {
				Header(title, icon, actions)
			};
			nodes.AddRange(content);

			return Card(grow, nodes.ToArray());
		}

		public static UiNode SideMenu(string title, string icon, float width, params UiNode[] content)
			=> SideMenu(title, icon, width, System.Array.Empty<UiNode>(), content);

		public static UiNode SideMenu(string title, string icon, float width, UiNode[] actions, params UiNode[] content) {
			var nodes = new List<UiNode>(1 + content.Length) {
				Header(title, icon, actions)
			};
			nodes.AddRange(content);

			var props = FluidSurface();
			props["width"] = width;
			props["height"] = "fill";
			props["padding"] = 0;
			props["gap"] = 0;
			props["align"] = "top-left";

			return Ui.Element("column", props, nodes);
		}

		public static UiNode Section(string title, string icon, bool fill, params UiNode[] content)
			=> Section(title, icon, fill, -1f, content);

		public static UiNode Section(string title, string icon, bool fill, float grow, params UiNode[] content) {
			var header = new List<UiNode>(2);

			if (!string.IsNullOrEmpty(icon))
				header.Add(Ui.Image(icon, Ui.Props(
					("width", "@number/size-icon-sm"),
					("height", "@number/size-icon-sm"),
					("aspect", true)
				)));

			if (!string.IsNullOrEmpty(title))
				header.Add(Ui.Text(title, Ui.Props(("style", TITLE_STYLE), ("size", "@number/size-subtitle"))));

			var children = new List<UiNode>(3) {
				Ui.Element(
					"row",
					Ui.Props(("align", "middle-left"), ("gap", "@dimen/gap-sm"), ("width", "fill"), ("height", "auto")),
					header
				),
				Divider()
			};

			children.AddRange(content);

			var props = new UiProps()
				.Set("style", CARD_STYLE)
				.Set("width", "fill")
				.Set("height", fill ? "fill" : "auto");

			if (grow > 0f)
				props["grow"] = grow;

			return Ui.Element("column", props, children);
		}

		/// <summary>
		/// Category entry of the settings rail, built exactly like the handler rows of the search page
		/// (<c>SEARCH_HANDLER_STYLE</c>): the same control plate, a 40px icon and the label, lit with the accent
		/// wash when it is the selected category.
		/// </summary>
		public static UiNode SettingNav(string label, Sprite icon, Action onPress, bool active)
			=> SettingNav(
				label,
				icon
					? Ui.Image(
						icon,
						Ui.Props(("style", LIST_ICON_STYLE))
					)
					: null,
				onPress,
				active
			);

		public static UiNode SettingNav(string label, string icon, Action onPress, bool active)
			=> SettingNav(
				label,
				string.IsNullOrEmpty(icon)
					? null
					: Ui.Image(
						icon,
						Ui.Props(("style", LIST_ICON_STYLE))
					),
				onPress,
				active
			);

		private static UiNode SettingNav(string label, UiNode icon, Action onPress, bool active) {
			var children = new List<UiNode>(2);

			if (icon != null)
				children.Add(icon);

			children.Add(Ui.Text(label, Ui.Props(
				("style", BODY_STYLE),
				("width", "fill"),
				("color", "@color/text-strong")
			)));

			return Ui.Button(
				Ui.Props(
					("onPress", onPress),
					("style", SETTING_NAV_STYLE),
					("background", active ? "@color/accent-wash" : "@color/control"),
					("width", "fill"),
					("height", "@number/height-control")
				),
				Ui.Row(
					Ui.Props(
						("align", "middle-left"),
						("gap", "@dimen/gap"),
						("width", "fill"),
						("height", "fill"),
						("padding", "@dimen/edge-list")
					),
					children.ToArray()
				)
			);
		}

		public static UiNode NavButton(string label, Action onPress, bool active = false)
			=> Ui.Button(
				label,
				onPress,
				Ui.Props(
					("style", active ? PRIMARY_STYLE : GHOST_STYLE),
					("width", "auto"),
					("height", "@number/height-tab")
				)
			);

		public static UiNode IconButton(string label, Action onPress)
			=> Ui.Button(
				label,
				onPress,
				Ui.Props(
					("style", GHOST_STYLE),
					("width", "auto"),
					("height", "@number/height-icon-button"),
					("size", "@number/size-caption")
				)
			);

		public static UiNode IconAction(string icon, Action onPress)
			=> IconAction(icon, onPress, ICON_BUTTON_STYLE);

		public static UiNode NavIcon(string icon)
			=> Ui.Image(
				icon,
				Ui.Props(
					("width", 44),
					("height", 44),
					("aspect", true),
					("align", "middle-center"),
					("raycast", false)
				)
			);

		public static UiNode IconAction(string icon, Action onPress, string style)
			=> Ui.Button(
				Ui.Props(
					("icon", icon),
					("onPress", onPress),
					("style", style)
				)
			);

		public static UiNode IconAction(string icon, Action onPress, float size, float iconSize)
			=> Ui.Button(
				Ui.Props(
					("icon", icon),
					("onPress", onPress),
					("style", ICON_BUTTON_STYLE),
					("width", size),
					("height", size),
					("icon-size", iconSize)
				)
			);

		public static UiNode SpecialAction(string icon, Action onPress)
			=> SpecialAction(icon, onPress, null, 0.5f);

		public static UiNode SpecialAction(string icon, Action onPress, Action onLongPress, float longPress = 0.5f)
			=> Ui.Button(
				Ui.Props(
					("onPress", onPress),
					("onLongPress", onLongPress),
					("long-press", longPress),
					("style", SPECIAL_STYLE),
					("width", "@number/height-special"),
					("height", "@number/height-special"),
					("padding", 0)
				),
				Ui.Image(icon, Ui.Props(
					("width", "@number/size-icon-special"),
					("height", "@number/size-icon-special"),
					("aspect", true),
					("align", "middle-center")
				))
			);

		public static UiNode Tabs(IList<string> labels, int active, Action<int> onSelect) {
			var buttons = new UiNode[labels.Count];

			for (var i = 0; i < labels.Count; i++) {
				var index = i;
				buttons[i] = NavButton(labels[i], () => onSelect(index), index == active);
			}

			return Ui.Element("row", Ui.Props(("gap", "@dimen/gap-sm"), ("width", "fill"), ("height", "auto")), buttons);
		}

		public static UiNode Metric(string label, string value)
			=> Ui.Column(
				Ui.Props(("gap", 0), ("width", "fill"), ("height", "auto")),
				Ui.Text(value, Ui.Props(
					("size", "@number/size-title"),
					("color", "@color/text"),
					("bold", true)
				)),
				Ui.Text(label, Ui.Props(("style", CAPTION_STYLE)))
			);

		public static UiNode ActionTile(
			string icon,
			string label,
			Action onPress,
			bool disabled = false,
			Action onEnter = null,
			Action onExit = null,
			object progress = null,
			bool active = false,
			string color = null
		) => ActionTile(
				props => Ui.Image(icon, props),
				label,
				onPress,
				disabled,
				onEnter,
				onExit,
				progress,
				active,
				color
			);

		public static UiNode ActionTile(
			ResourceTextureSource icon,
			string label,
			Action onPress,
			bool disabled = false,
			Action onEnter = null,
			Action onExit = null,
			object progress = null,
			bool active = false,
			string color = null
		) => ActionTile(
				props => Ui.Image(icon, props),
				label,
				onPress,
				disabled,
				onEnter,
				onExit,
				progress,
				active,
				color
			);

		private static UiNode ActionTile(
			Func<UiProps, UiNode> icon,
			string label,
			Action onPress,
			bool disabled,
			Action onEnter,
			Action onExit,
			object progress,
			bool active,
			string color
		) {
			var foreground = disabled
				? "@color/text-disabled"
				: color ?? (active
					? "@color/text-strong"
					: "@color/text");

			var props = Ui.Props(
				("style", ACTION_TILE_STYLE),
				("width", "@number/width-action"),
				("height", "@number/height-action"),
				("onPress", onPress),
				("onEnter", onEnter),
				("onExit", onExit),
				("disabled", disabled),
				("background-disabled", "@color/control")
			);

			if (active) {
				props["background"] = "@color/accent-wash";
				props["hover"] = "@color/accent-wash";
				props["pressed"] = "@color/accent-soft";
			}

			if (progress != null) {
				props["progress"] = progress;
				props["progress-color"] = "@color/accent-wash";
			}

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
					icon(
						Ui.Props(
							("width", "@number/size-icon-tile"),
							("height", "@number/size-icon-tile"),
							("aspect", true),
							("align", "middle-center"),
							("color", foreground),
							("raycast", false)
						)
					),
					Ui.Text(
						label,
						Ui.Props(
							("style", CAPTION_STYLE),
							("color", foreground),
							("align", "middle-center")
						)
					)
				)
			);
		}

		private const string CIRCLE_SPRITE = "textures/circle_large.png";
		private const float PROFILE_AVATAR = 128f;
		private const float PROFILE_BORDER = 8f;

		public static UiNode PresenceBadge(Color color, float size = 16f, float border = 4f)
			=> Ui.Element(
				"column",
				Ui.Props(
					("src", CIRCLE_SPRITE),
					("slice", true),
					("ppu", "4"),
					("material", "@material/background"),
					("background", "white"),
					("width", size + border * 2f),
					("height", size + border * 2f),
					("padding", border),
					("align", "middle-center"),
					("raycast", false)
				),
				Ui.Element(
					"panel",
					Ui.Props(
						("src", CIRCLE_SPRITE),
						("slice", true),
						("ppu", "4"),
						("background", color),
						("width", size),
						("height", size),
						("raycast", false)
					),
					(IEnumerable<UiNode>)null
				)
			);

		public static UiNode Profile(
			object banner,
			object thumbnail,
			UiNode title,
			UiNode identifier,
			Color? presence = null,
			bool placeholder = false,
			float minRatio = 0.75f,
			float maxRatio = 2.5f
		) {
			var children = new List<UiNode>(5) {
				ProfileBanner(
					placeholder
						? null
						: banner,
					minRatio,
					maxRatio
				)
			};

			var avatar = ProfileAvatar(
				placeholder
					? null
					: thumbnail,
				placeholder
					? null
					: presence,
				placeholder
			);

			if (avatar != null) {
				avatar.Props["offset"] = new Vector2(0f, PROFILE_AVATAR / 3f);
				children.Add(
					Ui.Element(
						"panel",
						Ui.Props(
							("width", "fill"),
							("height", PROFILE_AVATAR / 3f),
							("raycast", false)
						),
						avatar
					)
				);
			}

			children.Add(
				Ui.Element(
					"panel",
					Ui.Props(
						("width", "fill"),
						("height", "@dimen/gap-lg"),
						("raycast", false)
					),
					(IEnumerable<UiNode>)null
				)
			);
			children.Add(
				Ui.Column(
					Ui.Props(
						("width", "fill"),
						("height", "auto"),
						("gap", "@dimen/gap-sm"),
						("padding", "16,0,16,0"),
						("align", "top-left")
					),
					title,
					identifier
				)
			);

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("gap", 0),
					("padding", 0),
					("align", "top-left")
				),
				children.ToArray()
			);
		}

		private static UiNode ProfileBanner(object source, float minRatio, float maxRatio) {
			var picture = Picture(
				source,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("raycast", false)
				)
			);

			if (picture == null)
				return Ui.Element(
					"panel",
					Ui.Props(
						("style", AVATAR_STYLE),
						("width", "fill"),
						("height", "@number/height-banner"),
						("raycast", false)
					),
					(IEnumerable<UiNode>)null
				);

			return Ui.Element(
				"aspect",
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("src", "@drawable/panel"),
					("slice", true),
					("ppu", "@number/ppu-lg"),
					("mask", true),
					("min-ratio", minRatio),
					("max-ratio", maxRatio),
					("raycast", false)
				),
				picture
			);
		}

		private static UiNode ProfileAvatar(object source, Color? presence, bool placeholder) {
			var picture = Picture(
				source,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("raycast", false)
				)
			);

			if (picture == null && !placeholder && !presence.HasValue)
				return null;

			var circleChildren = new List<UiNode>(1);

			if (picture != null)
				circleChildren.Add(picture);

			var children = new List<UiNode>(2) {
				Ui.Element(
					"column",
					Ui.Props(
						("src", CIRCLE_SPRITE),
						("slice", true),
						("ppu", 4),
						("material", "@material/background"),
						("background", "white"),
						("width", PROFILE_AVATAR),
						("height", PROFILE_AVATAR),
						("padding", PROFILE_BORDER),
						("raycast", false)
					),
					Ui.Element(
						"panel",
						Ui.Props(
							("src", CIRCLE_SPRITE),
							("slice", true),
							("ppu", 4),
							("background", "@color/control"),
							("width", "fill"),
							("height", "fill"),
							("mask", true),
							("raycast", false)
						),
						circleChildren
					)
				)
			};

			if (presence.HasValue)
				children.Add(
					Ui.Element(
						"column",
						Ui.Props(
							("width", "fill"),
							("height", "fill"),
							("padding", "@dimen/gap"),
							("align", "lower-right"),
							("raycast", false)
						),
						PresenceBadge(presence.Value, 24f, 4f)
					)
				);

			return Ui.Element(
				"panel",
				Ui.Props(
					("width", PROFILE_AVATAR),
					("height", PROFILE_AVATAR),
					("raycast", false)
				),
				children
			);
		}

		private static UiNode Picture(object source, UiProps props)
			=> source switch {
				Sprite sprite => Ui.Image(sprite, props),
				string path when !string.IsNullOrEmpty(path) => Ui.Image(path, props),
				_ => null
			};

		private const float EMBED_THUMBNAIL = 64f;
		private const float EMBED_BORDER = 5f;
		private const float EMBED_BADGE = 16f;
		private const float EMBED_BADGE_BORDER = 4f;
		private const float EMBED_TITLE_SIZE = 24f;
		private const string EMBED_BORDER_SPRITE = "@drawable/button";
		private const float EMBED_PPU = 4f;

		/// <summary>
		/// Avatar of the embed rows: a bordered plate around the picture with the presence badge in its
		/// lower-right corner. Split out so a list that places its own label next to it looks the same.
		/// </summary>
		public static UiNode Avatar(
			object source,
			Color? presence,
			float size = EMBED_THUMBNAIL,
			float border = EMBED_BORDER,
			float badge = EMBED_BADGE,
			float badgeBorder = EMBED_BADGE_BORDER
		) {
			var picture = Picture(
				source,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("raycast", false)
				)
			);

			var plate = new List<UiNode>(2);

			if (picture != null)
				plate.Add(
					Ui.Element(
						"column",
						Ui.Props(
							("src", EMBED_BORDER_SPRITE),
							("slice", true),
							("ppu", EMBED_PPU),
							("radius-match", true),
							("material", "@material/background"),
							("background", "white"),
							("width", "fill"),
							("height", "fill"),
							("padding", border),
							("raycast", false)
						),
						Ui.Element(
							"panel",
							Ui.Props(
								("style", THUMBNAIL_STYLE),
								("ppu", EMBED_PPU),
								("width", "fill"),
								("height", "fill"),
								("mask", true)
							),
							picture
						)
					)
				);

			if (presence.HasValue)
				plate.Add(
					Ui.Element(
						"column",
						Ui.Props(
							("width", "fill"),
							("height", "fill"),
							("padding", "@dimen/gap-sm"),
							("align", "lower-right"),
							("raycast", false)
						),
						PresenceBadge(presence.Value, badge, badgeBorder)
					)
				);

			return Ui.Element(
				"panel",
				Ui.Props(
					("width", size + border * 2f),
					("height", size + border * 2f),
					("raycast", false)
				),
				plate.ToArray()
			);
		}

		/// <summary>
		/// Embed row: the banner fills the whole plate, the label sits on the left and an optional
		/// bordered thumbnail (with an optional presence badge) sits on the right.
		/// </summary>
		public static UiNode EmbedRow(
			object banner,
			object thumbnail,
			string title,
			string subtitle,
			Action onPress,
			Color? presence = null
		) {
			var texts = new List<UiNode>(2) {
				Ui.Text(
					title,
					Ui.Props(
						("style", BODY_STYLE),
						("size", EMBED_TITLE_SIZE)
					)
				)
			};

			if (!string.IsNullOrEmpty(subtitle))
				texts.Add(Ui.Text(subtitle, Ui.Props(("style", CAPTION_STYLE))));

			var cells = new List<UiNode>(3) {
				Ui.Column(
					Ui.Props(
						("style", ITEM_LABEL_STYLE),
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
				cells.Add(Avatar(thumbnail, presence));

			UiNode row = Ui.Element(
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

			var cover = Picture(
				banner,
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("raycast", false)
				)
			);

			if (cover != null)
				row = Ui.Element(
					"panel",
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("clip", true),
						("raycast", false)
					),
					cover,
					row
				);

			return Ui.Button(
				Ui.Props(
					("onPress", onPress),
					("style", ITEM_STYLE),
					("width", "fill")
				),
				row
			);
		}

		public static UiNode Divider(string background = "@color/divider")
			=> Ui.Element("panel", Ui.Props(
				("width", "fill"),
				("height", "@dimen/line"),
				("background", background)
			),
			(IEnumerable<UiNode>)null
		);
	}
}
