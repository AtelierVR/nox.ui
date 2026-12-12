using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using Nox.UI.Runtime;
using UnityEngine;
using UnityEngine.Events;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	internal enum UiHookKind {
		State,
		Ref,
		Effect,
		Memo,
		Reducer,
		Previous
	}

	internal sealed class UiHook {
		public UiHookKind Kind;
		public bool Initialized;
		public object State;
		public object Setter;
		public object[] Deps;
		public object[] NextDeps;
		public Func<Action> Effect;
		public bool Pending;
		public object Cleanup;
	}

	public static class UiHooks {
		private static readonly List<UiInstance> Stack = new();

		internal static UiInstance Current
			=> Stack.Count == 0 ? null : Stack[Stack.Count - 1];

		internal static void Push(UiInstance instance)
			=> Stack.Add(instance);

		internal static void Pop() {
			if (Stack.Count > 0)
				Stack.RemoveAt(Stack.Count - 1);
		}

		private static UiInstance Rendering
			=> Current ?? throw new InvalidOperationException("Hooks can only be used while a component renders.");

		private static UiHook NextHook(UiHookKind kind) {
			var instance = Rendering;
			var index = instance.HookCursor++;
			var hooks = instance.Hooks;

			while (hooks.Count <= index)
				hooks.Add(new UiHook { Kind = kind });

			return hooks[index];
		}

		internal static bool DepsChanged(UiHook hook, object[] deps) {
			if (deps == null)
				return true;

			if (!hook.Initialized) {
				hook.Initialized = true;
				return true;
			}

			var previous = hook.Deps;
			if (previous == null || previous.Length != deps.Length)
				return true;

			for (var i = 0; i < deps.Length; i++) {
				if (!Equals(previous[i], deps[i]))
					return true;
			}

			return false;
		}

		public static (T value, Action<T> set) UseState<T>(T initial) {
			var instance = Rendering;
			var hook = NextHook(UiHookKind.State);

			if (!hook.Initialized) {
				hook.State       = initial;
				hook.Initialized = true;
			}

			if (hook.Setter is Action<T> existing)
				return ((T)hook.State, existing);

			Action<T> setter = value => {
				if (EqualityComparer<T>.Default.Equals((T)hook.State, value))
					return;

				hook.State = value;
				UiScheduler.Invalidate(instance);
			};

			hook.Setter = setter;
			return ((T)hook.State, setter);
		}

		public static (TState state, Action<TValue> dispatch) UseReducer<TState, TValue>(Func<TState, TValue, TState> reducer, TState initial) {
			var instance = Rendering;
			var hook = NextHook(UiHookKind.Reducer);

			if (!hook.Initialized) {
				hook.State       = initial;
				hook.Initialized = true;
			}

			if (hook.Setter is Action<TValue> existing)
				return ((TState)hook.State, existing);

			Action<TValue> dispatch = value => {
				var next = reducer((TState)hook.State, value);
				if (EqualityComparer<TState>.Default.Equals((TState)hook.State, next))
					return;

				hook.State = next;
				UiScheduler.Invalidate(instance);
			};

			hook.Setter = dispatch;
			return ((TState)hook.State, dispatch);
		}

		public static UiRef<T> UseRef<T>(T initial = default) {
			var hook = NextHook(UiHookKind.Ref);

			if (!hook.Initialized) {
				hook.State       = new UiRef<T>(initial);
				hook.Initialized = true;
			}

			return (UiRef<T>)hook.State;
		}

		public static void UseEffect(Action effect, params object[] deps)
			=> UseEffect(
				() => {
					effect?.Invoke();
					return null;
				},
				deps
			);

		public static void UseEffect(Func<Action> effect, params object[] deps) {
			var hook = NextHook(UiHookKind.Effect);
			if (!DepsChanged(hook, deps))
				return;

			hook.Effect   = effect;
			hook.NextDeps = deps;
			hook.Pending  = true;
		}

		public static T UseMemo<T>(Func<T> factory, params object[] deps) {
			var hook = NextHook(UiHookKind.Memo);
			if (!DepsChanged(hook, deps) && hook.Initialized && hook.State != null)
				return (T)hook.State;

			hook.State       = factory();
			hook.Deps        = deps;
			hook.Initialized = true;
			return (T)hook.State;
		}

		public static Action UseCallback(Action callback, params object[] deps)
			=> UseMemo(() => callback, deps);

		public static T UsePrevious<T>(T value) {
			var hook = NextHook(UiHookKind.Previous);
			var previous = hook.Initialized ? (T)hook.State : default;

			hook.State       = value;
			hook.Initialized = true;
			return previous;
		}

		public static T UseContext<T>(UiContext<T> context) {
			if (context == null)
				return default;

			for (var instance = Current; instance != null; instance = instance.Parent) {
				if (ReferenceEquals(instance.ProviderContext, context))
					return (T)instance.ProviderValue;
			}

			return context.DefaultValue;
		}

		public static (Vector2 size, UiRef<RectTransform> target) UseSize() {
			var target = UseRef<RectTransform>();
			var (size, setSize) = UseState(Vector2.zero);

			UseEffect(
				() => {
					var rect = target.Current;
					if (!rect)
						return null;

					var observer = rect.GetOrAddComponent<UiRectObserver>();
					void OnResized(Vector2 value) => setSize(value);

					observer.Resized.AddListener(OnResized);
					OnResized(rect.rect.size);

					return () => {
						if (observer)
							observer.Resized.RemoveListener(OnResized);
					};
				},
				target
			);

			return (size, target);
		}

public static void ForceUpdate() {
			var instance = Current;
			if (instance != null)
				UiScheduler.Invalidate(instance);
		}

		public static (T asset, bool loading) UseAsset<T>(string path) where T : UnityEngine.Object {
			var (asset, setAsset)     = UseState<T>(null);
			var (loading, setLoading) = UseState(true);

			UseEffect(
				() => {
					if (string.IsNullOrEmpty(path)) {
						setLoading(false);
						return null;
					}

					var source = new CancellationTokenSource();
					LoadAssetAsync(path, setAsset, setLoading, source.Token).Forget();

					return () => {
						source.Cancel();
						source.Dispose();
					};
				},
				path
			);

			return (asset, loading);
		}

		public static (T value, bool loading, Exception error) UseAsync<T>(Func<CancellationToken, UniTask<T>> factory, params object[] deps) {
			var (value, setValue)     = UseState<T>(default(T));
			var (loading, setLoading) = UseState(true);
			var (error, setError)     = UseState<Exception>(null);

			UseEffect(
				() => {
					var source = new CancellationTokenSource();
					RunAsync(factory, setValue, setLoading, setError, source.Token).Forget();

					return () => {
						source.Cancel();
						source.Dispose();
					};
				},
				deps
			);

			return (value, loading, error);
		}

		private static async UniTaskVoid LoadAssetAsync<T>(string path, Action<T> set, Action<bool> setLoading, CancellationToken token) where T : UnityEngine.Object {
			try {
				var asset = await PageManager.GetAssetAsync<T>(path, token);
				if (token.IsCancellationRequested)
					return;

				set(asset);
			} catch (OperationCanceledException) {
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiHooks));
			} finally {
				if (!token.IsCancellationRequested)
					setLoading(false);
			}
		}

		private static async UniTaskVoid RunAsync<T>(Func<CancellationToken, UniTask<T>> factory, Action<T> set, Action<bool> setLoading, Action<Exception> setError, CancellationToken token) {
			try {
				var value = await factory(token);
				if (token.IsCancellationRequested)
					return;

				set(value);
				setError(null);
			} catch (OperationCanceledException) {
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiHooks));
				if (!token.IsCancellationRequested)
					setError(exception);
			} finally {
				if (!token.IsCancellationRequested)
					setLoading(false);
			}
		}

		internal static void Flush(UiInstance instance) {
			var hooks = instance.Hooks;
			if (hooks == null)
				return;

			for (var i = 0; i < hooks.Count; i++) {
				var hook = hooks[i];
				if (!hook.Pending)
					continue;

				hook.Pending = false;
				RunCleanup(hook);

				var effect = hook.Effect;
				hook.Effect   = null;
				hook.Deps     = hook.NextDeps;
				hook.NextDeps = null;

				if (effect == null)
					continue;

				try {
					hook.Cleanup = effect();
				} catch (Exception exception) {
					Logger.LogException(exception, tag: nameof(UiHooks));
				}
			}
		}

		internal static void Dispose(UiInstance instance) {
			var hooks = instance.Hooks;
			if (hooks == null)
				return;

			for (var i = 0; i < hooks.Count; i++) {
				RunCleanup(hooks[i]);
				hooks[i].Effect = null;
			}
		}

		private static void RunCleanup(UiHook hook) {
			if (!(hook.Cleanup is Action cleanup))
				return;

			hook.Cleanup = null;

			try {
				cleanup();
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiHooks));
			}
		}
	}

	public sealed class UiContext<T> {
		public readonly T DefaultValue;

		public UiContext(T defaultValue = default)
			=> DefaultValue = defaultValue;

		public UiNode Provider(T value, params UiNode[] children) {
			var props = new UiProps();
			props["context"] = this;
			props["value"]   = value;
			props["children"] = children ?? Array.Empty<UiNode>();
			return UiNode.ComponentNode(typeof(UiContextProvider<T>), props, null);
		}
	}

	public sealed class UiContextProvider<T> : UiComponent {
		public override UiNode Render() {
			var props = Props;

			Instance.ProviderContext = props?["context"];
			Instance.ProviderValue   = props != null && props.Has("value") ? props["value"] : default(T);

			return UiNode.FragmentNode(props?["children"] as IEnumerable<UiNode>);
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiRectObserver : MonoBehaviour {
		public readonly UnityEvent<Vector2> Resized = new();
		public Action<Vector2> Callback;

		private RectTransform _rect;
		private Vector2 _last = new(float.NaN, float.NaN);
		private bool _pending;

		private void Awake()
			=> _rect = transform as RectTransform;

		private void OnEnable()
			=> _pending = true;

		private void OnRectTransformDimensionsChange() {
			if (isActiveAndEnabled)
				_pending = true;
		}

		private void LateUpdate() {
			if (!_pending || !_rect)
				return;

			_pending = false;

			var size = _rect.rect.size;
			if (size == _last)
				return;

			_last = size;
			Resized.Invoke(size);
			Callback?.Invoke(size);
		}
	}
}
