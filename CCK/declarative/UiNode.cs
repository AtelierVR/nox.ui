using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Nox.CCK.Theme;

namespace Nox.UI.Declarative {
	public enum UiNodeKind {
		Element,
		Text,
		Component,
		Fragment
	}

	/// <summary>Host of a mounted tree: told when one of its nodes asks for a new render.</summary>
	public interface IUiDirtyHost {
		void MarkDirty();

		/// <summary>Renders the node again, and nothing else: a node that is not a component falls back to a full pass.</summary>
		void Invalidate(UiNode node);
	}

	public sealed class UiNode : INode {
		public UiNodeKind Kind;
		public string Tag;
		public string Text;
		public UiProps Props;
		public List<UiNode> Children;
		public object ComponentKey;

		/// <summary>Node this one was attached to by the last render (null for a root).</summary>
		public UiNode Parent;

		private IDocument _document;

		/// <summary>
		/// Document that rendered this node: the one set on the root of its tree, or the closest ancestor that
		/// has one, so a node deep in a page can reach its document without walking the instances.
		/// </summary>
		public IDocument Document
			=> _document ?? Parent?.Document;

		/// <summary>Sets the document of this node: called by the renderer on the root of a tree.</summary>
		public void AttachDocument(IDocument document)
			=> _document = document;

		/// <summary>
		/// Set on the nodes a page memoized (<see cref="UiDocument.Memo"/>): the reconciler hands the
		/// subtree back untouched as long as the page returns the same node.
		/// </summary>
		public bool Stable;

		/// <summary>
		/// Stylesheet of this subtree: the tokens and styles of the node and of all its descendants are
		/// resolved through it first, then through the sheets of the ancestors, then through the theme.
		/// </summary>
		public UiStyleSheet Sheet;

		public bool IsComponent
			=> Kind == UiNodeKind.Component && ComponentKey != null;

		/// <summary>
		/// Whether the node changed since the tree was rendered: the app renders the menu again. It is the only
		/// refresh a node can ask for.
		/// <para>
		/// The app that currently shows the node is told directly, so nothing has to walk the tree to
		/// find out whether it changed.
		/// </para>
		/// </summary>
		public bool IsDirty {
			get => _dirty;
			set {
				_dirty = value;

				if (value)
					Host?.MarkDirty();
			}
		}

		/// <summary>Application that shows this node (set when the node is mounted).</summary>
		public IUiDirtyHost Host;

		/// <summary>
		/// Renders this node again, and only it: a component that re-reads the state it renders from
		/// refreshes its own subtree instead of rebuilding the page it lives in.
		/// </summary>
		public void Refresh()
			=> Host?.Invalidate(this);

		private bool _dirty;

		/// <summary>Whether this node or one of its descendants asks for a new render.</summary>
		public bool HasDirty() {
			if (_dirty)
				return true;

			if (Children == null)
				return false;

			foreach (var child in Children)
				if (child != null && child.HasDirty())
					return true;

			return false;
		}

		public void ClearDirty() {
			_dirty = false;

			if (Children == null)
				return;

			foreach (var child in Children)
				child?.ClearDirty();
		}

		public bool IsFragment
			=> Kind == UiNodeKind.Fragment;

		public string Key
			=> Props?["key"] as string;

		public static UiNode Element(string tag, UiProps props, IEnumerable<UiNode> children)
			=> new() {
				Kind = UiNodeKind.Element,
				Tag = tag,
				Props = props ?? new UiProps(),
				Children = children == null ? new List<UiNode>() : new List<UiNode>(children)
			};

		public static UiNode ComponentNode(object key, UiProps props, IEnumerable<UiNode> children)
			=> new() {
				Kind = UiNodeKind.Component,
				ComponentKey = key,
				Props = props ?? new UiProps(),
				Children = children == null ? new List<UiNode>() : new List<UiNode>(children)
			};

		public static UiNode FragmentNode(IEnumerable<UiNode> children)
			=> new() {
				Kind = UiNodeKind.Fragment,
				Children = children == null ? new List<UiNode>() : new List<UiNode>(children)
			};

		public override string ToString()
			=> Kind switch {
				UiNodeKind.Text      => "#text",
				UiNodeKind.Fragment  => "#fragment",
				UiNodeKind.Component => "@" + (ComponentKey is Type type ? type.Name : ComponentKey.GetType().Name),
				_                    => Tag
			};
	}

	public sealed class UiProps : IEnumerable<KeyValuePair<string, object>> {
		private readonly Dictionary<string, object> _values;

		public UiProps()
			=> _values = new Dictionary<string, object>(StringComparer.Ordinal);

		public UiProps(int capacity)
			=> _values = new Dictionary<string, object>(capacity, StringComparer.Ordinal);

		public object this[string key] {
			get => _values.TryGetValue(key, out var value) ? value : null;
			set {
				if (value == null)
					_values.Remove(key);
				else
					_values[key] = value;
			}
		}

		public int Count
			=> _values.Count;

		public IEnumerable<string> Keys
			=> _values.Keys;

		public bool Has(string key)
			=> _values.ContainsKey(key);

		public bool TryGet(string key, out object value)
			=> _values.TryGetValue(key, out value);

		public bool Remove(string key)
			=> _values.Remove(key);

		public UiProps Set(string key, object value) {
			this[key] = value;
			return this;
		}

		public UiProps SetIf(bool condition, string key, object value)
			=> condition ? Set(key, value) : this;

		public UiProps Clone() {
			var clone = new UiProps(_values.Count);
			foreach (var pair in _values)
				clone._values[pair.Key] = pair.Value;
			return clone;
		}

