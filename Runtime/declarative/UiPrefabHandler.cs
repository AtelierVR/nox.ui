using System;
using Nox.CCK.Language;
using Nox.CCK.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	[DisallowMultipleComponent]
	public sealed class UiPrefabBinding : MonoBehaviour {
		public RectTransform Content;
		public RectTransform Viewport;
		public TextMeshProUGUI Text;
		public Image Background;
		public Image Icon;
		public Image Fill;
		public Image Handle;
		public Button Button;
		public Toggle Toggle;
		public Slider Slider;
		public TMP_InputField Input;
		public ScrollRect Scroll;

		public Delegate Press;
		public Delegate Changed;
		public Delegate Submit;

		internal Color BaseTint;
		internal bool BaseTintApplied;

		public void Bind() {
			Text = Ref<TextMeshProUGUI>("text") ?? Ref<TextMeshProUGUI>("label") ?? GetComponentInChildren<TextMeshProUGUI>(true);
			Background = Ref<Image>("background") ?? (TryGetComponent(out Image background) ? background : null);
			Icon = Ref<Image>("icon") ?? Ref<Image>("image");
			Fill = Ref<Image>("fill");
			Handle = Ref<Image>("handle");
			Content = Ref<RectTransform>("content");

			Button = Ref<Button>("button") ?? GetComponent<Button>();
			Toggle = GetComponent<Toggle>();
			Slider = GetComponent<Slider>();
			Input  = GetComponent<TMP_InputField>();
			Scroll = GetComponent<ScrollRect>();

			Viewport = Ref<RectTransform>("viewport") ?? (Scroll ? Scroll.viewport : null);

			if (Button) {
				Button.onClick.RemoveAllListeners();
				Button.onClick.AddListener(InvokePress);
			}

			if (Toggle) {
				Toggle.onValueChanged.RemoveAllListeners();
				Toggle.onValueChanged.AddListener(InvokeChanged);
			}

			if (Slider) {
				Slider.onValueChanged.RemoveAllListeners();
				Slider.onValueChanged.AddListener(InvokeChanged);
			}

			if (Input) {
				Input.onValueChanged.RemoveAllListeners();
				Input.onValueChanged.AddListener(InvokeChanged);
				Input.onSubmit.RemoveAllListeners();
				Input.onSubmit.AddListener(InvokeSubmit);
			}

			if (Scroll) {
				Scroll.viewport = Viewport;
				if (Content)
					Scroll.content = Content;
			}
		}

		public void InvokePress() {
			switch (Press) {
				case null:
					return;
				case Action action:
					action();
					break;
				default:
					Press.DynamicInvoke();
					break;
			}
		}

		public void InvokeChanged(bool value)
			=> Call(Changed, value);

		public void InvokeChanged(float value)
			=> Call(Changed, value);

		public void InvokeChanged(string value)
			=> Call(Changed, value);

		public void InvokeSubmit(string value)
			=> Call(Submit, value);

		private static void Call(Delegate handler, object value) {
			switch (handler) {
				case null:
					return;
				case Action plain:
					plain();
					break;
				case Action<bool> boolean:
					boolean((bool)value);
					break;
				case Action<float> number:
					number(Convert.ToSingle(value));
					break;
				case Action<string> text:
					text(Convert.ToString(value));
					break;
				default:
					handler.DynamicInvoke(value);
					break;
			}
		}

		private T Ref<T>(string key) where T : Component {
			var reference = Reference.GetReference(key, gameObject);
			return reference && reference.TryGetComponent(out T component) ? component : null;
		}
	}

	internal static class UiPrefabBinder {
		public static void Apply(UiBuildContext context, UiPrefabBinding binding) {
			var props = context.Props;

			if (context.GameObject.TryGetComponent(out HorizontalOrVerticalLayoutGroup layout)) {
				layout.padding               = UiElementsBuiltin.ToOffset(context.Edge("padding", UiEdge.Zero));
				layout.spacing               = context.Num("gap", layout.spacing);
				layout.childAlignment        = context.AnchorOf("align", layout.childAlignment);
				layout.childControlWidth     = true;
				layout.childControlHeight    = true;
				layout.childForceExpandWidth = false;
				layout.childForceExpandHeight = false;
			} else if (context.GameObject.TryGetComponent(out GridLayoutGroup grid)) {
				grid.padding        = UiElementsBuiltin.ToOffset(context.Edge("padding", UiEdge.Zero));
				grid.childAlignment = context.AnchorOf("align", grid.childAlignment);

				var gap = context.Num("gap", 0f);
				grid.spacing  = new Vector2(gap, gap);
				grid.cellSize = context.Vec("cell", grid.cellSize);
			}

			if (binding.Scroll && binding.Content && binding.Content.TryGetComponent(out HorizontalOrVerticalLayoutGroup contentLayout)) {
				contentLayout.spacing = context.Num("gap", contentLayout.spacing);
				contentLayout.padding = UiElementsBuiltin.ToOffset(context.Edge("padding", UiEdge.Zero));
			}

			if (binding.Background) {
				var background = context.ColorOf("background");
				if (background.HasValue && binding.Background.color != background.Value)
					binding.Background.color = background.Value;

				if (props != null && props.Has("raycast"))
					binding.Background.raycastTarget = context.Flag("raycast", binding.Background.raycastTarget);
			}

			if (binding.Icon) {
				if (props != null && props.Has("src"))
					UiElementsBuiltin.ApplySprite(context, binding.Icon, context.Value("src"));

				var tint = context.ColorOf("tint");
				if (tint.HasValue && binding.Icon.color != tint.Value)
					binding.Icon.color = tint.Value;
			}

			if (binding.Fill) {
				var fill = context.ColorOf("fill");
				if (fill.HasValue && binding.Fill.color != fill.Value)
					binding.Fill.color = fill.Value;
			}

			if (binding.Handle) {
				var handle = context.ColorOf("handle");
				if (handle.HasValue && binding.Handle.color != handle.Value)
					binding.Handle.color = handle.Value;
			}

			if (binding.Text) {
				var value = ResolveText(context, binding.Text.text);
				if (binding.Text.text != value)
					binding.Text.text = value;

				if (props != null && props.Has("size"))
					binding.Text.fontSize = context.Num("size", binding.Text.fontSize);

				var color = context.ColorOf("color");
				if (color.HasValue && binding.Text.color != color.Value)
					binding.Text.color = color.Value;

				if (props != null && props.Has("align"))
					binding.Text.alignment = UiElementsBuiltin.ToTextAlignment(context.AnchorOf("align", TextAnchor.MiddleCenter));
			}

			if (binding.Button) {
				var interactable = !context.Flag("disabled", false);
				if (binding.Button.interactable != interactable)
					binding.Button.interactable = interactable;

				var press = context.Handler("onPress");
				if (!ReferenceEquals(binding.Press, press))
					binding.Press = press;
			}

			if (binding.Toggle) {
				var value = context.Flag("value", context.Flag("checked", false));
				if (binding.Toggle.isOn != value) {
					binding.Toggle.SetIsOnWithoutNotify(value);
					binding.Toggle.graphic?.CrossFadeAlpha(value ? 1f : 0f, 0f, true);
				}

				var changed = context.Handler("onChanged");
				if (!ReferenceEquals(binding.Changed, changed))
					binding.Changed = changed;
			}

			if (binding.Slider) {
				if (props != null && props.Has("min"))
					binding.Slider.minValue = context.Num("min", binding.Slider.minValue);
				if (props != null && props.Has("max"))
					binding.Slider.maxValue = context.Num("max", binding.Slider.maxValue);
				if (props != null && props.Has("whole"))
					binding.Slider.wholeNumbers = context.Flag("whole", binding.Slider.wholeNumbers);
				if (props != null && props.Has("disabled"))
					binding.Slider.interactable = !context.Flag("disabled", false);

				var value = context.Num("value", binding.Slider.value);
				if (!Mathf.Approximately(binding.Slider.value, value))
					binding.Slider.SetValueWithoutNotify(value);

				var changed = context.Handler("onChanged");
				if (!ReferenceEquals(binding.Changed, changed))
					binding.Changed = changed;
			}

			if (binding.Input) {
				var value = context.Str("value", context.Str("text", binding.Input.text));
				if (binding.Input.text != value)
					binding.Input.text = value;

				if (props != null && props.Has("placeholder") && binding.Input.placeholder is TextMeshProUGUI placeholder)
					placeholder.text = context.Str("placeholder");

				var changed = context.Handler("onChanged");
				if (!ReferenceEquals(binding.Changed, changed))
					binding.Changed = changed;

				var submit = context.Handler("onSubmit");
				if (!ReferenceEquals(binding.Submit, submit))
					binding.Submit = submit;
			}

			if (binding.Scroll && props != null) {
				if (props.Has("horizontal"))
					binding.Scroll.horizontal = context.Flag("horizontal", binding.Scroll.horizontal);
				if (props.Has("vertical"))
					binding.Scroll.vertical = context.Flag("vertical", binding.Scroll.vertical);
			}
		}

		private static string ResolveText(UiBuildContext context, string fallback) {
			var key = context.Str("lang");
			if (string.IsNullOrEmpty(key))
				return context.Str("text", context.Str("value", fallback));

			var arguments = context.Value("args") as object[];
			if (arguments != null)
				return LanguageManager.Get(key, arguments);

			return UiStyles.TryResolve(UiStyles.PREFIX + UiStyles.LOCALIZED_PREFIX + key, out var resolved) && resolved is string text
				? text
				: LanguageManager.Get(key);
		}
	}

	internal sealed class UiPrefabHandler : UiElementHandler {
		private readonly string _tag;
		private readonly UiElementHandler _fallback;

		public UiPrefabHandler(string tag, UiElementHandler fallback) {
			_tag      = tag;
			_fallback = fallback;
		}

		public override string Tag
			=> _tag;

		public override UiLength DefaultWidth
			=> _fallback.DefaultWidth;

		public override UiLength DefaultHeight
			=> _fallback.DefaultHeight;

		public override bool AcceptsChildren
			=> true;

		public override GameObject Create(UiBuildContext context) {
			var prefab = UiAssets.GetPrefab(_tag);

			if (!prefab)
				return _fallback.Create(context);

			var root = prefab.Instantiate(context.Container);
			root.name = _tag;

			root.GetOrAddComponent<UiPrefabBinding>().Bind();
			return root;
		}

		public override void Update(UiBuildContext context) {
			if (context.GameObject.TryGetComponent(out UiPrefabBinding binding))
				UiPrefabBinder.Apply(context, binding);
			else
				_fallback.Update(context);
		}

		public override RectTransform Content(GameObject gameObject) {
			if (gameObject && gameObject.TryGetComponent(out UiPrefabBinding binding))
				return binding.Content ? binding.Content : (RectTransform)gameObject.transform;

			return _fallback.Content(gameObject);
		}
	}

        internal sealed class UiPrefabPathHandler : UiElementHandler {
                public override string Tag
                        => "prefab";

                public override bool AcceptsChildren
                        => true;

                public override GameObject Create(UiBuildContext context) {
                        var path = context.Str("src");
                        var prefab = UiAssets.GetPrefabAt(path);

                        if (!prefab)
                                return CreateRect("prefab", context.Container).gameObject;

                        var root = prefab.Instantiate(context.Container);
                        root.name = string.IsNullOrEmpty(path) ? "prefab" : System.IO.Path.GetFileNameWithoutExtension(path);

                        root.GetOrAddComponent<UiPrefabBinding>().Bind();
                        return root;
                }

                public override void Update(UiBuildContext context) {
                        if (context.GameObject.TryGetComponent(out UiPrefabBinding binding))
                                UiPrefabBinder.Apply(context, binding);
                }

                public override RectTransform Content(GameObject gameObject) {
                        if (gameObject && gameObject.TryGetComponent(out UiPrefabBinding binding))
                                return binding.Content ? binding.Content : (RectTransform)gameObject.transform;

                        return gameObject ? (RectTransform)gameObject.transform : null;
                }
        }
}
