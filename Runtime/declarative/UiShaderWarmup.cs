using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Compiles the pipeline states the UI shaders use, one material per frame, instead of letting the
	/// first panel that draws them pay for it: a GPU capture showed 400-1600 ms of device wait (render
	/// thread idle in <c>Gfx.WaitForGfxCommandsFromMainThread</c>) on the first use of a material after
	/// an asset load.
	/// </summary>
	internal static class UiShaderWarmup {
		private static readonly string[] Shaders = {
			"Nox/UI Face",
			"Nox/UI Border",
			"Custom/FluidBackground",
			"TextMeshPro/Distance Field",
			"Sprites/Default",
			"UI/Default"
		};

		private static bool _ran;

		public static void Run() {
			if (_ran)
				return;

			_ran = true;
			RunAsync(Application.exitCancellationToken).Forget();
		}

		private static async UniTaskVoid RunAsync(CancellationToken token) {
			// Let the first frames of the load settle before adding GPU work.
			await UniTask.NextFrame(token);

			var target  = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32);
			var created = new List<Material>();

			try {
				foreach (var name in Shaders) {
					if (token.IsCancellationRequested)
						return;

					var shader = Shader.Find(name);

					if (!shader)
						continue;

					var material = new Material(shader) {
						name      = $"warmup:{name}",
						hideFlags = HideFlags.HideAndDontSave
					};

					created.Add(material);

					Warm(target, material);

					await UniTask.NextFrame(token);
				}

				var font = TMPro.TMP_Settings.defaultFontAsset;

				if (font && font.material) {
					Warm(target, font.material);
					await UniTask.NextFrame(token);
				}
			} finally {
				foreach (var material in created)
					if (material)
						UnityEngine.Object.Destroy(material);

				RenderTexture.ReleaseTemporary(target);
			}
		}

		/// <summary>Draws the material once into a 4x4 target: that is what creates its pipeline state.</summary>
		private static void Warm(RenderTexture target, Material material) {
			try {
				var previous = RenderTexture.active;

				Graphics.Blit(Texture2D.whiteTexture, target, material);
				RenderTexture.active = previous;
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiShaderWarmup));
			}
		}
	}
}
