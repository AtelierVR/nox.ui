using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	public sealed class UiToolkitContext {
		public Dictionary<string, object> Data;
		public Dictionary<string, Delegate> Handlers;
		public bool Themed;

		public object Resolve(string path)
			=> UiValue.ResolvePath(Data, path);

		public object Value(UiNode node, string key, object fallback = null) {
			var raw = node?.Props?[key];
			return raw == null ? fallback : UiStyles.Resolve(UiValue.Resolve(raw, Resolve), node?.Props?["args"] as object[]) ?? fallback;
		}

		public string Str(UiNode node, string key, string fallback = null)
			=> UiValue.ToString(Value(node, key), fallback);

		public float Num(UiNode node, string key, float fallback = 0f)
			=> UiValue.ToFloat(Value(node, key), fallback);

		public bool Flag(UiNode node, string key, bool fallback = false)
			=> UiValue.ToBool(Value(node, key), fallback);

		public Color? ColorOf(UiNode node, string key)
			=> UiValue.TryColor(Value(node, key), out var color) ? color : (Color?)null;

		public Delegate Handler(UiNode node, string key) {
			var value = Value(node, key);

			switch (value) {
				case null:
					return null;
				case Delegate handler:
					return handler;
			}

			var name = value as string;
			return name != null && Handlers != null && Handlers.TryGetValue(name, out var registered) ? registered : null;
		}
	}

	public static class UiToolkit {
		public static void Render(VisualElement parent, UiNode node, UiToolkitContext context = null) {
			if (parent == null)
				return;

			parent.Clear();

			var root = Build(node, context);
			if (root != null)
				parent.Add(root);
		}

		public static VisualElement Build(UiNode node, UiToolkitContext context = null) {
			if (node == null)
				return null;

			node = UiStyles.Merge(node);
			context ??= new UiToolkitContext();

			if (node.IsFragment) {
				var fragment = new VisualElement { name = "fragment", pickingMode = PickingMode.Ignore };
				fragment.style.flexGrow = 1f;
				fragment.style.alignSelf = Align.Stretch;

				if (node.Children != null) {
					foreach (var child in node.Children) {
						var built = Build(child, context);
						if (built != null)
							fragment.Add(built);
					}
				}

				return fragment;
			}

			if (node.IsComponent) {
				Logger.LogWarning("Components are not supported by the UI Toolkit renderer.", tag: nameof(UiToolkit));
				return null;
			}

			var element = Create(node.Tag, context);
			if (element == null)
				return null;

			element.name = string.IsNullOrEmpty(node.Key) ? node.Tag : node.Key;
			Apply(element, node, context);

			if (node.Children == null)
				return element;

			var container = Content(element, node.Tag);

			var lower = (node.Tag ?? string.Empty).ToLowerInvariant();
			var horizontal = lower == "row" || lower == "grid";
			var gap = node.Props != null && node.Props.Has("gap") ? context.Num(node, "gap") : 0f;
			var index = 0;

			foreach (var child in node.Children) {
				var built = Build(child, context);
				if (built == null)
					continue;

				if (gap > 0f && index > 0) {
					if (horizontal)
						built.style.marginLeft = gap;
					else
						built.style.marginTop = gap;
				}

				container.Add(built);
				index++;
			}

			return element;
		}

		private static VisualElement Create(string tag, UiToolkitContext context) {
			var template = LoadTemplate(tag);
			if (template != null) {
				if (template.childCount == 0)
					return template;

				var inner = template[0];
				inner.RemoveFromHierarchy();
				return inner;
			}

			switch (tag.ToLowerInvariant()) {
				case "screen":
				case "panel":
				case "column":
				case "stack":
				case "row":
				case "grid":
				case "spacer":
					return new VisualElement();
				case "text":
				case "label":
					return new Label();
				case "image":
					return new Image();
				case "button":
					return new Button();
				case "toggle":
					return new Toggle();
				case "slider":
					return new Slider();
				case "input":
					return new TextField { isDelayed = false };
				case "scroll":
					return new ScrollView();
				default:
					Logger.LogWarning($"Unknown UI element <{tag}> for the UI Toolkit renderer.", tag: nameof(UiToolkit));
					return null;
			}
		}

		private static VisualElement Content(VisualElement element, string tag) {
			switch (element) {
				case ScrollView scroll:
					return scroll.contentContainer;
				case Button button:
					return button;
				case TextField field:
					return field;
				default:
					return element;
			}
		}

		private static void Apply(VisualElement element, UiNode node, UiToolkitContext context) {
			var tag = (node.Tag ?? string.Empty).ToLowerInvariant();
			var props = node.Props;

			ApplyLayout(element, node, context, tag);

			var background = context.ColorOf(node, "background");
			if (background.HasValue)
				element.style.backgroundColor = new StyleColor(background.Value);

			if (props != null && props.Has("padding")) {
				var padding = UiEdge.Parse(context.Value(node, "padding"), UiEdge.Zero);
				element.style.paddingLeft   = padding.Left;
				element.style.paddingRight  = padding.Right;
				element.style.paddingTop    = padding.Top;
				element.style.paddingBottom = padding.Bottom;
			}

			ApplyText(element, node, context);
			ApplyControl(element, node, context, tag);
		}

		private static void ApplyLayout(VisualElement element, UiNode node, UiToolkitContext context, string tag) {
			switch (tag) {
				case "row":
					element.style.flexDirection = FlexDirection.Row;
					break;
				case "grid":
					element.style.flexDirection = FlexDirection.Row;
					element.style.flexWrap = Wrap.Wrap;
					break;
				case "column":
				case "stack":
				case "screen":
					element.style.flexDirection = FlexDirection.Column;
					break;
			}

			var width = UiLength.Parse(context.Value(node, "width"), UiLength.Auto);
			var height = UiLength.Parse(context.Value(node, "height"), UiLength.Auto);

			ApplyLength(element, true, width, tag);
			ApplyLength(element, false, height, tag);

			if (node.Props != null && node.Props.Has("grow"))
				element.style.flexGrow = context.Num(node, "grow", 1f);

			if (node.Props != null && node.Props.Has("align"))
				element.style.alignItems = ToAlign(context.Str(node, "align", "start"));
		}

		private static void ApplyLength(VisualElement element, bool horizontal, UiLength length, string tag) {
			var row = tag == "row" || tag == "grid";

			switch (length.Unit) {
				case UiLength.Kind.Pixels:
					if (horizontal)
						element.style.width = length.Value;
					else
						element.style.height = length.Value;
					break;
				case UiLength.Kind.Percent:
					if (horizontal)
						element.style.width = Length.Percent(length.Value * 100f);
					else
						element.style.height = Length.Percent(length.Value * 100f);
					break;
				case UiLength.Kind.Fill:
					if (horizontal == row)
						element.style.flexGrow = 1f;
					else
						element.style.alignSelf = Align.Stretch;
					break;
			}
		}

		private static void ApplyText(VisualElement element, UiNode node, UiToolkitContext context) {
			var value = context.Str(node, "text", null) ?? context.Str(node, "value", null);
			var key = context.Str(node, "lang", null);
			var arguments = node.Props?["args"] as object[];

			if (!string.IsNullOrEmpty(key))
				value = arguments == null ? Nox.CCK.Language.LanguageManager.Get(key) : Nox.CCK.Language.LanguageManager.Get(key, arguments);

			if (value != null) {
				switch (element) {
					case Label label:
						label.text = value;
						break;
					case Button button:
						button.text = value;
						break;
					case Toggle toggle:
						toggle.label = value;
						break;
					case TextField field:
						field.value = value;
						break;
				}
			}

			var color = context.ColorOf(node, "color");
			if (color.HasValue)
				element.style.color = new StyleColor(color.Value);

			if (node.Props != null && node.Props.Has("size"))
				element.style.fontSize = context.Num(node, "size", 14f);

			if (node.Props != null && node.Props.Has("bold") && context.Flag(node, "bold"))
				element.style.unityFontStyleAndWeight = FontStyle.Bold;

			if (node.Props != null && node.Props.Has("italic") && context.Flag(node, "italic"))
				element.style.unityFontStyleAndWeight = FontStyle.Italic;
		}

		private static void ApplyControl(VisualElement element, UiNode node, UiToolkitContext context, string tag) {
			switch (element) {
				case Button button: {
					var press = context.Handler(node, "onPress");
					if (press != null)
						button.clicked += () => Invoke(press);

					button.SetEnabled(!context.Flag(node, "disabled", false));
					break;
				}
				case Toggle toggle: {
					toggle.SetValueWithoutNotify(context.Flag(node, "value", context.Flag(node, "checked", false)));

					var changed = context.Handler(node, "onChanged");
					if (changed != null)
						toggle.RegisterValueChangedCallback(evt => Invoke(changed, evt.newValue));
					break;
				}
				case Slider slider: {
					if (node.Props != null && node.Props.Has("min"))
						slider.lowValue = context.Num(node, "min", slider.lowValue);
					if (node.Props != null && node.Props.Has("max"))
						slider.highValue = context.Num(node, "max", slider.highValue);

					slider.SetValueWithoutNotify(context.Num(node, "value", slider.value));

					var changed = context.Handler(node, "onChanged");
					if (changed != null)
						slider.RegisterValueChangedCallback(evt => Invoke(changed, evt.newValue));
					break;
				}
				case TextField field: {
					var changed = context.Handler(node, "onChanged");
					if (changed != null)
						field.RegisterValueChangedCallback(evt => Invoke(changed, evt.newValue));

					var submit = context.Handler(node, "onSubmit");
					if (submit != null)
						field.RegisterCallback<KeyDownEvent>(evt => {
							if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
								Invoke(submit, field.value);
						});
					break;
				}
				case ScrollView scroll:
					scroll.verticalScrollerVisibility   = context.Flag(node, "vertical", true) ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
					scroll.horizontalScrollerVisibility = context.Flag(node, "horizontal", false) ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
					break;
			}
		}

		private static void Invoke(Delegate handler, params object[] arguments) {
			try {
				handler.DynamicInvoke(arguments);
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiToolkit));
			}
		}

		private static Align ToAlign(string value) {
			if (string.IsNullOrEmpty(value))
				return Align.FlexStart;

			value = value.ToLowerInvariant();

			if (value.Contains("center") || value.Contains("middle"))
				return Align.Center;
			if (value.Contains("end") || value.Contains("right") || value.Contains("bottom"))
				return Align.FlexEnd;

			return Align.FlexStart;
		}

		private static VisualElement LoadTemplate(string tag) {
#if UNITY_EDITOR
			try {
				var asset = UiAssets.LoadEditorTemplate(tag);
				if (asset == null)
					return null;

				return asset.Instantiate();
			} catch (Exception exception) {
				Logger.LogDebug($"UI Toolkit template '{tag}' not usable: {exception.Message}", tag: nameof(UiToolkit));
			}
#endif
			return null;
		}
	}
}
