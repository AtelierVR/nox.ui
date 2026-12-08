using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Nox.UI {
	/// <summary>
	/// Told when a list was scrolled outside of its <see cref="ScrollRect"/>: the drag of
	/// <see cref="Nox.CCK.UI.ScrollDragFix"/> moves the content itself, so
	/// <c>ScrollRect.onValueChanged</c> never fires for it and the parts of the UI that follow the
	/// position (the fades of the viewport, a scroll observer) would stay where they were.
	/// </summary>
	public static class UiScrollEvents {
		/// <summary>Raised with the list that moved, once per movement.</summary>
		public static readonly UnityEvent<ScrollRect> Scrolled = new();

		public static void Raise(ScrollRect scroll) {
			if (scroll == null)
				return;

			Scrolled.Invoke(scroll);
		}
	}
}
