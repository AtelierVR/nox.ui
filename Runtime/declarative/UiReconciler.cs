using System;
using System.Collections.Generic;
using Nox.CCK.Theme;
using Nox.CCK.Utils;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.UI.Declarative {
	internal sealed class UiInstance {
		public UiApp App;
		public UiInstance Parent;
		public UiNode Node;
		public UiElementHandler Handler;
		public GameObject Go;
		public RectTransform Container;
		public UiComponent Component;
		public Func<UiProps, UiNode> Function;
		public object ComponentKey;
		public List<UiInstance> Children;
		public List<UiHook> Hooks;
		public int HookCursor;
		public bool Destroyed;
		public object ProviderContext;
		public object ProviderValue;

		private UiProps _styled;
		private UiProps _styledSource;

		/// <summary>
		/// Stylesheet in scope of this node: the one it declares, or the one of its nearest ancestor.
		/// </summary>
		public UiStyleSheet Sheet {
			get {
				for (var instance = this; instance != null; instance = instance.Parent) {
					var sheet = instance.Node?.Sheet;

					if (sheet != null)
						return sheet;
				}

				return null;
			}
		}

		public UiProps StyledProps {
			get {
				var source = Node?.Props;

				if (!ReferenceEquals(_styledSource, source)) {
					_styled       = UiStyles.Apply(source, Sheet);
					_styledSource = source;
				}

				return _styled;
			}
		}

		public bool IsHost
			=> Handler != null;

		public string Key
			=> Node?.Key;
	}

	internal static class UiReconciler {
		internal static void ReconcileChildren(
			UiInstance parent,
			IList<UiNode> nodes,
			bool force = false
		) {
			if (parent == null || parent.Destroyed)
				return;

			var flat = new List<UiNode>();
			Flatten(nodes, flat);

			Attach(flat, parent.Node, parent.App?.Document);

			var previous = parent.Children ??= new List<UiInstance>();
			var matches = Match(flat, previous);
			var next = new List<UiInstance>(flat.Count);
			var kept = new bool[previous.Count];

			for (var i = 0; i < flat.Count; i++) {
				var node = flat[i];
				if (node == null)
					continue;

				node.Host = parent.App;

				var match = matches[i];
				UiInstance instance;

				if (match >= 0) {
					kept[match] = true;
					instance = UpdateInstance(previous[match], node, force);
				} else {
					instance = MountInstance(parent, node, force);
				}

				if (instance != null) {
					UiNodeBinding.Bind(node, instance);
					next.Add(instance);
				}
			}

			for (var i = 0; i < previous.Count; i++) {
				if (!kept[i])
					DestroyInstance(previous[i]);
			}

			parent.Children = next;

			if (parent.IsHost)
				ApplyOrder(parent);
		}

		/// <summary>
		/// Pairs every new node with the instance of the tree it replaces: keyed nodes by key, then the
		/// unkeyed ones by their longest common subsequence of tags, so inserting or removing a sibling
		/// remounts that sibling only instead of everything that comes after it.
		/// </summary>
		private static int[] Match(List<UiNode> nodes, List<UiInstance> previous) {
			var matches = new int[nodes.Count];
			var used = new bool[previous.Count];

			for (var i = 0; i < matches.Length; i++)
				matches[i] = -1;

			for (var i = 0; i < nodes.Count; i++) {
				var key = nodes[i].Key;

				if (key == null)
					continue;

				for (var j = 0; j < previous.Count; j++) {
					if (used[j] || previous[j].Key != key || !CanReuse(previous[j], nodes[i]))
						continue;

					matches[i] = j;
					used[j]     = true;
					break;
				}
			}

			var source = new List<int>(previous.Count);
			var target = new List<int>(nodes.Count);

			for (var j = 0; j < previous.Count; j++)
				if (!used[j] && previous[j].Key == null)
					source.Add(j);

			for (var i = 0; i < nodes.Count; i++)
				if (nodes[i].Key == null)
					target.Add(i);

			Align(nodes, previous, source, target, matches, used);
			return matches;
		}

		private static void Align(
			List<UiNode> nodes,
			List<UiInstance> previous,
			List<int> source,
			List<int> target,
			int[] matches,
			bool[] used
		) {
			var rows = source.Count;
			var columns = target.Count;

			if (rows == 0 || columns == 0)
				return;

			if ((long)rows * columns > ALIGNMENT_LIMIT) {
				for (var index = 0; index < columns && index < rows; index++) {
					if (!CanReuse(previous[source[index]], nodes[target[index]]))
						continue;

					matches[target[index]] = source[index];
					used[source[index]]    = true;
				}

				return;
			}

			var lengths = new int[rows + 1, columns + 1];

			for (var row = rows - 1; row >= 0; row--)
				for (var column = columns - 1; column >= 0; column--)
					lengths[row, column] = CanReuse(previous[source[row]], nodes[target[column]])
						? lengths[row + 1, column + 1] + 1
						: Math.Max(lengths[row + 1, column], lengths[row, column + 1]);

			var a = 0;
			var b = 0;

			while (a < rows && b < columns) {
				if (CanReuse(previous[source[a]], nodes[target[b]]) && lengths[a, b] == lengths[a + 1, b + 1] + 1) {
					matches[target[b]] = source[a];
					used[source[a]]    = true;
					a++;
					b++;
				} else if (lengths[a + 1, b] >= lengths[a, b + 1]) {
					a++;
				} else {
					b++;
				}
			}
		}

		private const long ALIGNMENT_LIMIT = 40000;

		internal static void RenderComponent(UiInstance instance, bool force = true) {
			if (instance == null || instance.Destroyed)
				return;

			instance.HookCursor = 0;

			UiNode output = null;
			var failed = false;

			UiHooks.Push(instance);

			try {
				output = instance.Component != null
					? instance.Component.Render()
					: instance.Function(instance.Node.Props);
			} catch (Exception exception) {
				failed = true;
				Logger.LogException(exception, tag: nameof(UiReconciler));
			} finally {
				UiHooks.Pop();
			}

			if (!failed)
				ReconcileChildren(instance, new List<UiNode> { output }, force);

			ApplyOrderFrom(instance);

			if (instance.Container)
				UiDepth.Order(instance.Container);

			UiHooks.Flush(instance);
		}

		private static void ApplyOrderFrom(UiInstance instance) {
			var host = instance;

			while (host != null && !host.IsHost)
				host = host.Parent;

			if (host != null)
				ApplyOrder(host);
		}

		internal static void DestroyInstance(UiInstance instance) {
			if (instance == null || instance.Destroyed)
				return;

			instance.Destroyed = true;

			UiNodeBinding.Unbind(instance.Node);

			if (instance.Children != null) {
				foreach (var child in instance.Children)
					DestroyInstance(child);

				instance.Children = null;
			}

			UiHooks.Dispose(instance);

			try {
				instance.Component?.OnUnmount();
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiReconciler));
			}

			if (instance.Go)
				instance.Go.Destroy();

			instance.Go = null;
			instance.Container = null;
			instance.Hooks = null;
		}

		private static void Flatten(IList<UiNode> nodes, List<UiNode> output) {			if (nodes == null)
				return;

			for (var i = 0; i < nodes.Count; i++) {
				var node = nodes[i];

				if (node == null)
					continue;

				if (node.IsFragment)
					Flatten(node.Children, output);
				else
					output.Add(node);
			}
		}

		/// <summary>
		/// Gives every node of these subtrees its parent, and the document of the tree to the ones that have
		/// none: a page can then reach both from a node it holds.
		/// </summary>
		private static void Attach(IList<UiNode> nodes, UiNode parent, IDocument document) {
			if (nodes == null)
				return;

			for (var i = 0; i < nodes.Count; i++) {
				var node = nodes[i];

				if (node == null)
					continue;

				node.Parent = parent;

				if (document != null)
					node.AttachDocument(document);

				Attach(node.Children, node, document);
			}
		}

		private static bool CanReuse(UiInstance instance, UiNode node) {
			if (instance == null || instance.Destroyed || instance.Node == null)
				return false;

			if (node.IsComponent) {
				if (instance.Component == null && instance.Function == null)
					return false;
				return Equals(instance.ComponentKey, node.ComponentKey);
			}

			if (instance.Handler == null)
				return false;

			return instance.Handler == UiElements.Get(node.Tag);
		}

		private static UiInstance UpdateInstance(UiInstance instance, UiNode node, bool force) {
			if (!force && node.Stable && ReferenceEquals(instance.Node, node))
				return instance;

			if (node.IsComponent) {
				instance.Node = node;
				RenderComponent(instance, force);
				return instance;
			}

			instance.Node = node;

			var context = new UiBuildContext(instance, null);
			UiStyle.Apply(context, instance.Handler.DefaultWidth, instance.Handler.DefaultHeight);
			instance.Handler.Update(context);
			ApplyDepth(instance, context);

			ReconcileChildren(instance, node.Children, force);
			return instance;
		}

		private static UiInstance MountInstance(UiInstance parent, UiNode node, bool force) {
			if (node.IsComponent)
				return MountComponent(parent, node, force);

			if (node.Kind == UiNodeKind.Text) {
				node = UiNode.Element("text", new UiProps().Set("text", node.Text), null);
				node.Parent = parent.Node;
			}

			var handler = UiElements.Get(node.Tag);
			if (handler == null) {
				Logger.LogError($"Unknown UI element <{node.Tag}>", tag: nameof(UiReconciler));
				return null;
			}

			return MountHost(parent, node, handler, force);
		}

		private static UiInstance MountHost(
			UiInstance parent,
			UiNode node,
			UiElementHandler handler,
			bool force
		) {
			var instance = new UiInstance {
				App      = parent.App,
				Parent   = parent,
				Node     = node,
				Handler  = handler,
				Children = new List<UiInstance>()
			};

			var context = new UiBuildContext(instance, null);
			instance.Go = handler.Create(context);

			if (!instance.Go)
				return null;

			instance.Go.transform.SetParent(parent.Container, false);
			instance.Container = handler.Content(instance.Go) ?? (RectTransform)instance.Go.transform;

			UiStyle.Apply(context, handler.DefaultWidth, handler.DefaultHeight);
			handler.Update(context);
			ApplyDepth(instance, context);

			ReconcileChildren(instance, node.Children, force);
			return instance;
		}

		/// <summary>
		/// Local z an element declares: a negative value brings it toward the viewer, positive past it. The renderer
		/// never places an element itself, so the z is written once here and left alone by the depth pass.
		/// </summary>
		private static void ApplyDepth(UiInstance instance, UiBuildContext context) {
			if (!instance.Go || context.Props?["z"] == null)
				return;

			var rect = (RectTransform)instance.Go.transform;
			var position = rect.localPosition;
			var depth = context.Num("z", position.z);

			if (!Mathf.Approximately(position.z, depth))
				rect.localPosition = new Vector3(position.x, position.y, depth);
		}

		private static UiInstance MountComponent(UiInstance parent, UiNode node, bool force) {
			node.Host = parent.App;

			var instance = new UiInstance {
				App          = parent.App,
				Parent       = parent,
				Node         = node,
				ComponentKey = node.ComponentKey,
				Container    = parent.Container,
				Children     = new List<UiInstance>(),
				Hooks        = new List<UiHook>()
			};

			if (node.ComponentKey is Type type) {
				if (!typeof(UiComponent).IsAssignableFrom(type)) {
					Logger.LogError($"Component type '{type.Name}' does not derive from UiComponent.", tag: nameof(UiReconciler));
					return null;
				}

				instance.Component = (UiComponent)Activator.CreateInstance(type);
				instance.Component.Instance = instance;
			} else if (node.ComponentKey is Func<UiProps, UiNode> function) {
				instance.Function = function;
			} else {
				Logger.LogError($"Invalid component key '{node.ComponentKey}'.", tag: nameof(UiReconciler));
				return null;
			}

			RenderComponent(instance, force);

			try {
				instance.Component?.OnMount();
			} catch (Exception exception) {
				Logger.LogException(exception, tag: nameof(UiReconciler));
			}

			return instance;
		}

		private static void ApplyOrder(UiInstance parent) {
			if (!parent.Container)
				return;

			var hosts = new List<UiInstance>();
			foreach (var child in parent.Children)
				CollectHosts(child, hosts);

			var container = parent.Container;
			var ordered = new List<Transform>();

			foreach (var host in hosts) {
				if (!host.Go || host.Go.transform.parent != container)
					continue;

				ordered.Add(host.Go.transform);
			}

			var offset = 0;
			while (offset < container.childCount && !ordered.Contains(container.GetChild(offset)))
				offset++;

			for (var i = 0; i < ordered.Count; i++)
				if (ordered[i].GetSiblingIndex() != offset + i)
					ordered[i].SetSiblingIndex(offset + i);
		}

		private static void CollectHosts(UiInstance instance, List<UiInstance> output) {
			if (instance == null || instance.Destroyed)
				return;

			if (instance.IsHost) {
				output.Add(instance);
				return;
			}

			if (instance.Children == null)
				return;

			foreach (var child in instance.Children)
				CollectHosts(child, output);
		}
	}
}
