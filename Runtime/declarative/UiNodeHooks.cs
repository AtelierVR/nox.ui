using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Hooks called from a node instead of from a component: the node reaches the instance that shows it
	/// (see <see cref="UiNodeBinding"/>) and runs the hook of that instance, then gives the place back.
	/// <para/>
	/// A node is rebuilt by each render, and the hooks it asks for belong to the instance rendering it: they
	/// must therefore be requested on every render of that instance, in the same order, exactly like in a
	/// component. <see cref="INode.Document"/> gives the page the node belongs to.
	/// </summary>
	public static class UiNodeHooks {
		private static T With<T>(INode node, Func<T> hooks) {
			var instance = UiNodeBinding.Of(node) ?? throw new InvalidOperationException(
				"Hooks can only be used from a node that is currently shown."
			);

			UiHooks.Push(instance);

			try {
				return hooks();
			} finally {
				UiHooks.Pop();
			}
		}

		private static void With(INode node, Action hooks)
			=> With(node, () => { hooks(); return true; });

		public static (T value, Action<T> set) UseState<T>(this INode node, T initial)
			=> With(node, () => UiHooks.UseState(initial));

		public static (TState state, Action<TValue> dispatch) UseReducer<TState, TValue>(
			this INode node,
			Func<TState, TValue, TState> reducer,
			TState initial
		) => With(node, () => UiHooks.UseReducer(reducer, initial));

		public static UiRef<T> UseRef<T>(this INode node, T initial = default)
			=> With(node, () => UiHooks.UseRef(initial));

		public static void UseEffect(this INode node, Action effect, params object[] deps)
			=> With(node, () => UiHooks.UseEffect(effect, deps));

		public static void UseEffect(this INode node, Func<Action> effect, params object[] deps)
			=> With(node, () => UiHooks.UseEffect(effect, deps));

		public static T UseMemo<T>(this INode node, Func<T> factory, params object[] deps)
			=> With(node, () => UiHooks.UseMemo(factory, deps));

		public static Action UseCallback(this INode node, Action callback, params object[] deps)
			=> With(node, () => UiHooks.UseCallback(callback, deps));

		public static T UsePrevious<T>(this INode node, T value)
			=> With(node, () => UiHooks.UsePrevious(value));

		public static T UseContext<T>(this INode node, UiContext<T> context)
			=> With(node, () => UiHooks.UseContext(context));

		public static (Vector2 size, UiRef<RectTransform> target) UseSize(this INode node)
			=> With(node, () => UiHooks.UseSize());

		public static (T asset, bool loading) UseAsset<T>(this INode node, string path)
			where T : Object
			=> With(node, () => UiHooks.UseAsset<T>(path));

		public static (T value, bool loading, Exception error) UseAsync<T>(
			this INode node,
			Func<CancellationToken, UniTask<T>> factory,
			params object[] deps
		) => With(node, () => UiHooks.UseAsync(factory, deps));

		/// <summary>Renders the instance showing the node again.</summary>
		public static void ForceUpdate(this INode node) {
			var instance = UiNodeBinding.Of(node);

			if (instance != null)
				UiScheduler.Invalidate(instance);
		}
	}
}
