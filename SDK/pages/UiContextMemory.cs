using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	/// <summary>Comparison of the dependency arrays the slots are keyed on.</summary>
	internal static class UiSlotHelper {
		public static bool SameDeps(object[] a, object[] b) {
			if (ReferenceEquals(a, b))
				return true;

			if (a == null || b == null || a.Length != b.Length)
				return false;

			for (var index = 0; index < a.Length; index++)
				if (!Equals(a[index], b[index]))
					return false;

			return true;
		}
	}

	/// <summary>
	/// Memo slots of a location, handed out in call order like the hooks of a component
	/// (<c>useMemo</c>): a value is kept until one of its deps changes. Slots are positional, so a
	/// page must ask for them unconditionally, at the same place of its render.
	/// </summary>
	public sealed class UiMemo {
		private sealed class Slot {
			public object[] Deps;
			public object   Value;
			public bool     Initialized;
		}

		private readonly List<Slot> _slots = new();

		private int _cursor;

		/// <summary>Starts a render pass: the slots are handed out from the first one again.</summary>
		public void Begin()
			=> _cursor = 0;

		/// <summary>Drops the slots the pass did not ask for (a section the page stopped showing).</summary>
		public void End() {
			if (_slots.Count > _cursor)
				_slots.RemoveRange(_cursor, _slots.Count - _cursor);
		}

		public T Use<T>(Func<T> factory, params object[] deps) where T : class {
			var index = _cursor++;

			while (_slots.Count <= index)
				_slots.Add(new Slot());

			var slot = _slots[index];

			if (!slot.Initialized || !UiSlotHelper.SameDeps(slot.Deps, deps)) {
				slot.Value       = factory();
				slot.Deps        = deps;
				slot.Initialized = true;
			}

			return slot.Value as T;
		}

		public void Clear() {
			_slots.Clear();
			_cursor = 0;
		}
	}

	/// <summary>
	/// State slots of a location, handed out in call order like the hooks of a component
	/// (<c>useState</c>): the value survives the rebuilds of the page and resets when the location
	/// changes.
	/// </summary>
	public sealed class UiState {
		private sealed class Slot {
			public object Value;
			public bool   Initialized;
		}

		private readonly List<Slot> _slots = new();

		private int _cursor;

		public void Begin()
			=> _cursor = 0;

		public void End() {
			if (_slots.Count > _cursor)
				_slots.RemoveRange(_cursor, _slots.Count - _cursor);
		}

		public T Use<T>(T initial, out Action<T> set) {
			var index = _cursor++;

			while (_slots.Count <= index)
				_slots.Add(new Slot());

			var slot = _slots[index];

			if (!slot.Initialized) {
				slot.Value       = initial;
				slot.Initialized = true;
			}

			set = next => slot.Value = next;
			return (T)slot.Value;
		}

		public void Clear() {
			_slots.Clear();
			_cursor = 0;
		}
	}

	/// <summary>
	/// Effect slots of a location, handed out in call order like the hooks of a component
	/// (<c>useEffect</c>): the effect runs after the render, its cleanup runs when the deps change,
	/// when the page stops asking for the slot, or when the page is destroyed.
	/// </summary>
	public sealed class UiEffect {
		private sealed class Slot {
			public object[]    Deps;
			public Func<Action> Run;
			public Action      Cleanup;
			public bool        Pending;
			public bool        Initialized;
		}

		private readonly List<Slot> _slots = new();

		private int _cursor;

		public void Begin()
			=> _cursor = 0;

		public void Use(Func<Action> effect, params object[] deps) {
			var index = _cursor++;

			while (_slots.Count <= index)
				_slots.Add(new Slot());

			var slot = _slots[index];

			if (slot.Initialized && UiSlotHelper.SameDeps(slot.Deps, deps))
				return;

			slot.Run         = effect;
			slot.Deps        = deps;
			slot.Pending     = true;
			slot.Initialized = true;
		}

		/// <summary>
		/// Runs the effects the render asked for (cleanup of the previous run first), then the cleanups
		/// of the slots the render did not ask for.
		/// </summary>
		public void Flush() {
			for (var index = 0; index < _cursor; index++) {
				var slot = _slots[index];

				if (!slot.Pending)
					continue;

				slot.Pending = false;

				Run(slot.Cleanup);
				slot.Cleanup = null;

				var run = slot.Run;

				slot.Run = null;

				if (run != null)
					slot.Cleanup = run();
			}

			for (var index = _slots.Count - 1; index >= _cursor; index--) {
				Run(_slots[index].Cleanup);
				_slots.RemoveAt(index);
			}
		}

		public void Clear() {
			foreach (var slot in _slots)
				Run(slot.Cleanup);

			_slots.Clear();
			_cursor = 0;
		}

		private static void Run(Action cleanup) {
			if (cleanup == null)
				return;

			try {
				cleanup();
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiEffect));
			}
		}
	}

	/// <summary>Slot bags of a location, kept alive as long as the location itself.</summary>
	internal static class UiContextStore {
		private static readonly ConditionalWeakTable<IContext, UiMemo>   Memos   = new();
		private static readonly ConditionalWeakTable<IContext, UiState>  States  = new();
		private static readonly ConditionalWeakTable<IContext, UiEffect> Effects = new();

		public static UiMemo Memo(IContext context)
			=> Memos.GetValue(context, _ => new UiMemo());

		public static UiState State(IContext context)
			=> States.GetValue(context, _ => new UiState());

		public static UiEffect Effect(IContext context)
			=> Effects.GetValue(context, _ => new UiEffect());
	}
}

