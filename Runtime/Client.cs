using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Initializers;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using Nox.UI.Declarative;
using Nox.UI.Keyboards;
using Nox.UI.modals;
using UnityEngine;

namespace Nox.UI.Runtime {
	public class Client : IUiAPI, IClientModInitializer {
		internal        MenuManager         Manager;
		private         PageManager         _pages;
		private          uint[]            _documents = Array.Empty<uint>();
		public          IClientModCoreAPI   CoreAPI;
		internal static Client              Instance;

		public IDocumentRegistry Documents { get; } = new DocumentRegistry();

		public void OnInitializeClient(IClientModCoreAPI api) {
			CoreAPI  = api;
			Instance = this;
			Manager  = new MenuManager(this);
			_pages   = new PageManager(this);

			_documents = new[] {
				Documents.Register(new DocumentGenerator(HomeDocument.Create)),
				Documents.Register(new PartGenerator(HomePart.Create, HomePart.Compare, HomePart.Compatible)),
				Documents.Register(new DocumentGenerator(KeyboardDocument.Create)),
				Documents.Register(new DocumentGenerator(ErrorDocument.Create))
			};

			Main.Instance?.Documents.Changed.AddListener(Menu.ReloadAll);
			InstantiateHelper.OnInstantiate.AddListener(EnsureScrollFix);

			UiShaderWarmup.Run();
		}

		public void OnDisposeClient() {
			InstantiateHelper.OnInstantiate.RemoveListener(EnsureScrollFix);
			Main.Instance?.Documents.Changed.RemoveListener(Menu.ReloadAll);

			foreach (var document in _documents)
				Documents.Unregister(document);

			_documents = Array.Empty<uint>();

			Manager.Dispose();
			_pages.Dispose();
			Manager = null;
			Manager = null;
		}

		/// <summary>
		/// Adds the <see cref="ScrollWheelFix"/> and <see cref="ScrollDragFix"/> of every instantiated
		/// Canvas that does not have them yet (the wheel and the drag are both swallowed by the
		/// interactive elements of a ScrollView).
		/// </summary>
		private static void EnsureScrollFix(GameObject instance) {
			if (!instance)
				return;

			EnsureScrollFixes(instance.transform);
		}

		/// <summary>Recursively walks the hierarchy and equips every Canvas found.</summary>
		private static void EnsureScrollFixes(Transform transform) {
			if (transform.TryGetComponent<Canvas>(out var canvas))
				AddScrollFixes(canvas);

			for (var i = 0; i < transform.childCount; i++)
				EnsureScrollFixes(transform.GetChild(i));
		}

		private static void AddScrollFixes(Canvas canvas) {
			if (!canvas.TryGetComponent<ScrollWheelFix>(out _))
				canvas.gameObject.AddComponent<ScrollWheelFix>();

			if (!canvas.TryGetComponent<ScrollDragFix>(out _))
				canvas.gameObject.AddComponent<ScrollDragFix>();
		}

		public T Get<T>(int id) where T : IMenu
			=> Manager.Get<T>(id);

		public bool Has(int id)
			=> Manager.Has(id);

		public void Add(IMenu menu)
			=> Manager.Add(menu);

		public void Remove(int id)
			=> Manager.Remove(id);

		public async UniTask<IMenu> Make(IMenuProvider container, CancellationToken cancellationToken = default)
			=> await Manager.Make(container, cancellationToken);

		public async UniTask<IRadialMenu> MakeRadial(IRadialMenuProvider container, CancellationToken cancellationToken = default)
			=> await Manager.MakeRadial(container, cancellationToken);

		public void SendRadialGoto(int menuId, string path, params object[] args)
			=> PageManager.SendRadialGoto(menuId, path, args);

		public void Navigate(int menuId, string path, params (string key, object value)[] arguments)
			=> Menu.Navigate(menuId, path, ContextExtensions.ToDictionary(arguments));

		public bool NavigateActive(string path, params (string key, object value)[] arguments)
			=> Menu.NavigateActive(path, ContextExtensions.ToDictionary(arguments));

		public IUiView MakeView(RectTransform root, bool themed)
			=> root ? new UiView(UiApp.Mount(root, themed)) : null;

		public void SendAction(int menuId, string action, int move = 0, int tab = 0)
			=> PageManager.SendAction(menuId, action, move, tab);

		public IModalBuilder MakeModal(IMenu menu) {
			if (menu is IModalMenu m)
				return new ModalBuilder(m);
			Debug.LogError($"Menu {menu} is not a modal menu");
			return null;
		}
	}
}
