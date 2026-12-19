using System;
using System.Collections.Generic;
using Nox.CCK.Theme;
using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.UI.Declarative {
	public sealed class UiBuildContext {
		internal readonly UiInstance Instance;

		internal UiBuildContext(UiInstance instance, UiNode previous) {
			Instance = instance;
			Previous = previous;
		}

		public UiApp App
			=> Instance.App;

		public GameObject GameObject
			=> Instance.Go;

		public RectTransform Rect
			=> Instance.Go ? (RectTransform)Instance.Go.transform : null;

		public UiNode Node
			=> Instance.Node;

		public UiNode Previous { get; }

		public RectTransform Container
			=> Instance.Parent?.Container;

		public LayoutGroup ParentLayout
			=> Rect && Rect.parent && Rect.parent.TryGetComponent(out LayoutGroup layout)
				? layout
				: null;

		public bool ParentIsLayout
			=> ParentLayout != null;

		public UiProps Props
			=> Instance.StyledProps;

		/// <summary>
		/// Stylesheet of the node: the one it declares, or the one of its nearest ancestor, or null when
		/// the subtree only uses the theme.
		/// </summary>
		public UiStyleSheet Sheet
			=> Instance.Sheet;

		public object Raw(string key)
			=> Props?[key];

		private object[] _arguments;
		private bool _argumentsRead;

		public object[] Arguments {
			get {
				if (!_argumentsRead) {
					_arguments = Props?["args"] as object[];
					_argumentsRead = true;
				}

				return _arguments;
			}
		}

		public object Value(string key, object fallback = null)
			=> UiStyles.Resolve(Sheet, UiValue.Resolve(Raw(key), App), Arguments) ?? fallback;

		public string Str(string key, string fallback = null)
			=> UiValue.ToString(Value(key), fallback);

		public float Num(string key, float fallback = 0f)
			=> UiValue.ToFloat(Value(key), fallback);

		public float Ppu(string key = "ppu", float fallback = 1f)
			=> UiDensity.For(Num(key, fallback));

		public int Int(string key, int fallback = 0)
			=> UiValue.ToInt(Value(key), fallback);

		public bool Flag(string key, bool fallback = false)
			=> UiValue.ToBool(Value(key), fallback);

		public Color? ColorOf(string key) {
			if (!UiValue.TryColor(Value(key), out var color))
				return null;

			return color;
		}

		public Vector2 Vec(string key, Vector2 fallback)
			=> UiValue.ToVector2(Value(key), fallback);

		public UiEdge Edge(string key, UiEdge fallback)
			=> UiEdge.Parse(Value(key), fallback);

		public TextAnchor AnchorOf(string key, TextAnchor fallback)
			=> UiValue.ToTextAnchor(Value(key), fallback);

		public Delegate Handler(string key)
			=> UiValue.ToDelegate(Value(key), App);

		public T Handler<T>(string key) where T : Delegate
			=> Handler(key) as T;
	}

	public abstract class UiElementHandler {
		public abstract string Tag { get; }

		public virtual UiLength DefaultWidth
			=> UiLength.Fill;

		public virtual UiLength DefaultHeight
			=> UiLength.Auto;

		public virtual bool AcceptsChildren
			=> true;

		public abstract GameObject Create(UiBuildContext context);

		public virtual void Update(UiBuildContext context) {
		}

		public virtual RectTransform Content(GameObject gameObject)
			=> gameObject ? (RectTransform)gameObject.transform : null;

		protected static RectTransform CreateRect(string name, Transform parent) {
			var gameObject = new GameObject(name, typeof(RectTransform));
			var rect = (RectTransform)gameObject.transform;

			if (parent) {
				rect.SetParent(parent, false);
				gameObject.layer = parent.gameObject.layer;
			}

			return rect;
		}
	}

	public static class UiElements {
		private static readonly Dictionary<string, UiElementHandler> Builtins = new(StringComparer.OrdinalIgnoreCase);
		private static readonly Dictionary<string, UiElementHandler> Composed = new(StringComparer.OrdinalIgnoreCase);

		static UiElements()
			=> UiElementsBuiltin.RegisterAll();

		public static IEnumerable<string> Tags
			=> Builtins.Keys;

		public static void Register(UiElementHandler handler) {
			if (handler?.Tag == null)
				return;

			Builtins[handler.Tag] = handler;
			Composed.Remove(handler.Tag);
		}

		public static UiElementHandler GetBuiltin(string tag)
			=> tag != null && Builtins.TryGetValue(tag, out var handler) ? handler : null;

		public static UiElementHandler Get(string tag) {
			if (tag == null)
				return null;

			if (Composed.TryGetValue(tag, out var composed))
				return composed;

			var builtin = GetBuiltin(tag);
			if (builtin == null)
				return null;

			composed = UiAssets.UsePrefabs ? new UiPrefabHandler(tag, builtin) : builtin;
			Composed[tag] = composed;
			return composed;
		}

		public static void ClearComposed()
			=> Composed.Clear();
	}

	internal static class UiStyle {
		public static void Apply(UiBuildContext context, UiLength defaultWidth, UiLength defaultHeight) {
			var gameObject = context.GameObject;
			var rect = context.Rect;
			if (!gameObject || !rect)
				return;

			var active = context.Flag("active", true);
			if (gameObject.activeSelf != active)
				gameObject.SetActive(active);

			var name = context.Str("name");
			if (!string.IsNullOrEmpty(name))
				gameObject.name = name;

			ApplyHoverStop(context, gameObject);
			ApplyHoverTarget(context, gameObject);
			ApplyIdle(context, gameObject);
			ApplyFlash(context, gameObject);
			ApplyAttach(context, gameObject);

			var width = UiLength.Parse(context.Value("width"), defaultWidth);
			var height = UiLength.Parse(context.Value("height"), defaultHeight);

			var cover = gameObject.TryGetComponent(out UiCoverImage foundCover)
				? foundCover
				: null;

			if (cover && cover.enabled) {
				ApplyResizeCallback(context, gameObject);
				cover.Refresh();
				return;
			}

			if (context.ParentIsLayout)
				ApplyLayout(context, rect, width, height);
			else
				ApplyAnchors(gameObject, rect, width, height, context.Edge("margin", UiEdge.Zero), context.Vec("offset", Vector2.zero));

			var absolute = context.Flag("absolute", false);

			if (gameObject.TryGetComponent(out LayoutElement layoutElement)
				&& layoutElement.ignoreLayout != absolute)
				layoutElement.ignoreLayout = absolute;

			if (absolute)
				ApplyAbsolute(
					gameObject,
					rect,
					width,
					height,
					context.Vec("offset", Vector2.zero)
				);

			var percent = gameObject.TryGetComponent(out UiPercentSize foundPercent)
				? foundPercent
				: null;

			if (width.IsPercent || height.IsPercent) {
				if (!percent)
					percent = gameObject.AddComponent<UiPercentSize>();

				percent.enabled = true;
				percent.Width = width.IsPercent ? width.Value : -1f;
				percent.Height = height.IsPercent ? height.Value : -1f;
				percent.Refresh();
			} else if (percent && percent.enabled)
				percent.enabled = false;

			ApplyResizeCallback(context, gameObject);
		}

		/// <summary>
		/// Hands the element over to the caller (<c>attach</c>): the escape hatch for a page that has to reach
		/// a component the declarative element owns, like the field of an input or a scroll. The delegate
		/// receives the object itself, or the component its parameter asks for (<c>Action&lt;GameObject&gt;</c>,
		/// <c>Action&lt;RectTransform&gt;</c>, <c>Action&lt;TMP_InputField&gt;</c>...).
		/// </summary>
		private static void ApplyAttach(UiBuildContext context, GameObject gameObject) {
			var attach = context.Handler("attach");

			if (attach == null)
				return;

			var hook = gameObject.TryGetComponent(out UiAttachHook foundHook)
				? foundHook
				: null;

			if (hook && ReferenceEquals(hook.Handler, attach))
				return;

			if (!hook)
				hook = gameObject.AddComponent<UiAttachHook>();

			hook.Handler = attach;

			var parameters = attach.Method.GetParameters();
			var type = parameters.Length == 1
				? parameters[0].ParameterType
				: typeof(GameObject);
			var value = type.IsInstanceOfType(gameObject)
				? gameObject
				: (object)gameObject.GetComponent(type);

			if (value != null)
				attach.DynamicInvoke(value);
		}

		/// <summary>Remembers the <c>attach</c> delegate already handed to the element.</summary>
		[DisallowMultipleComponent]
		public sealed class UiAttachHook : MonoBehaviour {
			public Delegate Handler;
		}

		private static void ApplyHoverStop(UiBuildContext context, GameObject gameObject) {
			var stop = context.Flag("hover-stop", false);
			var marker = gameObject.TryGetComponent(out UiHoverStop foundMarker)
				? foundMarker
				: null;

			if (stop) {
				if (!marker)
					gameObject.AddComponent<UiHoverStop>();

				return;
			}

			if (marker && marker.enabled)
				marker.enabled = false;
		}

		/// <summary>
		/// Pointer handlers of an element that is not a button: a button raises them through its own press
		/// component, so the two never run for the same element.
		/// </summary>
		private static void ApplyHoverTarget(UiBuildContext context, GameObject gameObject) {
			var target = gameObject.TryGetComponent(out UiHoverTarget foundTarget)
				? foundTarget
				: null;

			if (gameObject.TryGetComponent(out Selectable _)) {
				if (target && target.enabled)
					target.enabled = false;

				return;
			}

			var enter = context.Handler("onEnter");
			var exit = context.Handler("onExit");

			if (enter == null && exit == null) {
				if (target && target.enabled)
					target.enabled = false;

				return;
			}

			if (!target)
				target = gameObject.AddComponent<UiHoverTarget>();

			target.Enter = enter;
			target.Exit = exit;
			target.enabled = true;
		}

		/// <summary>
		/// Pointer activity of a page (<c>idle</c>, on the page root), the fade of the chrome bound to
		/// it (<c>hide-on-idle</c> = idle seconds before fading out, <c>keep-visible</c> = provider pinning
		/// the element visible, like the play button of a paused video) and the controls that keep it on
		/// screen while the pointer rests on them (<c>idle-hot</c>).
		/// </summary>
		private static void ApplyIdle(UiBuildContext context, GameObject gameObject) {
			var tracked = context.Flag("idle", false);
			var group = gameObject.TryGetComponent(out UiIdleGroup foundGroup)
				? foundGroup
				: null;

			if (tracked) {
				if (!group)
					group = gameObject.AddComponent<UiIdleGroup>();

				group.enabled = true;
			} else if (group && group.enabled) {
				group.enabled = false;
			}

			var hot = context.Flag("idle-hot", false);
			var zone = gameObject.TryGetComponent(out UiIdleHot foundZone)
				? foundZone
				: null;

			if (hot) {
				if (!zone)
					zone = gameObject.AddComponent<UiIdleHot>();

				zone.enabled = true;
			} else if (zone && zone.enabled) {
				zone.enabled = false;
			}

			var props = context.Props;
			var fade = gameObject.TryGetComponent(out UiIdleFade foundFade)
				? foundFade
				: null;

			if (props != null && props.Has("hide-on-idle")) {
				if (!fade)
					fade = gameObject.AddComponent<UiIdleFade>();

				fade.enabled = true;
				fade.Delay = context.Num("hide-on-idle", 2f);
				fade.Keep = context.Handler<Func<bool>>("keep-visible");
				fade.Refresh();
			} else if (fade && fade.enabled) {
				fade.enabled = false;
			}
		}

		private static void ApplyFlash(UiBuildContext context, GameObject gameObject) {
			var props = context.Props;
			var flash = gameObject.TryGetComponent(out UiFlash foundFlash)
				? foundFlash
				: null;

			if (props == null || !props.Has("flash")) {
				if (flash && flash.enabled)
					flash.enabled = false;

				return;
			}

			if (!flash)
				flash = gameObject.AddComponent<UiFlash>();

			flash.Duration = context.Num("flash", 0.24f);
			flash.Color    = context.ColorOf("flash-color") ?? Color.white;
			flash.Token    = context.Num("flash-token", 0f);
			flash.Play();
		}

		private static void ApplyResizeCallback(UiBuildContext context, GameObject gameObject) {
			var callback = context.Handler<Action<Vector2>>("onResize");
			var observer = gameObject.TryGetComponent(out UiRectObserver foundObserver)
				? foundObserver
				: null;

			if (callback != null) {
				if (!observer)
					observer = gameObject.AddComponent<UiRectObserver>();

				observer.Callback = callback;
			} else if (observer && observer.Callback != null) {
				observer.Callback = null;
			}
		}

		private static void ApplyLayout(UiBuildContext context, RectTransform rect, UiLength width, UiLength height) {
			var element = context.GameObject.GetOrAddComponent<LayoutElement>();

			ApplyAxis(element, true, width);
			ApplyAxis(element, false, height);

			var props = context.Props;
			if (props != null && props.Has("min-width"))
				element.minWidth = context.Num("min-width", element.minWidth);

			if (props != null && props.Has("min-height"))
				element.minHeight = context.Num("min-height", element.minHeight);

			if (props != null && props.Has("grow")) {
				var grow = context.Num("grow", 1f);
				element.flexibleWidth = grow;
				element.flexibleHeight = grow;
			}

			if (rect.TryGetComponent(out ContentSizeFitter fitter) && fitter.enabled)
				fitter.enabled = false;
		}

		private static void ApplyAxis(LayoutElement element, bool horizontal, UiLength length) {
			switch (length.Unit) {
				case UiLength.Kind.Fill:
					if (horizontal) {
						element.flexibleWidth = 1f;
						element.preferredWidth = -1f;
						element.minWidth = -1f;
					} else {
						element.flexibleHeight = 1f;
						element.preferredHeight = -1f;
						element.minHeight = -1f;
					}

					break;
				case UiLength.Kind.Pixels:
					if (horizontal) {
						element.preferredWidth = element.minWidth = length.Value;
						element.flexibleWidth = 0f;
					} else {
						element.preferredHeight = element.minHeight = length.Value;
						element.flexibleHeight = 0f;
					}

					break;
				case UiLength.Kind.Percent:
					if (horizontal)
						element.flexibleWidth = 0f;
					else
						element.flexibleHeight = 0f;
					break;
				default:
					if (horizontal) {
						element.preferredWidth = -1f;
						element.minWidth = -1f;
						element.flexibleWidth = 0f;
					} else {
						element.preferredHeight = -1f;
						element.minHeight = -1f;
						element.flexibleHeight = 0f;
					}

					break;
			}
		}

		private static void ApplyAbsolute(
			GameObject gameObject,
			RectTransform rect,
			UiLength width,
			UiLength height,
			Vector2 offset
		) {
			rect.anchorMin = new Vector2(1f, 1f);
			rect.anchorMax = new Vector2(1f, 1f);
			rect.pivot = new Vector2(1f, 0.5f);
			rect.anchoredPosition = offset;

			var size = rect.sizeDelta;

			if (width.IsPixels)
				size.x = width.Value;

			if (height.IsPixels)
				size.y = height.Value;

			rect.sizeDelta = size;

			var fitter = gameObject.TryGetComponent(out ContentSizeFitter foundFitter)
				? foundFitter
				: gameObject.AddComponent<ContentSizeFitter>();

			fitter.enabled = true;
			fitter.horizontalFit = width.IsAuto
				? ContentSizeFitter.FitMode.PreferredSize
				: ContentSizeFitter.FitMode.Unconstrained;
			fitter.verticalFit = height.IsAuto
				? ContentSizeFitter.FitMode.PreferredSize
				: ContentSizeFitter.FitMode.Unconstrained;
		}

		private static void ApplyAnchors(GameObject gameObject, RectTransform rect, UiLength width, UiLength height, UiEdge margin, Vector2 offset) {
			rect.pivot = new Vector2(0.5f, 0.5f);

			var min = rect.anchorMin;
			var max = rect.anchorMax;
			var size = rect.sizeDelta;
			var position = rect.anchoredPosition;

			AnchorAxis(true, width, margin.Left, margin.Right, ref min, ref max, ref size, ref position);
			AnchorAxis(false, height, margin.Bottom, margin.Top, ref min, ref max, ref size, ref position);

			position += offset;

			rect.anchorMin = min;
			rect.anchorMax = max;
			rect.sizeDelta = size;
			rect.anchoredPosition = position;

			var fitter = gameObject.TryGetComponent(out ContentSizeFitter foundFitter)
				? foundFitter
				: null;
			var needFit = width.IsAuto || height.IsAuto;

			if (needFit) {
				if (!fitter)
					fitter = gameObject.AddComponent<ContentSizeFitter>();

				fitter.enabled = true;
				fitter.horizontalFit = width.IsAuto ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
				fitter.verticalFit = height.IsAuto ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
			} else if (fitter && fitter.enabled) {
				fitter.enabled = false;
			}
		}

		private static void AnchorAxis(bool horizontal, UiLength length, float start, float end, ref Vector2 min, ref Vector2 max, ref Vector2 size, ref Vector2 position) {
			if (length.IsFill) {
				if (horizontal) {
					min.x = 0f;
					max.x = 1f;
					size.x = -(start + end);
					position.x = (start - end) * 0.5f;
				} else {
					min.y = 0f;
					max.y = 1f;
					size.y = -(start + end);
					position.y = (start - end) * 0.5f;
				}

				return;
			}

			if (length.IsAuto)
				return;

			var value = length.IsPixels ? length.Value : 0f;

			if (horizontal) {
				min.x = max.x = 0.5f;
				size.x = value;
				position.x = (start - end) * 0.5f;
			} else {
				min.y = max.y = 0.5f;
				size.y = value;
				position.y = (start - end) * 0.5f;
			}
		}
	}

	[DisallowMultipleComponent]
	public sealed class UiPercentSize : MonoBehaviour {
		public float Width = -1f;
		public float Height = -1f;

		private RectTransform _rect;
		private RectTransform _parent;
		private LayoutElement _element;
		private Vector2 _last;

		public void Refresh() {
			if (!_rect)
				_rect = transform as RectTransform;
			if (!_rect)
				return;

			_parent = _rect.parent as RectTransform;
			if (!_parent)
				return;

			var size = _parent.rect.size;
			_last = size;

			if (_parent.TryGetComponent<LayoutGroup>(out _)) {
				if (!_element)
					_element = GetComponent<LayoutElement>();
				if (!_element)
					return;

				if (Width >= 0f) {
					_element.preferredWidth = _element.minWidth = size.x * Width;
					_element.flexibleWidth = 0f;
				}

				if (Height >= 0f) {
					_element.preferredHeight = _element.minHeight = size.y * Height;
					_element.flexibleHeight = 0f;
				}

				return;
			}

			var delta = _rect.sizeDelta;
			if (Width >= 0f)
				delta.x = size.x * Width;
			if (Height >= 0f)
				delta.y = size.y * Height;
			_rect.sizeDelta = delta;
		}

		private void OnEnable()
			=> Refresh();

		private void OnRectTransformDimensionsChange() {
			if (!isActiveAndEnabled || !_parent)
				return;

			if (_parent.rect.size != _last)
				Refresh();
		}
	}
}

