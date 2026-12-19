using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.Audio;
using Nox.CCK.Utils;
using Nox.UI.Audio;
using UnityEngine;

namespace Nox.UI.Runtime {
	public class ExternalAudioMenu : MonoBehaviour {
		[Header("Default Source")]
		public AudioSource defaultSource;

		[Header("Generic Sounds")]
		public AudioClip clickSound;
		public AudioClip hoverSound;
		public AudioClip showSound;
		public AudioClip hideSound;
		public AudioClip errorSound;
		public AudioClip successSound;
		public AudioClip warningSound;
		public AudioClip notificationSound;
		public AudioClip notificationSilentSound;
		public AudioClip modalSound;
		public AudioClip grabSound;
		public AudioClip releaseSound;
		public AudioClip playerJoinSound;
		public AudioClip playerLeaveSound;
		public AudioClip recordingStartSound;
		public AudioClip recordingStopSound;

		private const string CHANNEL = "ui";

		private static IAudioAPI Audio
			=> Main.Instance?.CoreAPI?.ModAPI
				?.GetMod("audio")
				?.GetInstance<IAudioAPI>();

		private AudioClip GetClip(MenuSound sound)
			=> sound switch {
				MenuSound.Click              => clickSound,
				MenuSound.Hover              => hoverSound,
				MenuSound.Show               => showSound,
				MenuSound.Hide               => hideSound,
				MenuSound.Error              => errorSound,
				MenuSound.Success            => successSound,
				MenuSound.Warning            => warningSound,
				MenuSound.Notification       => notificationSound,
				MenuSound.NotificationSilent => notificationSilentSound,
				MenuSound.Modal              => modalSound,
				MenuSound.Grab               => grabSound,
				MenuSound.Release            => releaseSound,
				MenuSound.PlayerJoin         => playerJoinSound,
				MenuSound.PlayerLeave        => playerLeaveSound,
				MenuSound.RecordingStart     => recordingStartSound,
				MenuSound.RecordingStop      => recordingStopSound,
				_                            => null
			};

		private AudioPlaybackOptions Options(AudioSource source, float delay)
			=> new() {
				Channel = CHANNEL,
				Source  = source && source.isActiveAndEnabled
					? source
					: null,
				Delay   = delay
			};

		public IAudioPlayback Play(ResourceIdentifier sound, AudioSource source = null, float delay = 0f) {
			var audio = Audio;
			return audio == null
				? NullAudioPlayback.Instance
				: audio.Play(sound, Options(source, delay));
		}

		public IAudioPlayback Play(MenuSound sound, AudioSource source = null, float delay = 0f)
			=> Play(GetClip(sound), source, delay);

		public IAudioPlayback Play(AudioClip clip, AudioSource source = null, float delay = 0f) {
			var audio = Audio;
			if (!clip || audio == null)
				return NullAudioPlayback.Instance;

			return audio.Play(clip, Options(source, delay));
		}
	}

	internal sealed class NullAudioPlayback : IAudioPlayback {
		internal static readonly NullAudioPlayback Instance = new();

		public bool IsEnded
			=> true;

		public bool IsLoop
			=> false;

		public AudioSource Source
			=> null;

		public void Dispose() { }

		public UniTask WhenDone(CancellationToken token = default)
			=> UniTask.CompletedTask;
	}
}
