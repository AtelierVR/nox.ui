using System;

namespace Nox.UI.Declarative {
	/// <summary>
	/// A page of the UI, created by a generator for one location: the context it is built with is the
	/// one it renders from and the tab it navigates through, so the document is final once consumed.
	/// <para>
	/// A page that is not on screen does not rebuild itself nor re-render the menu: it only remembers
	/// that its state changed and rebuilds when shown again (<see cref="IDocument.OnEnable"/>), so a
	/// page left behind (still subscribed to the event bus) costs nothing until it is displayed.
	/// </para>
	/// </summary>
	public abstract class UiDocument : IDocument, IDisposable {
		private IContext _context;

		private UiNode _root;
		private bool _visible;
		private bool _dirty;
		private bool _building;

		protected UiDocument(IContext context)
			=> _context = context;

		public abstract string Path { get; }

		public virtual string Title
			=> null;

		public IContext Context
			=> _context;

		public UiNode Root
			=> _root;

		INode IDocument.Root
			=> Root;

		/// <summary>
		/// Renders the tree of the location. A hidden page does not render: it remembers that its state
		/// changed and renders once when it is shown again.
		/// </summary>
		public UiDocument Build() {
			_dirty    = false;
			_building = true;

			var context = _context;

			context?.Memo?.Begin();
			context?.State?.Begin();
			context?.Effects?.Begin();

			try {
				_root = context == null
					? null
					: Render(context);
			} finally {
				_building = false;
			}

			context?.Effects?.Flush();
			context?.Memo?.End();
			context?.State?.End();

			return this;
		}

		void IDocument.Invalidate()
			=> Invalidate();

		void IDocument.OnEnable() {
			_visible = true;

			if (!_dirty)
				return;

			Build();
		}

		void IDocument.OnDisable()
			=> _visible = false;

		void IDocument.OnDestroy() {
			_context?.Effects?.Clear();

			Dispose();

			_context = null;
			_root    = null;
			_dirty   = false;
		}

		/// <summary>Releases the subscriptions and resources the page holds.</summary>
		public virtual void Dispose() { }

		/// <summary>Rebuilds the tree of the location and asks the menu to show it again.</summary>
		protected void Invalidate() {
			if (_building)
				return;

			if (!_visible) {
				_dirty = true;
				return;
			}

			Build();
			_context?.Tab?.Reload();
		}

		public abstract UiNode Render(IContext context);
	}
}
