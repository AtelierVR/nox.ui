using System;

namespace Nox.UI.Declarative.Layouts {
	public sealed class UiNavItem : UiComponent {
		public override UiNode Render() {
			var part    = Props?["part"] as IPartDocument;
			var context = Props?["context"] as IContext;
			var active  = part != null && part.Active;

			return Ui.Button(
				Ui.Props(
					("onPress", (Action)(() => part?.OnClick(context))),
					("onLongPress", (Action)(() => part?.OnLongPress(context))),
					("onDown", (Action)(() => part?.OnPointerDown(context))),
					("onUp", (Action)(() => part?.OnPointerUp(context))),
					("onEnter", (Action)(() => part?.OnPointerEnter(context))),
					("onExit", (Action)(() => part?.OnPointerExit(context))),
					("long-press", part?.LongPressDelay ?? 0.5f),
					("style", active ? UiLayout.PRIMARY_STYLE : UiLayout.GHOST_STYLE),
					("width", 82.53f),
					("height", 82.53f),
					("padding", 0),
					("raycast", true)
				),
				part?.Content
			);
		}
	}
}
