using System.Collections.Generic;
using System.Text;

namespace Nox.UI.Keyboards {
	public static class KeyboardDeadKeys {
		private static readonly Dictionary<string, string> Marks = new() {
			{ "~", "\u0303" },
			{ "^", "\u0302" },
			{ "¨", "\u0308" },
			{ "`", "\u0300" },
			{ "´", "\u0301" }
		};

		public static bool IsDead(string value)
			=> !string.IsNullOrEmpty(value) && Marks.ContainsKey(value);

		public static bool TryCombine(string dead, string next, out string result) {
			result = null;

			if (!Marks.TryGetValue(dead ?? string.Empty, out var mark))
				return false;

			if (string.IsNullOrEmpty(next) || next.Length != 1)
				return false;

			var combined = (next + mark).Normalize(NormalizationForm.FormC);

			if (combined.Length != 1 || combined[0] == next[0])
				return false;

			result = combined;

			return true;
		}
	}
}
