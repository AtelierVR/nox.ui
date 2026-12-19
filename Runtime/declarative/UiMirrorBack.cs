using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nox.UI.Runtime {
	public sealed class UiMirrorBack : MonoBehaviour {
		private const string LOGO_RESOURCE = "icons/logo";
		private const float LOGO_HEIGHT = 0.38f;
		private const float LOGO_ALPHA = 0.9f;

		private static readonly int UiMask = Layers.MaskBits(Layers.Ui);

		private static Material _material;
		private static Mesh _quad;

		private Canvas _canvas;
		private MeshRenderer _renderer;

		private void Awake() {
			_canvas = GetComponentInParent<Canvas>();
			Build();
		}

		private void OnEnable() {
			RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
			RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
		}

		private void OnDisable() {
			RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
			RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

			if (_renderer)
				_renderer.enabled = false;
		}

		private void OnDestroy() {
			if (_renderer)
				_renderer.gameObject.Destroy();

			_renderer = null;
		}

		private void OnRectTransformDimensionsChange() {
			if (_renderer)
				Place();
		}

		private void Build() {
			if (_renderer || transform is not RectTransform rect)
				return;

			var material = Material();
			if (!material)
				return;

			var owner = new GameObject("[mirror back]", typeof(MeshFilter), typeof(MeshRenderer)) {
				layer     = 0,
				hideFlags = HideFlags.HideAndDontSave
			};

			owner.transform.SetParent(rect, false);
			owner.GetOrAddComponent<MeshFilter>().sharedMesh = Quad();

			_renderer = owner.GetComponent<MeshRenderer>();
			_renderer.sharedMaterial        = material;
			_renderer.enabled               = false;
			_renderer.shadowCastingMode     = ShadowCastingMode.Off;
			_renderer.receiveShadows        = false;
			_renderer.lightProbeUsage       = LightProbeUsage.Off;
			_renderer.reflectionProbeUsage  = ReflectionProbeUsage.Off;

			Place();
		}

		private void Place() {
			if (!_renderer || transform is not RectTransform rect)
				return;

			var area = rect.rect;
			var size = Mathf.Max(1f, LOGO_HEIGHT * area.height);

			_renderer.transform.localPosition = new Vector3(area.center.x, area.center.y, 0f);
			_renderer.transform.localRotation = Quaternion.identity;
			_renderer.transform.localScale    = new Vector3(size, size, 1f);
		}

		private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera) {
			if (_renderer)
				_renderer.enabled = Draws(camera);
		}

		private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera) {
			if (_renderer)
				_renderer.enabled = false;
		}

		private bool Draws(Camera camera) {
			if (!camera || !_canvas || !_canvas.isActiveAndEnabled)
				return false;

			if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay)
				return false;

			return (camera.cullingMask & UiMask) == 0;
		}

		private static Mesh Quad() {
			if (_quad)
				return _quad;

			_quad = new Mesh {
				name = "Nox UI Mirror Back",
				hideFlags = HideFlags.DontSave,
				vertices = new[] {
					new Vector3(-0.5f, -0.5f, 0f),
					new Vector3(-0.5f, 0.5f, 0f),
					new Vector3(0.5f, 0.5f, 0f),
					new Vector3(0.5f, -0.5f, 0f)
				},
				uv = new[] {
					new Vector2(0f, 0f),
					new Vector2(0f, 1f),
					new Vector2(1f, 1f),
					new Vector2(1f, 0f)
				},
				colors = new[] {
					Color.white,
					Color.white,
					Color.white,
					Color.white
				},
				triangles = new[] {
					0,
					1,
					2,
					0,
					2,
					3
				}
			};
			_quad.RecalculateBounds();

			return _quad;
		}

		private static Material Material() {
			if (_material)
				return _material;

			var shader = Shader.Find("Nox/UI Face");
			if (!shader)
				return null;

			_material = new Material(shader) {
				name             = "Nox UI Mirror Back",
				hideFlags        = HideFlags.DontSave,
				enableInstancing = true
			};
			_material.SetFloat("_Cull", 0f);
			_material.SetFloat("_ZWrite", 0f);
			_material.SetColor("_Color", new Color(1f, 1f, 1f, LOGO_ALPHA));
			_material.mainTexture = Resources.Load<Texture2D>(LOGO_RESOURCE);

			return _material;
		}
	}
}
