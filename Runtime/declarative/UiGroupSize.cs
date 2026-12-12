using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiGroupSize : MonoBehaviour, ILayoutElement {
		public HorizontalOrVerticalLayoutGroup Group;

		public int layoutPriority
			=> 2;

		public float minWidth
			=> Width(Group ? Group.minWidth : -1f);

		public float preferredWidth
			=> Width(Group ? Group.preferredWidth : -1f);

		public float flexibleWidth
			=> -1f;

		public float maxWidth
			=> -1f;

		public float minHeight
			=> Height(Group ? Group.minHeight : -1f);

		public float preferredHeight
			=> Height(Group ? Group.preferredHeight : -1f);

		public float flexibleHeight
			=> -1f;

		public float maxHeight
			=> -1f;

		public void CalculateLayoutInputHorizontal() {
		}

		public void CalculateLayoutInputVertical() {
		}

		private float Width(float value)
			=> Constrained(true) ? -1f : value;

		private float Height(float value)
			=> Constrained(false) ? -1f : value;

		private bool Constrained(bool horizontal) {
			if (!TryGetComponent(out LayoutElement element))
				return false;

			return horizontal
				? element.flexibleWidth > 0f || element.minWidth >= 0f
				: element.flexibleHeight > 0f || element.minHeight >= 0f;
		}
	}
}
