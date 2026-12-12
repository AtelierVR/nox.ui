using System;
using UnityEngine;

namespace Nox.UI.Declarative {
	public abstract class UiComponent {
		internal UiInstance Instance;

		public UiProps Props
			=> Instance?.StyledProps;

		public UiApp App
			=> Instance?.App;

		public RectTransform Rect
			=> Instance?.Go ? (RectTransform)Instance.Go.transform : null;

		public abstract UiNode Render();

		public virtual void OnMount() {
		}

		public virtual void OnUnmount() {
		}

		protected (T value, Action<T> set) UseState<T>(T initial)
			=> UiHooks.UseState(initial);

		protected (TState state, Action<TValue> dispatch) UseReducer<TState, TValue>(Func<TState, TValue, TState> reducer, TState initial)
			=> UiHooks.UseReducer(reducer, initial);

		protected UiRef<T> UseRef<T>(T initial = default)
			=> UiHooks.UseRef(initial);

		protected void UseEffect(Action effect, params object[] deps)
			=> UiHooks.UseEffect(effect, deps);

		protected void UseEffect(Func<Action> effect, params object[] deps)
			=> UiHooks.UseEffect(effect, deps);

		protected T UseMemo<T>(Func<T> factory, params object[] deps)
			=> UiHooks.UseMemo(factory, deps);

		protected Action UseCallback(Action callback, params object[] deps)
			=> UiHooks.UseCallback(callback, deps);

		protected T UsePrevious<T>(T value)
			=> UiHooks.UsePrevious(value);

		protected T UseContext<T>(UiContext<T> context)
			=> UiHooks.UseContext(context);

		protected (Vector2 size, UiRef<RectTransform> target) UseSize()
			=> UiHooks.UseSize();

		protected (T asset, bool loading) UseAsset<T>(string path) where T : UnityEngine.Object
			=> UiHooks.UseAsset<T>(path);

		protected (T value, bool loading, Exception error) UseAsync<T>(Func<System.Threading.CancellationToken, Cysharp.Threading.Tasks.UniTask<T>> factory, params object[] deps)
			=> UiHooks.UseAsync(factory, deps);

		protected void ForceUpdate()
			=> UiScheduler.Invalidate(Instance ?? UiHooks.Current);
	}
}
