using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiFlash : MonoBehaviour {
		private const string LAYER = "flash";

		public float Duration = 0.24f;

		public Color Color = Color.white;

		public float Token;

		private Image _image;

		private float _time;

		private bool _playing;

		private float _lastToken = float.NaN;

		public void Play() {
			if (Token == _lastToken)
				return;

			_lastToken = Token;

			if (Mathf.Approximately(Token, 0f))
				return;

			Ensure();

			_time    = 0f;
			_playing = true;
			enabled  = true;
		}

		private void OnEnable() {
			Ensure();
			Paint(0f);
		}

		private void Update() {
			if (!_playing) {
				Paint(0f);
				return;
			}

			_time += Time.unscaledDeltaTime;

			var ratio = Duration > 0f
				? 1f - Mathf.Clamp01(_time / Duration)
				: 0f;

			Paint(ratio);

			if (ratio > 0f)
				return;

			_playing = false;
			enabled  = false;
		}

		private void OnDisable()
			=> Paint(0f);

		private void Paint(float alpha) {
			if (_image == null)
				return;

			var color = new Color(Color.r, Color.g, Color.b, Color.a * alpha);

			if (_image.color != color)
				_image.color = color;
		}

		private void Ensure() {
			if (_image != null)
				return;

			var existing = transform.Find(LAYER) as RectTransform;

			if (existing == null) {
				var host = new GameObject(LAYER, typeof(RectTransform));

				existing = (RectTransform)host.transform;
				existing.SetParent(transform, false);
				host.layer = transform.gameObject.layer;
				existing.anchorMin = Vector2.zero;
				existing.anchorMax = Vector2.one;
				existing.offsetMin = Vector2.zero;
				existing.offsetMax = Vector2.zero;

				host.AddComponent<LayoutElement>().ignoreLayout = true;
			}

			_image = existing.GetComponent<Image>() ?? existing.gameObject.AddComponent<Image>();
			_image.raycastTarget = false;
			_image.enabled       = true;
		}
	}
}
