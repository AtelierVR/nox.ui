using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using TMPro;
using UnityEngine;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Text fed by a provider: the provider is asked at the interval the element declared, and never in
	/// between. The wait between two reads is a delay, not a per-frame check.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiLiveText : MonoBehaviour {
		public Func<string> Provider;
		public float Interval = 0.25f;

		private TextMeshProUGUI _text;
		private CancellationTokenSource _loop;

		private void Awake()
			=> _text = GetComponent<TextMeshProUGUI>();

		private void OnEnable() {
			if (!_loop?.IsCancellationRequested == true)
				return;

			_loop?.Dispose();
			_loop = new CancellationTokenSource();
			Loop(_loop.Token).Forget();
		}

		private void OnDisable() {
			UiAnim.Stop(ref _loop);
			_loop = null;
		}

		private async UniTaskVoid Loop(CancellationToken token) {
			try {
				while (!token.IsCancellationRequested) {
					if (_text && Provider != null) {
						var value = Provider();

						if (_text.text != value)
							_text.text = value;
					}

					await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, Interval)), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, token);
				}
			} catch (OperationCanceledException) {
				// The element went away.
			}
		}
	}

	internal sealed class LiveHandler : UiElementHandler {
		public override string Tag
			=> "live";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("live", context.Container);
			var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
			text.raycastTarget    = false;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var text = context.GameObject.GetOrAddComponent<TextMeshProUGUI>();
			text.fontSize         = context.Num("size", 18f);
			text.color            = context.ColorOf("color") ?? Color.white;
			text.alignment        = UiElementsBuiltin.ToTextAlignment(context.AnchorOf("align", TextAnchor.MiddleCenter));
			text.textWrappingMode = context.Flag("wrap", true)
				? TextWrappingModes.Normal
				: TextWrappingModes.NoWrap;
			text.raycastTarget = false;

			var live = context.GameObject.GetOrAddComponent<UiLiveText>();
			live.Provider = context.Value("provider") as Func<string>;
			live.Interval = context.Num("interval", 0.25f);
		}
	}
}
