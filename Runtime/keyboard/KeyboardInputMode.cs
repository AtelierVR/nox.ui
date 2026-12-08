using System.Text;

namespace Nox.UI.Keyboards {
	public static class KeyboardInputModes {
		public static readonly KeyboardInputMode[] All = {
			KeyboardInputMode.Text,
			KeyboardInputMode.Password,
			KeyboardInputMode.Number,
			KeyboardInputMode.Decimal,
			KeyboardInputMode.Phone,
			KeyboardInputMode.Email,
			KeyboardInputMode.Url,
			KeyboardInputMode.Multiline
		};

		private const string EMAIL_ALLOWED  = "@._-+";
		private const string URL_ALLOWED    = ":/?#[]@!$&'()*+,;=%._~-";
		private const string PHONE_ALLOWED  = " +-().#*";

		public static bool IsNumeric(this KeyboardInputMode mode)
			=> mode == KeyboardInputMode.Number
				|| mode == KeyboardInputMode.Decimal
				|| mode == KeyboardInputMode.Phone;

		public static bool IsSecret(this KeyboardInputMode mode)
			=> mode == KeyboardInputMode.Password;

		public static bool IsSingleLine(this KeyboardInputMode mode)
			=> mode != KeyboardInputMode.Multiline;

		public static bool Allows(this KeyboardInputMode mode, char glyph) {
			switch (mode) {
				case KeyboardInputMode.Number:
					return char.IsDigit(glyph);
				case KeyboardInputMode.Decimal:
					return char.IsDigit(glyph) || glyph == '.' || glyph == ',';
				case KeyboardInputMode.Phone:
					return char.IsDigit(glyph) || PHONE_ALLOWED.IndexOf(glyph) >= 0;
				case KeyboardInputMode.Email:
					return char.IsLetterOrDigit(glyph) || EMAIL_ALLOWED.IndexOf(glyph) >= 0;
				case KeyboardInputMode.Url:
					return !char.IsWhiteSpace(glyph) && !char.IsControl(glyph)
						&& (char.IsLetterOrDigit(glyph) || URL_ALLOWED.IndexOf(glyph) >= 0);
				case KeyboardInputMode.Multiline:
					return glyph == '\n' || glyph == '\t' || !char.IsControl(glyph);
				case KeyboardInputMode.Password:
					return !char.IsControl(glyph);
				default:
					return !char.IsControl(glyph);
			}
		}

		public static bool Allows(this KeyboardInputMode mode, string text) {
			if (string.IsNullOrEmpty(text))
				return true;

			foreach (var glyph in text) {
				if (!mode.Allows(glyph))
					return false;
			}

			return true;
		}

		public static string Sanitize(this KeyboardInputMode mode, string text) {
			if (string.IsNullOrEmpty(text))
				return string.Empty;

			var single = mode.IsSingleLine();
			var builder = new StringBuilder(text.Length);

			foreach (var glyph in text) {
				if (single && (glyph == '\n' || glyph == '\r' || glyph == '\t'))
					continue;

				if (mode.Allows(glyph))
					builder.Append(glyph);
			}

			return builder.ToString();
		}

		public static string Mask(this KeyboardInputMode mode, string text)
			=> mode.IsSecret() && !string.IsNullOrEmpty(text)
				? new string('*', text.Length)
				: text;

		public static string LabelKey(this KeyboardInputMode mode)
			=> "keyboard.mode." + mode.ToString().ToLowerInvariant();
	}
}
