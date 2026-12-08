using System.Collections.Generic;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Links a node to the instance that shows it, so a node can reach the hooks of its own render.
	/// Filled by the reconciler, dropped when the instance goes away.
	/// </summary>
	internal static class UiNodeBinding {
		private static readonly Dictionary<INode, UiInstance> _bound = new();

		public static void Bind(INode node, UiInstance instance) {
			if (node == null || instance == null)
				return;

			_bound[node] = instance;
		}

		public static void Unbind(INode node) {
			if (node == null)
				return;

			_bound.Remove(node);
		}

		public static UiInstance Of(INode node)
			=> node != null && _bound.TryGetValue(node, out var instance)
				? instance
				: null;
	}
}
