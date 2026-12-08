using System.Collections.Generic;
using Nox.UI.Declarative;

namespace Nox.UI.Runtime {
	internal sealed class Context : IContext {
		private readonly ITab _tab;

		public Context(ITab tab, string path, Dictionary<string, object> arguments) {
			_tab      = tab;
			Path      = path;
			Arguments = arguments ?? new Dictionary<string, object>();
		}

		/// <summary>First active tab of the menu, so a part navigates through the tab it is shown in.</summary>
		public ITab Tab {
			get {
				var tabs = _tab?.Menu?.Tabs;

				if (tabs != null)
					foreach (var tab in tabs)
						if (tab != null && tab.Active)
							return tab;

				return _tab;
			}
		}

		public string Path { get; }

		public Dictionary<string, object> Arguments { get; }

		public T Get<T>(string name, T fallback = default)
			=> Arguments.TryGetValue(name, out var value) && value is T typed
				? typed
				: fallback;

		public bool Has(string name)
			=> Arguments.TryGetValue(name, out var value) && value != null;
	}

	public static class ContextExtensions {
		public static Dictionary<string, object> ToDictionary(params (string key, object value)[] arguments) {
			var values = new Dictionary<string, object>(arguments?.Length ?? 0);

			if (arguments == null)
				return values;

			foreach (var (key, value) in arguments)
				values[key] = value;

			return values;
		}
	}

	public sealed class DocumentRegistry : IDocumentRegistry {
		public uint Register(IDocumentGenerator generator)
			=> Main.Instance.Documents.Register(generator);

		public bool Unregister(uint id)
			=> Main.Instance.Documents.Unregister(id);

		public bool Has(uint id)
			=> Main.Instance.Documents.Has(id);
	}
}
