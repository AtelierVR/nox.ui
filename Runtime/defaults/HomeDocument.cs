using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;

namespace Nox.UI.Runtime {
	public sealed class HomeDocument : UiDocument {
		internal HomeDocument(IContext context) : base(context) { }

		public static string GetStaticKey()
			=> "home";

		internal static IDocument Create(IContext context)
			=> context != null
				? new HomeDocument(context).Build()
				: null;

		public override string Path
			=> GetStaticKey();

		public override UiNode Render(IContext context)
			=> Ui.Component<HomeLayout>();
	}
}
