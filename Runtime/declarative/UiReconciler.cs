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
			var used = new bool[previous.Count];
			var next = new List<UiInstance>(flat.Count);

			for (var i = 0; i < flat.Count; i++) {
				var node = flat[i];
				if (node == null)
					continue;

				node.Host = parent.App;

				var match = -1;
				var key = node.Key;

				if (key != null) {
					for (var j = 0; j < previous.Count; j++) {
						if (used[j] || previous[j].Key != key || !CanReuse(previous[j], node))
							continue;

						match = j;
						break;
					}
				} else if (i < previous.Count && !used[i] && previous[i].Key == null && CanReuse(previous[i], node)) {
					match = i;
				}

				UiInstance instance;

				if (match >= 0) {
					used[match] = true;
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
				if (!used[i])
					DestroyInstance(previous[i]);
			}

			parent.Children = next;

			if (parent.IsHost)
				ApplyOrder(parent);
		}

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
