using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Blinking bar of a caret, drawn over a text at the index the field writes at. A caret character would
	/// push the text aside and would not blink: the bar is placed on the text measure instead, so it sits
	/// exactly where the caret of the field sits.
	/// </summary>
	public sealed class UiTextCaret : MonoBehaviour {
		public TMP_Text Label;
		public Image Bar;
		public int Index;
		public float Width = 2f;
		public Color BaseColor = Color.white;

		private RectTransform _rect;
		private int _placedIndex = -1;
		private string _placedText;
		private float _placedWidth = -1f;
		private float _placedSize = -1f;
		private Vector2 _offset;
		private bool _visible;

		private CancellationTokenSource _blink;

		private void OnEnable() {
			_visible = true;
			_placedIndex = -1;
			_placedText = null;

			Refresh();
			UiAnim.Stop(ref _blink);
			_blink = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			Blink(_blink.Token).Forget();
		}

		private void OnDisable() {
			UiAnim.Stop(ref _blink);
			_placedIndex = -1;
			_placedText = null;
		}

		/// <summary>
		/// Measures and places the bar when the text, the index or the font changed, then applies the blink
		/// state. Called by the handler on every tree update and by the blink loop.
		/// </summary>
		public void Refresh() {
			if (!Label || !Bar)
				return;

			if (!_rect)
				_rect = (RectTransform)transform;

			if (!_rect)
				return;

			var text  = Label.text;
			var size  = Label.fontSize;
			var stale = _placedIndex != Index || _placedText != text || !Mathf.Approximately(_placedSize, size) || !Mathf.Approximately(_placedWidth, Width);

			if (stale) {
				_placedIndex = Index;
				_placedText  = text;
				_placedSize  = size;
				_placedWidth = Width;

				Measure();
				Place();
			}

			Apply();
		}

		private async UniTaskVoid Blink(CancellationToken token) {
			var delay = TimeSpan.FromSeconds(0.5);

			while (!token.IsCancellationRequested) {
				var stopped = await UniTask.Delay(delay, DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, token).SuppressCancellationThrow();

				if (stopped || token.IsCancellationRequested)
					return;

				_visible = !_visible;
				Refresh();
			}
		}

		/// <summary>Left edge of the caret and bottom of its line, in the space of the text it sits on.</summary>
		private void Measure() {
			Label.ForceMeshUpdate();

			var info = Label.textInfo;
			var count = info.characterCount;

			if (count == 0) {
				_offset = new Vector2(0f, -Label.fontSize * 0.5f);
				return;
			}

			var index = Mathf.Clamp(Index, 0, count);
			var glyph = info.characterInfo[Mathf.Min(index, count - 1)];
			var x = index < count
				? glyph.origin
				: glyph.xAdvance;

			_offset = new Vector2(x, glyph.bottomLeft.y);
		}

		private void Place() {
			var height = Mathf.Max(1f, Label.fontSize * 1.15f);

			if (transform.parent != Label.transform)
				transform.SetParent(Label.transform, false);

			_rect.anchorMin = new Vector2(0.5f, 0.5f);
			_rect.anchorMax = new Vector2(0.5f, 0.5f);
			_rect.pivot     = new Vector2(0f, 0f);
			_rect.sizeDelta = new Vector2(Width, height);
			_rect.anchoredPosition = _offset;
		}

		private void Apply() {
			var color = BaseColor;
			color.a *= _visible
				? 1f
				: 0f;

			if (Bar.color != color)
				Bar.color = color;
		}
	}

	internal sealed class CaretHandler : UiElementHandler {
		public override string Tag
			=> "caret";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("caret", context.Container);

			var bar = rect.gameObject.AddComponent<Image>();
			bar.raycastTarget = false;

			rect.gameObject.AddComponent<UiTextCaret>();

			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var rect = context.Rect;

			if (!rect || !rect.parent)
				return;

			var label = rect.parent.GetComponentInChildren<TMP_Text>(true);

			var caret = context.GameObject.GetOrAddComponent<UiTextCaret>();
			var bar = context.GameObject.GetComponent<Image>();

			caret.Label = label;
			caret.Bar = bar;
			caret.Index = Mathf.RoundToInt(context.Num("index", 0f));
			caret.BaseColor = context.ColorOf("color") ?? Color.white;
			caret.Width = context.Num("caret-width", 2f);
			caret.Refresh();
		}
	}
}
