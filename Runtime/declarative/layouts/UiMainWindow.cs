using System;
using System.Collections.Generic;
using Nox.CCK.Utils;
using UnityEngine.Events;

namespace Nox.UI.Declarative.Layouts {
	public sealed class UiMainWindow : UiComponent {
		public override UiNode Render() {
			var document = Props?["document"] as UiNode;
			var parts    = Props?["parts"] as IPart[] ?? Array.Empty<IPart>();
			var context  = Props?["context"] as IContext;
			var navigate = Props?["navigate"] as Action<string>;
			var back     = Props?["back"] as Action;
			var next     = Props?["next"] as Action;
			var refresh  = Props?["refresh"] as Action;
			var exit     = Props?["close"] as Action;

			UseEffect(
				() => {
					UnityAction<string[], object, object> changed = OnSettingChanged;
					UnityAction reloaded = ForceUpdate;

					Config.OnChanged.AddListener(changed);
					Config.OnReloaded.AddListener(reloaded);

					return () => {
						Config.OnChanged.RemoveListener(changed);
						Config.OnReloaded.RemoveListener(reloaded);
					};
				},
				Array.Empty<object>()
			);

			var items = new List<UiNode>();

			foreach (var item in Items(parts, MenuPart.Main)) {
				if (item is not IPartDocument part || part.Content == null)
					continue;

				items.Add(
					Ui.Component<UiNavItem>(
						Ui.Props(
							("part", part),
							("context", context)
						)
					)
				);
			}

			return UiWindow.Frame(
				UiWindow.Bar(
					UiWindow.Pill(
						Join(
							new List<UiNode> {
								UiLayout.IconAction("icons/left.png", back),
								UiLayout.IconAction("icons/right.png", next),
								UiLayout.IconAction("icons/refresh.png", refresh)
							},
							Nodes(parts, MenuPart.Top)
						)
					),
					UiWindow.Pill(
						UiLayout.IconAction("icons/notifications.png", () => navigate?.Invoke("notifications")),
						UiWindow.Clock(),
						UiLayout.IconAction("icons/power.png", exit)
					),
					UiWindow.Group(
						Join(
							new List<UiNode> {
								UiWindow.Fps()
							},
							Nodes(parts, MenuPart.Status)
						)
					),
					177.59f
				),
				UiWindow.Document(document),
				UiWindow.Bar(
					UiWindow.BareOrbiter(Nodes(parts, MenuPart.Actions)),
					UiWindow.Orbiter(items.ToArray()),
					null,
					311.59f
				)
			);
		}

		private void OnSettingChanged(string[] path, object value, object previous) {
			if (path == null
				|| path.Length != FpsCounter.EnabledKey.Length
				|| path[^1] != FpsCounter.EnabledKey[^1])
				return;

			ForceUpdate();
		}

		private static IDocument[] Items(IPart[] parts, string key) {
			foreach (var part in parts)
				if (part != null && part.Key == key)
					return part.Items;

			return Array.Empty<IDocument>();
		}

		/// <summary>Content of the part: every item renders its own tree.</summary>
		private static UiNode[] Nodes(IPart[] parts, string key) {
			var items = Items(parts, key);

			if (items.Length == 0)
				return Array.Empty<UiNode>();

			var nodes = new List<UiNode>(items.Length);

			foreach (var item in items)
				if (item?.Root is UiNode node)
					nodes.Add(node);

			return nodes.ToArray();
		}

		private static UiNode[] Join(List<UiNode> nodes, UiNode[] extra) {
			nodes.AddRange(extra);
			return nodes.ToArray();
		}
	}
}
