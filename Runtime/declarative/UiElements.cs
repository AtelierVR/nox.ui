using System;
using System.Collections.Generic;
using System.Text;
using Nox.CCK.Language;
using Nox.CCK.Network;
using Nox.CCK.Theme;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using Nox.CCK.Sources;
using Nox.UI.Audio;
using Nox.UI.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static TMPro.TMP_InputField;

namespace Nox.UI.Declarative {
	internal enum UiContainerMode {
		Vertical,
		Horizontal,
		Grid,
		Panel
	}

	internal class ContainerHandler : UiElementHandler {
		private const string BackgroundLayer = "[background]";
		private const string FluidLayer = "[fluid]";
		private const string BorderLayer = "[border]";
		private const string HoverLayer = "[hover]";
		private const string BorderSprite = "textures/normal_border.png";

		private readonly string _tag;
		private readonly UiContainerMode _mode;

		public ContainerHandler(string tag, UiContainerMode mode) {
			_tag = tag;
			_mode = mode;
		}

		public override string Tag
			=> _tag;

		public override UiLength DefaultWidth
			=> _mode == UiContainerMode.Horizontal ? UiLength.Auto : UiLength.Fill;

		public override UiLength DefaultHeight
			=> _mode switch {
				UiContainerMode.Vertical => UiLength.Auto,
				UiContainerMode.Horizontal => UiLength.Fill,
				_ => UiLength.Fill
			};

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect(_tag, context.Container);

			switch (_mode) {
				case UiContainerMode.Vertical:
					rect.gameObject.AddComponent<VerticalLayoutGroup>();
					break;
				case UiContainerMode.Horizontal:
					rect.gameObject.AddComponent<HorizontalLayoutGroup>();
					break;
				case UiContainerMode.Grid:
					rect.gameObject.AddComponent<GridLayoutGroup>();
					break;
			}

			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var gameObject = context.GameObject;
			var padding = context.Edge("padding", UiEdge.Zero);
			var alignment = context.AnchorOf("align", _mode == UiContainerMode.Horizontal ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft);

			if (_mode == UiContainerMode.Vertical || _mode == UiContainerMode.Horizontal) {
				var group = gameObject.GetComponent<HorizontalOrVerticalLayoutGroup>();
				if (group) {
					group.padding = UiElementsBuiltin.ToOffset(padding);
					group.spacing = context.Num("gap", 0f);
					group.childAlignment = alignment;
					group.childControlWidth = true;
					group.childControlHeight = true;
					group.childForceExpandWidth = false;
					group.childForceExpandHeight = false;
					group.childScaleWidth = false;
					group.childScaleHeight = false;
					group.reverseArrangement = context.Flag("reverse", false);
				}
			} else if (_mode == UiContainerMode.Grid) {
				var grid = gameObject.GetComponent<GridLayoutGroup>();
				if (grid) {
					grid.padding = UiElementsBuiltin.ToOffset(padding);
					grid.childAlignment = alignment;

					var gap = context.Num("gap", 0f);
					grid.spacing = new Vector2(gap, gap);
					grid.cellSize = context.Vec("cell", new Vector2(100f, 100f));

					ApplyGridFit(context);
				}
			}

			var background = context.ColorOf("background");
			var source = context.Raw("src");
			var material = context.Raw("material");
			var border = context.ColorOf("border");

			var fluid = material != null && source != null;
			var shape = context.GameObject.TryGetComponent(out Image foundShape)
				? foundShape
				: null;
			var mask = context.GameObject.TryGetComponent(out Mask foundMask)
				? foundMask
				: null;

			if (fluid) {
				if (!shape)
					shape = context.GameObject.AddComponent<Image>();

				UiElementsBuiltin.ApplySprite(context, shape, context.Value("src"));
				shape.type = Image.Type.Sliced;
				shape.pixelsPerUnitMultiplier = context.Ppu();
				shape.color = Color.white;
				shape.raycastTarget = context.Flag("raycast", false);

				if (!mask)
					mask = context.GameObject.AddComponent<Mask>();

				mask.showMaskGraphic = false;
				mask.enabled = true;

				var group = context.GameObject.GetComponent<HorizontalOrVerticalLayoutGroup>();

				if (group) {
					var size = context.GameObject.GetOrAddComponent<UiGroupSize>();
					size.Group = group;
				}
			} else {
				if (mask && mask.enabled)
					mask.enabled = false;

				if (shape && shape.enabled)
					shape.enabled = false;
			}

			ApplyClip(context, fluid, fluid ? null : background);

			ApplyLayer(
				context,
				BackgroundLayer,
				0,
				!fluid && !context.Flag("mask", false) && (background.HasValue || source != null),
				layer => {
					UiElementsBuiltin.ApplySprite(context, layer, source != null ? context.Value("src") : null);

					var tint = background ?? (source != null ? UiElementsBuiltin.DefaultBackground() : Color.white);

					if (layer.color != tint)
						layer.color = tint;

					var type = context.Flag("slice", false)
						? Image.Type.Sliced
						: Image.Type.Simple;
					if (layer.type != type)
						layer.type = type;

					layer.pixelsPerUnitMultiplier = context.Ppu();
					layer.raycastTarget = context.Flag("raycast", false);
				}
			);

			ApplyLayer(
				context,
				FluidLayer,
				0,
				fluid,
				layer => {
					UiElementsBuiltin.ApplySprite(context, layer, source != null ? context.Value("src") : null);
					UiElementsBuiltin.ApplyMaterial(context, layer, context.Value("material"), useTexture: true);

					var tint = background ?? Color.white;
					if (layer.color != tint)
						layer.color = tint;

					var type = context.Flag("slice", true)
						? Image.Type.Sliced
						: Image.Type.Simple;
					if (layer.type != type)
						layer.type = type;

					layer.pixelsPerUnitMultiplier = context.Ppu();
					layer.raycastTarget = false;
				}
			);

			var borderIndex = context.GameObject.transform.Find(BackgroundLayer)
				? 1
				: 0;

			if (context.GameObject.transform.Find(FluidLayer))
				borderIndex = Mathf.Max(borderIndex, 1);

			ApplyBorder(context, border, borderIndex);
			ApplyHover(context, source, background);
			ApplyObservation(context);
			OrderLayers(context.GameObject.transform);

			var clip = context.Flag("clip", false);
			var rectMask = gameObject.TryGetComponent(out RectMask2D foundRectMask)
				? foundRectMask
				: null;

			if (clip) {
				if (!rectMask)
					rectMask = gameObject.AddComponent<RectMask2D>();

				rectMask.enabled = true;
			} else if (rectMask && rectMask.enabled) {
				rectMask.enabled = false;
			}

			ApplyRadiusMatch(context);
			ApplyBackLogo(context);
		}

		private static void ApplyGridFit(UiBuildContext context) {
			var gameObject = context.GameObject;
			var fit = gameObject.TryGetComponent(out UiGridFit foundFit)
				? foundFit
				: null;

			if (!context.Flag("fit", false)) {
				if (fit && fit.enabled)
					fit.enabled = false;

				return;
			}

			if (!fit)
				fit = gameObject.AddComponent<UiGridFit>();

			fit.enabled = true;
			fit.Ratio = context.Num("ratio", 1f);
			fit.MinCell = context.Num("min-cell", 150f);
			fit.MaxCell = context.Vec("cell", Vector2.zero).x;
			fit.Even = context.Flag("even", false);
			fit.Refresh();
		}

		private static void ApplyRadiusMatch(UiBuildContext context) {
			var gameObject = context.GameObject;
			var match = context.Flag("radius-match", false);
			var component = gameObject.TryGetComponent(out UiRadiusMatch foundMatch)
				? foundMatch
				: null;
			if (!match) {
				if (component)
					component.enabled = false;

				return;
			}

			if (!component)
				component = gameObject.AddComponent<UiRadiusMatch>();

			component.enabled = true;
			component.Target = FirstContent(gameObject.transform);
			component.Refresh();
		}

		private static void ApplyBackLogo(UiBuildContext context) {
			var logo = context.Flag("back-logo", false);
			var gameObject = context.GameObject;
			var component = gameObject.TryGetComponent(out UiBackLogo foundLogo)
				? foundLogo
				: null;

			if (!logo) {
				if (component && component.enabled)
					component.enabled = false;

				return;
			}

			if (!component)
				component = gameObject.AddComponent<Nox.UI.Runtime.UiBackLogo>();

			component.enabled = true;
		}

		private static RectTransform FirstContent(Transform root) {
			for (var i = 0; i < root.childCount; i++) {
				var child = root.GetChild(i);

				if (child.name.Length > 0 && child.name[0] == '[')
					continue;

				return child as RectTransform;
			}

			return null;
		}

		private static void ApplyObservation(UiBuildContext context) {
			var callback = context.Handler<Action<float, float>>("observe");
			var observer = context.GameObject.TryGetComponent(out UiScrollObserver foundObserver)
				? foundObserver
				: null;

			if (callback == null) {
				if (observer)
					observer.Callback = null;

				return;
			}

			if (!observer)
				observer = context.GameObject.AddComponent<UiScrollObserver>();

			observer.Callback = callback;
		}

		internal static void ApplyClip(UiBuildContext context, bool fluid, Color? tint) {
			var clip = context.Flag("mask", false);
			var mask = context.GameObject.TryGetComponent(out Mask foundMask)
				? foundMask
				: null;
			var shape = context.GameObject.TryGetComponent(out Image foundShape)
				? foundShape
				: null;

			if (!clip) {
				if (mask && mask.enabled && !fluid && !context.GameObject.transform.Find(FluidLayer))
					mask.enabled = false;

				return;
			}

			if (!shape)
				shape = context.GameObject.AddComponent<Image>();

			UiElementsBuiltin.ApplySprite(context, shape, context.Value("src"));

			shape.enabled = true;
			shape.type = context.Flag("slice", true)
				? Image.Type.Sliced
				: Image.Type.Simple;
			shape.pixelsPerUnitMultiplier = context.Ppu();
			shape.color = tint ?? Color.white;
			shape.raycastTarget = context.Flag("raycast", false);

			if (!mask)
				mask = context.GameObject.AddComponent<Mask>();

			mask.showMaskGraphic = true;
			mask.enabled = true;
		}

		private static readonly string[] LayerOrder = { BackgroundLayer, FluidLayer, HoverLayer, BorderLayer };

		private static void OrderLayers(Transform root) {
			var index = 0;

			foreach (var name in LayerOrder) {
				if (!(root.Find(name) is { } child))
					continue;

				if (child.GetSiblingIndex() != index)
					child.SetSiblingIndex(index);

				index++;
			}
		}

		internal static void ApplyBorder(UiBuildContext context, Color? border, int index = -1) {
			ApplyLayer(
				context,
				BorderLayer,
				index < 0
					? 1
					: index,
				border.HasValue,
				layer => {
					UiElementsBuiltin.ApplySprite(context, layer, BorderSprite);

					if (layer.color != border.Value)
						layer.color = border.Value;

					if (layer.type != Image.Type.Sliced)
						layer.type = Image.Type.Sliced;

					layer.pixelsPerUnitMultiplier = context.Ppu("border-ppu", context.Num("ppu", 4f));
					layer.raycastTarget = false;
				}
			);

			if (context.GameObject.transform.Find(BorderLayer) is { } borderLayer)
				borderLayer.gameObject.GetOrAddComponent<UiTopLayer>();
		}

		private static void ApplyHover(UiBuildContext context, object source, Color? background) {
			var root = context.GameObject.transform;
			var existing = root.Find(HoverLayer) as RectTransform;
			var hover = context.ColorOf("hover");
			var fade = context.GameObject.TryGetComponent(out UiHoverFade foundFade)
				? foundFade
				: null;

			if (!hover.HasValue) {
				if (existing && existing.TryGetComponent(out Image hidden) && hidden.enabled)
					hidden.enabled = false;

				if (fade && fade.enabled)
					fade.enabled = false;

				return;
			}

			if (!existing) {
				var child = new GameObject(HoverLayer, typeof(RectTransform));
				existing = (RectTransform)child.transform;
				existing.SetParent(root, false);
				child.layer = root.gameObject.layer;
				UiElementsBuiltin.Stretch(existing);
				existing.gameObject.GetOrAddComponent<LayoutElement>().ignoreLayout = true;
			}

			var image = existing.GetOrAddComponent<Image>();
			image.enabled = true;
			UiElementsBuiltin.ApplySprite(context, image, source != null ? context.Value("src") : null);
			image.type = context.Flag("slice", false)
				? Image.Type.Sliced
				: Image.Type.Simple;
			image.pixelsPerUnitMultiplier = context.Ppu();
			image.raycastTarget = true;

			// The fade lives on the element root: pointer enter/exit walk the whole
			// ancestor chain, so hovering a card also lights up the box it sits in.
			if (!fade)
				fade = context.GameObject.AddComponent<UiHoverFade>();

			fade.enabled = true;
			fade.Bind(image, hover.Value.a);

			if (existing.TryGetComponent(out UiHoverFade legacy))
				legacy.enabled = false;

			var index = root.Find(BackgroundLayer) || root.Find(FluidLayer) ? 1 : 0;
			if (existing.GetSiblingIndex() != index)
				existing.SetSiblingIndex(index);
		}

