using UnityEngine;

namespace Nox.UI.Keyboards {
	/// <summary>
	/// Socket the keyboard is attached to when it opens on a field of the panel this component sits on: the
	/// keyboard aligns its own anchor with the socket, so the panel decides where the keys land without the
	/// keyboard knowing what the panel is. The component goes on the root of the panel - a field is found from
	/// its ancestors - and points at the socket, or uses its own transform when it has none.
	/// </summary>
	[AddComponentMenu("Nox/UI/Keyboard/Keyboard Anchor")]
	public sealed class KeyboardAnchor : MonoBehaviour {
		[SerializeField, Tooltip("Socket of the panel. Defaults to this transform.")]
		private Transform _socket;

		/// <summary>Socket the keyboard of the panel is aligned with.</summary>
		public Transform Socket
			=> _socket
				? _socket
				: transform;

		/// <summary>Socket of the panel <paramref name="source"/> belongs to, or <c>null</c> when it has none.</summary>
		public static Transform Of(Transform source)
			=> source
				? source.GetComponentInParent<KeyboardAnchor>(true)
					?.Socket
				: null;
	}
}
