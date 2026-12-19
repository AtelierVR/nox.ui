using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Runtime {
	public class MenuManager {
		private readonly List<IMenu> _menus = new();
		private readonly List<IRadialMenu> _radialMenus = new();
		private readonly Client _client;

		public MenuManager(Client client)
			=> _client = client;

		public bool Has(int id)
			=> _menus.Any(m => m.Id == id);

		public T Get<T>(int id) where T : IMenu
			=> (T)_menus.Find(m => m.Id == id && m is T);

		public void Add(IMenu menu) {
			if (Has(menu.Id))
				return;
			_menus.Add(menu);
			_client.CoreAPI.EventAPI.Emit("menu_added", menu);
		}

		public void Remove(int id) {
			var menu = Get<IMenu>(id);
			if (menu == null)
				return;

			var canRemove = true;
			_client.CoreAPI.EventAPI.Emit("menu_request_remove", menu, new Action<object[]>(OnMenuRequestRemove));
			if (!canRemove) {
				Logger.LogDebug($"Canceling removing menu {menu.Id}");
				return;
			}

			_menus.Remove(menu);

			if (!IsDestroyed(menu))
				menu.Dispose();

			_client.CoreAPI.EventAPI.Emit("menu_removed", menu);
			return;

			void OnMenuRequestRemove(object[] rms) {
				if (rms.Length > 0 && rms[0] is false)
					canRemove = false;
			}
		}

		public bool HasRadial(int id)
			=> _radialMenus.Any(m => m.Id == id);

		public IRadialMenu GetRadial(int id)
			=> _radialMenus.Find(m => m.Id == id);

		public void AddRadial(IRadialMenu menu) {
			if (HasRadial(menu.Id))
				return;
			_radialMenus.Add(menu);
		}

		public void RemoveRadial(int id) {
			var menu = _radialMenus.Find(m => m.Id == id);
			if (menu == null)
				return;
			_radialMenus.Remove(menu);

			if (!IsDestroyed(menu))
				menu.Dispose();
		}

		public void Dispose() {
			foreach (var menu in _menus)
				if (!IsDestroyed(menu))
					menu.Dispose();
			_menus.Clear();

			foreach (var menu in _radialMenus)
				if (!IsDestroyed(menu))
					menu.Dispose();
			_radialMenus.Clear();
		}

		/// <summary>
		/// A menu is instantiated under the proxy of its provider and is destroyed with it, before
		/// nox.ui is disposed: disposing a destroyed menu would throw.
		/// </summary>
		private static bool IsDestroyed<T>(T menu)
			where T : class
			=> menu is UnityEngine.Object o && o.IsDestroyed();

		public async UniTask<Menu> Make(IMenuProvider container, CancellationToken cancellationToken = default) {
			if (container == null) {
				Logger.LogError("Container is null");
				return null;
			}

			var menu = await PageManager
				.GetAssetAsync<GameObject>("prefabs/menu.prefab")
				.InstantiateAsync<MainMenu>(container.Container, cancellationToken: cancellationToken);

			// The instantiation was cancelled (or failed): nothing was added to the manager.
			if (menu == null)
				return null;

			menu.Client          = _client;
			menu.gameObject.name = $"[{menu.GetType().Name}_{menu.GetId()}]";
			menu.Provider        = container;

			Add(menu);
			return menu;
		}

		public async UniTask<RadialMenu> MakeRadial(IRadialMenuProvider container, CancellationToken cancellationToken = default) {
			if (container == null) {
				Logger.LogError("Container is null");
				return null;
			}

			var prefab = await PageManager.GetAssetAsync<GameObject>("prefabs/radial_menu.prefab", cancellationToken);
			if (prefab == null) {
				Logger.LogError("Failed to load radial menu prefab");
				return null;
			}

			var menu = await prefab.InstantiateAsync<RadialMenu>(container.Container, cancellationToken: cancellationToken);
			if (menu == null) {
				Logger.LogError("Failed to instantiate radial menu");
				return null;
			}

			menu.gameObject.name = $"[{menu.GetType().Name}_{menu.GetId()}]";
			menu.Provider        = container;
			menu.Client          = _client;

			AddRadial(menu);
			return menu;
		}
	}
}
