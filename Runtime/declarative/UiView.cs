using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.UI.Runtime {
	internal sealed class UiView : IUiView {
		private readonly UiApp _app;

		public UiView(UiApp app) {
			_app = app;
		}

		public RectTransform Content
			=> _app?.Content;

		public void Render(INode node) {
			if (_app == null || node is not UiNode tree)
				return;

			_app.Render(tree);
		}

		public void Unmount() {
			if (_app == null)
				return;

			_app.Unmount();
		}
	}
}
