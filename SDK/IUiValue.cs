using UnityEngine.Events;

namespace Nox.UI.Declarative {
	public interface IUiValue {
		object Value { get; }

		UnityEvent Changed { get; }

		void Bind();

		void Unbind();
	}

	public interface IUiValue<out T> : IUiValue {
		new T Value { get; }
	}
}
