using System;
using Nox.Social.Clients;

namespace Nox.UI.Declarative.Layouts {
	public static class UiFriendsRoster {
		public const float ITEM_HEIGHT = 96f;

		public static UiNode List(FriendEntry[] entries, bool loading, Action<FriendEntry> onPress) {
			if (loading)
				return Ui.Column(Ui.Props(
					("width", "fill"),
					("height", "auto")
				));

			if (entries == null || entries.Length == 0)
				return Ui.Column(
					Ui.Props(
						("gap", 16f),
						("width", "fill"),
						("height", "auto")
					),
					Ui.Text(
						"@localizations/friends.empty",
						Ui.Props(("style", UiLayout.CAPTION_STYLE))
					)
				);

			return Ui.Component<UiVirtualList>(
				Ui.Props(
					("items", entries ?? Array.Empty<FriendEntry>()),
					("height", ITEM_HEIGHT),
					("gap", 16f),
					("item", new Func<object, int, UiNode>((item, index) => Row((FriendEntry)item, onPress)))
				)
			);
		}

		public static UiNode Row(FriendEntry entry, Action<FriendEntry> onPress) {
			var captured = entry;

			return UiLayoutItems.ItemRow(
				entry.Banner,
				entry.Thumbnail,
				entry.Name,
				entry.Presence,
				entry.Color,
				onPress == null
					? null
					: new Action(() => onPress(captured))
			);
		}
	}
}
