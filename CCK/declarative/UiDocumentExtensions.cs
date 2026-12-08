using System;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Hook-style helpers of a page: the slots live in its location (<see cref="IContext"/>), so two
	/// pages never share them and they reset when the location changes.
	/// </summary>
	public static class UiDocumentExtensions {
		/// <summary>
		/// A subtree (or any value) rebuilt only when one of <paramref name="deps"/> changes, like
		/// <c>useMemo</c>: the very same node is handed back while the deps are equal, and the
		/// reconciler skips the whole subtree. Slots are positional, so it must be called
		/// unconditionally at the same place of the render.
		/// </summary>
		public static T UseMemo<T>(this IDocument document, Func<T> factory, params object[] deps) where T : class {
			var memo = document?.Context?.Memo;

			if (memo == null)
				return factory();

			var value = memo.Use(factory, deps);

			if (value is UiNode node)
				node.Stable = true;

			return value;
		}

		/// <summary>
		/// A value that survives the rebuilds of the page, like <c>useState</c>: the setter stores the
		/// value and asks the document to rebuild. Slots are positional, so it must be called
		/// unconditionally at the same place of the render.
		/// </summary>
		public static (T value, Action<T> set) UseState<T>(this IDocument document, T initial) {
			var state = document?.Context?.State;

			if (state == null)
				return (initial, _ => { });

			var value = state.Use(initial, out var store);

			return (value, next => {
				store(next);
				document.Invalidate();
			});
		}

		/// <summary>
		/// A side effect that runs after the render, like <c>useEffect</c>: it runs once, then again when
		/// one of <paramref name="deps"/> changes. The cleanup it returns runs before the next run, when
		/// the page stops asking for the slot, and when the page is destroyed. Slots are positional, so
		/// it must be called unconditionally at the same place of the render.
		/// </summary>
		public static void UseEffect(this IDocument document, Func<Action> effect, params object[] deps)
			=> document?.Context?.Effects?.Use(effect, deps);
	}
}
