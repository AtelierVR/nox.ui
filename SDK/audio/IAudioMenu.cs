using Nox.Audio;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.UI.Audio {
	public enum MenuSound {
		Click,
		Hover,
		Show,
		Hide,
		Error,
		Success,
		Warning,
		Notification,
		NotificationSilent,
		Modal,
		Grab,
		Release,
		PlayerJoin,
		PlayerLeave,
		RecordingStart,
		RecordingStop
	}

	public interface IAudioMenu : IMenu {
		public IAudioPlayback Play(ResourceIdentifier sound, AudioSource source = null, float delay = 0f);

		public IAudioPlayback Play(MenuSound sound, AudioSource source = null, float delay = 0f);

		public IAudioPlayback Play(AudioClip clip, AudioSource source = null, float delay = 0f);
	}
}
