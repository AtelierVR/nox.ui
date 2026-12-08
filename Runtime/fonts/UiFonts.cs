using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Nox.UI.Runtime {
	/// <summary>
	/// Adds the fonts the theme does not carry (kanji, kana, emoji) as fallbacks of the default TMP font and of
	/// the global TMP fallback list, so any label renders them whatever font it is authored with. The assets are
	/// downloaded and built by <see cref="UiFontInstaller"/>.
	/// <para>
	/// A label authored with a font asset that does not resolve its fallbacks renders the missing glyph box, so the
	/// scripts of every label are added to the fallbacks ahead of its generation (<see
	/// cref="TMPro_EventManager.TEXT_CHANGED_EVENT"/>).
	/// </para>
	/// </summary>
	public static class UiFonts {
		private const string FOLDER = "ui:fonts/";

		private static readonly string[] _fallbacks = {
			"noto_sans_jp.asset",
			"noto_emoji.asset"
		};

		private static readonly List<TMP_FontAsset> _fonts = new();

		private static bool _installed;
		private static bool _warming;

		public static void Ensure() {
			if (_installed)
				return;

			_installed = true;

			var everything = TMP_Settings.fallbackFontAssets;

			foreach (var name in _fallbacks) {
				var font = Load(FOLDER + name);

				if (font == null)
					continue;

				_fonts.Add(font);
				Add(everything, font);
			}

			foreach (var target in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
				foreach (var font in _fonts)
					Add(target, font);

			TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);

			Refresh();
		}

		/// <summary>Labels generated before the fallbacks existed are parsed again with the new glyphs.</summary>
		private static void Refresh() {
			foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)) {
				if (text == null)
					continue;

				Warm(text.text);
				text.ForceMeshUpdate(true, true);
			}
		}

		/// <summary>
		/// A label shows the missing glyph box when its font asset does not resolve the fallbacks: its scripts are
		/// added to the fallbacks here, before TMP generates it.
		/// </summary>
		private static void OnTextChanged(Object changed) {
			if (_warming || changed is not TMP_Text text)
				return;

			_warming = true;

			try {
				if (Warm(text.text))
					text.ForceMeshUpdate(true, true);
			} finally {
				_warming = false;
			}
		}

		/// <summary>
		/// Adds the glyphs of <paramref name="value"/> to the fallbacks before a label is generated: called by the
		/// text handler so a kanji, kana or emoji never renders as the missing glyph box on its first frame.
		/// </summary>
		public static void Prepare(string value)
			=> Warm(value);

		/// <summary>Adds the scripts of <paramref name="value"/> to the fallbacks, so the generation finds them.</summary>
		private static bool Warm(string value) {
			if (string.IsNullOrEmpty(value) || _fonts.Count == 0)
				return false;

			var added = false;

			foreach (var character in value) {
				if (character < '\u0080' || Resolved(character))
					continue;

				var glyph = character.ToString();

				foreach (var font in _fonts) {
					if (font == null)
						continue;

					font.TryAddCharacters(glyph, out var missing);

					if (string.IsNullOrEmpty(missing))
						break;
				}

				added = true;
			}

			return added;
		}

		/// <summary>
		/// A character can be listed by a font while its glyph never made it to an atlas: TMP then drops the whole
		/// label, since the missing glyph character is disabled in the theme.
		/// </summary>
		private static bool Resolved(char character) {
			foreach (var font in _fonts) {
				if (font == null || font.characterLookupTable == null)
					continue;

				if (!font.characterLookupTable.TryGetValue(character, out var entry) || entry?.glyph == null)
					continue;

				var glyph = entry.glyph;

				if (glyph.atlasIndex >= 0 && glyph.glyphRect.width > 0 && glyph.glyphRect.height > 0)
					return true;
			}

			return false;
		}

		private static void Add(List<TMP_FontAsset> table, TMP_FontAsset font) {
			if (table == null || font == null || table.Contains(font))
				return;

			table.Add(font);
		}

		private static void Add(TMP_FontAsset target, TMP_FontAsset font) {
			if (target == null || font == null || target == font)
				return;

			target.fallbackFontAssetTable ??= new List<TMP_FontAsset>();

			Add(target.fallbackFontAssetTable, font);
		}

		private static TMP_FontAsset Load(string path) {
			try {
				return PageManager.GetCoreAPI()?.AssetAPI.GetAsset<TMP_FontAsset>(path);
			} catch {
				return null;
			}
		}
	}
}
