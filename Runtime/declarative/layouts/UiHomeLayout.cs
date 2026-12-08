using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.Social.Clients;

namespace Nox.UI.Declarative.Layouts {
	public sealed class HomeLayout : UiComponent {
		private const float SideWidth = 420f;

		public override UiNode Render() {
			var (feed, loading, _) = UseAsync(Load, "friends");

			// The header says whether a session is open: it has to follow a login or a logout, which the friend
			// feed itself does not report (it is a snapshot).
			UseEffect(
				() => {
					Action handler = ForceUpdate;
					Friends.Watch(handler);

					return () => Friends.Unwatch(handler);
				},
				Array.Empty<object>()
			);

			var (group, setGroup) = UseState(Friends.All);
			var selected = Friends.HasGroup(feed, group)
				? group
				: Friends.All;
			var entries = Friends.Select(feed, selected);

			return Ui.Element(
				"row",
				Ui.Props(
					("gap", 32f),
					("width", "fill"),
					("height", "fill")
				),
				new List<UiNode> {
					UiLayout.SideMenu(
						"@localizations/notifications.title",
						"icons/notifications.png",
						SideWidth,
						UiLayout.Body(
							Ui.Text("@localizations/layout.home.placeholder", Ui.Props(("style", UiLayout.CAPTION_STYLE)))
						)
					),
					UiLayout.Menu(
						"@localizations/layout.home.dashboard",
						"icons/dashboard.png",
						1f,
						UiLayout.Body(Widgets())
					),
					UiLayout.SideMenu(
						"@localizations/friends.title",
						"icons/friend.png",
						SideWidth,
						FriendsActions(
							feed,
							selected,
							setGroup,
							loading || feed == null,
							Tab
						),
						Friends.IsConnected
							? UiLayout.Body(
								UiFriendsRoster.List(
									entries,
									loading || feed == null,
									entry => Friends.Open(entry, Tab)
								)
							)
							: SignedOut()
					)
				}
			);
		}

		private ITab Tab
			=> Props != null && Props.Has("tab")
				? Props["tab"] as ITab
				: App?.Document?.Context?.Tab;

		/// <summary>
		/// The column of a player who has no session: the same block as an instance without players, with the
		/// way in under it.
		/// </summary>
		private UiNode SignedOut()
			=> Ui.Column(
				Ui.Props(
					("style", UiLayout.STATE_STYLE),
					("align", "middle-center")
				),
				Ui.Image("icons/friend.png",
					Ui.Props(
						("style", UiLayout.STATE_ICON_STYLE)
				)),
				Ui.Text(
					"@localizations/friends.disconnected",
					Ui.Props(
						("style", UiLayout.STATE_LABEL_STYLE),
						("valign", "middle"),
						("align", "middle-center")
				)),
				Ui.Button(
					"@localizations/friends.login",
					new Action(() => Friends.Login(Tab)),
					Ui.Props(
						("style", UiLayout.GHOST_STYLE),
						("width", "auto"),
						("height", "@number/height-tab"),
						("ppu", "@number/ppu-sm")
					)
				)
			);

		private static UniTask<FriendsFeed> Load(CancellationToken token)
			=> Friends.Load(token);

		private static UiNode[] FriendsActions(FriendsFeed feed, string selected, Action<string> setGroup, bool loading, ITab tab) {
			// No session: no group to switch to, the body says how to get one.
			if (!Friends.IsConnected)
				return new[] {
					UiLayout.HeaderIconAction("icons/settings.png", null)
				};

			var keys = new List<string> { Friends.All };

			foreach (var group in feed?.Groups ?? Array.Empty<FavoriteGroup>())
				if (!keys.Contains(group.Key))
					keys.Add(group.Key);

			var index = Math.Max(0, keys.IndexOf(selected));
			var label = loading
				? LOADING_LABEL
				: selected == Friends.All
					? "@localizations/friends.filter.all"
					: GroupLabel(feed, selected);

			return new[] {
				UiLayout.HeaderButton(
					label,
					loading || keys.Count < 2
						? null
						: new Action(() => setGroup(keys[(index + 1) % keys.Count]))
				),
				UiLayout.HeaderIconAction("icons/settings.png", null)
			};
		}

		private const string LOADING_LABEL = "@localizations/friends.loading";

		private static string GroupLabel(FriendsFeed feed, string key) {
			foreach (var group in feed?.Groups ?? Array.Empty<FavoriteGroup>())
				if (group.Key == key)
					return string.IsNullOrEmpty(group.Label)
						? GroupFallback(key)
						: group.Label;

			return "@localizations/friends.filter.all";
		}

		private const string FAVORITE_INDEX_KEY = "@localizations/friends.group.favorite_index";

		private static string GroupFallback(string key) {
			var index = FavoriteIndex(key);

			return index < 0
				? $"@localizations/friends.group({key})"
				: $"{FAVORITE_INDEX_KEY}({index})";
		}

		private static int FavoriteIndex(string key) {
			if (string.IsNullOrEmpty(key) || key.IndexOf(".favorites.", StringComparison.OrdinalIgnoreCase) < 0)
				return -1;

			var last = key.LastIndexOf('.');

			if (last < 0 || last == key.Length - 1)
				return -1;

			return int.TryParse(key.Substring(last + 1), out var index) ? index : -1;
		}

		private static UiNode Widgets()
			=> Ui.Element(
				"column",
				Ui.Props(
					("style", UiLayout.BOX_STYLE),
					("width", "fill"),
					("height", "auto"),
					("align", "top-left")
				),
				Ui.Text(
					"@localizations/widgets.title",
					Ui.Props(
						("style", UiLayout.CAPTION_STYLE),
						("color", "@color/text-strong")
				)),
				Ui.Element(
					"widget-group",
					Ui.Props(
						("columns", 9),
						("rows", 0),
						("gap", 8f),
						("menu", "{menu}"),
						("width", "fill"),
						("height", "auto")
					)
				)
			);
	}
}
