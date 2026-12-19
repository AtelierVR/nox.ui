using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.UI {
	public interface IUiView {
		RectTransform Content { get; }

		void Render(INode node);

		void Unmount();
	}
}
