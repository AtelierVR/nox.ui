using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;

namespace Nox.UI.Runtime {
	/// <summary>
	/// Base of every menu: it hosts a single tab, resolves the document of the current path and renders
	/// its content. A concrete menu decides where it mounts and what it renders
	/// (see <see cref="MainMenu"/> and <see cref="KeyboardMenu"/>).
	/// </summary>
	public abstract class Menu : MonoBehaviour, IMenu {
		[SerializeField] protected string defaultPath = "home";

		/// <summary>Provider that created the menu.</summary>
		public IMenuProvider Provider;

		internal Client Client;

		private static readonly List<Menu> Instances = new();

		private UiApp     _app;
		private Tab       _tab;
		private IDocument _shown;
		private bool      _reloadPending;

		public int Id
			=> this.GetId();

		IMenuProvider IMenu.Provider
			=> Provider;

		public virtual bool Active {
			get => gameObject.activeSelf;
			set => gameObject.SetActive(value);
		}

		public string CurrentPath
			=> _tab?.Context?.Path;

		public ITab[] Tabs
			=> _tab == null ? Array.Empty<ITab>() : new ITab[] { _tab };

		public IPart[] Parts
			=> Main.Instance == null
				? Array.Empty<IPart>()
				: Main.Instance.Documents.Parts(_tab?.Context);

		/// <summary>Rect the declarative application is mounted on.</summary>
		protected virtual RectTransform Host
			=> (RectTransform)transform;

		/// <summary>Whether the menu resolves documents for its paths.</summary>
		protected virtual bool UsesDocuments
			=> true;

		/// <summary>Content of the menu for its current location.</summary>
		protected virtual UiNode Content() {
			var document = _tab?.Document?.Root as UiNode;
			var navigate = new Action<string>(path => Open(path));

			return Ui.Component<UiMainWindow>(
				Ui.Props(
					("context", _tab?.Context),
					("document", document),
					("parts", Parts),
					("navigate", navigate),
					("back", (Action)Back),
					("next", (Action)Next),
					("refresh", (Action)Reload),
					("close", (Action)Close)
				)
			);
		}

		public ITab OpenTab(IContext context) {
			if (context == null)
				throw new ArgumentNullException(nameof(context));

			if (_tab != null)
				throw new InvalidOperationException("The menu only supports a single tab, navigate it instead.");

			_tab = new Tab(this, 1);
			_tab.Navigate(context);
			return _tab;
		}

		public void Open() {
			Active = true;

			if (_tab == null && UsesDocuments)
				Open(string.IsNullOrEmpty(defaultPath) ? "home" : defaultPath);
		}

		public void Close()
			=> Active = false;

		public virtual void Dispose() {
			if (this)
				gameObject.Destroy();
		}

		public void Open(string path, Dictionary<string, object> arguments = null) {
			if (string.IsNullOrEmpty(path))
				return;

			_tab ??= new Tab(this, 1);

			if (path == CurrentPath && arguments == null)
				return;

			_tab.Navigate(_tab.Create(path, arguments));
		}

		public void Back()
			=> _tab?.History?.Back();

		public void Next()
			=> _tab?.History?.Forward();

		public void Reload()
			=> _tab?.Reload();

		public static Menu Find(int menuId) {
			for (var i = Instances.Count - 1; i >= 0; i--) {
				var menu = Instances[i];

				if (!menu || menu.Id != menuId)
					continue;

				return menu;
			}

			return null;
		}

		public static bool Navigate(int menuId, string path, Dictionary<string, object> arguments = null) {
			var menu = Find(menuId);

			if (!menu)
				return false;

			menu.Open(path, arguments);
			return true;
		}

		public static bool NavigateActive(string path, Dictionary<string, object> arguments = null) {
			Menu target = null;

			for (var i = Instances.Count - 1; i >= 0; i--) {
				var menu = Instances[i];
				if (!menu)
					continue;

				if (target == null)
					target = menu;

				if (!menu.Active)
					continue;

				target = menu;
				break;
			}

			if (!target)
				return false;

			target.Active = true;
			target.Open(path, arguments);
			return true;
		}

		protected virtual void Start() {
			_app = UiApp.Mount(Host, themed: true);
			_app.SetData("menu", Id);
			_app.Dirty.AddListener(OnAppDirty);
			Host.gameObject.GetOrAddComponent<UiMirrorBack>();
			Instances.Add(this);

			if (UsesDocuments)
				Open(string.IsNullOrEmpty(defaultPath) ? "home" : defaultPath);
			else
				Render();
		}

