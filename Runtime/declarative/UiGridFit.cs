using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiGridFit : MonoBehaviour {
		public float Ratio = 1f;
		public float MinCell = 150f;
		public float MaxCell;

		/// <summary>Keeps an even number of columns, so the cells come in pairs.</summary>
		public bool Even;

		private float _width = -1f;

		private void OnEnable() {
			_width = -1f;
			Refresh();
		}

		private void OnDisable()
			=> _width = -1f;

		private void OnValidate()
			=> _width = -1f;

		private void OnRectTransformDimensionsChange()
			=> Refresh();

		private void Tick() {
			var rect = transform as RectTransform;

			if (!rect)
				return;

			var width = rect.rect.width;

			if (width <= 0f || Mathf.Approximately(width, _width))
				return;

			Refresh();
		}

		public void Refresh() {
			if (!enabled)
				return;

			if (!TryGetComponent(out GridLayoutGroup grid))
				return;

			var rect = transform as RectTransform;

			if (!rect)
				return;

			var width = rect.rect.width;

			if (width <= 0f)
				return;

			_width = width;

			var padding   = grid.padding;
			var spacing   = grid.spacing.x;
			var available = width - padding.left - padding.right;
			var minimum   = Mathf.Max(1f, MinCell);
			var target    = MaxCell > 0f ? Mathf.Max(MaxCell, minimum) : minimum;
			var columns   = Mathf.Max(1, Mathf.FloorToInt((available + spacing) / (target + spacing)));

			if (Even && columns > 2 && columns % 2 == 1)
				columns--;

			var cellWidth = (available - spacing * (columns - 1)) / columns;

			if (MaxCell > 0f)
				cellWidth = Mathf.Min(cellWidth, target);

			var size = new Vector2(cellWidth, cellWidth / Mathf.Max(0.0001f, Ratio));

			if (Mathf.Approximately(grid.cellSize.x, size.x) && Mathf.Approximately(grid.cellSize.y, size.y))
				return;

			grid.cellSize = size;
		}
	}
}
