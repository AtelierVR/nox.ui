using System.Collections.Generic;

namespace Nox.UI.Keyboards {
	public sealed class KeyboardState {
		private readonly HashSet<string> _toggles;

		public KeyboardLayout Layout { get; }

		public KeyboardInputMode Mode { get; }

		public bool Shift { get; }

		public bool AltGr { get; }

		public bool Ctrl { get; }

		public bool Caps { get; }

		public int Page { get; }

		public bool Upper
			=> Shift ^ Caps;

		public KeyboardState(KeyboardLayout layout, KeyboardInputMode mode, bool shift = false, bool caps = false, HashSet<string> toggles = null, bool altGr = false, int page = 0, bool ctrl = false) {
			Layout   = layout;
			Mode     = mode;
			Shift    = shift;
			AltGr    = altGr;
			Ctrl     = ctrl;
			Caps     = caps;
			Page     = page;
			_toggles = toggles ?? new HashSet<string>();
		}

		private KeyboardState(KeyboardState source, bool? shift = null, bool? caps = null, bool? altGr = null, int? page = null, KeyboardLayout layout = null, KeyboardInputMode? mode = null, bool? ctrl = null)
			: this(
				layout ?? source.Layout,
				mode ?? source.Mode,
				shift ?? source.Shift,
				caps ?? source.Caps,
				new HashSet<string>(source._toggles),
				altGr ?? source.AltGr,
				page ?? source.Page,
				ctrl ?? source.Ctrl
			) {
		}

		public KeyboardState Clone()
			=> new(this);

		public KeyboardState WithLayout(KeyboardLayout layout)
			=> layout == null || layout == Layout
				? this
				: new KeyboardState(this, layout: layout, shift: false, altGr: false, page: 0);

		public KeyboardState WithMode(KeyboardInputMode mode)
			=> mode == Mode
				? this
				: new KeyboardState(this, mode: mode, shift: false, altGr: false, page: 0);

		public KeyboardState WithPage(int page)
			=> Page == page
				? this
				: new KeyboardState(this, page: page, shift: false, altGr: false);

		public KeyboardState WithShift(bool shift)
			=> Shift == shift
				? this
				: new KeyboardState(this, shift: shift);

		public KeyboardState WithAltGr(bool altGr)
			=> AltGr == altGr
				? this
				: new KeyboardState(this, altGr: altGr);

		public KeyboardState WithCtrl(bool ctrl)
			=> Ctrl == ctrl
				? this
				: new KeyboardState(this, ctrl: ctrl);

		public KeyboardState WithCaps(bool caps)
			=> Caps == caps
				? this
				: new KeyboardState(this, caps: caps);

		public KeyboardState WithToggle(string id) {
			if (string.IsNullOrEmpty(id))
				return this;

			var next = new KeyboardState(this);

			if (!next._toggles.Remove(id))
				next._toggles.Add(id);

			return next;
		}

		public bool IsToggled(string id)
			=> !string.IsNullOrEmpty(id) && _toggles.Contains(id);

		public bool IsShifted(KeyboardKey key)
			=> key != null && key.IsLetter
				? Upper
				: Shift;

		public bool IsActive(KeyboardKey key) {
			if (key == null)
				return false;

			return key.Kind switch {
				KeyboardKeyKind.Shift     => Shift,
				KeyboardKeyKind.AltGr     => AltGr,
				KeyboardKeyKind.Control   => Ctrl,
				KeyboardKeyKind.CapsLock  => Caps,
				KeyboardKeyKind.Toggle    => IsToggled(key.Identifier),
				KeyboardKeyKind.Character => AltGr ? key.HasAlt : Shift && !string.IsNullOrEmpty(key.ShiftLabel),
				_                          => false
			};
		}
	}
}
