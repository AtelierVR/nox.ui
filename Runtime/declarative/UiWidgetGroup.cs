using System.Collections.Generic;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiWidgetGroup : MonoBehaviour {
		public int Columns = 9;
		public int Rows;
		public float Spacing = 8f;

		private Vector2 _size = new Vector2(-1f, -1f);
		private int _signature;

		private void OnEnable()
			=> Refresh();

		private void OnRectTransformDimensionsChange()
			=> Refresh();

		private void OnTransformChildrenChanged()
			=> Refresh();

		private void Refresh() {
			var rect = (RectTransform)transform;
			var size = rect.rect.size;

			if (Mathf.Approximately(size.x, _size.x) && Mathf.Approximately(size.y, _size.y)
				&& Signature(rect) == _signature)
				return;

			Relayout();
		}

		private static int Signature(RectTransform rect) {
			var hash = rect.childCount * 397;

			for (var i = 0; i < rect.childCount; i++) {
				var child = rect.GetChild(i);
				hash = hash * 31 + child.gameObject.GetId();
				hash = hash * 31 + (child.gameObject.activeSelf ? 1 : 0);

				if (child.TryGetComponent(out WidgetGridItem grid))
					hash = hash * 31 + grid.size.x * 17 + grid.size.y * 131 + (int)grid.index * 7;
				else if (child.TryGetComponent(out UiWidgetItem item))
					hash = hash * 31 + item.SpanX * 17 + item.SpanY * 131;
			}

			return hash;
		}

		public void Relayout() {
			var rect = (RectTransform)transform;
			var size = rect.rect.size;

			if (Columns <= 0 || size.x <= 0f)
				return;

			var cells = new List<(RectTransform Child, int SpanX, int SpanY, uint Order)>(rect.childCount);

			for (var i = 0; i < rect.childCount; i++) {
				if (!(rect.GetChild(i) is RectTransform child) || !child.gameObject.activeSelf)
					continue;

				if (child.TryGetComponent(out WidgetGridItem grid)) {
					cells.Add((child, grid.size.x, grid.size.y, grid.index));
					continue;
				}

				var item = child.TryGetComponent(out UiWidgetItem foundItem)
					? foundItem
					: null;

				cells.Add((child, item ? item.SpanX : 1, item ? item.SpanY : 1, (uint)i));
			}

			cells.Sort((a, b) => a.Order.CompareTo(b.Order));

			var rows  = Rows > 0 ? Rows : SumHeight(cells);
			var used  = new bool[Columns, rows];
			var depth = 0;
			var cellWidth  = CellWidth(size.x, Columns);
			var cellHeight = Rows > 0 ? CellHeight(size.y, Rows) : cellWidth;

			foreach (var (child, rawSpanX, rawSpanY, _) in cells) {
				var spanX = Mathf.Clamp(rawSpanX, 1, Columns);
				var spanY = Mathf.Max(1, rawSpanY);

				var position = FindSlot(used, Columns, rows, spanX, spanY);

				Mark(used, position, spanX, spanY);

				depth = Mathf.Max(depth, position.y + spanY);

				var width  = spanX * cellWidth + (spanX - 1) * Spacing;
				var height = spanY * cellHeight + (spanY - 1) * Spacing;

				child.anchorMin        = new Vector2(0f, 1f);
				child.anchorMax        = new Vector2(0f, 1f);
				child.pivot            = new Vector2(0f, 1f);
				child.sizeDelta        = new Vector2(width, height);
				child.anchoredPosition = new Vector2(
					position.x * (cellWidth + Spacing),
					-position.y * (cellHeight + Spacing)
				);

				var element = child.TryGetComponent(out LayoutElement foundElement)
					? foundElement
					: child.gameObject.AddComponent<LayoutElement>();
				element.ignoreLayout = true;

				if (child.TryGetComponent(out ContentSizeFitter fitter) && fitter.enabled)
					fitter.enabled = false;
			}

			_size      = size;
			_signature = Signature(rect);

			if (Rows > 0)
				return;

			var filled = cells.Count == 0
				? 0f
				: depth * cellWidth + (depth - 1) * Spacing;

			var layout = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
			layout.preferredHeight = filled;
			layout.minHeight       = filled;

			if (rect.parent is RectTransform parent)
				LayoutRebuilder.MarkLayoutForRebuild(parent);
		}

		private float CellWidth(float width, int columns)
			=> (width - Spacing * (columns - 1)) / columns;

		private float CellHeight(float height, int rows)
			=> (height - Spacing * (rows - 1)) / rows;

		private static int SumHeight(List<(RectTransform Child, int SpanX, int SpanY, uint Order)> cells) {
			var total = 0;

			foreach (var cell in cells)
				total += Mathf.Max(1, cell.SpanY);

			return Mathf.Max(1, total);
		}

		private static void Mark(bool[,] used, Vector2Int position, int spanX, int spanY) {
			for (var x = position.x; x < position.x + spanX; x++)
				for (var y = position.y; y < position.y + spanY; y++)
					if (x >= 0 && x < used.GetLength(0) && y >= 0 && y < used.GetLength(1))
						used[x, y] = true;
		}

		private static Vector2Int FindSlot(bool[,] used, int columns, int rows, int spanX, int spanY) {
			for (var y = 0; y < rows; y++)
				for (var x = 0; x <= columns - spanX; x++) {
					var free = true;

					for (var xx = x; xx < x + spanX && free; xx++)
						for (var yy = y; yy < y + spanY && free; yy++)
							free = !used[xx, yy];

					if (free)
						return new Vector2Int(x, y);
				}

			return new Vector2Int(columns, rows);
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiWidgetItem : MonoBehaviour {
		public int SpanX = 1;
		public int SpanY = 1;

		public void SetSpan(int x, int y) {
			SpanX = Mathf.Max(1, x);
			SpanY = Mathf.Max(1, y);
		}
	}
}
