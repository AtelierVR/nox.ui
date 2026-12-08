using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Keyboards {
	[Serializable]
	public sealed class KeyboardRow {
		public List<KeyboardKey> Keys = new();

		public float PadLeft;
		public float PadRight;

		public KeyboardRow() {
		}

		public KeyboardRow(params KeyboardKey[] keys)
			=> Keys = keys == null
				? new List<KeyboardKey>()
				: new List<KeyboardKey>(keys);

		public float Units {
			get {
				var units = PadLeft + PadRight;

				if (Keys == null)
					return units;

				foreach (var key in Keys) {
					if (key != null)
						units += Mathf.Max(0f, key.Units);
				}

				return units;
			}
		}

		public KeyboardRow WithPadding(float left, float right = 0f) {
			PadLeft  = left;
			PadRight = right;

			return this;
		}

		public KeyboardRow Add(params KeyboardKey[] keys) {
			Keys ??= new List<KeyboardKey>();
			Keys.AddRange(keys);

			return this;
		}
	}
}
