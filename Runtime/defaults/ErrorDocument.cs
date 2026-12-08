using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;

namespace Nox.UI.Runtime {
	public sealed class ErrorDocument : UiDocument {
		internal ErrorDocument(IContext context) : base(context) { }

		public static string GetStaticKey()
			=> "error";

		internal static IDocument Create(IContext context)
			=> context?.Path == GetStaticKey()
				? new ErrorDocument(context).Build()
				: null;

		public override string Path
			=> GetStaticKey();

		public override UiNode Render(IContext context) {
			var message = context.Get<string>("message");

			return Ui.Column(
				Ui.Props(
					("gap", "@dimen/gap"),
					("width", "fill"),
					("height", "fill"),
					("align", "middle-center")
				),
				Ui.Text("@localizations/error.title", Ui.Props(("style", UiLayout.TITLE_STYLE))),
				message == null
					? null
					: Ui.Text(message, Ui.Props(("style", UiLayout.CAPTION_STYLE)))
			);
		}
	}
}
