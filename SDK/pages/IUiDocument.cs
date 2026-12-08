using System;
using System.Collections.Generic;
using UnityEngine.Events;

namespace Nox.UI.Declarative {
	public interface INode {
		/// <summary>Document that rendered this node, when the node knows it.</summary>
		IDocument Document
			=> null;
	}

	/// <summary>
	/// A page of the UI. It renders itself from its location (<see cref="IContext"/>) and navigates
	/// through its tab, like a component of a router that reads the location and uses the navigator.
	/// </summary>
	public interface IDocument {
		string Path { get; }

		string Title
			=> null;

		INode Root { get; }

		/// <summary>Location the document renders from, when it has one (slots live there).</summary>
		IContext Context
			=> null;

		/// <summary>Called when the host starts showing the document.</summary>
		void OnEnable() { }

		/// <summary>Called when the host stops showing the document, without destroying it.</summary>
		void OnDisable() { }

		/// <summary>Called when the document is dropped: release the subscriptions and resources it holds.</summary>
		void OnDestroy() { }

		/// <summary>Asks the document to rebuild its tree (a state slot changed).</summary>
		void Invalidate() { }
	}

	/// <summary>
	/// Location of a tab: the path it shows and the arguments it was opened with. It never navigates,
	/// the tab does.
	/// </summary>
	public interface IContext {
		ITab Tab { get; }

		string Path { get; }

		Dictionary<string, object> Arguments { get; }

		/// <summary>Memo slots of this location, see <c>IDocument.UseMemo</c>.</summary>
		UiMemo Memo
			=> UiContextStore.Memo(this);

		/// <summary>State slots of this location, see <c>IDocument.UseState</c>.</summary>
		UiState State
			=> UiContextStore.State(this);

		/// <summary>Effect slots of this location, see <c>IDocument.UseEffect</c>.</summary>
		UiEffect Effects
			=> UiContextStore.Effect(this);

		T Get<T>(string name, T fallback = default);

		bool Has(string name);
	}

	public interface IHistoryStack {
		int Count { get; }

		bool CanGoBack { get; }

		bool CanGoForward { get; }

		void Push(IContext context);

		void Back();

		void Forward();

		void Clear();
	}

	/// <summary>
	/// An open tab of a menu: it owns the location, the document showing it and the history.
	/// </summary>
	public interface ITab {
		uint Id { get; }

		IMenu Menu { get; }

		/// <summary>Whether this tab is the one the menu shows.</summary>
		bool Active { get; set; }

		IHistoryStack History { get; }

		IDocument Document { get; }

		IContext Context { get; }

		void Navigate(string path, params (string key, object value)[] arguments);

		void Navigate(IContext context);

		void Reload();

		void Close();
	}

	/// <summary>
	/// A named zone of the menu window ("main" is the navigation bar, the others are the orbiters), filled
	/// with the documents the generators declare compatible.
	/// </summary>
	public interface IPart {
		string Key { get; }

		/// <summary>Documents of the part, sorted by the generator comparison.</summary>
		IDocument[] Items { get; }
	}

	/// <summary>Keys of the parts of the menu window.</summary>
	public static class MenuPart {
		/// <summary>Main barycenter: the documents are the navigation entries.</summary>
		public const string Main = "main";

		/// <summary>Top left, after the navigation buttons.</summary>
		public const string Top = "top";

		/// <summary>Top right, after the FPS and the profile.</summary>
		public const string Status = "status";

		/// <summary>Bottom left: the actions of the mods (microphone, quick toggles...).</summary>
		public const string Actions = "actions";

		/// <summary>Every part the menu window renders.</summary>
		public static readonly string[] All = { Main, Top, Status, Actions };
	}

	/// <summary>Documents the menus can show, resolved by path.</summary>
	public interface IDocumentRegistry {
		uint Register(IDocumentGenerator generator);

		bool Unregister(uint id);

		bool Has(uint id);
	}

	/// <summary>Generator of a document (a page the menu can navigate to).</summary>
	public interface IDocumentGenerator {
		/// <summary>Raised when the document this generator gives may have changed, so the menus ask for it again.</summary>
		UnityEvent Changed { get; }

		bool TryConsume(IContext context, out IDocument document);
	}

	/// <summary>
	/// Generator of the document an item of a menu part shows. A part is not a page: its document is never
	/// resolved by path, it only fills the part.
	/// </summary>
	public interface IPartGenerator : IDocumentGenerator {
		/// <summary>Sort key of the document inside its part: a higher value is shown later.</summary>
		int Compare(IDocument document);

		/// <summary>Whether the document belongs to <paramref name="part"/>.</summary>
		bool IsCompatible(IPart part);
	}

	/// <summary>Generator of a document a path resolves to.</summary>
	public class DocumentGenerator : IDocumentGenerator {
		private readonly Func<IContext, IDocument> _create;

		public DocumentGenerator(Func<IContext, IDocument> create)
			=> _create = create;

		public UnityEvent Changed { get; } = new();

		public virtual bool TryConsume(IContext context, out IDocument document) {
			document = _create?.Invoke(context);
			return document != null;
		}
	}

	/// <summary>Generator of a document used as an item of a menu part.</summary>
	public sealed class PartGenerator : DocumentGenerator, IPartGenerator {
		private readonly Func<IDocument, int> _compare;
		private readonly Func<IPart, bool> _compatible;

		public PartGenerator(
			Func<IContext, IDocument> create,
			Func<IDocument, int> compare = null,
			Func<IPart, bool> compatible = null
		) : base(create) {
			_compare = compare;
			_compatible = compatible;
		}

		public int Compare(IDocument document)
			=> _compare?.Invoke(document) ?? 0;

		public bool IsCompatible(IPart part)
			=> part != null && _compatible != null && _compatible(part);
	}
}
