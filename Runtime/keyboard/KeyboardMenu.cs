using UnityEngine;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// Menu of the on-screen keyboard: it is its own menu (its own prefab) and shows the
	/// <see cref="KeyboardDocument"/> page. It is closed, not destroyed, when dismissed.
	/// </summary>
	public sealed class KeyboardMenu : Runtime.Menu {
		[SerializeField] private string path = KeyboardDocument.DOCUMENT_KEY;

		private void Awake()
			=> defaultPath = path;
	}
}
