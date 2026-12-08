using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Declarative.Layouts {
	public sealed class UiVirtualList : UiComponent {
		private const int INITIAL_WINDOW = 12;
		private const float MARGIN = 480f;

		public override UiNode Render() {
			var (scroll, setScroll) = UseState(Vector2.zero);

			var items  = Props?["items"] as Array;
			var build  = Props?["item"] as Func<object, int, UiNode>;
			var height = Props?["height"] is float h && h > 0f ? h : 96f;
			var gap    = Props?["gap"] is float g && g >= 0f ? g : 16f;

			if (items == null || items.Length == 0 || build == null)
				return Empty(gap);

			var step  = height + gap;
			var count = items.Length;
			int first;
			int last;

			if (scroll.y > 0f) {
				first = Mathf.FloorToInt((scroll.x - MARGIN) / step);
				last  = Mathf.CeilToInt((scroll.x + scroll.y + MARGIN) / step);
			} else {
				first = 0;
				last  = INITIAL_WINDOW - 1;
			}

			first = Mathf.Clamp(first, 0, count - 1);
			last  = Mathf.Clamp(last, first, count - 1);

			var nodes = new List<UiNode>(last - first + 3);

			if (first > 0)
				nodes.Add(Spacer(first * step));

			for (var i = first; i <= last; i++) {
				nodes.Add(
					Ui.Element(
						"column",
						Ui.Props(
							("key", "row" + i),
							("width", "fill"),
							("height", "auto"),
							("gap", 0),
							("padding", new UiEdge(0f, 0f, 0f, gap))
						),
						build(items.GetValue(i), i)
					)
				);
			}

			if (last < count - 1)
				nodes.Add(Spacer((count - 1 - last) * step));

			var root = Ui.Props(
				("width", "fill"),
				("height", "auto"),
				("gap", 0),
				(
					"observe",
					new Action<float, float>(
						(offset, viewport) => {
							if (Mathf.Approximately(offset, scroll.x) && Mathf.Approximately(viewport, scroll.y))
								return;

							setScroll(new Vector2(offset, viewport));
						}
					)
				)
			);

			return Ui.Element("column", root, nodes);
		}

		private static UiNode Empty(float gap)
			=> Ui.Element(
				"column",
				Ui.Props(("gap", gap), ("width", "fill"), ("height", "auto")),
				Array.Empty<UiNode>()
			);

		private static UiNode Spacer(float height)
			=> Ui.Element(
				"panel",
				Ui.Props(("width", "fill"), ("height", Mathf.Max(0f, height))),
				(IEnumerable<UiNode>)null
			);
	}
}
