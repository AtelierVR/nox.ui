using System;
using System.Collections.Generic;
using Nox.CCK.Language;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.UI.Declarative.Layouts {
	public static class UiWindow {
		public static UiNode Frame(UiNode header, UiNode document, UiNode footer)
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("padding", 0),
					("gap", 16)
				),
				new List<UiNode> { header, document, footer }
			);

		public static UiNode Bar(UiNode left, UiNode center, UiNode right, float side = 0f)
			=> Ui.Element(
				"row",
				Ui.Props(("width", "fill"), ("height", "auto"), ("gap", "@dimen/gap")),
				new List<UiNode> {
					Zone(left, "middle-left", side),
					Zone(center, "middle-center", side > 0f ? -1f : 0f),
					Zone(right, "middle-right", side)
				}
			);

		public static UiNode Group(params UiNode[] items)
			=> Group(-1f, items);

		public static UiNode Group(float gap, params UiNode[] items)
			=> Ui.Element(
				"row",
				Ui.Props(
					("align", "middle-left"),
					("gap", gap >= 0f ? gap : "@dimen/gap-sm"),
					("width", "auto"),
					("height", "auto")
				),
				items
			);

		public static UiNode BareOrbiter(params UiNode[] items)
			=> Ui.Element(
				"row",
				Ui.Props(
					("align", "middle-left"),
					("gap", 8),
					("width", "auto"),
					("height", 98.85f),
					("padding", 8)
				),
				items
			);

		public static UiNode Zone(UiNode content, string align)
			=> Zone(content, align, 0f);

		public static UiNode Zone(UiNode content, string align, float width)
			=> Ui.Element(
				"row",
				Ui.Props(
					("width", width > 0f ? (object)width : width < 0f ? "fill" : "auto"),
					("height", "auto"),
					("align", align),
					("gap", "@dimen/gap-sm")
				),
				content
			);

		public static UiNode Pill(params UiNode[] items)
			=> Pill(64.85f, 8f, items);

		public static UiNode Pill(float height, params UiNode[] items)
			=> Pill(height, 8f, items);

		public static UiNode Pill(float height, float padding, params UiNode[] items) {
			var props = Ui.Props(
				("src", "@drawable/panel"),
				("slice", "true"),
				("ppu", "4"),
				("background", "@color/surface"),
				("width", "auto"),
				("height", height),
				("align", "middle-center"),
				("gap", "@dimen/gap"),
				("padding", padding),
				("raycast", true)
			);

			return Ui.Element("row", props, items);
		}

		public static UiNode Orbiter(params UiNode[] items)
			=> Ui.Element(
				"row",
				Ui.Props(
					("src", "@drawable/button"),
					("slice", "true"),
					("ppu", "4"),
					("background", "@color/surface"),
					("width", "auto"),
					("height", 98.85f),
					("align", "middle-center"),
					("gap", "@dimen/gap"),
					("padding", 8),
					("raycast", true)
				),
				items
			);

		public static UiNode Document(params UiNode[] content)
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("padding", 0),
					("gap", "@dimen/gap"),
					("align", "top-left"),
					("back-logo", true)
				),
				content
			);

		public static UiNode Clock()
			=> Live(() => DateTime.Now.ToString("HH:mm"), "@number/size-title", interval: 1f);

		/// <summary>
		/// FPS readout, or <c>null</c> when its setting is off: a disabled readout is not drawn, so the node is
		/// not even built. The window renders again when the setting changes (see <see cref="UiMainWindow"/>).
		/// <para>
		/// The value is rounded to a step of 5 frames per second: a text writes to its canvas only when its
		/// content changes, and a canvas rebuild redraws the whole menu, so a readout that oscillates between
		/// 89 and 90 would rebuild the menu four times a second for nothing.
		/// </para>
		/// </summary>
		public static UiNode Fps() {
			if (!Config.Load().Get(FpsCounter.EnabledKey, false))
				return null;

			var frames = Time.frameCount;
			var time   = Time.unscaledTime;

			return Live(
				() => {
					var now  = Time.unscaledTime;
					var span = now - time;

					if (span <= 0f)
						return string.Empty;

					var fps = Mathf.RoundToInt((Time.frameCount - frames) / span);

					frames = Time.frameCount;
					time   = now;

					var step = fps >= 30
						? 5
						: 1;
					fps = Mathf.Max(0, Mathf.RoundToInt(fps / (float)step) * step);

					return LanguageManager.Get(FpsCounter.TEXT_KEY, fps);
				},
				28f,
				"middle-right",
				0.5f
			);
		}

		private static UiNode Live(Func<string> provider, object size, string align = "middle-center", float interval = 0.25f)
			=> Ui.Element(
				"live",
				Ui.Props(
					("provider", provider),
					("interval", interval),
					("size", size),
					("color", "@color/text-strong"),
					("align", align)
				),
				(IEnumerable<UiNode>)null
			);
	}
}
