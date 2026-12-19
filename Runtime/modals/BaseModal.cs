using System.Linq;
using Nox.CCK.Utils;
using Nox.UI.Audio;
using Nox.UI.modals;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.UI.Runtime {
	public sealed class BaseModal : MonoBehaviour, IModal {
		public GameObject content;
		public IModalMenu Menu;

		/// <inheritdoc/>
		public bool Closable { get; set; } = true;

		public void Close() {
			InternalClose();
			OnClose.Invoke();
		}

		private void InternalClose() {
			gameObject.SetActive(false);
			if (Menu == null)
				return;
			var modals = Menu.GetModals();
			var active = modals.Any(m => m.IsOpen());
			Menu.SetActiveForeground(active);
		}

		public void Show() {
			gameObject.SetActive(true);
			transform.SetAsLastSibling();
			Menu.SetActiveForeground(true);

			if (Menu is IAudioMenu audio)
				audio.Play(MenuSound.Modal);

			OnOpen.Invoke();
		}

		public bool IsOpen()
			=> gameObject.activeSelf;

		public IModalMenu GetMenu()
			=> Menu;

		public GameObject GetContent()
			=> content;

		private void OnDestroy()
			=> Dispose();

		public void Dispose() {
			InternalClose();
			Menu?.UnregisterModal(this);
			Menu = null;
			gameObject.Destroy();
		}

		public UnityEvent OnClose { get; } = new();
		public UnityEvent OnOpen { get; } = new();

		public void OnCloseClicked()
			=> Dispose();

		public void Attach(IModalMenu menu) {
			if (Menu == menu)
				return;
			Menu?.UnregisterModal(this);
			Menu = menu;
			Menu?.RegisterModal(this);
		}
	}
}
