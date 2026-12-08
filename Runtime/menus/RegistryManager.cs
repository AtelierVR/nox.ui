using System;
using System.Collections.Generic;
using System.Linq;
using Nox.UI.Declarative;
using Nox.UI.Widgets;
using UnityEngine.Events;

namespace Nox.UI.Runtime {
	/// <summary>
	/// Registry of the documents the menus can navigate to: one generator per id, resolved when a
	/// path is opened. The builtin placeholder pages are generators too.
	/// </summary>
	public sealed class RegistryManager : IDocumentRegistry {
		private readonly Dictionary<uint, IDocumentGenerator> _pages = new();
		private readonly Dictionary<uint, IPartGenerator> _parts = new();
		private readonly Dictionary<uint, IWidgetGenerator> _widgets = new();
		private uint _nextId;

		/// <summary>Raised when a document is registered or removed: the menus re-render their window.</summary>
		public UnityEvent Changed { get; } = new();

		public uint Register(IDocumentGenerator generator) {
			if (generator == null)
				return 0;

			var id = ++_nextId;

			switch (generator) {
				case IWidgetGenerator widget:
					_widgets[id] = widget;
					break;

				case IPartGenerator part:
					_parts[id] = part;
					break;

				default:
					_pages[id] = generator;
					break;
			}

			generator.Changed.AddListener(Changed.Invoke);
			Changed.Invoke();
			return id;
		}

		public bool Unregister(uint id) {
			if (id == 0)
				return false;

			var removed = _pages.Remove(id, out var page)
				| _parts.Remove(id, out var part)
				| _widgets.Remove(id, out var widget);

			var generator = page
				?? (IDocumentGenerator)part
				?? widget;

			generator?.Changed.RemoveListener(Changed.Invoke);

			if (removed)
				Changed.Invoke();

			return removed;
		}

		public bool Has(uint id)
			=> id != 0 && (_pages.ContainsKey(id) || _parts.ContainsKey(id) || _widgets.ContainsKey(id));

		/// <summary>
		/// Parts of the menu for the given location: each part generator whose document is compatible fills the
		/// part, sorted by <see cref="IPartGenerator.Compare"/>.
		/// </summary>
		public IPart[] Parts(IContext context) {
			if (context == null)
				return Array.Empty<IPart>();

			var parts = new List<IPart>(MenuPart.All.Length);

			foreach (var key in MenuPart.All) {
				var part = new Part(key);

				foreach (var partGenerator in _parts.Values) {
					if (!partGenerator.IsCompatible(part))
						continue;

					if (!partGenerator.TryConsume(context, out var item) || item == null)
						continue;

					part.Add(item, partGenerator.Compare(item));
				}

				if (part.Count > 0)
					parts.Add(part);
			}

			return parts.ToArray();
		}

		/// <summary>
		/// Widgets of the given location: each widget generator that consumes the location, sorted by priority.
		/// A widget is not a page, it never resolves a path.
		/// </summary>
		public IWidgetDocument[] Widgets(IContext context) {
			if (context == null)
				return Array.Empty<IWidgetDocument>();

			var widgets = new List<IWidgetDocument>(_widgets.Count);

			foreach (var widgetGenerator in _widgets.Values) {
				if (!widgetGenerator.TryConsume(context, out var widget) || widget == null)
					continue;

				widgets.Add(widget);
			}

			return widgets
				.OrderByDescending(widget => widget.Priority)
				.ToArray();
		}

		/// <summary>Document of the given location, or null when no generator handles the path.</summary>
		public IDocument Resolve(IContext context) {
			foreach (var generator in _pages.Values)
				if (generator is not BuiltinGenerator && TryCreate(generator, context, out var document))
					return document;

			foreach (var generator in _pages.Values)
				if (generator is BuiltinGenerator && TryCreate(generator, context, out var document))
					return document;

			return null;
		}

		public void Builtin(string path, Func<UiNode> document)
			=> Register(new BuiltinGenerator(new DelegateGenerator(path, () => document())));

		private static bool TryCreate(IDocumentGenerator generator, IContext context, out IDocument document) {
			document = null;

			if (generator == null || !generator.TryConsume(context, out var created) || created == null)
				return false;

			if (!string.Equals(created.Path, context.Path, StringComparison.OrdinalIgnoreCase))
				return false;

			document = created;
			return true;
		}

		private sealed class Part : IPart {
			private readonly List<(IDocument Document, int Order)> _items = new();

			public Part(string key)
				=> Key = key;

			public string Key { get; }

			public int Count
				=> _items.Count;

			public IDocument[] Items
				=> _items
					.OrderBy(item => item.Order)
					.Select(item => item.Document)
					.ToArray();

			public void Add(IDocument document, int order)
				=> _items.Add((document, order));
		}

		private sealed class BuiltinGenerator : DocumentGenerator {
			public BuiltinGenerator(IDocumentGenerator inner)
				: base(_ => null) {
				Inner = inner;
			}

			private IDocumentGenerator Inner { get; }

			public override bool TryConsume(IContext context, out IDocument document)
				=> Inner.TryConsume(context, out document);
		}

		private sealed class DelegateDocument : IDocument {
			private readonly Func<UiNode> _factory;

			public DelegateDocument(string path, Func<UiNode> factory) {
				Path = path;
				_factory = factory;
			}

			public string Path { get; }

			public UiNode Root
				=> _factory?.Invoke();

			INode IDocument.Root
				=> Root;
		}

		private sealed class DelegateGenerator : DocumentGenerator {
			private readonly Func<IContext, IDocument> _create;

			public DelegateGenerator(string path, Func<UiNode> create) : base(null)
				=> _create = _ => new DelegateDocument(path, create);

			public override bool TryConsume(IContext context, out IDocument document) {
				document = _create(context);
				return document != null;
			}
		}
	}
}
