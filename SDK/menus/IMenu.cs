using Nox.UI.Declarative;

namespace Nox.UI {
	/// <summary>
	/// Interface for a menu in the UI.
	/// </summary>
	public interface IMenu {
		/// <summary>
		/// Get the unique identifier of the menu.
		/// </summary>
		/// <returns></returns>
		public int Id { get; }

		/// <summary>
		/// Provider the menu was built for: the component holding the platform side of the panel, and the
		/// implementer of the interfaces a document reads from it.
		/// </summary>
		public IMenuProvider Provider { get; }

		/// <summary>
		/// Tabs currently open in the menu.
		/// </summary>
		public ITab[] Tabs { get; }

		/// <summary>Parts of the menu ("main" is the navigation bar), each filled by the compatible documents.</summary>
		public IPart[] Parts { get; }

		/// <summary>
		/// Open a tab for the given context and return it.
		/// </summary>
		/// <param name="context"></param>
		public ITab OpenTab(IContext context);

		/// <summary>
		/// Get if the menu is displayed or not.
		/// </summary>
		/// <returns></returns>
		public bool Active { get; set;  }

		/// <summary>
		/// Show the menu (it may have been closed with <see cref="Close"/>).
		/// </summary>
		public void Open();

		/// <summary>
		/// Close the menu: it is hidden, not destroyed, so its pages stay alive.
		/// </summary>
		public void Close();

		/// <summary>
		/// Close the menu and remove it from the UI.
		/// </summary>
		public void Dispose();


	}
}
