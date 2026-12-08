using System;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using TMPro;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// Page of the on-screen keyboard: it reads the layout, the mode, the title and the input field
	/// from its location, and closes its menu when the user dismisses it.
	/// </summary>
	public sealed class KeyboardDocument : UiDocument {
		public const string DOCUMENT_KEY = "keyboard";

		internal KeyboardDocument(IContext context) : base(context) { }

		internal static IDocument Create(IContext context)
			=> context?.Path == DOCUMENT_KEY
				? new KeyboardDocument(context).Build()
				: null;

		public override string Path
			=> DOCUMENT_KEY;

		public override string Title
			=> "Keyboard";

		public override UiNode Render(IContext context) {
			var mode = context.Get<object>("mode") switch {
				KeyboardInputMode value => value,
				string text when Enum.TryParse<KeyboardInputMode>(text, true, out var parsed) => parsed,
				_ => KeyboardInputMode.Text
			};
			var layout = context.Get<KeyboardLayout>("layout") ?? KeyboardLayouts.For(mode);
			var title = context.Get<string>("title") ?? Title;
			var field = context.Get<TMP_InputField>("field");

			var props = Ui.Props(
				("layout", layout),
				("layouts", KeyboardLayouts.All),
				("mode", mode),
				("onClose", (Action)(() => context.Tab.Menu.Close()))
			);

			if (field)
				props["field"] = field;

			return UiLayout.Menu(
				title,
				null,
				1f,
				Ui.Element(
					"column",
					Ui.Props(
						("width", "fill"),
						("height", "auto"),
						("padding", "@dimen/gap-lg"),
						("gap", "@dimen/gap-lg")
					),
					Ui.Component<UiKeyboard>(props)
				)
			);
		}
	}
}
