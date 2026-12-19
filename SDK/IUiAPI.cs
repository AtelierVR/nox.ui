using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.UI.Declarative;
using Nox.UI.modals;
using UnityEngine;

namespace Nox.UI {
	/// <summary>
	/// Interface for the UI API, providing methods to manage menus.
	/// </summary>
	public interface IUiAPI {
		/// <summary>
		/// Registry of the declarative documents other mods can provide as pages.
		/// </summary>
		public IDocumentRegistry Documents { get; }

		/// <summary>
		/// Gets a menu by its ID.
		/// </summary>
		/// <param name="id"></param>
		/// <typeparam name="T"></typeparam>
		/// <returns></returns>
		public T Get<T>(int id) where T : IMenu;

		/// <summary>
		/// Checks if a menu exists in the manager.
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		public bool Has(int id);

		/// <summary>
		/// Adds a menu to the manager.
		/// </summary>
		/// <param name="menu"></param>
		public void Add(IMenu menu);

		/// <summary>
		/// Removes a menu from the manager by its ID.
		/// </summary>
		/// <param name="id"></param>
		public void Remove(int id);

		/// <summary>
		/// Create a main default menu.
		/// </summary>
		/// <param name="container"></param>
		/// <param name="cancellationToken">Cancels the creation (the avatar swapped, the rig was disposed...).</param>
		/// <returns></returns>
		public UniTask<IMenu> Make(IMenuProvider container, CancellationToken cancellationToken = default);

		/// <summary>
		/// Create a radial menu.
		/// </summary>
		/// <param name="container"></param>
		/// <returns></returns>
		public UniTask<IRadialMenu> MakeRadial(IRadialMenuProvider container, CancellationToken cancellationToken = default);

		/// <summary>
		/// Opens the document registered under the specified key in the menu with the specified ID.
		/// </summary>
		/// <param name="menuId"></param>
		/// <param name="key"></param>
		/// <param name="args"></param>
		public void Navigate(int menuId, string path, params (string key, object value)[] arguments);

		public bool NavigateActive(string path, params (string key, object value)[] arguments);

		public IUiView MakeView(RectTransform root, bool themed);

		/// <summary>
		/// Sends an action event to the menu with the specified ID.
		/// </summary>
		/// <param name="menuId"></param>
		/// <param name="action"></param>
		/// <param name="move"></param>
		public void SendAction(int menuId, string action, int move = 0, int tab = 0);

		/// <summary>
		/// Creates a new modal builder instance.
		/// </summary>
		/// <param name="menu"></param>
		/// <returns></returns>
		public IModalBuilder MakeModal(IMenu menu);
	}
}
