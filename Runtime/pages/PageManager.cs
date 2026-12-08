using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Events;
using Nox.CCK.Utils;

namespace Nox.UI.Runtime {
	public class PageManager : INoxObject, IDisposable {
		public const string ActionEvent = "menu_action";

		public const string RadialGotoEvent = "radial_goto";
		public const string RadialDisplayEvent = "radial_display";

		private readonly EventSubscription[] _events;
		private readonly Client _client;

		public PageManager(Client client) {
			_client = client;
			_events = new[] {
				_client.CoreAPI.EventAPI.Subscribe(ActionEvent, OnAction),
				_client.CoreAPI.EventAPI.Subscribe(RadialDisplayEvent, OnRadialDisplay),
			};
		}

		public static async UniTask<T> GetAssetAsync<T>(ResourceIdentifier path, CancellationToken cancellationToken = default) where T : UnityEngine.Object
			=> await GetCoreAPI().AssetAPI.GetAssetAsync<T>(path, cancellationToken);

		public static IModCoreAPI GetCoreAPI()
#if UNITY_EDITOR
			=> Editor.CoreAPI;
#else
			=> Client.Instance.CoreAPI;
#endif

		public static void SendAction(int menuId, string action, int move = 0, int tab = 0)
			=> GetCoreAPI().EventAPI.Emit(ActionEvent, menuId, action, move, tab);

		public static void SendRadialGoto(int menuId, string path, params object[] args)
			=> GetCoreAPI().EventAPI.Emit(RadialGotoEvent, Wrap(menuId, path, args));

		private static object[] Wrap(int menuId, string key, object[] args) {
			if (args == null || args.Length == 0)
				return new object[] { menuId, key };

			var data = new object[args.Length + 2];
			data[0] = menuId;
			data[1] = key;
			Array.Copy(args, 0, data, 2, args.Length);
			return data;
		}

		private void OnAction(EventData context) {
			if (!context.TryGet(0, out int id) || !context.TryGet(1, out string action)) return;
			var menu = _client.Manager.Get<IMenu>(id);
			if (menu == null) return;

			var tabs = menu.Tabs;
			if (tabs.Length == 0) return;

			context.TryGet(3, out int index);

			var tab = tabs[Math.Clamp(index, 0, tabs.Length - 1)];

			switch (action) {
				case "back":
					tab.History.Back();
					break;
				case "forward":
					tab.History.Forward();
					break;
				case "refresh":
					tab.Reload();
					break;
			}
		}

		private void OnRadialDisplay(EventData context) {
			if (!context.TryGet(0, out int id)) return;
			var menu = _client.Manager.GetRadial(id);
			if (menu == null) return;
			if (!context.TryGet(1, out IRadialPage page)) return;
			menu.Go(page);
		}

		public void Dispose() {
			foreach (var ev in _events)
				_client.CoreAPI.EventAPI.Unsubscribe(ev);
		}
	}
}
