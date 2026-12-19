using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.Audio;
using Nox.CCK.Theme;
using Nox.CCK.Utils;
using Nox.UI.Audio;
using Nox.UI.modals;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Nox.UI.Runtime {
	public sealed class MainMenu : Menu, INoxObject, IModalMenu, IAudioMenu {
		[Header("Menu Settings")]
		public string defaultKey = HomeDocument.GetStaticKey();

		[Header("References")]
		public RectTransform contentContainer;
		public RectTransform modalContainer;
		public ExternalAudioMenu audioMenu;

		protected override RectTransform Host
			=> contentContainer;





		protected override void Start() {
			if (!string.IsNullOrEmpty(defaultKey))
				defaultPath = defaultKey;

			UpdateForeground();
			StartAsync(this.GetCancellationTokenOnDestroy()).Forget();
			base.Start();
		}

		private async UniTask StartAsync(CancellationToken cancellationToken) {

			await UniTask.NextFrame(cancellationToken: cancellationToken);
			UpdateLayout.UpdateImmediate(gameObject);
			await UniTask.NextFrame(cancellationToken: cancellationToken);
			UpdateLayout.UpdateImmediate(gameObject);

			RaycastTrimmer.Trim(gameObject);

			gameObject.GetOrAddComponent<ThemedRoot>();
		}

		private bool _shown;

		public override bool Active {
			get => Provider != null
				? Provider.Active
				: base.Active;
			set {
				if (Provider == null) {
					base.Active = value;
					return;
				}

				if (Provider.Active == value)
					return;

				Provider.Active = value;

				if (value)
					_shown = true;
				else if (!_shown)
					return;

				Play(value ? MenuSound.Show : MenuSound.Hide);
			}
		}



		public bool activeForeground;
		public IModal[] Modals = Array.Empty<IModal>();

		/// <summary>Reference key of the veils a page and the zones of the orbiters bring with them.</summary>
		private const string FOREGROUND = "foreground";

		/// <summary>Reference key of the transparent layer that catches the click meant for what it covers.</summary>
		private const string INTERACTION = "modal_interaction";

		public RectTransform GetModalContainer()
			=> modalContainer;

		public bool GetActiveForeground()
			=> activeForeground;

		/// <summary>
		/// Shows or hides what covers the menu while a modal is open: the veils of the page, the veils of the orbiter
		/// zones, and the transparent layer that dismisses a closable modal.
		/// <para>
		/// Everything about a veil is authored, not built here: its colour, its shape, the corner it is rounded with,
		/// the raycasts it keeps (<see cref="RaycastBlocker"/>) and the click that dismisses (<see cref="ModalDismiss"/>)
		/// live in <c>foreground.prefab</c> and in the menu prefab. A zone with nothing to click simply has no veil.
		/// </para>
		/// </summary>
		private void UpdateForeground() {
			foreach (var go in Reference.GetReferences(FOREGROUND, gameObject))
				if (go)
					go.SetActive(activeForeground);

			foreach (var go in Reference.GetReferences(INTERACTION, gameObject)) {
				if (!go)
					continue;

				if (!modalContainer || go.transform.parent != modalContainer.parent)
					go.transform.SetAsLastSibling();

				go.SetActive(activeForeground);
			}
		}

		public void SetActiveForeground(bool active) {
			activeForeground = active;
			UpdateForeground();
		}

		public IModal[] GetModals()
			=> Modals;

		public void RegisterModal(IModal modal) {
			if (modal == null)
				return;
			Client.CoreAPI.LoggerAPI.LogDebug($"Registering modal '{modal}' to menu '{Id}'", modal is Object o ? o : modal.GetContent());
			var list = Modals.ToList();
			if (!list.Contains(modal))
				list.Add(modal);
			Modals = list.ToArray();
		}

		public void UnregisterModal(IModal modal) {
			if (modal == null)
				return;
			Client.CoreAPI.LoggerAPI.LogDebug($"Unregistering modal '{modal}' from menu '{Id}'", modal is Object o ? o : modal.GetContent());
			var list = Modals.ToList();
			if (list.Contains(modal))
				list.Remove(modal);
			Modals = list.ToArray();
		}

		public IAudioPlayback Play(ResourceIdentifier sound, AudioSource source = null, float delay = 0f)
			=> audioMenu
				? audioMenu.Play(sound, source, delay)
				: NullAudioPlayback.Instance;

		public IAudioPlayback Play(MenuSound sound, AudioSource source = null, float delay = 0f)
			=> audioMenu
				? audioMenu.Play(sound, source, delay)
				: NullAudioPlayback.Instance;

		public IAudioPlayback Play(AudioClip clip, AudioSource source = null, float delay = 0f)
			=> audioMenu
				? audioMenu.Play(clip, source, delay)
				: NullAudioPlayback.Instance;
	}
}
