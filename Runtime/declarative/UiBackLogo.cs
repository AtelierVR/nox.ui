using Nox.UI.Declarative;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Runtime {
	[ExecuteAlways]
	[DisallowMultipleComponent]
	[AddComponentMenu("Nox/UI/Back Logo")]
	public class UiBackLogo : MonoBehaviour {
		[SerializeField] private string texture = "icons/logo";
		[SerializeField, Tooltip("Depth of the logo, in the units of the canvas, past the backgrounds.")]
		private float depth = 2f;
		[SerializeField, Range(0f, 1f), Tooltip("Height of the logo as a fraction of the height of the rect it is drawn in.")]
		private float height = 0.38f;
		[SerializeField, Range(0f, 1f)] private float alpha = 0.9f;

		private static Sprite _sprite;

		private Image _image;

		private void OnEnable()
			=> Apply();

		/// <summary>The rect holding the logo was laid out again: its size follows it.</summary>
		private void OnRectTransformDimensionsChange()
			=> Apply();

		private void OnDisable() {

			if (_image)
				_image.gameObject.SetActive(false);
		}

		private void Apply() {
			Ensure();

			if (!_image)
				return;

			var host = ((RectTransform)transform).rect;
			var size = Mathf.Max(1f, height * host.height);

			_image.rectTransform.sizeDelta     = new Vector2(size, size);
			_image.rectTransform.localPosition = new Vector3(0f, 0f, depth);
		}

		private void Ensure() {
			if (_image) {
				if (!_image.gameObject.activeSelf)
					_image.gameObject.SetActive(true);

				return;
			}

			var gameObject = new GameObject("[logo]", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)) {
				layer = this.gameObject.layer
			};

			var rect = (RectTransform)gameObject.transform;
			rect.SetParent(transform, false);
			rect.SetAsFirstSibling();
			rect.anchorMin     = Vector2.one * 0.5f;
			rect.anchorMax     = Vector2.one * 0.5f;
			rect.pivot         = Vector2.one * 0.5f;
			rect.sizeDelta     = Vector2.one * 100f;
			rect.localPosition = new Vector3(0f, 0f, depth);
			rect.localRotation = Quaternion.Euler(0f, 180f, 0f);
			rect.localScale    = Vector3.one;

			var layout = gameObject.AddComponent<LayoutElement>();
			layout.ignoreLayout = true;

			_image = gameObject.GetComponent<Image>();
			_image.raycastTarget  = false;
			_image.preserveAspect = true;
			_image.color          = new Color(1f, 1f, 1f, alpha);
			_image.sprite         = Logo();

			if (!UiDepth.IsOverlay(transform))
				_image.material = UiDepth.Logo();
		}

		private static Sprite Logo() {
			if (_sprite)
				return _sprite;

			var source = Resources.Load<Texture2D>("icons/logo");

			if (!source)
				return null;

			_sprite = Sprite.Create(source, new Rect(0f, 0f, source.width, source.height), Vector2.one * 0.5f, 100f);
			return _sprite;
		}
	}
}