		public static UiProps Of(params (string Key, object Value)[] values) {
			var props = new UiProps(values?.Length ?? 0);
			if (values == null)
				return props;
			foreach (var (key, value) in values)
				props[key] = value;
			return props;
		}

		public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
			=> _values.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator()
			=> GetEnumerator();
	}

	public readonly struct UiLength {
		public enum Kind {
			Auto,
			Fill,
			Percent,
			Pixels
		}

		public readonly Kind Unit;
		public readonly float Value;

		public UiLength(Kind unit, float value) {
			Unit  = unit;
			Value = value;
		}

		public static readonly UiLength Auto = new(Kind.Auto, 0f);
		public static readonly UiLength Fill = new(Kind.Fill, 0f);

		public static UiLength Pixels(float value)
			=> new(Kind.Pixels, value);

		public static UiLength Percent(float ratio)
			=> new(Kind.Percent, ratio);

		public bool IsAuto
			=> Unit == Kind.Auto;

		public bool IsFill
			=> Unit == Kind.Fill;

		public bool IsPercent
			=> Unit == Kind.Percent;

		public bool IsPixels
			=> Unit == Kind.Pixels;

		public static UiLength Parse(object raw, UiLength fallback) {
			if (raw == null)
				return fallback;

			switch (raw) {
				case UiLength length:
					return length;
				case float f:
					return Pixels(f);
				case double d:
					return Pixels((float)d);
				case int i:
					return Pixels(i);
				case long l:
					return Pixels(l);
				case bool b:
					return b ? Fill : Auto;
			}

			var text = raw.ToString();
			if (string.IsNullOrWhiteSpace(text))
				return fallback;

			text = text.Trim().ToLowerInvariant();

			switch (text) {
				case "auto":
				case "wrap":
				case "wrap_content":
					return Auto;
				case "fill":
				case "match":
				case "match_parent":
				case "stretch":
				case "*":
					return Fill;
			}

			if (text.EndsWith("%") && float.TryParse(text[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent))
				return Percent(percent / 100f);

			if (text.EndsWith("px"))
				text = text[..^2];

			return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels)
				? Pixels(pixels)
				: fallback;
		}

		public float Resolve(float available)
			=> Unit switch {
				Kind.Pixels  => Value,
				Kind.Percent => available * Value,
				_            => 0f
			};

		public override string ToString()
			=> Unit switch {
				Kind.Auto    => "auto",
				Kind.Fill    => "fill",
				Kind.Percent => (Value * 100f).ToString("0.##", CultureInfo.InvariantCulture) + "%",
				_            => Value.ToString("0.##", CultureInfo.InvariantCulture)
			};
	}

	public readonly struct UiEdge {
		public readonly float Left;
		public readonly float Top;
		public readonly float Right;
		public readonly float Bottom;

		public UiEdge(float left, float top, float right, float bottom) {
			Left   = left;
			Top    = top;
			Right  = right;
			Bottom = bottom;
		}

		public static readonly UiEdge Zero = new(0f, 0f, 0f, 0f);

		public static UiEdge All(float value)
			=> new(value, value, value, value);

		public static UiEdge Parse(object raw, UiEdge fallback) {
			if (raw == null)
				return fallback;

			switch (raw) {
				case float f:
					return All(f);
				case double d:
					return All((float)d);
				case int i:
					return All(i);
				case UiEdge edge:
					return edge;
			}

			var text = raw.ToString();
			if (string.IsNullOrWhiteSpace(text))
				return fallback;

			if (TryReference(text, out var referenced))
				text = referenced;

			var parts = text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length == 0)
				return fallback;

			var values = new float[parts.Length];
			for (var i = 0; i < parts.Length; i++) {
				if (!TrySide(parts[i], out values[i]))
					return fallback;
			}

			return parts.Length switch {
				1 => All(values[0]),
				2 => new UiEdge(values[0], values[1], values[0], values[1]),
				3 => new UiEdge(values[0], values[1], values[2], values[1]),
				_ => new UiEdge(values[0], values[1], values[2], values[3])
			};
		}

		/// <summary>
		/// One side of a compound edge: a plain number, or a <c>@number/…</c> / <c>@dimen/…</c> reference
		/// resolved on its own so the sides can be mixed (<c>"@number/padding,@dimen/gap"</c>).
		/// </summary>
		private static bool TrySide(string part, out float value) {
			value = 0f;

			if (part.Length > 1 && part[0] == UiStyles.PREFIX) {
				if (!UiStyles.TryResolve(part, out var resolved))
					return false;

				return TryNumber(resolved, out value);
			}

			return float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
		}

		private static bool TryNumber(object raw, out float value) {
			value = 0f;

			switch (raw) {
				case float f:
					value = f;
					return true;
				case double d:
					value = (float)d;
					return true;
				case int i:
					value = i;
					return true;
				case string text:
					return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
				default:
					return false;
			}
		}

		private static bool TryReference(string text, out string value) {
			value = null;

			if (text.Length < 2 || text[0] != UiStyles.PREFIX)
				return false;

			if (!UiStyles.TryResolve(text, out var resolved) || resolved is not string reference || string.IsNullOrEmpty(reference))
				return false;

			value = reference;
			return true;
		}
	}

	public sealed class UiRef<T> {
		public T Current;

		public UiRef(T value = default)
			=> Current = value;

		public static implicit operator T(UiRef<T> reference)
			=> reference == null ? default : reference.Current;

		public override string ToString()
			=> Current?.ToString() ?? "null";
	}
}
