using System;
using Nox.UI.Declarative;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.UI.Widgets {
	/// <summary>
	/// Declarative widget: the tile a menu shows in its widget group. A widget is not a page, its root is
	/// rendered inside the widget host and re-rendered when the tree asks for it (<see cref="UiNode.IsDirty"/>).
	/// </summary>
	public interface IWidgetDocument : IDocument {
		/// <summary>Size of the tile, in grid cells.</summary>
		Vector2Int Size { get; }

		/// <summary>Sort key of the tile: a higher value is shown first.</summary>
		int Priority { get; }
	}

	/// <summary>
	/// Generator of a widget of the menus. Registered in the document registry, it is not a page: it is never
	/// resolved by path, it only fills the widget group of a menu.
	/// </summary>
	public interface IWidgetGenerator : IDocumentGenerator {
		bool TryConsume(IContext context, out IWidgetDocument widget);

		bool IDocumentGenerator.TryConsume(IContext context, out IDocument document) {
			var consumed = TryConsume(context, out var widget);

			document = widget;
			return consumed;
		}
	}

	/// <summary>Generator of a widget built from the location of the menu.</summary>
	public sealed class WidgetGenerator : IWidgetGenerator {
		private readonly Func<IContext, IWidgetDocument> _create;

		public WidgetGenerator(Func<IContext, IWidgetDocument> create)
			=> _create = create;

		public UnityEvent Changed { get; } = new();

		public bool TryConsume(IContext context, out IWidgetDocument widget) {
			widget = _create?.Invoke(context);
			return widget != null;
		}
	}
}
