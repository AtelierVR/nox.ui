using Nox.UI.Declarative.Layouts;

namespace Nox.UI.Keyboards {
	public sealed class KeyboardOptions {
		public float Gap = 6f;
		public float Width = 1048f;
		public float Height = 56f;
		public float FontSize = 22f;
		public float IconSize = 26f;
		public object Ppu = "@number/ppu-xs";
		public float AlternateSize = 12f;
		public string AlternateColor = "@color/text";

		public string KeyStyle = UiLayout.GHOST_STYLE;
		public string Plate = "@drawable/panel";
		public string KeyBackground = "@color/control";
		public string KeyColor = "@color/text";
		public string KeyHover = "@color/accent-wash";
		public string FieldBackground = "@color/switch-off";

		public string ModifierBackground = "@color/wash";
		public string ModifierColor = "@color/text-strong";

		public string ActiveBackground = "@color/accent-wash";
		public string ActiveColor = "@color/text-strong";

		public string ConfirmStyle = UiLayout.PRIMARY_STYLE;
		public string ConfirmBackground = null;
		public string ConfirmColor = "@color/text-strong";

		public string Font { get; set; }

		public bool ShowHeader = true;
		public float HeaderHeight = 56f;
		public float HeaderFontSize = 20f;
		public float HeaderButtonWidth = 48f;
		public float SuggestionHeight = 40f;
		public string HeaderPlaceholder = "...";
		public string PlaceholderColor = "@color/text-muted";
		public string CaretColor = "@color/caret";
		public float CaretWidth = 2f;

		public KeyboardOptions Clone()
			=> (KeyboardOptions)MemberwiseClone();
	}
}
