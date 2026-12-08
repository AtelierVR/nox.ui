using System.Collections.Generic;
using UnityEngine;

namespace Nox.UI.Keyboards {
	[CreateAssetMenu(menuName = "Nox/UI/Keyboard Layout", fileName = "KeyboardLayout")]
	public sealed class KeyboardLayout : ScriptableObject {
		public string Id = "custom";
		public string Title = "Custom";

		public bool Numeric;

		public float KeyHeight = 56f;
		public float Spacing = 6f;

		public List<KeyboardPage> Pages = new();

		public List<KeyboardRow> Rows
			=> Pages.Count > 0 ? Pages[0].Rows : null;

		public int RowCount {
			get {
				var rows = 0;

				foreach (var page in Pages) {
					if (page?.Rows != null)
						rows = Mathf.Max(rows, page.Rows.Count);
				}

				return rows;
			}
		}

		public float Width {
			get {
				var width = 0f;

				foreach (var page in Pages) {
					if (page?.Rows == null)
						continue;

					foreach (var row in page.Rows)
						width = Mathf.Max(width, row?.Units ?? 0f);
				}

				return width;
			}
		}

		public List<KeyboardPage> PagesFor(KeyboardInputMode mode) {
			var pages = new List<KeyboardPage>(Pages.Count);

			foreach (var page in Pages) {
				if (page != null && page.Supports(mode))
					pages.Add(page);
			}

			if (pages.Count == 0 && Pages.Count > 0)
				pages.Add(Pages[0]);

			return pages;
		}

		public KeyboardPage PageFor(KeyboardInputMode mode, int index) {
			var pages = PagesFor(mode);

			if (pages.Count == 0)
				return null;

			var wrapped = index % pages.Count;

			return pages[wrapped < 0 ? wrapped + pages.Count : wrapped];
		}

		public KeyboardPage NextPage(KeyboardInputMode mode, int index) {
			var pages = PagesFor(mode);

			return pages.Count <= 1
				? PageFor(mode, index)
				: pages[(index + 1) % pages.Count];
		}

		public KeyboardPage AddPage(string id, string title, params KeyboardRow[] rows) {
			var page = new KeyboardPage(id, title, rows);
			Pages ??= new List<KeyboardPage>();
			Pages.Add(page);

			return page;
		}

		public static KeyboardLayout Create(string id, string title, params KeyboardRow[] rows)
			=> CreateInstance<KeyboardLayout>().With(id, title, rows);

		public KeyboardLayout With(string id, string title, params KeyboardRow[] rows) {
			Id    = id;
			Title = title;

			if (rows != null && rows.Length > 0)
				Pages = new List<KeyboardPage> { new("main", title, rows) };

			return this;
		}

		public KeyboardLayout WithMetrics(float keyHeight, float spacing) {
			KeyHeight = keyHeight;
			Spacing   = spacing;

			return this;
		}

		public KeyboardLayout AsNumeric() {
			Numeric = true;

			return this;
		}
	}
}
