using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;

namespace Nox.UI.Runtime {
	/// <summary>
	/// Entry of the main bar that opens the home page: a part is not a page, so it only renders the icon
	/// the bar shows, the page itself is <see cref="HomeDocument"/>.
	/// </summary>
	internal static class HomePart {
		internal static IDocument Create(IContext context)
			=> context != null
				? new Bar(context).Build()
				: null;

		internal static int Compare(IDocument document)
			=> 0;

		internal static bool Compatible(IPart part)
			=> part.Key == MenuPart.Main;

		private sealed class Bar : UiPartDocument {
			public Bar(IContext context) : base(context) { }

			public override string Path
				=> HomeDocument.GetStaticKey();

			public override bool Active
				=> Context?.Tab?.Document?.Path == HomeDocument.GetStaticKey();

			public override void OnClick(IContext context)
				=> context?.Tab?.Navigate(HomeDocument.GetStaticKey());

			public override UiNode Render(IContext context)
				=> UiLayout.NavIcon("icons/home.png");
		}
	}
}
