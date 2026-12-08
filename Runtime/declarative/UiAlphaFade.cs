using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	/// <summary>
	/// Soft alpha mask on one side of a picture: over <see cref="Width"/> pixels from its edge the
	/// vertices lose their opacity, so the picture dissolves into whatever is behind it instead of
	/// ending on a hard cut. No colour is drawn, the pixels of the UI under it stay visible.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiAlphaFade : BaseMeshEffect {
		/// <summary>Width of the fade, from the edge of the picture.</summary>
		public float Width = 160f;

		/// <summary>Fade the right edge instead of the left one.</summary>
		public bool Right = true;

		private RectTransform _rect;

		/// <summary>Rewrites the vertices: the row was rendered again or the picture changed.</summary>
		public void Refresh()
			=> Dirty();

		public override void ModifyMesh(VertexHelper vh) {
			if (!IsActive() || Width <= 0f)
				return;

			if (!_rect)
				_rect = transform as RectTransform;

			if (!_rect)
				return;

			var area = _rect.rect;
			var edge = Right ? area.xMax : area.xMin;
			var vertex = default(UIVertex);

			for (var i = 0; i < vh.currentVertCount; i++) {
				vh.PopulateUIVertex(ref vertex, i);

				var distance = Right
					? edge - vertex.position.x
					: vertex.position.x - edge;
				var color = vertex.color;

				color.a = (byte)(color.a * Mathf.Clamp01(distance / Width));
				vertex.color = color;

				vh.SetUIVertex(vertex, i);
			}
		}

		protected override void OnEnable() {
			base.OnEnable();
			Dirty();
		}

		protected override void OnDisable() {
			base.OnDisable();
			Dirty();
		}

		private void Dirty() {
			if (graphic)
				graphic.SetVerticesDirty();
		}
	}
}
