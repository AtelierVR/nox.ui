using System;
using System.Collections.Generic;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	internal static class UiScheduler {
		private static readonly List<UiInstance> Dirty = new();
		private static readonly List<UiApp> Roots = new();
		private static UiSchedulerHost _host;

		public static void Invalidate(UiInstance instance) {
			if (instance == null || instance.Destroyed)
				return;

			if (!Dirty.Contains(instance))
				Dirty.Add(instance);

			EnsureHost();
		}

		public static void InvalidateRoot(UiApp app) {
			if (app == null)
				return;

			if (!Roots.Contains(app))
				Roots.Add(app);

			EnsureHost();
		}

		public static void Release(UiApp app)
			=> Roots.Remove(app);

		/// <summary>
		/// Time one flush may spend before the rest waits for the next frame. A big tree used to be mounted
		/// or re-rendered entirely in the frame that asked for it (a capture showed a single component
		/// render at 69 ms): with a budget the same work is spread, and only very large trees ever see it.
		/// </summary>
		private const double FRAME_BUDGET_MS = 4.0;

		public static void Flush() {
			var deadline = Time.realtimeSinceStartupAsDouble + FRAME_BUDGET_MS / 1000.0;

			while (Roots.Count > 0) {
				var root = Roots[0];
				Roots.RemoveAt(0);

				if (root == null)
					continue;

				try {
					root.Reconcile();
				} catch (Exception exception) {
					Logger.LogException(exception, tag: nameof(UiScheduler));
				}

				if (Time.realtimeSinceStartupAsDouble >= deadline)
					return;
			}

			while (Dirty.Count > 0) {
				var instance = Dirty[0];
				Dirty.RemoveAt(0);

				if (instance == null || instance.Destroyed)
					continue;

				try {
					UiReconciler.RenderComponent(instance);
				} catch (Exception exception) {
					Logger.LogException(exception, tag: nameof(UiScheduler));
				}

				if (Time.realtimeSinceStartupAsDouble >= deadline)
					return;
			}
		}

		private static void EnsureHost() {
			if (_host)
				return;

			var gameObject = new GameObject("[ui-scheduler]") { hideFlags = HideFlags.HideAndDontSave };

			if (Application.isPlaying)
				UnityEngine.Object.DontDestroyOnLoad(gameObject);

			_host = gameObject.AddComponent<UiSchedulerHost>();
		}

		/// <summary>Makes sure the host exists, without invalidating anything: an element needs a tick.</summary>
		internal static void Wake()
			=> EnsureHost();
	}

	internal sealed class UiSchedulerHost : MonoBehaviour {
		private void Update()
			=> UiScheduler.Flush();
	}
}
