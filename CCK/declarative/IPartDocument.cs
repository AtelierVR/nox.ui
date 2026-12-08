namespace Nox.UI.Declarative {
	/// <summary>
	/// Document used as an item of a menu part: it is not a page, so its path is only indicative,
	/// never resolved. It renders the node the part shows and receives the pointer events the EventSystem
	/// raises on it.
	/// </summary>
	public interface IPartDocument : IDocument {
		/// <summary>Node the part displays for this item.</summary>
		UiNode Content { get; }

		/// <summary>Whether the item is the location the tab currently shows.</summary>
		bool Active { get; }

		/// <summary>Delay in seconds after which a press becomes a long press.</summary>
		float LongPressDelay { get; }

		void OnClick(IContext context);

		void OnLongPress(IContext context);

		void OnPointerDown(IContext context);

		void OnPointerUp(IContext context);

		void OnPointerEnter(IContext context);

		void OnPointerExit(IContext context);
	}

	/// <summary>
	/// Base class of the documents used as items of a menu part: the rendered node is the content of the
	/// item and the item is never resolved by path.
	/// </summary>
	public abstract class UiPartDocument : UiDocument, IPartDocument {
		protected UiPartDocument(IContext context) : base(context) { }

		public UiNode Content
			=> Root;

		public virtual bool Active
			=> false;

		public virtual float LongPressDelay
			=> 0.5f;

		public virtual void OnClick(IContext context) { }

		public virtual void OnLongPress(IContext context) { }

		public virtual void OnPointerDown(IContext context) { }

		public virtual void OnPointerUp(IContext context) { }

		public virtual void OnPointerEnter(IContext context) { }

		public virtual void OnPointerExit(IContext context) { }
	}
}