		private static void ApplyLayer(UiBuildContext context, string name, int index, bool visible, Action<Image> apply) {
			var root = context.GameObject.transform;
			var existing = root.Find(name) as RectTransform;

			if (!visible) {
				if (existing) {
					if (existing.TryGetComponent(out Image hidden) && hidden.enabled)
						hidden.enabled = false;

					if (existing.TryGetComponent(out UiSpriteLoader loader))
						loader.Clear();
				}

				return;
			}

			if (!existing) {
				var child = new GameObject(name, typeof(RectTransform));
				existing = (RectTransform)child.transform;
				existing.SetParent(root, false);
				child.layer = root.gameObject.layer;
				UiElementsBuiltin.Stretch(existing);
				existing.gameObject.GetOrAddComponent<LayoutElement>().ignoreLayout = true;
			}

			if (existing.GetSiblingIndex() != index && index < root.childCount)
				existing.SetSiblingIndex(index);

			var image = existing.GetOrAddComponent<Image>();
			image.enabled = true;
			apply(image);

			if (name == BackgroundLayer || name == FluidLayer || name == BorderLayer)
				UiDepth.Apply(existing, name == BorderLayer);
		}
	}

	internal sealed class SpacerHandler : UiElementHandler {
		public override string Tag
			=> "spacer";

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("spacer", context.Container);
			rect.gameObject.AddComponent<LayoutElement>();
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var element = context.GameObject.GetOrAddComponent<LayoutElement>();
			var grow = context.Num("grow", 1f);

			element.flexibleWidth = grow;
			element.flexibleHeight = grow;
			element.minWidth = 0f;
			element.minHeight = 0f;
			element.preferredWidth = -1f;
			element.preferredHeight = -1f;
		}
	}

	internal sealed class WidgetGroupHandler : ContainerHandler {
		public WidgetGroupHandler()
			: base("widget-group", UiContainerMode.Panel) {
		}

		public override void Update(UiBuildContext context) {
			base.Update(context);

			var group = context.GameObject.GetOrAddComponent<UiWidgetGroup>();
			group.Columns = context.Int("columns", 9);
			group.Rows = context.Int("rows", 0);
			group.Spacing = context.Num("gap", 8f);

			var host = context.GameObject.GetOrAddComponent<UiWidgetHost>();
			host.Root = context.App?.Content;
			host.MenuId = context.Int("menu", 0);
		}
	}

	internal sealed class WidgetItemHandler : ContainerHandler {
		public WidgetItemHandler()
			: base("widget-item", UiContainerMode.Vertical) {
		}

		public override void Update(UiBuildContext context) {
			base.Update(context);

			var item = context.GameObject.GetOrAddComponent<UiWidgetItem>();
			var span = context.Str("span", "1,1").Split(new[] { ',', 'x', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			var x = 1;
			var y = 1;
			if (span.Length > 0)
				int.TryParse(span[0], out x);

			if (span.Length > 1)
				int.TryParse(span[1], out y);

			item.SetSpan(x, y);

			if (context.GameObject.TryGetComponent(out ContentSizeFitter fitter))
				fitter.enabled = false;

			var group = context.GameObject.GetComponentInParent<UiWidgetGroup>();

			if (group)
				group.Relayout();
		}
	}

	internal sealed class TextHandler : UiElementHandler {
		private const int MAX_LINES = 99999;

		private readonly string _tag;

		public TextHandler(string tag = "text")
			=> _tag = tag;

		public override string Tag
			=> _tag;

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect(_tag, context.Container);
			var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
			text.raycastTarget = false;
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var text = context.GameObject.GetOrAddComponent<TextMeshProUGUI>();
			var markdown = ResolveMarkdown(context);
			var rich = !string.IsNullOrEmpty(markdown);
			var value = rich
				? RichText.MarkdownToRichText(markdown)
				: ResolveText(context);

			if (context.GameObject.TryGetComponent(out UiTextLink link))
				value = link.Stylize(value);

			var changed = text.text != value;
			var overflow = UiElementsBuiltin.ToOverflow(context.Str("overflow"))
				?? TextOverflowModes.Overflow;

			if (changed) {
				UiFonts.Prepare(value);

				if (overflow == TextOverflowModes.Ellipsis)
					text.overflowMode = TextOverflowModes.Overflow;

				text.text = value;
				text.ForceMeshUpdate();
			}

			text.fontSize = context.Num("size", 24f);
			text.color = context.ColorOf("color") ?? Color.white;
			text.alignment = UiElementsBuiltin.ToTextAlignment(context.AnchorOf("align", TextAnchor.UpperLeft));

			if (UiElementsBuiltin.ToVerticalAlignment(context.Str("valign")) is { } vertical)
				text.verticalAlignment = vertical;
			text.lineSpacing = context.Num("line", 0f);
			text.raycastTarget = context.Flag("raycast", false);
			text.textWrappingMode = context.Flag("wrap", true)
				? TextWrappingModes.Normal
				: TextWrappingModes.NoWrap;
			text.richText = rich || context.Flag("rich", false);

			ApplyLinks(context, text);

			var lines = context.Int("lines", 0);

			text.maxVisibleLines = lines > 0
				? lines
				: MAX_LINES;

			text.overflowMode = overflow;

			if (context.Value("material") is Material material)
				text.fontSharedMaterial = material;
			text.fontStyle = (context.Flag("bold", false) ? FontStyles.Bold : FontStyles.Normal) |
							 (context.Flag("italic", false) ? FontStyles.Italic : FontStyles.Normal);

			ApplyVisibleHeight(context, text, lines);

			if (context.GameObject.TryGetComponent(out UiTextLink styled)) {
				var linked = styled.Stylize(value);

				if (text.text != linked) {
					text.text = linked;
					text.ForceMeshUpdate();
				}
			}

			if (changed && context.Rect && context.Rect.parent is RectTransform parent)
				LayoutRebuilder.MarkLayoutForRebuild(parent);
		}

		/// <summary>
		/// Turns the <c>&lt;link&gt;</c> tags of the text into clicks: the element reports the id of the link the
		/// pointer is on through <c>onLink</c>, and draws it with <c>link-hover</c> while it is pointed at.
		/// </summary>
		private static void ApplyLinks(UiBuildContext context, TextMeshProUGUI text) {
			var handler = context.Handler("onLink");

			if (handler == null) {
				if (context.GameObject.TryGetComponent(out UiTextLink unbound)) {
					unbound.Handler = null;
					unbound.Hover = null;
				}

				return;
			}

			text.raycastTarget = true;

			var link = context.GameObject.GetOrAddComponent<UiTextLink>();
			link.Text = text;
			link.Hover = context.ColorOf("link-hover");
			link.Handler = handler switch {
				Action<string> withId => withId,
				Action without => _ => without(),
				_ => null
			};
		}

		/// <summary>
		/// A text limited to a number of visible lines is still measured on every line of its content, so the
		/// containers sized on it keep the height of the hidden lines: the layout element is clamped to the
		/// height of the visible lines only.
		/// </summary>
		private static void ApplyVisibleHeight(UiBuildContext context, TextMeshProUGUI text, int lines) {
			if (lines <= 0 || !UiLength.Parse(context.Value("height"), UiLength.Auto).IsAuto)
				return;

			var face = text.font ? text.font.faceInfo : default;
			var scale = face.pointSize > 0f ? text.fontSize / face.pointSize : 1f;
			var first = (face.ascentLine - face.descentLine) * scale;
			var next = face.lineHeight * scale;
			var clamp = first + (lines - 1) * next;

			context.GameObject.GetOrAddComponent<LayoutElement>().preferredHeight =
				Mathf.Ceil(Mathf.Min(text.preferredHeight, clamp));
		}

		private static string ResolveText(UiBuildContext context) {
			var key = context.Str("lang");
			if (string.IsNullOrEmpty(key))
				return context.Str("text", context.Str("value", string.Empty));

			var arguments = context.Value("args") as object[];
			if (arguments != null)
				return LanguageManager.Get(key, arguments);

			return UiStyles.TryResolve(UiStyles.PREFIX + UiStyles.LOCALIZED_PREFIX + key, out var resolved) && resolved is string text
				? text
				: LanguageManager.Get(key);
		}

		private static string ResolveMarkdown(UiBuildContext context) {
			var raw = context.Raw("markdown");

			return raw is string literal
				? literal
				: context.Str("markdown");
		}
	}

	/// <summary>
	/// Notification block: an icon, a title and a body on the tip surface, the shape the CCK uses to
	/// surface an explanation or an alert. Children (usually an action button) are laid out below the body.
	/// </summary>
	internal sealed class TipHandler : ContainerHandler {
		private const string HeaderName = "header";
		private const string IconName = "icon";
		private const string TitleName = "title";
		private const string BodyName = "body";

		public TipHandler()
			: base("tip", UiContainerMode.Vertical) {
		}

		public override GameObject Create(UiBuildContext context) {
			var gameObject = base.Create(context);
			var root = (RectTransform)gameObject.transform;

			var header = CreateRect(HeaderName, root);
			var group = header.gameObject.AddComponent<HorizontalLayoutGroup>();
			group.childAlignment = TextAnchor.MiddleLeft;
			group.childControlWidth = true;
			group.childControlHeight = true;
			group.childForceExpandWidth = false;
			group.childForceExpandHeight = false;
			group.spacing = 8f;

			var iconRect = CreateRect(IconName, header);
			iconRect.gameObject.AddComponent<Image>().raycastTarget = false;
			iconRect.gameObject.AddComponent<LayoutElement>();

			var titleRect = CreateRect(TitleName, header);
			var title = titleRect.gameObject.AddComponent<TextMeshProUGUI>();
			title.raycastTarget = false;
			title.alignment = TextAlignmentOptions.Left;

			var bodyRect = CreateRect(BodyName, root);
			var body = bodyRect.gameObject.AddComponent<TextMeshProUGUI>();
			body.raycastTarget = false;
			body.alignment = TextAlignmentOptions.TopLeft;

			return gameObject;
		}

		public override void Update(UiBuildContext context) {
			base.Update(context);

			var root = context.GameObject.transform;
			var header = root.Find(HeaderName) as RectTransform;
			var headerGroup = header ? header.GetComponent<HorizontalLayoutGroup>() : null;

			if (headerGroup)
				headerGroup.spacing = context.Num("icon-gap", 8f);

			var iconRect = header ? header.Find(IconName) as RectTransform : null;
			var iconImage = iconRect ? iconRect.GetComponent<Image>() : null;
			var source = context.Raw("icon") != null ? context.Value("icon") : null;

			if (iconRect && iconImage) {
				var size = context.Num("icon-size", 24f);
				var element = iconRect.GetComponent<LayoutElement>() ?? iconRect.gameObject.AddComponent<LayoutElement>();
				element.minWidth = element.preferredWidth = element.minHeight = element.preferredHeight = size;
				element.flexibleWidth = element.flexibleHeight = 0f;
				iconRect.gameObject.SetActive(source != null);

				if (source != null) {
					iconImage.enabled = true;
					iconImage.preserveAspect = true;
					UiElementsBuiltin.ApplySprite(context, iconImage, source);

					var tint = context.ColorOf("icon-color") ?? context.ColorOf("title-color") ?? Color.white;
					if (iconImage.color != tint)
						iconImage.color = tint;
				}
			}

			ApplyText(root.Find(TitleName)?.GetComponent<TextMeshProUGUI>(), context, "title", "title-size", "title-color", 20f, FontStyles.Bold);
			ApplyText(root.Find(BodyName)?.GetComponent<TextMeshProUGUI>(), context, "text", "body-size", "body-color", 18f, FontStyles.Normal);

			var title = root.Find(TitleName)?.GetComponent<TextMeshProUGUI>();
			var body = root.Find(BodyName)?.GetComponent<TextMeshProUGUI>();

			if (header)
				header.gameObject.SetActive(source != null || (title && !string.IsNullOrEmpty(title.text)));

			if (body)
				body.gameObject.SetActive(!string.IsNullOrEmpty(body.text));
		}

		private static void ApplyText(TextMeshProUGUI text, UiBuildContext context, string textKey, string sizeKey, string colorKey, float defaultSize, FontStyles style) {
			if (!text)
				return;

			var value = context.Str(textKey);
			if (text.text != value)
				text.text = value;

			text.fontSize = context.Num(sizeKey, defaultSize);
			text.color = context.ColorOf(colorKey) ?? Color.white;
			text.fontStyle = style;
			text.textWrappingMode = TextWrappingModes.Normal;
		}
	}

	internal sealed class ImageHandler : UiElementHandler {
		public override string Tag
			=> "image";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("image", context.Container);
			rect.gameObject.AddComponent<Image>();
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var image = context.GameObject.GetOrAddComponent<Image>();
			var source = context.Value("src");
			var url = context.Str("url");

			if (string.IsNullOrEmpty(url) && source is ResourceTextureSource { HasUri: true } remote)
				url = remote.Uri.ToString();

			ApplyRemote(context, image, url);

			if (string.IsNullOrEmpty(url))
				UiElementsBuiltin.ApplySprite(context, image, source);

			if (context.Raw("material") != null)
				UiElementsBuiltin.ApplyMaterial(context, image, context.Value("material"));

			image.color = context.ColorOf("color") ?? Color.white;
			image.preserveAspect = context.Flag("aspect", false);
			image.raycastTarget = context.Flag("raycast", false);
			image.type = context.Flag("slice", false) ? Image.Type.Sliced : Image.Type.Simple;
			image.pixelsPerUnitMultiplier = context.Ppu();

			ApplyFit(context, image);

			ApplySheet(context);

			var expectsImage = !string.IsNullOrEmpty(url) || source != null || context.Raw("sheet") != null;

			if (expectsImage) {
				var visible = image.sprite != null || context.Raw("sheet") != null;

				if (image.enabled != visible)
					image.enabled = visible;
			}
		}

		/// <summary>
		/// Plays a sprite sheet on the same <see cref="Image"/>: prop <c>sheet</c> (a <see cref="Sprite"/>
		/// whose texture is the grid) plus <c>fps</c>. The layout of the grid is read from the sprite.
		/// </summary>
		private static void ApplySheet(UiBuildContext context) {
			var sheet = context.Value("sheet");
			var anime = context.GameObject.TryGetComponent(out SpriteAnimation foundAnime)
				? foundAnime
				: null;

			if (sheet is not Sprite sprite) {
				if (anime && anime.enabled)
					anime.enabled = false;

				return;
			}

			if (!anime)
				anime = context.GameObject.AddComponent<SpriteAnimation>();

			anime.enabled = true;
			anime.Fps = context.Num("fps", 10f);
			anime.Sprite = sprite;
			anime.Play();
		}

		private static void ApplyFit(UiBuildContext context, Image image) {
			var cover = string.Equals(context.Str("fit"), "cover", StringComparison.OrdinalIgnoreCase);
			var fitter = context.GameObject.TryGetComponent(out UiCoverImage foundCover)
				? foundCover
				: null;

			if (!cover) {
				if (fitter && fitter.enabled)
					fitter.enabled = false;

				return;
			}

			if (!fitter)
				fitter = context.GameObject.AddComponent<UiCoverImage>();

			fitter.Image = image;
			fitter.Inset = context.Edge("inset", UiEdge.Zero);
			fitter.Fade = context.Num("fade", 0f);
			fitter.FadeRight = context.Flag("fade-right", true);
			fitter.MaxWidth = context.Num("max-width", 0f);
			fitter.enabled = true;
			fitter.Refresh();
		}

		private static void ApplyRemote(UiBuildContext context, Image image, string url) {
			var network = context.GameObject.TryGetComponent(out NetworkImage foundNetwork)
				? foundNetwork
				: null;

			if (!string.IsNullOrEmpty(url)) {
				if (!network)
					network = context.GameObject.AddComponent<NetworkImage>();

				network.enabled = true;

				network.SizeMultiplier = context.Num("dpr", DefaultDpr);
				network.MaxSize = Mathf.RoundToInt(context.Num("max-width", 0f));

				if (network.Url != url) {
					if (image.sprite)
						image.sprite = null;

					network.Url = url;
				}

				return;
			}

			if (network && network.enabled)
				network.enabled = false;
		}

		private const float DefaultDpr = 2f;
	}

	/// <summary>
	/// Raw image fed by a texture: either handed over once or polled every frame through a
	/// <c>Func&lt;Texture&gt;</c> provider (a decoder writing into the same buffer). With
	/// <c>ratio-fit</c> the element keeps the aspect ratio of the texture inside its parent.
	/// </summary>
	internal sealed class RawHandler : UiElementHandler {
		public override string Tag
			=> "raw";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("raw", context.Container);
			rect.gameObject.AddComponent<RawImage>();
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var raw = context.GameObject.GetOrAddComponent<RawImage>();

			raw.color = context.ColorOf("color") ?? Color.white;
			raw.raycastTarget = context.Flag("raycast", false);

			if (context.Value("material") is Material material)
				raw.material = material;

			var source = context.GameObject.GetOrAddComponent<UiTextureSource>();
			source.Raw = raw;
			source.Source = context.Value("texture");
			source.RatioFit = context.Flag("ratio-fit", false);
			source.Cover = string.Equals(context.Str("fit"), "cover", StringComparison.OrdinalIgnoreCase);
			source.Refresh();
		}
	}

	internal sealed class AspectHandler : ContainerHandler {
		public AspectHandler()
			: base("aspect", UiContainerMode.Panel) {
		}

		public override void Update(UiBuildContext context) {
			base.Update(context);

			var aspect = context.GameObject.GetOrAddComponent<UiAspectHeight>();
			aspect.MinRatio = context.Num("min-ratio", 0.75f);
			aspect.MaxRatio = context.Num("max-ratio", 2.5f);
			aspect.DefaultRatio = context.Num("default-ratio", 1.333333f);
			aspect.Refresh();
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiButtonBinding : MonoBehaviour {
		public Button Button;
		public TextMeshProUGUI Label;
		public RectTransform Content;
		public RectTransform Face;
		public Image Plate;
		public Image Progress;
		public Image Fill;
		public UiButtonPress Press;
		public Delegate Action;
		public Delegate Enter;
		public Delegate Exit;

		internal Color BaseTint;
		internal bool BaseTintApplied;

		private int _firedFrame = -1;

		/// <summary>
		/// Runs the action of the button, once per frame: a poke can raise its down, up and click in a single
		/// frame and the click then reaches the button more than once. A later press is a new click, so the guard
		/// only covers the frame that raised it and never outlives the press: pressing the same button twice in a
		/// row, without leaving it in between, must run the action twice.
		/// </summary>
		public void Invoke() {
			if (_firedFrame == Time.frameCount)
				return;

			_firedFrame = Time.frameCount;

			if (Press && Press.ConsumeLongPress())
				return;

			switch (Action) {
				case null:
					return;
				case Action action:
					action();
					break;
				default:
					Action.DynamicInvoke();
					break;
			}
		}
	}

	internal sealed class ButtonHandler : UiElementHandler {
		public override string Tag
			=> "button";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("button", context.Container);

			var plateRect = CreateRect("[back]", rect);
			UiElementsBuiltin.Stretch(plateRect);
			var plate = plateRect.gameObject.AddComponent<Image>();
			plate.raycastTarget = false;
			plate.enabled = false;

			var face = CreateRect("face", rect);
			UiElementsBuiltin.Stretch(face);
			face.localPosition = new Vector3(0f, 0f, FACE_DEPTH);

			var image = face.gameObject.AddComponent<Image>();
			image.raycastTarget = true;

			var mask = face.gameObject.AddComponent<Mask>();
			mask.showMaskGraphic = true;

			var button = rect.gameObject.AddComponent<Button>();
			button.targetGraphic = image;

			var progressRect = CreateRect("[progress]", face);
			UiElementsBuiltin.Stretch(progressRect);
			var progress = progressRect.gameObject.AddComponent<Image>();
			progress.sprite = ProgressSprite;
			progress.raycastTarget = false;
			progress.type = Image.Type.Filled;
			progress.fillMethod = Image.FillMethod.Horizontal;
			progress.fillOrigin = (int)Image.OriginHorizontal.Left;
			progress.fillAmount = 0f;
			progress.enabled = false;

			var fillRect = CreateRect("[fill]", face);
			fillRect.anchorMin = new Vector2(0.5f, 0.5f);
			fillRect.anchorMax = new Vector2(0.5f, 0.5f);
			fillRect.pivot = new Vector2(0.5f, 0.5f);
			fillRect.anchoredPosition = Vector2.zero;
			fillRect.sizeDelta = Vector2.zero;
			var fill = fillRect.gameObject.AddComponent<Image>();
			fill.raycastTarget = false;
			fillRect.gameObject.SetActive(false);

			var labelRect = CreateRect("label", face);
			UiElementsBuiltin.Stretch(labelRect);
			var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
			label.raycastTarget = false;
			label.alignment = TextAlignmentOptions.Center;
			label.textWrappingMode = TextWrappingModes.NoWrap;

			var content = CreateRect("content", face);
			UiElementsBuiltin.Stretch(content);

			var binding = rect.gameObject.AddComponent<UiButtonBinding>();
			binding.Button = button;
			binding.Label = label;
			binding.Content = content;
			binding.Face = face;
			binding.Plate = plate;
			binding.Progress = progress;
			binding.Fill = fill;

			button.onClick.AddListener(binding.Invoke);

			var press = rect.gameObject.AddComponent<UiButtonPress>();
			press.Face = face;
			press.Depth = FACE_DEPTH;
			press.Fill = fillRect;
			press.Hover = CreateSound(rect.gameObject, MenuSound.Hover);
			press.Click = CreateSound(rect.gameObject, MenuSound.Click);

			return rect.gameObject;
		}

		private const float FACE_DEPTH = -5f;

		private static Sprite _progressSprite;

		private static Sprite ProgressSprite {
			get {
				if (_progressSprite == null) {
					var texture = Texture2D.whiteTexture;

					_progressSprite = Sprite.Create(
						texture,
						new Rect(0f, 0f, texture.width, texture.height),
						new Vector2(0.5f, 0.5f),
						100f
					);
					_progressSprite.name = "[progress]";
				}

				return _progressSprite;
			}
		}

		private static readonly Color _defaultProgressTint = new Color(0.125f, 0.588f, 0.953f, 0.149f);

		private static void ApplyProgress(UiBuildContext context, UiButtonBinding binding) {
			var fill = binding.Progress;
			if (!fill)
				return;

			Func<float> provider = null;
			float? amount = null;

			switch (context.Value("progress")) {
				case Func<float> live:
					provider = live;
					break;
				case float value:
					amount = value;
					break;
				case int value:
					amount = value;
					break;
				case double value:
					amount = (float)value;
					break;
			}

			var poll = fill.TryGetComponent(out UiProgressFill foundPoll)
				? foundPoll
				: null;
			var active = provider != null || amount.HasValue;

			fill.enabled = active;

			if (!active) {
				if (poll && poll.enabled)
					poll.enabled = false;

				return;
			}

			fill.color = context.ColorOf("progress-color") ?? _defaultProgressTint;

			if (provider != null) {
				if (!poll)
					poll = fill.gameObject.AddComponent<UiProgressFill>();

				poll.Fill = fill;
				poll.Provider = provider;
				poll.enabled = true;
				poll.Refresh();
				return;
			}

			if (poll && poll.enabled)
				poll.enabled = false;

			var clamped = Mathf.Clamp01(amount.Value);
			fill.fillAmount = clamped;
			fill.enabled = clamped > 0f;
		}

		/// <summary>
		/// Disc that grows from the middle of the button while it is pressed. It takes the sprite of the face, so the
		/// mask of the button clips it to the shape of the plate (a circle stays a circle); buttons without a plate
		/// have nothing to grow.
		/// </summary>
		private static void ApplyPressFill(UiBuildContext context, UiButtonBinding binding) {
			if (!binding.Fill)
				return;

			var source = context.Raw("src") != null ? context.Value("src") : null;
			var shown = source != null;

			if (binding.Fill.enabled != shown)
				binding.Fill.enabled = shown;

			if (!shown)
				return;

			UiElementsBuiltin.ApplySprite(context, binding.Fill, source);
			binding.Fill.color = PressFillColor(context);
			binding.Fill.type = context.Flag("slice", false)
				? Image.Type.Sliced
				: Image.Type.Simple;
			binding.Fill.pixelsPerUnitMultiplier = context.Ppu();
		}

		private const string DEFAULT_PRESS_FILL = "@color/accent-wash";

		private static Color PressFillColor(UiBuildContext context) {
			var tint = context.ColorOf("press-fill");

			if (tint.HasValue)
				return tint.Value;

			var wash = UiStyles.Resolve(context.Sheet, DEFAULT_PRESS_FILL, context.Arguments);

			return UiValue.TryColor(wash, out var color) ? color : _defaultProgressTint;
		}

		private static void ApplyPlate(UiBuildContext context, UiButtonBinding binding) {
			if (!binding.Plate)
				return;

			var plate = context.ColorOf("back");
			binding.Plate.enabled = plate.HasValue;

			if (!plate.HasValue)
				return;

			var source = context.Raw("back-src") != null
				? context.Value("back-src")
				: context.Raw("src") != null
					? context.Value("src")
					: null;

			if (source != null)
				UiElementsBuiltin.ApplySprite(context, binding.Plate, source);

			binding.Plate.color = plate.Value;
			binding.Plate.type = context.Flag("slice", false)
				? Image.Type.Sliced
				: Image.Type.Simple;
			binding.Plate.pixelsPerUnitMultiplier = context.Ppu("back-ppu", context.Num("ppu", 1f));
		}

		private static AudioMenuTrigger CreateSound(GameObject host, MenuSound sound) {
			var trigger = host.AddComponent<AudioMenuTrigger>();
			trigger.mode = AudioMenuTriggerMode.Sound;
			trigger.sound = sound;
			return trigger;
		}

		public override void Update(UiBuildContext context) {
			var binding = context.GameObject.TryGetComponent(out UiButtonBinding foundButtonBinding)
				? foundButtonBinding
				: null;
			if (!binding)
				return;

			var background = context.ColorOf("background") ?? new Color(1f, 1f, 1f, 0.15f);
			var hover = context.ColorOf("hover");
			var pressed = context.ColorOf("pressed");
			var image = binding.Button.targetGraphic as Image;
			var tinted = hover.HasValue || pressed.HasValue;

			if (image) {
				if (context.Raw("src") != null)
					UiElementsBuiltin.ApplySprite(context, image, context.Value("src"));

				if (context.Raw("material") != null)
					UiElementsBuiltin.ApplyMaterial(context, image, context.Value("material"));

				var color = tinted ? Color.white : background;
				if (image.color != color)
					image.color = color;

				image.type = context.Flag("slice", false) ? Image.Type.Sliced : Image.Type.Simple;
				image.pixelsPerUnitMultiplier = context.Ppu();

				if (binding.Face) {
					var mask = binding.Face.GetComponent<Mask>();
					var invisible = background.a <= 0.001f;

					if (mask && mask.enabled == invisible)
						mask.enabled = !invisible;
				}

				// Selectable only tints on a state change and its first transition runs
				// while the button has no target graphic yet, so the face would keep the
				// full white color until the first hover: apply the resting tint here.
				var tint = tinted ? background : Color.white;

				if (!binding.BaseTintApplied || binding.BaseTint != tint) {
					binding.BaseTintApplied = true;
					binding.BaseTint = tint;
					image.canvasRenderer.SetColor(tint);
				}
			}

			ApplyColors(
				binding.Button,
				background,
				hover,
				pressed,
				tinted,
				context.ColorOf("background-disabled") ?? _defaultDisabledTint
			);
			ApplyPlate(context, binding);
			ApplyProgress(context, binding);
			ApplyPressFill(context, binding);

			if (binding.Face && binding.Face.TryGetComponent(out Mask faceMask))
				faceMask.enabled = context.Flag("mask", true);

			var label = context.Str("text", string.Empty);
			if (binding.Label.text != label)
				binding.Label.text = label;

			binding.Label.fontSize = context.Num("size", 22f);
			binding.Label.color = context.ColorOf("color") ?? Color.white;
			binding.Label.alignment = UiElementsBuiltin.ToTextAlignment(context.AnchorOf("align", TextAnchor.MiddleCenter));
			ApplyLabelPadding(context, binding);
			binding.Button.interactable = !context.Flag("disabled", false);

			ApplyIcon(context, binding);
			ApplyTrailingIcon(context, binding);
			ApplyContent(context, binding);

			var action = context.Handler("onPress");
			if (!ReferenceEquals(binding.Action, action))
				binding.Action = action;

			var enter = context.Handler("onEnter");
			if (!ReferenceEquals(binding.Enter, enter))
				binding.Enter = enter;

			var exit = context.Handler("onExit");
			if (!ReferenceEquals(binding.Exit, exit))
				binding.Exit = exit;

			if (context.GameObject.TryGetComponent(out UiButtonPress press)) {
				press.Enter = binding.Enter;
				press.Exit = binding.Exit;
				press.Down = context.Handler("onDown");
				press.Up = context.Handler("onUp");
				press.LongPress = context.Handler("onLongPress");
				press.LongPressDelay = context.Num("long-press", 0.5f);
				press.Fill = binding.Fill && binding.Fill.enabled ? binding.Fill.rectTransform : null;

				if (context.Props != null && context.Props.Has("press"))
					press.SetPress(context.Num("press", 0f));

				binding.Press = press;
			}

			ApplyPreferredSize(context, binding, label, DefaultWidth, DefaultHeight);
		}

		/// <summary>
		/// Lays out the children of a button inside its content: a button used as a card carries its own title and
		/// description instead of a single label, spaced and inset like the container it looks like.
		/// </summary>
		private static void ApplyContent(UiBuildContext context, UiButtonBinding binding) {
			var content = binding.Content;

			if (!content)
				return;

			// Opt-in: a button is a label by default, and its children are laid out by the caller (images of a widget,
			// icons of a menu). Only a card asks for the stacked content.
			if (!context.Flag("content-stack", false)) {
				if (content.TryGetComponent(out VerticalLayoutGroup unstacked) && unstacked.enabled)
					unstacked.enabled = false;

				if (context.GameObject.TryGetComponent(out UiCardContent idle))
					idle.enabled = false;

				return;
			}

			var padding = context.Edge("padding", UiEdge.Zero);
			var spacing = context.Num("gap", 0f);
			var group = content.GetOrAddComponent<VerticalLayoutGroup>();
			group.enabled = true;
			group.padding = UiElementsBuiltin.ToOffset(padding);
			group.spacing = spacing;
			group.childAlignment = context.AnchorOf("align", TextAnchor.MiddleLeft);
			group.childControlWidth = true;
			group.childControlHeight = true;
			group.childForceExpandWidth = true;
			group.childForceExpandHeight = false;

			// The trailing icon sits on the face, over the content: keep the texts clear of it.
			if (binding.Face && binding.Face.Find("icon-right") is RectTransform icon && icon.gameObject.activeSelf) {
				var roomy = group.padding;
				roomy.right = Mathf.Max(roomy.right, Mathf.RoundToInt(context.Num("icon-size", 44f) + context.Num("icon-inset", 22f)));
				group.padding = roomy;
			}

			if (UiLength.Parse(context.Value("height"), UiLength.Auto).Unit != UiLength.Kind.Auto) {
				if (context.GameObject.TryGetComponent(out UiCardContent fixedHeight))
					fixedHeight.enabled = false;

				return;
			}

			var card = context.GameObject.GetOrAddComponent<UiCardContent>();
			card.enabled = true;
			card.Bind(content, context.GameObject.GetOrAddComponent<LayoutElement>(), padding, spacing);
		}

		/// <summary>
		/// Inset of the label by the button's padding: a left-aligned label (dropdown) keeps its left margin
		/// and stays clear of a trailing icon, a centred one stays centred. Buttons without padding keep the
		/// label full-stretch.
		/// </summary>
		private static void ApplyLabelPadding(UiBuildContext context, UiButtonBinding binding) {
			if (!binding.Label)
				return;

			var rect = binding.Label.rectTransform;

			if (context.Props == null || !context.Props.Has("padding")) {
				rect.offsetMin = Vector2.zero;
				rect.offsetMax = Vector2.zero;
				return;
			}

			var padding = context.Edge("padding", UiEdge.Zero);
			rect.offsetMin = new Vector2(padding.Left, padding.Bottom);
			rect.offsetMax = new Vector2(-padding.Right, -padding.Top);
		}

		private static void ApplyIcon(UiBuildContext context, UiButtonBinding binding) {
			var content = binding.Content;
			if (!content)
				return;

			var source = context.Raw("icon") != null ? context.Value("icon") : null;
			var icon = content.Find("icon") as RectTransform;

			if (source == null) {
				if (icon && icon.gameObject.activeSelf)
					icon.gameObject.SetActive(false);

				return;
			}

			if (!icon) {
				icon = CreateRect("icon", content);
				icon.gameObject.AddComponent<Image>().raycastTarget = false;
			}

			icon.gameObject.SetActive(true);
			icon.anchorMin = new Vector2(0.5f, 0.5f);
			icon.anchorMax = new Vector2(0.5f, 0.5f);
			icon.pivot = new Vector2(0.5f, 0.5f);
			icon.sizeDelta = Vector2.one * context.Num("icon-size", 32f);
			icon.anchoredPosition = Vector2.zero;

			var image = icon.GetOrAddComponent<Image>();
			image.enabled = true;
			image.preserveAspect = true;
			UiElementsBuiltin.ApplySprite(context, image, source);

			var tint = context.ColorOf("icon-color") ?? context.ColorOf("color") ?? Color.white;
			if (image.color != tint)
				image.color = tint;
		}

		private static void ApplyTrailingIcon(UiBuildContext context, UiButtonBinding binding) {
			var face = context.GameObject.transform.Find("face") as RectTransform;
			if (!face)
				return;

			var source = context.Raw("icon-right") != null ? context.Value("icon-right") : null;
			var icon = face.Find("icon-right") as RectTransform;

			if (source == null) {
				if (icon && icon.gameObject.activeSelf)
					icon.gameObject.SetActive(false);

				return;
			}

			if (!icon) {
				icon = CreateRect("icon-right", face);
				icon.gameObject.AddComponent<Image>().raycastTarget = false;
			}

			icon.gameObject.SetActive(true);
			var size = context.Num("icon-size", 44f);
			var inset = context.Num("icon-inset", 22f);
			icon.anchorMin = new Vector2(1f, 0.5f);
			icon.anchorMax = new Vector2(1f, 0.5f);
			icon.pivot = new Vector2(1f, 0.5f);
			icon.sizeDelta = new Vector2(size, size);
			icon.anchoredPosition = new Vector2(-inset, 0f);

			var image = icon.GetOrAddComponent<Image>();
			image.enabled = true;
			image.preserveAspect = true;
			UiElementsBuiltin.ApplySprite(context, image, source);

			var tint = context.ColorOf("icon-right-color") ?? context.ColorOf("color") ?? Color.white;
			if (image.color != tint)
				image.color = tint;
		}

		private static void ApplyColors(Button button, Color background, Color? hover, Color? pressed, bool tinted, Color disabled) {
			var colors = button.colors;

			colors.normalColor = tinted ? background : Color.white;
			colors.highlightedColor = hover ?? colors.normalColor;
			colors.pressedColor = pressed ?? colors.highlightedColor;
			colors.selectedColor = colors.normalColor;
			colors.disabledColor = disabled;
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.1f;
			button.colors = colors;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
		}

		private static readonly Color _defaultDisabledTint = new Color(1f, 1f, 1f, 0.012f);

		private static void ApplyPreferredSize(
			UiBuildContext context,
			UiButtonBinding binding,
			string label,
			UiLength defaultWidth,
			UiLength defaultHeight
		) {
			var props = context.Props;
			var element = context.GameObject.GetOrAddComponent<LayoutElement>();
			var padding = context.Edge("padding", new UiEdge(16f, 8f, 16f, 8f));
			var width = UiLength.Parse(context.Value("width"), defaultWidth);
			var height = UiLength.Parse(context.Value("height"), defaultHeight);
			var preferred = string.IsNullOrEmpty(label)
				? PreferredContent(binding.Content)
				: binding.Label.GetPreferredValues(label);

			if (props == null || width.Unit == UiLength.Kind.Auto)
				element.preferredWidth = Mathf.Ceil(preferred.x + padding.Left + padding.Right);

			if (props == null || height.Unit == UiLength.Kind.Auto)
				element.preferredHeight = Mathf.Ceil(preferred.y + padding.Top + padding.Bottom);
		}

		private static Vector2 PreferredContent(RectTransform content) {
			if (!content)
				return Vector2.zero;

			var size = Vector2.zero;

			for (var i = 0; i < content.childCount; i++) {
				var child = content.GetChild(i) as RectTransform;

				if (!child || !child.gameObject.activeSelf)
					continue;

				if (child.TryGetComponent(out LayoutElement ignored)
					&& ignored.ignoreLayout)
					continue;

				size.x = Mathf.Max(size.x, LayoutUtility.GetPreferredWidth(child));
				size.y = Mathf.Max(size.y, LayoutUtility.GetPreferredHeight(child));
			}

			return size;
		}

		public override RectTransform Content(GameObject gameObject)
			=> gameObject && gameObject.TryGetComponent(out UiButtonBinding binding) ? binding.Content : base.Content(gameObject);
	}

	/// <summary>
	/// Sizes a button used as a card to the content it holds: the vertical group of its content measures the
	/// children, and the layout element of the button has to repeat it, because the group is mounted after the
	/// pass that lays the button out.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiCardContent : MonoBehaviour {
		public RectTransform Content;
		public LayoutElement Element;
		public UiEdge Padding;
		public float Spacing;

		private bool _watching;

		public void Bind(RectTransform content, LayoutElement element, UiEdge padding, float spacing) {
			if (Content != content)
				Unwatch();

			Content = content;
			Element = element;
			Padding = padding;
			Spacing = spacing;

			Watch();
			Refresh();
		}

		private void OnEnable()
			=> Watch();

		private void OnDisable() {
			Unwatch();

			if (Element)
				Element.preferredHeight = -1f;
		}

		private void Watch() {
			if (_watching || !Content || !isActiveAndEnabled)
				return;

			UiRectWatcher.Watch(Content, Refresh);
			_watching = true;
		}

		private void Unwatch() {
			if (!_watching)
				return;

			if (Content)
				UiRectWatcher.Unwatch(Content, Refresh);

			_watching = false;
		}

		public void Refresh() {
			if (!Content || !Element)
				return;

			var height = 0f;
			var count = 0;

			for (var i = 0; i < Content.childCount; i++) {
				var child = Content.GetChild(i) as RectTransform;

				if (!child || !child.gameObject.activeSelf)
					continue;

				if (child.TryGetComponent(out LayoutElement ignored)
					&& ignored.ignoreLayout)
					continue;

				if (count++ > 0)
					height += Spacing;

				height += LayoutUtility.GetPreferredHeight(child);
			}

			if (Element.preferredHeight != Mathf.Ceil(height + Padding.Top + Padding.Bottom))
				Element.preferredHeight = Mathf.Ceil(height + Padding.Top + Padding.Bottom);
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiProgressFill : MonoBehaviour {
		public Image Fill;
		public Func<float> Provider;

		public void Refresh() {
			if (!Fill || Provider == null)
				return;

			var value = Mathf.Clamp01(Provider());

			Fill.fillAmount = value;
			Fill.enabled = value > 0f;
		}
	}

	/// <summary>
	/// Shows a texture handed over directly, through a sprite made for it and owned by the element: the frame it
	/// is handed another texture releases the previous sprite, and so does its destruction, so nothing piles up
	/// while the menu lives.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiTextureSprite : MonoBehaviour {
		private Texture2D _texture;
		private Sprite _sprite;

		public Sprite Bind(Texture2D texture) {
			if (_texture == texture && _sprite)
				return _sprite;

			Release();

			_texture = texture;

			if (!texture)
				return null;

			_sprite = Sprite.Create(
				texture,
				new Rect(0f, 0f, texture.width, texture.height),
				new Vector2(0.5f, 0.5f),
				100f
			);
			_sprite.name = texture.name;

			return _sprite;
		}

		public void Release() {
			if (_sprite)
				_sprite.Destroy();

			_sprite = null;
			_texture = null;
		}

		private void OnDestroy()
			=> Release();
	}

	[DisallowMultipleComponent]
	public sealed class UiScrollBinding : MonoBehaviour {
		public ScrollRect Scroll;
		public RectTransform Viewport;
		public RectTransform Content;
		public VerticalLayoutGroup Vertical;
		public HorizontalLayoutGroup Horizontal;
		public ContentSizeFitter Fitter;
		public Scrollbar VerticalBar;
		public Image Handle;
	}

	/// <summary>
	/// Reserves the room a vertical scrollbar needs: the bar and its right margin only while the list overflows,
	/// the matching gutter on the left always, so the content never shifts when the bar appears.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiScrollInset : MonoBehaviour {
		public RectTransform Content;
		public RectTransform Viewport;
		public float Left;
		public float Right;
		public bool Vertical;

		/// <summary>
		/// Subscribes to the size of the content. Called by the handler: the component is enabled before it is
		/// handed its rects, so it cannot wire itself from <c>OnEnable</c>.
		/// </summary>
		public void Bind() {
			if (!Content)
				return;

			UiRectWatcher.Watch(Content, Apply);
			Apply();
		}

		private void Apply() {
			if (!Content || !Viewport)
				return;

			var shown = Vertical && Content.rect.height > Viewport.rect.height + 0.5f;
			var right = shown ? Right : 0f;
			var max = Viewport.offsetMax;

			if (!Mathf.Approximately(max.x, -right))
				Viewport.offsetMax = new Vector2(-right, max.y);
		}
	}

	/// <summary>
	/// Hides the dots drawn on the handle of a scrollbar while the handle is too short to hold them: the icon needs
	/// its own height plus a margin, so a thin handle stays plain instead of overflowing the track.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiScrollHandleIcon : MonoBehaviour {
		public RectTransform Handle;
		public RectTransform Icon;
		public float Margin = 32f;

		/// <summary>
		/// Subscribes to the size of the handle. Called by the handler, which hands the rects over after the
		/// component is enabled.
		/// </summary>
		public void Bind() {
			if (!Handle || !Icon)
				return;

			UiRectWatcher.Watch(Handle, Apply);
			Apply();
		}

		private void Apply() {
			if (!Handle || !Icon)
				return;

			var visible = Icon.rect.height <= Handle.rect.height - Margin;

			if (Icon.gameObject.activeSelf != visible)
				Icon.gameObject.SetActive(visible);
		}
	}

	internal sealed class ScrollHandler : UiElementHandler {
		/// <summary>
		/// Keeps the bar right after the viewport: the viewport is a masked panel drawn over what precedes it, so a
		/// bar that ends up before it is hidden by the content.
		/// </summary>
		private static void OrderBar(Transform root) {
			if (!root || root.Find("scrollbar") is not RectTransform bar)
				return;

			if (root.Find("viewport") is not RectTransform viewport)
				return;

			var target = Mathf.Min(
				viewport.GetSiblingIndex() + 1,
				root.childCount - 1
			);

			if (bar.GetSiblingIndex() != target)
				bar.SetSiblingIndex(target);
		}

		private const float BAR_WIDTH = 24f;
		private const float BAR_RIGHT = 16f;
		private const float BAR_VERTICAL = 0f;

		public override string Tag
			=> "scroll";

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("scroll", context.Container);
			var scroll = rect.gameObject.AddComponent<ScrollRect>();
			scroll.movementType = ScrollRect.MovementType.Elastic;
			scroll.elasticity = 0.1f;
			scroll.inertia = true;
			scroll.decelerationRate = 0.135f;
			scroll.scrollSensitivity = 8f;
			rect.gameObject.AddComponent<ScrollDragFix>();

			var viewport = CreateRect("viewport", rect);
			UiElementsBuiltin.Stretch(viewport);
			viewport.gameObject.AddComponent<RectMask2D>();

			var viewportImage = viewport.gameObject.AddComponent<Image>();
			viewportImage.color = Color.white;
			viewportImage.raycastTarget = true;

			var clip = viewport.gameObject.AddComponent<Mask>();
			clip.showMaskGraphic = false;
			clip.enabled = true;

			var content = CreateRect("content", viewport);
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.sizeDelta = Vector2.zero;
			content.anchoredPosition = Vector2.zero;

			var fadeEnabled = context.Flag("fade", true);

			if (fadeEnabled) {
				CreateGradient(
					context,
					viewport,
					"gradient_top",
					"textures/gradient_tb.png",
					1f
				);
				CreateGradient(
					context,
					viewport,
					"gradient_bottom",
					"textures/gradient_bt.png",
					0f
				);
			}

			// Scrollbar of `scroll.prefab` (the one the modal uses): an invisible track, a 24px handle and a
			// `dots` image centred on it, 16px from the right and 20px from the top and bottom.
			var barRect = CreateRect("scrollbar", rect);
			barRect.anchorMin = new Vector2(1f, 0f);
			barRect.anchorMax = new Vector2(1f, 1f);
			barRect.pivot = new Vector2(1f, 1f);
			barRect.offsetMin = new Vector2(-(BAR_RIGHT + BAR_WIDTH), BAR_VERTICAL);
			barRect.offsetMax = new Vector2(-BAR_RIGHT, -BAR_VERTICAL);

			var track = barRect.gameObject.AddComponent<Image>();
			track.color = new Color(1f, 1f, 1f, 0f);
			track.raycastTarget = true;
			UiElementsBuiltin.ApplySprite(context, track, "textures/normal_background.png");
			track.type = Image.Type.Sliced;
			track.pixelsPerUnitMultiplier = 10f;

			var sliding = CreateRect("sliding", barRect);
			UiElementsBuiltin.Stretch(sliding);

			var handle = CreateRect("handle", sliding);
			handle.anchorMin = new Vector2(0f, 0f);
			handle.anchorMax = new Vector2(1f, 1f);
			handle.pivot = new Vector2(0.5f, 0.5f);
			handle.sizeDelta = Vector2.zero;
			var handleImage = handle.gameObject.AddComponent<Image>();
			handleImage.color = new Color(1f, 1f, 1f, 0.050980393f);
			handleImage.raycastTarget = true;
			UiElementsBuiltin.ApplySprite(context, handleImage, "textures/normal_background.png");
			handleImage.type = Image.Type.Sliced;
			handleImage.pixelsPerUnitMultiplier = 10f;

			// `Handle/Image`: the `dots` texture centred on the handle (60x60, white 0.149), as in the prefab.
			var handleDot = CreateRect("image", handle);
			handleDot.anchorMin = new Vector2(0.5f, 0.5f);
			handleDot.anchorMax = new Vector2(0.5f, 0.5f);
			handleDot.pivot = new Vector2(0.5f, 0.5f);
			handleDot.sizeDelta = new Vector2(60f, 60f);
			handleDot.anchoredPosition = Vector2.zero;
			var handleDotImage = handleDot.gameObject.AddComponent<Image>();
			handleDotImage.color = new Color(1f, 1f, 1f, 0.14901961f);
			handleDotImage.raycastTarget = false;
			UiElementsBuiltin.ApplySprite(context, handleDotImage, "textures/dots.png");
			handleDotImage.type = Image.Type.Simple;
			handleDotImage.pixelsPerUnitMultiplier = 1f;
			handleDot.gameObject.SetActive(false);

			var handleIcon = handle.gameObject.AddComponent<UiScrollHandleIcon>();
			handleIcon.Handle = handle;
			handleIcon.Icon = handleDot;
			handleIcon.Bind();

			var bar = barRect.gameObject.AddComponent<Scrollbar>();
			bar.handleRect = handle;
			UiElementsBuiltin.Press(barRect.gameObject);
			bar.targetGraphic = handleImage;
			bar.direction = Scrollbar.Direction.BottomToTop;

			var binding = rect.gameObject.AddComponent<UiScrollBinding>();
			binding.Scroll = scroll;
			binding.Viewport = viewport;
			binding.Content = content;
			binding.VerticalBar = bar;
			binding.Handle = handleImage;

			var inset = rect.gameObject.AddComponent<UiScrollInset>();
			inset.Content = content;
			inset.Viewport = viewport;
			inset.Right = BAR_WIDTH + BAR_RIGHT;
			inset.Bind();
			inset.Bind();

			scroll.viewport = viewport;
			scroll.content = content;

			if (!fadeEnabled)
				return rect.gameObject;

			var fade = rect.gameObject.AddComponent<UiScrollFade>();
			fade.Scroll = scroll;
			fade.Top = viewport.Find("gradient_top") as RectTransform;
			fade.Bottom = viewport.Find("gradient_bottom") as RectTransform;
			fade.Bind();

			if (fade.Top)
				fade.Top.SetAsLastSibling();

			if (fade.Bottom)
				fade.Bottom.SetAsLastSibling();

			return rect.gameObject;
		}

		private static void CreateGradient(UiBuildContext context, RectTransform parent, string name, string sprite, float anchorY) {
			var rect = CreateRect(name, parent);
			rect.anchorMin = new Vector2(0f, anchorY);
			rect.anchorMax = new Vector2(1f, anchorY);
			rect.pivot = new Vector2(0.5f, anchorY);
			rect.sizeDelta = new Vector2(0f, 64f);
			rect.anchoredPosition = Vector2.zero;
			rect.gameObject.GetOrAddComponent<LayoutElement>().ignoreLayout = true;

			var image = rect.gameObject.AddComponent<Image>();
			image.raycastTarget = false;
			UiElementsBuiltin.ApplySprite(context, image, sprite);
			UiElementsBuiltin.ApplyMaterial(context, image, "materials/background.mat");

			if (!UiDepth.IsOverlay(rect))
				image.material = UiDepth.Overlay(image.material);
		}

		public override void Update(UiBuildContext context) {
			var binding = context.GameObject.TryGetComponent(out UiScrollBinding foundScrollBinding)
				? foundScrollBinding
				: null;
			if (!binding)
				return;

			OrderBar(context.GameObject.transform);
			var vertical = context.Flag("vertical", true);
			var horizontal = context.Flag("horizontal", false);

			binding.Scroll.horizontal = horizontal;
			binding.Scroll.vertical = vertical;

			if (binding.VerticalBar) {
				var barRect = (RectTransform)binding.VerticalBar.transform;
				var edge = context.Edge("padding", UiEdge.Zero);
				barRect.offsetMin = new Vector2(barRect.offsetMin.x, edge.Bottom);
				barRect.offsetMax = new Vector2(barRect.offsetMax.x, -edge.Top);

				binding.Scroll.verticalScrollbar = vertical
					? binding.VerticalBar
					: null;
				binding.Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

				if (!vertical && binding.VerticalBar.gameObject.activeSelf)
					binding.VerticalBar.gameObject.SetActive(false);
			}

			// The viewport only reserves room for the bar while it is shown (see UiScrollInset).
			if (binding.Viewport && context.GameObject.TryGetComponent(out UiScrollInset inset))
				inset.Vertical = vertical;

			var gradient = context.ColorOf("gradient") ?? context.ColorOf("background") ?? Color.white;

			foreach (var name in new[] { "gradient_top", "gradient_bottom" }) {
				var child = context.GameObject.transform.Find(name);

				if (child && child.TryGetComponent(out Image gradientImage) && gradientImage.color != gradient)
					gradientImage.color = gradient;
			}

			ApplyFollow(context, binding);

			var content = binding.Content;
			if (!content)
				return;

			var gap = context.Num("gap", 0f);
			var padding = UiElementsBuiltin.ToOffset(context.Edge("padding", UiEdge.Zero));

			var horizontalOnly = horizontal && !vertical;

			if (horizontalOnly) {
				var group = content.GetOrAddComponent<HorizontalLayoutGroup>();
				group.enabled = true;
				group.padding = padding;
				group.spacing = gap;
				group.childControlWidth = true;
				group.childControlHeight = true;
				group.childForceExpandWidth = false;
				group.childForceExpandHeight = false;

				if (content.TryGetComponent(out VerticalLayoutGroup other))
					other.enabled = false;
			} else {
				var group = content.GetOrAddComponent<VerticalLayoutGroup>();
				group.enabled = true;
				group.padding = padding;
				group.spacing = gap;
				group.childControlWidth = true;
				group.childControlHeight = true;
				group.childForceExpandWidth = false;
				group.childForceExpandHeight = false;

				if (content.TryGetComponent(out HorizontalLayoutGroup other))
					other.enabled = false;
			}

			var anchorMin = horizontalOnly ? new Vector2(0f, 0f) : new Vector2(0f, 1f);
			var anchorMax = horizontalOnly ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
			var pivot = horizontalOnly ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f);

			if (content.anchorMin != anchorMin)
				content.anchorMin = anchorMin;
			if (content.anchorMax != anchorMax)
				content.anchorMax = anchorMax;
			if (content.pivot != pivot)
				content.pivot = pivot;

			var fitter = content.GetOrAddComponent<ContentSizeFitter>();
			fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
			fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
		}

		private static void ApplyFollow(UiBuildContext context, UiScrollBinding binding) {
			var follow = context.Flag("follow", false);
			var follower = context.GameObject.TryGetComponent(out UiScrollFollow foundFollower)
				? foundFollower
				: null;

			if (follow) {
				if (!follower)
					follower = context.GameObject.AddComponent<UiScrollFollow>();

				follower.Scroll = binding.Scroll;

				if (!follower.enabled)
					follower.enabled = true;

				follower.Bind();
			} else if (follower && follower.enabled) {
				follower.Scroll = null;
				follower.enabled = false;
			}
		}

		public override RectTransform Content(GameObject gameObject)
			=> gameObject && gameObject.TryGetComponent(out UiScrollBinding binding) ? binding.Content : base.Content(gameObject);
	}

	/// <summary>
	/// Keeps the scroll on its last entry (<c>follow</c>): while the content grows, the view jumps to the
	/// bottom, but only as long as the reader is already there, so scrolling back through the log is not
	/// interrupted by the next line.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiScrollFollow : MonoBehaviour {
		public ScrollRect Scroll;

		private float _height = -1f;
		private bool _atBottom = true;
		private ScrollRect _bound;

		/// <summary>
		/// Subscribes to the list it has to follow. The handler hands the rects over after the component is
		/// enabled, so it cannot wire itself from <c>OnEnable</c>.
		/// </summary>
		public void Bind() {
			if (!Scroll)
				return;

			if (!ReferenceEquals(_bound, Scroll)) {
				Unbind();

				_bound = Scroll;
				UiScrollEvents.Scrolled.AddListener(OnListScrolled);
				Scroll.onValueChanged.AddListener(OnValueChanged);

				if (Scroll.content)
					UiRectWatcher.Watch(Scroll.content, OnContentChanged);
			}

			Apply();
		}

		public void Unbind() {
			if (!_bound)
				return;

			UiScrollEvents.Scrolled.RemoveListener(OnListScrolled);
			_bound.onValueChanged.RemoveListener(OnValueChanged);

			if (_bound.content)
				UiRectWatcher.Unwatch(_bound.content, OnContentChanged);

			_bound = null;
			_height = -1f;
			_atBottom = true;
		}

		private void OnDisable()
			=> Unbind();

		private void OnListScrolled(ScrollRect scroll) {
			if (ReferenceEquals(scroll, Scroll))
				Record();
		}

		private void OnValueChanged(Vector2 _)
			=> Record();

		/// <summary>
		/// Latches where the reader is, from the moves they made. It cannot be read after a growth: the
		/// content is taller then, so the same offset that meant "bottom" a moment ago reports "top". Moves
		/// raised while the height is not the one last seen are therefore ignored, whatever their origin.
		/// </summary>
		private void Record() {
			if (!Scroll || !Scroll.content)
				return;

			var height = Scroll.content.rect.height;

			if (!Mathf.Approximately(height, _height))
				return;

			var viewport = Scroll.viewport
				? Scroll.viewport
				: Scroll.transform as RectTransform;

			if (!viewport)
				return;

			var overflowing = height > viewport.rect.height + 0.5f;

			_atBottom = !overflowing || Scroll.verticalNormalizedPosition <= 0.001f;
		}

		private void OnContentChanged()
			=> Apply();

		private void Apply() {
			if (!Scroll || !Scroll.content)
				return;

			var height = Scroll.content.rect.height;

			if (Mathf.Approximately(height, _height))
				return;

			_height = height;

			if (_atBottom)
				Scroll.verticalNormalizedPosition = 0f;
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiToggleBinding : MonoBehaviour {
		public Toggle Toggle;
		public TextMeshProUGUI Label;
		public Delegate Action;
		public bool Suppress;

		public void Set(bool value) {
			Suppress = true;
			Toggle.SetIsOnWithoutNotify(value);
			Suppress = false;
		}

		public void Invoke(bool value) {
			if (Suppress)
				return;

			switch (Action) {
				case null:
					return;
				case Action<bool> action:
					action(value);
					break;
				default:
					Action.DynamicInvoke(value);
					break;
			}
		}
	}

	internal sealed class ToggleHandler : UiElementHandler {
		public override string Tag
			=> "toggle";

		public override UiLength DefaultWidth
			=> UiLength.Auto;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("toggle", context.Container);

			var background = rect.gameObject.AddComponent<Image>();
			background.raycastTarget = true;

			var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
			group.childAlignment = TextAnchor.MiddleLeft;
			group.childControlWidth = true;
			group.childControlHeight = true;
			group.childForceExpandWidth = false;
			group.childForceExpandHeight = false;
			group.spacing = 8f;

			var boxRect = CreateRect("box", rect);
			var boxElement = boxRect.gameObject.AddComponent<LayoutElement>();
			boxElement.minWidth = boxElement.preferredWidth = 22f;
			boxElement.minHeight = boxElement.preferredHeight = 22f;
			boxElement.flexibleWidth = 0f;
			boxElement.flexibleHeight = 0f;

			var boxImage = boxRect.gameObject.AddComponent<Image>();
			boxImage.raycastTarget = false;

			var checkRect = CreateRect("check", boxRect);
			UiElementsBuiltin.Stretch(checkRect, 4f);
			var checkImage = checkRect.gameObject.AddComponent<Image>();
			checkImage.color = new Color(1f, 1f, 1f, 0.9f);
			checkImage.raycastTarget = false;

			var labelRect = CreateRect("label", rect);
			var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
			label.raycastTarget = false;
			label.alignment = TextAlignmentOptions.Left;

			var toggle = rect.gameObject.AddComponent<Toggle>();
			toggle.targetGraphic = background;
			toggle.graphic = checkImage;
			toggle.isOn = false;
				UiElementsBuiltin.Press(rect.gameObject);

			var binding = rect.gameObject.AddComponent<UiToggleBinding>();
			binding.Toggle = toggle;
			binding.Label = label;
			binding.Action = null;

			toggle.onValueChanged.AddListener(binding.Invoke);
			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var binding = context.GameObject.TryGetComponent(out UiToggleBinding foundBinding)
				? foundBinding
				: null;
			if (!binding)
				return;

			var value = context.Flag("value", context.Flag("checked", false));
			if (binding.Toggle.isOn != value)
				binding.Set(value);

			var label = context.Str("text", string.Empty);
			if (binding.Label.text != label)
				binding.Label.text = label;

			binding.Label.fontSize = context.Num("size", 22f);
			binding.Label.color = context.ColorOf("color") ?? Color.white;

			var boxImage = binding.Toggle.targetGraphic as Image;
			if (boxImage) {
				var background = context.ColorOf("background") ?? new Color(1f, 1f, 1f, 0.15f);
				if (boxImage.color != background)
					boxImage.color = background;
			}

			var check = binding.Toggle.graphic as Image;
			if (check) {
				var color = context.ColorOf("check") ?? new Color(1f, 1f, 1f, 0.9f);
				if (check.color != color)
					check.color = color;
			}

			var action = context.Handler("onChanged");
			if (!ReferenceEquals(binding.Action, action))
				binding.Action = action;

			binding.Toggle.interactable = !context.Flag("disabled", false);
		}
	}

	/// <summary>
	/// Switch of the settings rows, drawn like the CCK toggle prefab: a rounded track that lights up when the
	/// value is on, and a knob sliding to the matching end.
	/// </summary>
	internal sealed class SwitchHandler : UiElementHandler {
		private const string TrackName = "track";
		private const string OnName = "on";
		private const string KnobName = "knob";

		public override string Tag
			=> "switch";

		public override UiLength DefaultWidth
			=> UiLength.Pixels(70f);

		public override UiLength DefaultHeight
			=> UiLength.Pixels(60f);

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("switch", context.Container);

			var hit = rect.gameObject.AddComponent<Image>();
			hit.color = Color.clear;
			hit.raycastTarget = true;

			var trackRect = CreateRect(TrackName, rect);
			var track = trackRect.gameObject.AddComponent<Image>();
			track.raycastTarget = false;

			var onRect = CreateRect(OnName, rect);
			var on = onRect.gameObject.AddComponent<Image>();
			on.raycastTarget = false;

			var knobRect = CreateRect(KnobName, rect);
			var knob = knobRect.gameObject.AddComponent<Image>();
			knob.raycastTarget = false;

			var toggle = rect.gameObject.AddComponent<Toggle>();
			toggle.targetGraphic = hit;
			toggle.graphic = null;
			toggle.isOn = false;
			toggle.transition = Selectable.Transition.None;
			toggle.navigation = new Navigation { mode = Navigation.Mode.None };

			var binding = rect.gameObject.AddComponent<UiToggleBinding>();
			binding.Toggle = toggle;

			toggle.onValueChanged.AddListener(binding.Invoke);

			var motion = rect.gameObject.AddComponent<UiSwitchKnob>();
			motion.Knob = knobRect;

			toggle.onValueChanged.AddListener(on => ApplyState(onRect, motion, on));
			UiElementsBuiltin.Press(rect.gameObject);
			return rect.gameObject;
		}

		/// <summary>Paints the state of a switch: the track that lights up, and the knob that slides.</summary>
		private static void ApplyState(RectTransform onRect, UiSwitchKnob motion, bool on) {
			if (onRect)
				onRect.gameObject.SetActive(on);

			if (motion)
				motion.Value = on;
		}

		public override void Update(UiBuildContext context) {
			var binding = context.GameObject.TryGetComponent(out UiToggleBinding switchBinding)
				? switchBinding
				: null;
			var motion = context.GameObject.TryGetComponent(out UiSwitchKnob foundMotion)
				? foundMotion
				: null;

			if (!binding)
				return;

			var value = context.Flag("value", context.Flag("checked", false));
			var width = context.Num("width", 70f);
			var track = context.Num("track-height", 36f);
			var knob = context.Num("knob-size", 32f);
			var source = context.Value("src", "@drawable/panel");

			var trackRect = context.GameObject.transform.Find(TrackName) as RectTransform;
			var onRect = context.GameObject.transform.Find(OnName) as RectTransform;
			var knobRect = context.GameObject.transform.Find(KnobName) as RectTransform;

			ApplyTrack(context, trackRect, source, track, context.ColorOf("background") ?? new Color(0.18f, 0.18f, 0.18f, 1f));
			ApplyTrack(context, onRect, source, track, context.ColorOf("active") ?? new Color(0f, 0.6f, 1f, 1f));

			if (knobRect) {
				knobRect.anchorMin = new Vector2(0.5f, 0.5f);
				knobRect.anchorMax = new Vector2(0.5f, 0.5f);
				knobRect.pivot = new Vector2(0.5f, 0.5f);
				knobRect.sizeDelta = new Vector2(knob, knob);

				var image = knobRect.GetComponent<Image>();
				var tint = context.ColorOf("knob") ?? new Color(0.894f, 0.894f, 0.894f, 1f);
				image.enabled = true;
				UiElementsBuiltin.ApplySprite(context, image, source);
				image.type = Image.Type.Sliced;
				image.pixelsPerUnitMultiplier = context.Ppu("knob-ppu", 4f);
				image.color = tint;
			}

			if (motion) {
				motion.Offset = Mathf.Max(0f, (width - knob) * 0.5f - 2f);
				motion.Value = value;
				motion.Bind();
			}

			ApplyState(onRect, motion, value);

			var action = context.Handler("onChanged");
			if (!ReferenceEquals(binding.Action, action))
				binding.Action = action;

			if (binding.Toggle.isOn != value)
				binding.Set(value);

			binding.Toggle.interactable = !context.Flag("disabled", false);
		}

		private static void ApplyTrack(UiBuildContext context, RectTransform rect, object source, float height, Color tint) {
			if (!rect)
				return;

			rect.anchorMin = new Vector2(0f, 0.5f);
			rect.anchorMax = new Vector2(1f, 0.5f);
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = new Vector2(0f, height);
			rect.anchoredPosition = Vector2.zero;

			var image = rect.GetComponent<Image>();
			image.enabled = true;
			UiElementsBuiltin.ApplySprite(context, image, source);
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = context.Ppu("ppu", 7f);
			image.color = tint;
		}
	}

	/// <summary>
	/// Opens the <c>&lt;link&gt;</c> a rich text holds under the pointer. The handler receives the link id, so a
	/// single sentence can carry several targets.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiTextLink : MonoBehaviour, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler {
		public TMP_Text Text;
		public Action<string> Handler;

		/// <summary>
		/// Colour the link under the pointer takes, underlined, or <c>null</c> to leave the links as the rich text
		/// draws them.
		/// </summary>
		public Color? Hover;

		private string _base;
		private string _hovered;

		public void OnPointerClick(PointerEventData eventData) {
			if (!Text || Handler == null)
				return;

			var index = TMP_TextUtilities.FindIntersectingLink(Text, eventData.position, eventData.pressEventCamera);

			if (index < 0)
				return;

			Handler(Text.textInfo.linkInfo[index].GetLinkID());
		}

		public void OnPointerMove(PointerEventData eventData) {
			if (!Text || !Hover.HasValue)
				return;

			var index = TMP_TextUtilities.FindIntersectingLink(Text, eventData.position, eventData.pressEventCamera);

			SetHovered(index < 0 ? null : Text.textInfo.linkInfo[index].GetLinkID());
		}

		public void OnPointerExit(PointerEventData eventData)
			=> SetHovered(null);

		private void OnDisable()
			=> SetHovered(null);

		/// <summary>
		/// The text with every link underlined and the hovered one wrapped in its colour: the element calls it with
		/// the value it is about to assign, so the style is not lost when the label is rebuilt.
		/// </summary>
		public string Stylize(string value) {
			_base = value;

			if (string.IsNullOrEmpty(value))
				return value;

			var builder = new StringBuilder(value.Length + 16);
			var hovered = _hovered != null && Hover.HasValue;
			var index = 0;

			while (index < value.Length) {
				var from = value.IndexOf("<link=", index, StringComparison.Ordinal);

				if (from < 0)
					break;

				var tag = value.IndexOf('>', from);

				if (tag < 0)
					break;

				var close = value.IndexOf("</link>", tag + 1, StringComparison.Ordinal);

				if (close < 0)
					break;

				var id = value[(from + 6)..tag].Trim('"', '\'');
				var current = hovered && id == _hovered;

				builder.Append(value, index, tag + 1 - index);

				if (current)
					builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Hover.Value)).Append("><u>");
				else
					builder.Append("<u>");

				builder.Append(value, tag + 1, close - tag - 1);
				builder.Append("</u>");

				if (current)
					builder.Append("</color>");

				builder.Append("</link>");
				index = close + 7;
			}

			if (index == 0)
				return value;

			builder.Append(value, index, value.Length - index);

			return builder.ToString();
		}

		private void SetHovered(string id) {
			if (!Text || id == _hovered)
				return;

			_hovered = id;
			Text.text = Stylize(_base ?? Text.text);
			Text.ForceMeshUpdate();
		}
	}

	/// <summary>
	/// Wires the events of an <c>input</c> to the handlers the element was built with. The delegates are
	/// assigned by the handler, so they are read at call time: a rebuilt input keeps the same component.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UiInputBinding : MonoBehaviour {
		internal const string ActionName = "action";

		public TMP_InputField Field;
		public Delegate Changed;
		public Delegate Submit;
		public Delegate ActionHandler;
		public bool KeepFocus;

		internal RectTransform Area;
		internal float ActionInset;
		internal float ActionWidth;
		internal GameObject Trailing;

		private Button _actionButton;

		private void Awake() {
			if (!Field)
				Field = GetComponent<TMP_InputField>();
		}

		private void OnEnable() {
			if (!Field)
				return;

			Field.onValueChanged.AddListener(OnValueChanged);
			Field.onSubmit.AddListener(OnSubmit);
			SyncAction();
		}

		private void OnDisable() {
			if (!Field)
				return;

			Field.onValueChanged.RemoveListener(OnValueChanged);
			Field.onSubmit.RemoveListener(OnSubmit);
		}

		private static readonly List<TMP_InputField> _peers = new();
		private int _submitted = -1;
		private bool _refocus;

		/// <summary>
		/// Keeps the field declared as the focused one and walks the fields of its form with <c>Tab</c> and
		/// <c>Shift+Tab</c> like a browser form does. <c>Enter</c> is left to the field itself, which raises
		/// <c>onSubmit</c>: handling it here too would submit twice for one key.
		/// </summary>
		private void Update() {
			if (!Field || !Field.isFocused)
				return;

			UiKeyboardFocus.Report();

			var keyboard = UnityEngine.InputSystem.Keyboard.current;

			if (keyboard == null)
				return;

			if (keyboard.tabKey.wasPressedThisFrame) {
				var backward = keyboard.leftShiftKey.isPressed
					|| keyboard.rightShiftKey.isPressed;

				Focus(backward ? -1 : 1);
			}
		}

		private void Focus(int direction) {
			var peers = PeersOf();

			if (peers.Count < 2)
				return;

			var index = peers.IndexOf(Field);

			if (index < 0)
				return;

			var target = peers[(index + direction + peers.Count) % peers.Count];

			if (!target || target == Field)
				return;

			if (EventSystem.current)
				EventSystem.current.SetSelectedGameObject(target.gameObject);

			target.ActivateInputField();
			target.caretPosition = target.text?.Length ?? 0;
		}

		/// <summary>
		/// Fields of the form: the closest ancestor holding more than one, so a page with several forms keeps each
		/// Tab cycle to itself.
		/// </summary>
		private List<TMP_InputField> PeersOf() {
			var node = transform;

			while (node) {
				_peers.Clear();
				node.GetComponentsInChildren(false, _peers);
				_peers.RemoveAll(field => !field || !field.interactable || field.readOnly);

				if (_peers.Count > 1)
					return _peers;

				node = node.parent;
			}

			_peers.Clear();
			transform.root.GetComponentsInChildren(false, _peers);
			_peers.RemoveAll(field => !field || !field.interactable || field.readOnly);
			return _peers;
		}

		/// <summary>Wires the icon held by the field; <c>null</c> removes it.</summary>
		public void BindAction(GameObject holder) {
			if (Trailing == holder) {
				SyncAction();
				return;
			}

			if (_actionButton)
				_actionButton.onClick.RemoveListener(InvokeAction);

			Trailing = holder;
			_actionButton = holder ? holder.GetComponent<Button>() : null;

			if (_actionButton)
				_actionButton.onClick.AddListener(InvokeAction);

			SyncAction();
		}

		/// <summary>
		/// The action only shows while the field holds something: its room is taken from the text area on the same
		/// edge, so the text never runs under the icon.
		/// </summary>
		public void SyncAction() {
			var shown = Trailing && Field && !string.IsNullOrEmpty(Field.text);

			if (Trailing && Trailing.activeSelf != shown)
				Trailing.SetActive(shown);

			if (!Area)
				return;

			var max = Area.offsetMax;
			var right = -(ActionInset + (shown ? ActionWidth : 0f));

			if (!Mathf.Approximately(max.x, right))
				Area.offsetMax = new Vector2(right, max.y);
		}

		private void InvokeAction() {
			switch (ActionHandler) {
				case null:
					return;
				case Action action:
					action();
					break;
				default:
					ActionHandler.DynamicInvoke();
					break;
			}
		}

		private void OnValueChanged(string value) {
			switch (Changed) {
				case null:
					break;
				case Action<string> action:
					action(value);
					break;
				default:
					Changed.DynamicInvoke(value);
					break;
			}

			SyncAction();
		}

		/// <summary>
		/// Field declared with <c>keep-focus</c>: the field deselects itself when it raises <c>onSubmit</c>, so the
		/// focus is given back once the handlers ran, like a chat box that stays ready for the next message.
		/// </summary>
		private void LateUpdate() {
			if (!_refocus)
				return;

			_refocus = false;

			if (!Field || !Field.isActiveAndEnabled || !Field.interactable)
				return;

			if (EventSystem.current)
				EventSystem.current.SetSelectedGameObject(Field.gameObject);

			Field.ActivateInputField();
			Field.caretPosition = Field.text?.Length ?? 0;
		}

		private void OnSubmit(string value) {
			if (_submitted == Time.frameCount)
				return;

			_submitted = Time.frameCount;

			if (KeepFocus)
				_refocus = true;

			switch (Submit) {
				case null:
					return;
				case Action<string> action:
					action(value);
					break;
				case Action action:
					action();
					break;
				default:
					Submit.DynamicInvoke(value);
					break;
			}
		}
	}

	internal sealed class InputHandler : UiElementHandler {
		public override string Tag
			=> "input";
		public override UiLength DefaultWidth
			=> UiLength.Fill;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("input", context.Container);

			var background = rect.gameObject.AddComponent<Image>();
			background.color = new Color(1f, 1f, 1f, 0.1f);
			background.raycastTarget = true;

			var viewport = CreateRect("text_area", rect);
			UiElementsBuiltin.Stretch(viewport, 12f);
			viewport.gameObject.AddComponent<RectMask2D>();

			var textRect = CreateRect("text", viewport);
			UiElementsBuiltin.Stretch(textRect);
			var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
			text.richText = false;
			text.alignment = TextAlignmentOptions.Left;
			text.textWrappingMode = TextWrappingModes.NoWrap;

			var placeholderRect = CreateRect("placeholder", viewport);
			UiElementsBuiltin.Stretch(placeholderRect);
			var placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
			placeholder.color = new Color(1f, 1f, 1f, 0.35f);
			placeholder.fontStyle = FontStyles.Italic;
			placeholder.alignment = TextAlignmentOptions.Left;
			placeholder.textWrappingMode = TextWrappingModes.NoWrap;

			var input = rect.gameObject.AddComponent<TMP_InputField>();
				UiElementsBuiltin.Press(rect.gameObject);

			// TMP builds its caret/selection renderer in OnEnable, which runs on
			// AddComponent before the text component exists: cycle the component once
			// the references are wired so the caret is actually created.
			input.enabled = false;
			input.textViewport = viewport;
			input.textComponent = text;
			input.placeholder = placeholder;
			input.targetGraphic = background;
			input.lineType = TMP_InputField.LineType.SingleLine;
			input.pointSize = 22f;
			input.enabled = true;

			rect.gameObject.AddComponent<UiPrefabBinding>().Bind();

			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var props = context.Props;
			if (props == null || !props.Has("height")) {
				var element = context.GameObject.GetOrAddComponent<LayoutElement>();
				element.preferredHeight = 60f;
				element.minHeight = 40f;
			}

			if (context.GameObject.TryGetComponent(out UiPrefabBinding binding))
				UiPrefabBinder.Apply(context, binding);

			var background = context.GameObject.GetComponent<Image>();
			var backgroundTint = context.ColorOf("background");
			var hoverTint = context.ColorOf("hover");
			var pressedTint = context.ColorOf("pressed");
			var tinted = hoverTint.HasValue || pressedTint.HasValue;

			if (background) {
				var source = context.Raw("src");
				if (source != null)
					UiElementsBuiltin.ApplySprite(context, background, context.Value("src"));

				var tint = tinted ? Color.white : backgroundTint;
				if (tint.HasValue && background.color != tint.Value)
					background.color = tint.Value;

				background.type = Image.Type.Sliced;
				background.pixelsPerUnitMultiplier = context.Ppu("ppu", 5f);

				// Same as buttons: the field's selectable never applies its resting
				// tint on its own, so the background would keep the raw white color.
				var baseTint = tinted ? backgroundTint : Color.white;

				if (baseTint.HasValue && binding && (!binding.BaseTintApplied || binding.BaseTint != baseTint.Value)) {
					binding.BaseTintApplied = true;
					binding.BaseTint = baseTint.Value;
					background.canvasRenderer.SetColor(baseTint.Value);
				}
			}

			if (context.GameObject.TryGetComponent(out TMP_InputField input)) {
				var size = context.Num("size", 20f);
				input.pointSize = size;

				if (props != null && props.Has("disabled"))
					input.interactable = !context.Flag("disabled", false);

				if (props != null && props.Has("limit"))
					input.characterLimit = Mathf.Max(0, context.Int("limit", 0));

				var secret = context.Str("type");
				var contentType = UiElementsBuiltin.ToContentType(secret)
					?? ContentType.Standard;

				if (input.contentType != contentType) {
					input.contentType = contentType;
					input.ForceLabelUpdate();
				}

				var value = context.Str("value", null);

				if (value != null && input.text != value)
					input.SetTextWithoutNotify(value);

				var colors = input.colors;
				colors.normalColor = backgroundTint ?? Color.white;
				colors.highlightedColor = hoverTint ?? colors.normalColor;
				colors.pressedColor = pressedTint ?? colors.highlightedColor;
				colors.selectedColor = colors.normalColor;
				colors.disabledColor = new Color(1f, 1f, 1f, 0.012f);
				colors.colorMultiplier = 1f;
				colors.fadeDuration = 0.1f;
				input.colors = colors;

				if (input.textComponent) {
					input.textComponent.fontSize = size;
					var color = context.ColorOf("color");
					if (color.HasValue && input.textComponent.color != color.Value)
						input.textComponent.color = color.Value;
				}

				var caret = context.ColorOf("caret");
				input.customCaretColor = caret.HasValue;
				if (caret.HasValue)
					input.caretColor = caret.Value;

				var selection = context.ColorOf("selection");
				if (selection.HasValue && input.selectionColor != selection.Value)
					input.selectionColor = selection.Value;

				if (input.placeholder is TextMeshProUGUI placeholder) {
					placeholder.fontSize = size;
					placeholder.alignment = TextAlignmentOptions.Left;
					placeholder.color = context.ColorOf("color") is { } glyph
						? new Color(glyph.r, glyph.g, glyph.b, 0.5f)
						: new Color(1f, 1f, 1f, 0.35f);
				}

				var events = context.GameObject.GetOrAddComponent<UiInputBinding>();
				events.Field = input;
				events.Changed = context.Handler("onChanged");
				events.Submit = context.Handler("onSubmit");
				events.KeepFocus = context.Flag("keep-focus", false);
			}

			ApplyInsets(context);

			if (context.GameObject.TryGetComponent(out TMP_InputField field))
				ApplyAction(context, field);
		}

		/// <summary>
		/// Action of the field (<c>action</c> + <c>onAction</c>): an icon at the end of the text, inside the field, shown
		/// only while the field holds something so an empty field keeps its whole width.
		/// </summary>
		private static void ApplyAction(UiBuildContext context, TMP_InputField input) {
			var binding = context.GameObject.GetOrAddComponent<UiInputBinding>();
			var root = context.GameObject.transform;
			var source = context.Raw("action") != null ? context.Value("action") : null;
			var holder = root.Find(UiInputBinding.ActionName) as RectTransform;

			if (source == null) {
				binding.BindAction(null);
				return;
			}

			var padding = context.Edge("padding", new UiEdge(12f, 8f, 12f, 8f));
			var size = context.Num("action-size", 28f);
			var gap = context.Num("action-gap", 8f);

			if (!holder) {
				holder = CreateRect(UiInputBinding.ActionName, root);
				holder.gameObject.AddComponent<Image>();
			}

			holder.anchorMin = new Vector2(1f, 0.5f);
			holder.anchorMax = new Vector2(1f, 0.5f);
			holder.pivot = new Vector2(1f, 0.5f);
			holder.sizeDelta = new Vector2(size, size);
			holder.anchoredPosition = new Vector2(-padding.Right, 0f);

			var image = holder.GetOrAddComponent<Image>();
			image.enabled = true;
			image.preserveAspect = true;
			image.raycastTarget = true;
			UiElementsBuiltin.ApplySprite(context, image, source);

			var tint = context.ColorOf("action-color") ?? context.ColorOf("color") ?? Color.white;
			if (image.color != tint)
				image.color = tint;

			var button = holder.GetOrAddComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.None;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			button.interactable = input.interactable;

			binding.Area = root.Find("text_area") as RectTransform;
			binding.ActionInset = padding.Right;
			binding.ActionWidth = size + gap;
			binding.ActionHandler = context.Handler("onAction");
			binding.BindAction(holder.gameObject);
		}

		private static void ApplyInsets(UiBuildContext context) {
			var padding = context.Edge("padding", new UiEdge(12f, 8f, 12f, 8f));
			var gap = context.Num("icon-gap", 16f);
			var iconSize = context.Num("icon-size", 44f);
			var source = context.Raw("icon") != null ? context.Value("icon") : null;
			var tint = context.ColorOf("icon-color") ?? context.ColorOf("color") ?? Color.white;
			var root = context.GameObject.transform;
			var icon = root.Find("icon") as RectTransform;

			if (source != null) {
				if (!icon) {
					icon = CreateRect("icon", root);
					icon.gameObject.AddComponent<Image>().raycastTarget = false;
				}

				icon.gameObject.SetActive(true);
				icon.anchorMin = new Vector2(0f, 0.5f);
				icon.anchorMax = new Vector2(0f, 0.5f);
				icon.pivot = new Vector2(0f, 0.5f);
				icon.sizeDelta = new Vector2(iconSize, iconSize);
				icon.anchoredPosition = new Vector2(padding.Left, 0f);

				var image = icon.GetOrAddComponent<Image>();
				image.enabled = true;
				image.preserveAspect = true;
				UiElementsBuiltin.ApplySprite(context, image, source);

				if (image.color != tint)
					image.color = tint;
			} else if (icon && icon.gameObject.activeSelf) {
				icon.gameObject.SetActive(false);
			}

			var area = root.Find("text_area") as RectTransform;

			if (!area)
				return;

			var left = padding.Left + (source != null ? iconSize + gap : 0f);

			area.offsetMin = new Vector2(left, padding.Bottom);
			area.offsetMax = new Vector2(-padding.Right, -padding.Top);
		}
	}

	internal sealed class SliderHandler : UiElementHandler {
		private const string TrackName = "background";
		private const string FillName = "fill";
		private const string HandleAreaName = "handle_area";
		private const string HandleName = "handle";

		public override string Tag
			=> "slider";

		public override UiLength DefaultWidth
			=> UiLength.Fill;

		public override UiLength DefaultHeight
			=> UiLength.Auto;

		public override bool AcceptsChildren
			=> false;

		public override GameObject Create(UiBuildContext context) {
			var rect = CreateRect("slider", context.Container);
			var slider = rect.gameObject.AddComponent<Slider>();
				UiElementsBuiltin.Press(rect.gameObject);

			// `range.prefab`: the track is the masked bar (`Fill Area Background`), the accent fill lives
			// inside it, the handle only marks the grab position and the value/unit are written on the bar.
			var trackRect = CreateRect(TrackName, rect);
			UiElementsBuiltin.Stretch(trackRect);
			var trackImage = trackRect.gameObject.AddComponent<Image>();
			trackImage.raycastTarget = true;
			trackRect.gameObject.AddComponent<Mask>().showMaskGraphic = true;

			var fillRect = CreateRect(FillName, trackRect);
			fillRect.anchorMin = new Vector2(0f, 0f);
			fillRect.anchorMax = new Vector2(0f, 1f);
			fillRect.pivot = new Vector2(0f, 0.5f);
			fillRect.sizeDelta = Vector2.zero;
			fillRect.anchoredPosition = Vector2.zero;
			var fillImage = fillRect.gameObject.AddComponent<Image>();
			fillImage.raycastTarget = false;
			fillImage.type = Image.Type.Simple;

			var handleArea = CreateRect(HandleAreaName, rect);
			UiElementsBuiltin.Stretch(handleArea);

			var handleRect = CreateRect(HandleName, handleArea);
			handleRect.anchorMin = new Vector2(0f, 0f);
			handleRect.anchorMax = new Vector2(0f, 1f);
			handleRect.pivot = new Vector2(0.5f, 0.5f);
			handleRect.sizeDelta = new Vector2(48f, 0f);
			handleRect.anchoredPosition = Vector2.zero;
			var handleImage = handleRect.gameObject.AddComponent<Image>();
			handleImage.raycastTarget = false;
			handleImage.enabled = false;

			slider.fillRect = fillRect;
			slider.handleRect = handleRect;
			slider.targetGraphic = trackImage;
			slider.direction = Slider.Direction.LeftToRight;
			slider.minValue = 0f;
			slider.maxValue = 1f;

			var binding = rect.gameObject.AddComponent<UiPrefabBinding>();
			binding.Bind();
			binding.Fill = fillImage;
			binding.Handle = handleImage;
			binding.Background = trackImage;

			return rect.gameObject;
		}

		public override void Update(UiBuildContext context) {
			var props = context.Props;
			if (props == null || !props.Has("height")) {
				var element = context.GameObject.GetOrAddComponent<LayoutElement>();
				element.preferredHeight = 60f;
				element.minHeight = 60f;
			}

			var root = context.GameObject.transform;
			var trackRect = root.Find(TrackName) as RectTransform;
			var trackImage = trackRect ? trackRect.GetComponent<Image>() : null;
			var fillImage = root.Find(FillName)?.GetComponent<Image>();
			var handleRect = root.Find(HandleName) as RectTransform;
			var handleImage = handleRect ? handleRect.GetComponent<Image>() : null;

			ApplyBand(context, trackRect);

			if (trackImage) {
				var source = context.Raw("track-src") != null
					? context.Value("track-src")
					: context.Value("src");

				if (source != null) {
					UiElementsBuiltin.ApplySprite(context, trackImage, source);
					trackImage.type = Image.Type.Sliced;
					trackImage.pixelsPerUnitMultiplier = context.Ppu("ppu", 5f);
				}

				var tint = context.ColorOf("background") ?? new Color(1f, 1f, 1f, 0.050980393f);
				if (trackImage.color != tint)
					trackImage.color = tint;
			}

			if (fillImage) {
				if (context.Raw("fill-src") != null) {
					UiElementsBuiltin.ApplySprite(context, fillImage, context.Value("fill-src"));
					fillImage.type = Image.Type.Sliced;
					fillImage.pixelsPerUnitMultiplier = context.Ppu("ppu", 5f);
				}

				var tint = context.ColorOf("fill") ?? ThemeAccent();
				if (fillImage.color != tint)
					fillImage.color = tint;
			}

			if (handleRect) {
				var width = context.Num("handle-width", 48f);
				handleRect.sizeDelta = new Vector2(width, 0f);

				ApplyDot(context, handleRect);
			}

			if (handleImage) {
				var hasHandle = context.Raw("handle-src") != null;
				handleImage.enabled = hasHandle;

				if (hasHandle) {
					UiElementsBuiltin.ApplySprite(context, handleImage, context.Value("handle-src"));
					handleImage.type = Image.Type.Sliced;
					handleImage.pixelsPerUnitMultiplier = context.Ppu("handle-ppu", 5f);

					var tint = context.ColorOf("handle") ?? Color.white;
					if (handleImage.color != tint)
						handleImage.color = tint;
				}
			}

			ApplyTexts(context);

			if (context.GameObject.TryGetComponent(out UiPrefabBinding binding))
				UiPrefabBinder.Apply(context, binding);

			ApplyValue(context);
		}

		/// <summary>
		/// Value of the slider: a number or a provider polled every frame (<c>value</c>), the bounds
		/// (<c>min</c>/<c>max</c>), <c>disabled</c> and the action fired when the user moves it
		/// (<c>onChanged</c>).
		/// </summary>
		private static void ApplyValue(UiBuildContext context) {
			var slider = context.GameObject.TryGetComponent(out Slider foundSlider)
				? foundSlider
				: null;
			if (!slider)
				return;

			var props = context.Props;

			if (props != null && props.Has("min"))
				slider.minValue = context.Num("min", slider.minValue);

			if (props != null && props.Has("max"))
				slider.maxValue = context.Num("max", slider.maxValue);

			if (props != null && props.Has("disabled"))
				slider.interactable = !context.Flag("disabled", false);

			var source = context.GameObject.GetOrAddComponent<UiSliderSource>();
			source.Slider = slider;
			source.Source = props != null && props.Has("value")
				? context.Value("value")
				: null;
			source.Changed = context.Handler("onChanged");

			source.Value = Localized(context, "value-text", "slider_value");
			source.Unit = Localized(context, "unit-text", "slider_unit");
			source.Refresh();
		}

		private static TextLanguage Localized(UiBuildContext context, string prop, string name) {
			if (!Entry(context.Raw(prop)))
				return null;

			var rect = context.GameObject.transform.Find(name);

			return rect && rect.TryGetComponent(out TextLanguage language)
				? language
				: null;
		}

		/// <summary>Whether the prop names an entry of the language, rather than the text to show as it is.</summary>
		private static bool Entry(object value)
			=> value is Language
			   || value is string reference
			   && UiStyles.IsReference(reference)
			   && UiStyles.IsLocalized(reference.Substring(1));

		private static Color ThemeAccent()
			=> ThemeManager.TryGetStyle("color/accent", out var value) && UiValue.TryColor(value, out var color)
				? color
				: new Color(0.125f, 0.588f, 0.953f, 1f);

		/// <summary>
		/// The track of `range.prefab` fills the whole row (a 60 px rounded bar). A positive
		/// <c>track-height</c> draws a centred bar of that height instead.
		/// </summary>
		private static void ApplyBand(UiBuildContext context, RectTransform rect) {
			if (!rect)
				return;

			var height = context.Num("track-height", 0f);

			if (height <= 0f) {
				UiElementsBuiltin.Stretch(rect);
				return;
			}

			rect.anchorMin = new Vector2(0f, 0.5f);
			rect.anchorMax = new Vector2(1f, 0.5f);
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = new Vector2(0f, height);
			rect.anchoredPosition = Vector2.zero;
		}

		/// <summary>
		/// Round marker of the position: a square sprite centred inside the handle rect, which the slider keeps
		/// on the current value. 0 hides it (the handle sprite itself is used instead).
		/// </summary>
		private static void ApplyDot(UiBuildContext context, RectTransform handleRect) {
			var size = context.Num("handle-dot", 0f);
			var dot = handleRect.Find("dot") as RectTransform;

			if (size <= 0f) {
				if (dot && dot.gameObject.activeSelf)
					dot.gameObject.SetActive(false);

				return;
			}

			if (!dot) {
				dot = CreateRect("dot", handleRect);
				dot.gameObject.AddComponent<Image>();
			}

			var image = dot.GetComponent<Image>();

			UiElementsBuiltin.ApplySprite(
				context,
				image,
				context.Value("handle-src") ?? "textures/circle_large.png"
			);
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = context.Ppu("handle-ppu", 5f);
			image.color = context.ColorOf("handle") ?? Color.white;
			image.raycastTarget = false;

			dot.anchorMin = new Vector2(0.5f, 0.5f);
			dot.anchorMax = new Vector2(0.5f, 0.5f);
			dot.pivot = new Vector2(0.5f, 0.5f);
			dot.sizeDelta = new Vector2(size, size);
			dot.anchoredPosition = Vector2.zero;

			if (!dot.gameObject.activeSelf)
				dot.gameObject.SetActive(true);
		}

		/// <summary>
		/// Value and type written inside the bar, at each end, like the two texts of `range.prefab`: a
		/// <see cref="Language"/> each (an entry of the language, or a literal), whose arguments the element fills
		/// from the value it holds.
		/// </summary>
		private static void ApplyTexts(UiBuildContext context) {
			var inset = context.Num("text-inset", 16f);
			var size = context.Num("text-size", 24f);
			var tint = context.ColorOf("text-color") ?? Color.white;

			Place(
				context,
				"slider_value",
				context.Value("value-text"),
				size,
				tint,
				new Vector2(0f, 0.5f),
				new Vector2(0f, 0.5f),
				new Vector2(inset, 0f),
				TextAlignmentOptions.Left
			);
			Place(
				context,
				"slider_unit",
				context.Value("unit-text"),
				size,
				tint,
				new Vector2(1f, 0.5f),
				new Vector2(1f, 0.5f),
				new Vector2(-inset, 0f),
				TextAlignmentOptions.Right
			);
		}

		private static void Place(
			UiBuildContext context,
			string name,
			object value,
			float size,
			Color tint,
			Vector2 anchor,
			Vector2 pivot,
			Vector2 position,
			TextAlignmentOptions alignment
		) {
			var text = value switch {
				Language language => language,
				string reference
					when UiStyles.IsReference(reference)
					&& UiStyles.IsLocalized(reference.Substring(1))
						=> new Language(UiStyles.LanguageKey(reference.Substring(1))),
				string literal => Language.Literal(literal),
				_ => default
			};
			var rect = context.GameObject.transform.Find(name) as RectTransform;

			if (text.IsEmpty || string.IsNullOrEmpty(text.Resolve())) {
				if (rect && rect.gameObject.activeSelf)
					rect.gameObject.SetActive(false);

				return;
			}

			if (!rect) {
				rect = CreateRect(name, context.GameObject.transform);
				rect.gameObject.AddComponent<TextMeshProUGUI>().raycastTarget = false;
			}

			rect.gameObject.SetActive(true);
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.pivot = pivot;
			rect.sizeDelta = Vector2.zero;
			rect.anchoredPosition = position;

			var label = rect.GetComponent<TextMeshProUGUI>();
			var entry = rect.gameObject.GetOrAddComponent<TextLanguage>();

			entry.enabled = true;
			entry.UpdateText(
				text.Key,
				text.Arguments == null
					? null
					: Array.ConvertAll(
						text.Arguments,
						argument => Convert.ToString(argument)
					)
			);

			label.fontSize = size;
			label.color = tint;
			label.alignment = alignment;
			label.textWrappingMode = TextWrappingModes.NoWrap;
			label.overflowMode = TextOverflowModes.Overflow;
		}
	}

	internal static class UiElementsBuiltin {
		public static AudioMenuTrigger Sound(GameObject host, MenuSound sound) {
			var trigger = host.AddComponent<AudioMenuTrigger>();
			trigger.mode = AudioMenuTriggerMode.Sound;
			trigger.sound = sound;
			return trigger;
		}

		public static UiSound Press(GameObject host) {
			var press = host.AddComponent<UiSound>();
			press.Hover = Sound(host, MenuSound.Hover);
			press.Click = Sound(host, MenuSound.Click);
			return press;
		}

		public static Color DefaultBackground() {
			if (ThemeManager.TryGetStyle("color/surface", out var value) && UiValue.TryColor(value, out var color))
				return color;

			return new Color(0.18f, 0.18f, 0.18f, 1f);
		}

		public static void RegisterAll() {
			UiElements.Register(new ContainerHandler("column", UiContainerMode.Vertical));
			UiElements.Register(new ContainerHandler("stack", UiContainerMode.Vertical));
			UiElements.Register(new ContainerHandler("row", UiContainerMode.Horizontal));
			UiElements.Register(new ContainerHandler("grid", UiContainerMode.Grid));
			UiElements.Register(new ContainerHandler("panel", UiContainerMode.Panel));
			UiElements.Register(new ContainerHandler("screen", UiContainerMode.Panel));
			UiElements.Register(new AspectHandler());
			UiElements.Register(new WidgetGroupHandler());
			UiElements.Register(new WidgetItemHandler());
			UiElements.Register(new SpacerHandler());
			UiElements.Register(new TextHandler());
			UiElements.Register(new TextHandler("label"));
			UiElements.Register(new CaretHandler());
			UiElements.Register(new TipHandler());
			UiElements.Register(new ImageHandler());
			UiElements.Register(new RawHandler());
			UiElements.Register(new ButtonHandler());
			UiElements.Register(new ScrollHandler());
			UiElements.Register(new ToggleHandler());
			UiElements.Register(new SwitchHandler());
			UiElements.Register(new InputHandler());
			UiElements.Register(new SliderHandler());
			UiElements.Register(new LiveHandler());
			UiElements.Register(new UiPrefabPathHandler());
		}

		public static RectOffset ToOffset(UiEdge edge)
			=> new(Mathf.RoundToInt(edge.Left), Mathf.RoundToInt(edge.Right), Mathf.RoundToInt(edge.Top), Mathf.RoundToInt(edge.Bottom));

		public static void ApplySprite(UiBuildContext context, Image image, object source) {
			if (!image)
				return;

			var host = image.gameObject;

			if (source is ResourceTextureSource candidate) {
				ApplySprite(
					context,
					image,
					candidate.HasResource
						? candidate.Resource.ToString()
						: candidate.Texture
				);

				return;
			}

			if (source is Texture2D texture) {
				var sprite = host.GetOrAddComponent<UiTextureSprite>().Bind(texture);

				if (image.sprite != sprite)
					image.sprite = sprite;

				image.enabled = true;

				if (host.TryGetComponent(out UiSpriteLoader inline))
					inline.Clear();

				return;
			}

			Release(host);

			if (source is Sprite spriteAsset) {
				if (image.sprite != spriteAsset)
					image.sprite = spriteAsset;

				image.enabled = true;

				if (host.TryGetComponent(out UiSpriteLoader inline))
					inline.Clear();

				return;
			}

			if (source is string path && !string.IsNullOrEmpty(path)) {
				image.enabled = true;
				host.GetOrAddComponent<UiSpriteLoader>().Load(path);
				return;
			}

			if (image.sprite)
				image.sprite = null;

			if (context.GameObject.TryGetComponent(out UiSpriteLoader loader))
				loader.Clear();
		}

		/// <summary>Drops the sprite an element made for a texture it no longer shows.</summary>
		private static void Release(GameObject host) {
			if (host.TryGetComponent(out UiTextureSprite owned))
				owned.Release();
		}

		public static void ApplyMaterial(UiBuildContext context, Image image, object source, bool useTexture = true) {
			if (!image)
				return;

			if (source is Material material) {
				image.material = material;
				return;
			}

			if (source is string path && !string.IsNullOrEmpty(path)) {
				var loader = image.gameObject.GetOrAddComponent<UiSpriteLoader>();
				loader.UseTexture = useTexture;
				loader.LoadMaterial(path);
			}
		}

		public static void Stretch(RectTransform rect, float inset = 0f) {
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = new Vector2(inset, inset);
			rect.offsetMax = new Vector2(-inset, -inset);
			rect.anchoredPosition = Vector2.zero;
		}

		public static TextAlignmentOptions ToTextAlignment(TextAnchor anchor)
			=> anchor switch {
				TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
				TextAnchor.UpperCenter => TextAlignmentOptions.Top,
				TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
				TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
				TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
				TextAnchor.MiddleRight => TextAlignmentOptions.Right,
				TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
				TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
				TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
				_ => TextAlignmentOptions.Left
			};

		public static VerticalAlignmentOptions? ToVerticalAlignment(string value)
			=> value?.ToLowerInvariant() switch {
				"top" => VerticalAlignmentOptions.Top,
				"middle" or "center" => VerticalAlignmentOptions.Middle,
				"bottom" => VerticalAlignmentOptions.Bottom,
				"baseline" => VerticalAlignmentOptions.Baseline,
				"geometry" => VerticalAlignmentOptions.Geometry,
				"capline" => VerticalAlignmentOptions.Capline,
				_ => null
			};

		/// <summary>What an <c>input</c> accepts and how it renders it (<c>type</c>).</summary>
		public static ContentType? ToContentType(string value)
			=> value?.ToLowerInvariant() switch {
				"text" or "standard" => ContentType.Standard,
				"password" => ContentType.Password,
				"email" => ContentType.EmailAddress,
				"number" or "decimal" => ContentType.DecimalNumber,
				"integer" => ContentType.IntegerNumber,
				"pin" => ContentType.Pin,
				"name" => ContentType.Name,
				_ => null
			};

		public static TextOverflowModes? ToOverflow(string value)
			=> value?.ToLowerInvariant() switch {
				"overflow" => TextOverflowModes.Overflow,
				"ellipsis" => TextOverflowModes.Ellipsis,
				"mask" or "masking" => TextOverflowModes.Masking,
				"truncate" => TextOverflowModes.Truncate,
				"scroll" or "scrollrect" => TextOverflowModes.ScrollRect,
				"page" => TextOverflowModes.Page,
				"linked" => TextOverflowModes.Linked,
				_ => null
			};
	}
}


