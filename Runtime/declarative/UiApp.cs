using System;
using System.Collections.Generic;
using Nox.CCK.Language;
using Nox.CCK.Theme;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using Nox.UI.Runtime;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.UI.Declarative {
	public sealed class UiApp : IUiDirtyHost {
		private readonly Dictionary<string, object> _data = new(StringComparer.Ordinal);
		private readonly Dictionary<string, Delegate> _handlers = new(StringComparer.Ordinal);

		private UiInstance _holder;
		private UiNode _tree;
		private bool _dirty;
		private UnityAction<string> _languageChanged;
		private UnityAction<string> _themeChanged;

		public RectTransform Root { get; private set; }
		public RectTransform Content { get; private set; }

		public bool Themed { get; set; }

		/// <summary>
		/// Raised when a node of the mounted tree asked for a new render. The menu and the widget host listen to it
		/// instead of asking <see cref="HasDirty"/> every frame.
		/// </summary>
		public UnityEvent Dirty { get; } = new();

		public IReadOnlyDictionary<string, object> Data
			=> _data;

		public IReadOnlyDictionary<string, Delegate> Handlers
			=> _handlers;

		public static UiApp Mount(RectTransform root, bool themed = false) {
			if (!root)
				throw new ArgumentNullException(nameof(root));

			UiFonts.Ensure();

			var content = new GameObject("[ui]", typeof(RectTransform));
			var rect = (RectTransform)content.transform;
			rect.SetParent(root, false);
			rect.anchorMin        = Vector2.zero;
			rect.anchorMax        = Vector2.one;
			rect.offsetMin        = Vector2.zero;
			rect.offsetMax        = Vector2.zero;
			rect.pivot            = new Vector2(0.5f, 0.5f);
			rect.anchoredPosition = Vector2.zero;

			var app = new UiApp {
				Root    = root,
				Content = rect,
				Themed  = themed,
				_holder = new UiInstance {
					Container = rect,
					Children = new List<UiInstance>()
				}
			}.Bind();

			// One wheel handler per canvas: a widget mounts its own application inside the page, and a second one would
			// poll the pointers for nothing on every frame.
			if (!root.GetComponentInParent<ScrollWheelFix>())
				root.gameObject.GetOrAddComponent<ScrollWheelFix>();

			app._languageChanged = _ => app.Invalidate();
			LanguageManager.OnLanguageChanged.AddListener(app._languageChanged);

			app._themeChanged = _ => app.Invalidate();
			ThemeManager.OnThemeChanged.AddListener(app._themeChanged);
			return app;
		}

		private UiApp Bind() {
			_holder.App = this;
			return this;
		}

		public UiApp SetHandler(string name, Delegate handler) {
			if (!string.IsNullOrEmpty(name))
				_handlers[name] = handler;
			return this;
		}

		public UiApp SetHandler(string name, Action handler)
			=> SetHandler(name, (Delegate)handler);

		public UiApp SetHandler(string name, Action<bool> handler)
			=> SetHandler(name, (Delegate)handler);

		public UiApp SetHandler(string name, Action<string> handler)
			=> SetHandler(name, (Delegate)handler);

		public UiApp SetHandler(string name, Action<Vector2> handler)
			=> SetHandler(name, (Delegate)handler);

		public UiApp SetData(string key, object value) {
			_data[key] = value;
			Invalidate();
			return this;
		}

		public UiApp SetData(IEnumerable<KeyValuePair<string, object>> values) {
			if (values != null) {
				foreach (var pair in values)
					_data[pair.Key] = pair.Value;
			}

			Invalidate();
			return this;
		}

		public void Render(UiNode node) {
			_tree = node;

			if (_tree != null && Document != null)
				_tree.AttachDocument(Document);

			ReconcileTree(false);
			_tree?.ClearDirty();
			_dirty = false;
		}

		/// <summary>Document this app shows: the nodes of its tree reach it through <see cref="UiNode.Document"/>.</summary>
		public IDocument Document { get; internal set; }

		/// <summary>Whether a node of the tree rendered last asks for a new render.</summary>
		public bool HasDirty()
			=> _dirty;

		void IUiDirtyHost.MarkDirty() {
			_dirty = true;
			Dirty.Invoke();
		}

		void IUiDirtyHost.Invalidate(UiNode node) {
			var instance = UiNodeBinding.Of(node);

			if (instance == null || instance.Destroyed) {
				((IUiDirtyHost)this).MarkDirty();
				return;
			}

			if (instance.Component != null || instance.Function != null) {
				UiScheduler.Invalidate(instance);
				return;
			}

			UiScheduler.InvalidateRoot(this);
		}

		public void Render(string markup)
			=> Render(UiMarkup.Parse(markup));

		public void Invalidate() {
			if (!Content)
				return;

			UiScheduler.InvalidateRoot(this);
		}

		public void Unmount() {
			if (_holder != null) {
				UiReconciler.DestroyInstance(_holder);
				_holder = null;
			}

			if (_languageChanged != null) {
				LanguageManager.OnLanguageChanged.RemoveListener(_languageChanged);
				_languageChanged = null;
			}

			if (_themeChanged != null) {
				ThemeManager.OnThemeChanged.RemoveListener(_themeChanged);
				_themeChanged = null;
			}

			UiScheduler.Release(this);

			if (Content) {
				Content.gameObject.Destroy();
				Content = null;
			}

			Root = null;
		}

		internal void Reconcile()
			=> ReconcileTree(true);

		private void ReconcileTree(bool force) {
			if (_holder == null || _holder.Destroyed || !Content)
				return;

			UiReconciler.ReconcileChildren(
				_holder,
				new List<UiNode> { _tree },
				force
			);
			UiDepth.Order(Content);
			InheritLayer(Content);
		}

		/// <summary>
		/// Puts every element the tree holds on the layer of its canvas. An element left on the default layer is drawn
		/// by every camera that renders the scene, the mirrors included: the personal menu alone cost its 211 graphics
		/// in each of the reflection passes.
		/// </summary>
		private static void InheritLayer(Transform root) {
			var canvas = root.GetComponentInParent<Canvas>();
			var layer  = canvas
				? canvas.gameObject.layer
				: root.gameObject.layer;

			foreach (var child in root.GetComponentsInChildren<Transform>(true))
				child.gameObject.layer = layer;
		}

		public object ResolvePath(string path)
			=> UiValue.ResolvePath(_data, path);
	}
}
