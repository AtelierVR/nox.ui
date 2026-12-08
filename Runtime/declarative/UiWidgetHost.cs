using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using Nox.UI.Runtime;
using Nox.UI.Widgets;
using UnityEngine;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiWidgetHost : MonoBehaviour {
		private sealed class WidgetEntry {
			public IWidgetDocument Document;
			public GameObject      Container;
			public WidgetGridItem  Item;
			public UiApp           App;
			public UiNode          Tree;
		}

		private readonly Dictionary<string, WidgetEntry> _entries = new();

		private int _menuId = int.MinValue;
		private bool _pending;

		public int MenuId {
			get => _menuId;
			set {
				if (_menuId == value)
					return;

				_menuId = value;

				if (isActiveAndEnabled)
					Request();
			}
		}

		private void OnEnable() {
			Main.Instance?.Documents.Changed.AddListener(Request);
			Request();

			foreach (var entry in _entries.Values)
				entry.Document?.OnEnable();

		}

		private void OnDisable() {
			Main.Instance?.Documents.Changed.RemoveListener(Request);

			foreach (var entry in _entries.Values)
				entry.Document?.OnDisable();
		}

		private void Request() {
			if (_menuId == int.MinValue)
				return;

			var menu = Client.Instance?.Manager?.Get<IMenu>(_menuId);
			var widgets = menu == null ? null : Main.Instance?.Documents?.Widgets(menu.Tabs.FirstOrDefault()?.Context);
			var kept = new HashSet<string>();

			if (widgets != null)
				foreach (var widget in widgets) {
					if (string.IsNullOrEmpty(widget.Path) || !kept.Add(widget.Path))
						continue;

					Attach(widget, kept.Count - 1);
				}

			foreach (var key in _entries.Keys.Where(key => !kept.Contains(key)).ToArray())
				Remove(key);

			Refresh();
		}

		/// <summary>
		/// Root of the application the widgets are shown in, given by the widget group from its build context. A widget
		/// mounts its own application, which orders its tree from zero, so the page has to order the whole tree again
		/// once the widget exists.
		/// </summary>
		public RectTransform Root { get; set; }

		private void Attach(IWidgetDocument widget, int index) {
			Remove(widget.Path);

			var container = new GameObject($"[{widget.Path}]", typeof(RectTransform));

			container.transform.SetParent(transform, false);

			var item = container.AddComponent<WidgetGridItem>();

			item.size  = widget.Size;
			item.index = (uint)index;

			var tree = widget.Root as UiNode;
			var app  = tree == null ? null : UiApp.Mount(container.transform as RectTransform, themed: true);

			if (app != null) {
				app.Document = widget;
				app.Dirty.AddListener(OnDirty);
			}

			app?.Render(tree);

			UiDepth.Order(Root);

			_entries[widget.Path] = new WidgetEntry {
				Document  = widget,
				Container = container,
				Item      = item,
				App       = app,
				Tree      = tree
			};

			widget.OnEnable();
		}

		/// <summary>Unmounts the widget already shown for the same key.</summary>
		private void Remove(string key) {
			if (!_entries.Remove(key, out var entry))
				return;

			entry.Document?.OnDisable();
			entry.Document?.OnDestroy();

			if (entry.App != null) {
				entry.App.Dirty.RemoveListener(OnDirty);
				entry.App.Unmount();
			}

			if (entry.Container != null)
				entry.Container.Destroy();
		}

		/// <summary>
		/// A widget asked for a new render: its tree is rendered again in the late update, so the node that marked it
		/// does not rebuild under its own feet, and before the canvas update of the frame, so the new geometry is drawn
		/// right away instead of costing a second rebuild on the next frame. Nothing runs on a frame where no widget
		/// changed.
		/// </summary>
		private void OnDirty() {
			if (_pending)
				return;

			_pending = true;

			RenderLater(this.GetCancellationTokenOnDestroy()).Forget();
		}

		private async UniTaskVoid RenderLater(CancellationToken token) {
			await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, token)
				.SuppressCancellationThrow();

			_pending = false;

			if (token.IsCancellationRequested)
				return;

			RenderDirty();
		}

		/// <summary>Renders the widgets whose tree asked for it, and relays the page out when a tile changed size.</summary>
		private void RenderDirty() {
			var relayout = false;
			var rendered = false;

			foreach (var entry in _entries.Values.ToArray()) {
				if (entry.App == null || entry.Tree == null || !entry.App.HasDirty())
					continue;

				entry.Tree = entry.Document.Root as UiNode;

				if (entry.Tree == null)
					continue;

				entry.App.Render(entry.Tree);
				rendered = true;

				var size = entry.Document.Size;

				if (entry.Item != null && entry.Item.size != size) {
					entry.Item.size = size;
					relayout        = true;
				}
			}

			if (rendered)
				UiDepth.Order(Root);

			if (relayout)
				Refresh();
		}

		private void Refresh() {
			if (TryGetComponent(out UiWidgetGroup group))
				group.Relayout();
		}
	}
}
