using UnityEngine;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Keeps an overlay (the border of an element) after every other child of its parent: the layers of an
	/// element are added over time (gradients, fills, hover), after the overlay itself.
	/// <para/>
	/// It follows the children of its parent instead of looking at them every frame.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiTopLayer : MonoBehaviour {
		private RectTransform _parent;

		private void OnEnable() {
			_parent = transform.parent as RectTransform;

			UiRectWatcher.Watch(_parent, Raise);
			Raise();
		}

		private void OnDisable() {
			UiRectWatcher.Unwatch(_parent, Raise);
			_parent = null;
		}

		private void Raise() {
			var parent = transform.parent;

			if (!parent || transform.GetSiblingIndex() == parent.childCount - 1)
				return;

			transform.SetAsLastSibling();
		}
	}
}