		protected virtual void OnDestroy() {
			Instances.Remove(this);
			_tab = null;

			_shown?.OnDisable();
			_shown?.OnDestroy();
			_shown = null;

			if (_app == null)
				return;

			_app.Dirty.RemoveListener(OnAppDirty);
			_app.Unmount();
			_app = null;
		}

		internal void Render() {
			if (_app == null)
				return;

			var document = _tab?.Document;

			if (!ReferenceEquals(document, _shown)) {
				_shown?.OnDisable();

				_shown = document;

				_shown?.OnEnable();
			}
			_app.Document = document;
			_app.Render(Content());
		}

		/// <summary>
		/// A node of the page asked for a new render: the page is built again in the late update, so a handler that
		/// marked the tree does not rebuild it under its own feet, and before the canvas update of the frame, so the
		/// new geometry is drawn right away instead of costing a second rebuild on the next frame. Nothing runs on a
		/// frame where nothing changed.
		/// </summary>
		private void OnAppDirty() {
			if (_reloadPending)
				return;

			_reloadPending = true;

			ReloadLater(this.GetCancellationTokenOnDestroy()).Forget();
		}

		private async UniTaskVoid ReloadLater(CancellationToken token) {
			await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, token)
				.SuppressCancellationThrow();

			_reloadPending = false;

			if (token.IsCancellationRequested || _app == null || _tab == null)
				return;

			Reload();
		}

		internal IDocument Resolve(IContext context)
			=> Main.Instance.Documents.Resolve(context);

		/// <summary>Re-renders every menu, after a part changed.</summary>
		internal static void ReloadAll() {
			foreach (var menu in Instances)
				if (menu)
					menu.Reload();
		}

		private sealed class Tab : ITab {
			private readonly Menu _menu;
			private bool _pass;

			public Tab(Menu menu, uint id) {
				_menu   = menu;
				Id      = id;
				History = new History(this);
			}

			public uint Id { get; }

			public IMenu Menu
				=> _menu;

			public bool Active { get; set; } = true;

			public IHistoryStack History { get; }

			public IDocument Document { get; private set; }

			public IContext Context { get; private set; }

			public void Navigate(string path, params (string key, object value)[] arguments)
				=> Navigate(Create(path, ContextExtensions.ToDictionary(arguments)));

			public void Navigate(IContext context) {
				if (context == null)
					return;

				History.Push(Context);
				Apply(context);
			}

			public void Reload() {
				if (Context == null)
					return;

				Pass(() => _menu.Render());
			}

			public void Close()
				=> throw new NotSupportedException("A tab cannot be closed, the menu owns its single tab.");

			internal IContext Create(string path, Dictionary<string, object> arguments)
				=> new Context(this, path, arguments);

			internal void Apply(IContext context) {
				Context = context;

				Pass(() => {
					Document = _menu.Resolve(Context);
					_menu.Render();
				});
			}

			internal void Restore(Entry entry) {
				Context  = entry.Context;
				Document = entry.Document;

				Pass(() => _menu.Render());
			}

			/// <summary>
			/// Resolves and renders once. A document that invalidates itself during the pass is ignored: the
			/// tree being built reads the current state anyway, and reloading from inside the document (or the
			/// menu) would recurse until the stack overflows.
			/// </summary>
			private void Pass(Action pass) {
				if (_pass)
					return;

				_pass = true;

				try {
					pass();
				} finally {
					_pass = false;
				}
			}
		}

		private sealed class History : IHistoryStack {
			private readonly Tab _tab;
			private readonly List<Entry> _back    = new();
			private readonly List<Entry> _forward = new();

			public History(Tab tab)
				=> _tab = tab;

			public int Count         => _back.Count;
			public bool CanGoBack    => _back.Count > 0;
			public bool CanGoForward => _forward.Count > 0;

			public void Push(IContext context) {
				if (context == null)
					return;

				_back.Add(new Entry { Document = _tab.Document, Context = context });
				_forward.Clear();
			}

			public void Back() {
				if (_back.Count == 0)
					return;

				var entry = Pop(_back);

				_forward.Add(new Entry { Document = _tab.Document, Context = _tab.Context });
				_tab.Restore(entry);
			}

			public void Forward() {
				if (_forward.Count == 0)
					return;

				var entry = Pop(_forward);

				_back.Add(new Entry { Document = _tab.Document, Context = _tab.Context });
				_tab.Restore(entry);
			}

			public void Clear() {
				_back.Clear();
				_forward.Clear();
			}

			private static Entry Pop(List<Entry> entries) {
				var entry = entries[entries.Count - 1];

				entries.RemoveAt(entries.Count - 1);
				return entry;
			}
		}

		private sealed class Entry {
			public IDocument Document;
			public IContext Context;
		}
	}
}
