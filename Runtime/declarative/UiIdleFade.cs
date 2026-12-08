using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Fades a part of the chrome out once the pointer stops moving on the page (see
	/// <see cref="UiIdleGroup"/>), and back in as soon as it moves again. It stays on screen while a
	/// pointer rests on a control of the page, and <see cref="Keep"/> can pin it visible regardless of
	/// the idle state (a paused video keeps its play button, for instance).
	/// <para>
	/// The group pushes its state changes here, and a transition only runs while the alpha moves: a settled
	/// chrome costs nothing, where a <c>LateUpdate</c> read the idle state on every frame.
	/// </para>
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiIdleFade : MonoBehaviour {
		/// <summary>Idle time, in seconds, before the element fades out.</summary>
		public float Delay = 2f;

		/// <summary>Duration of the fade, in seconds.</summary>
		public float Speed = 0.25f;

		/// <summary>Optional provider pinning the element visible when it returns true.</summary>
		public Func<bool> Keep;

		public CanvasGroup Group;

		private const float KEEP_POLL = 0.25f;

		private UiIdleGroup _source;
		private CancellationTokenSource _pending;
		private CancellationTokenSource _fade;

		public void Refresh() {
			if (!Group)
				Group = gameObject.GetOrAddComponent<CanvasGroup>();

			_source = UiIdleGroup.Find(transform.parent);

			if (!_source)
				_source = UiIdleGroup.Find(transform);
		}

		private void OnEnable() {
			Refresh();
			_source?.Register(this);
			OnIdleChanged();
		}

		private void OnDisable() {
			_source?.Unregister(this);
			Stop();
		}

		private void Stop() {
			UiAnim.Stop(ref _pending);
			UiAnim.Stop(ref _fade);
		}

		internal void OnIdleChanged() {
			if (!Group)
				Group = gameObject.GetOrAddComponent<CanvasGroup>();

			if (!_source)
				Refresh();

			Stop();

			if (Wanted()) {
				Fade(1f);
				return;
			}

			_pending = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			HideLater(_pending.Token).Forget();
		}

		private bool Wanted() {
			if (Keep != null && Keep())
				return true;

			return _source && (_source.Busy || _source.Hovered);
		}

		private async UniTaskVoid HideLater(CancellationToken token) {
			var elapsed = _source
				? Time.unscaledTime - _source.LastActivity
				: Delay;

			var left = Delay - elapsed;

			if (left > 0f) {
				var stopped = await UniTask
					.Delay(TimeSpan.FromSeconds(left), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, token)
					.SuppressCancellationThrow();

				if (stopped || token.IsCancellationRequested)
					return;
			}

			Fade(0f);

			if (Keep != null)
				WatchKeep(token).Forget();
		}

		private async UniTaskVoid WatchKeep(CancellationToken token) {
			while (!token.IsCancellationRequested) {
				var stopped = await UniTask
					.Delay(TimeSpan.FromSeconds(KEEP_POLL), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, token)
					.SuppressCancellationThrow();

				if (stopped || token.IsCancellationRequested)
					return;

				if (Keep == null || !Keep())
					continue;

				Stop();
				Fade(1f);
				return;
			}
		}

		private void Fade(float target)
			=> UiAnim.Run(this, ref _fade, () => Step(target));

		private bool Step(float target) {
			if (!Group)
				return false;

			var alpha = Mathf.MoveTowards(Group.alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, Speed));

			if (!Mathf.Approximately(Group.alpha, alpha))
				Group.alpha = alpha;

			var clickable = Group.alpha > 0.5f;

			if (Group.blocksRaycasts != clickable)
				Group.blocksRaycasts = clickable;

			if (Group.interactable != clickable)
				Group.interactable = clickable;

			return !Mathf.Approximately(Group.alpha, target);
		}
	}
}
