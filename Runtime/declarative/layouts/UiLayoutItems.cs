using System;
using UnityEngine;

namespace Nox.UI.Declarative.Layouts {
	public static class UiLayoutItems {
		public static UiNode ItemRow(string icon, string title, string subtitle, Action onPress)
			=> ItemRow(null, icon, title, subtitle, null, onPress);

		public static UiNode ItemRow(Sprite icon, string title, string subtitle, Action onPress)
			=> Ui.Component<UiEmbedItem>(
				Ui.Props(
					("thumbnail", icon),
					("title", title),
					("subtitle", subtitle),
					("onPress", onPress)
				)
			);

		public static UiNode ItemRow(string banner, string thumbnail, string title, string subtitle, object presence, Action onPress)
			=> Ui.Component<UiEmbedItem>(
				Ui.Props(
					("banner", banner),
					("thumbnail", thumbnail),
					("title", title),
					("subtitle", subtitle),
					("presence", presence),
					("onPress", onPress)
				)
			);
	}
}
