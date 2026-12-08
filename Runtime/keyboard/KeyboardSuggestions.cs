using System;
using System.Collections.Generic;

namespace Nox.UI.Keyboards {
	public static class KeyboardSuggestions {
		private const int LEARNED_LIMIT = 200;

		private static readonly Dictionary<string, string[]> Dictionaries = new(StringComparer.OrdinalIgnoreCase) {
			["en"] = new[] {
				"the", "and", "you", "that", "was", "for", "are", "with", "his", "they", "this", "have", "from",
				"one", "had", "word", "but", "not", "what", "all", "were", "when", "your", "can", "said", "there",
				"each", "which", "she", "how", "their", "will", "other", "about", "out", "many", "then", "them",
				"these", "some", "her", "would", "make", "like", "him", "into", "time", "has", "look", "hello",
				"thanks", "please", "sorry", "world", "name", "where", "yes", "no", "maybe"
			},
			["fr"] = new[] {
				"le", "la", "les", "de", "des", "du", "un", "une", "et", "est", "que", "qui", "dans", "pour",
				"pas", "sur", "avec", "plus", "par", "son", "ses", "mais", "comme", "tout", "faire", "bien",
				"merci", "bonjour", "salut", "oui", "non", "peut", "être", "avoir", "cette", "aussi", "nous",
				"vous", "ils", "elles", "mon", "ton", "votre", "notre", "message", "aujourd", "demain", "comment",
				"pourquoi", "quand", "où", "très", "encore", "déjà", "salutations", "au", "revoir", "bonsoir"
			}
		};

		private static readonly List<string> Learned = new();

		public static IReadOnlyList<string> Suggest(string text, KeyboardLayout layout, int count = 3) {
			var results = new List<string>(count);

			if (count <= 0)
				return results;

			var prefix = CurrentWord(text);

			if (string.IsNullOrEmpty(prefix))
				return results;

			var key = layout != null && !string.IsNullOrEmpty(layout.Id) && layout.Id.StartsWith("fr", StringComparison.OrdinalIgnoreCase)
				? "fr"
				: "en";

			Collect(Learned, prefix, results, count);
			Collect(Dictionaries[key], prefix, results, count);

			return results;
		}

		public static string CurrentWord(string text) {
			if (string.IsNullOrEmpty(text))
				return string.Empty;

			var end = text.Length;

			while (end > 0 && char.IsWhiteSpace(text[end - 1]))
				end--;

			var start = end;

			while (start > 0 && !char.IsWhiteSpace(text[start - 1]))
				start--;

			return text.Substring(start, end - start);
		}

		public static void Learn(string text) {
			if (string.IsNullOrEmpty(text))
				return;

			foreach (var word in text.Split(new[] { ' ', '\n', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries)) {
				if (word.Length < 2 || Learned.Contains(word))
					continue;

				Learned.Insert(0, word);

				if (Learned.Count > LEARNED_LIMIT)
					Learned.RemoveAt(Learned.Count - 1);
			}
		}

		private static void Collect(IEnumerable<string> words, string prefix, List<string> results, int count) {
			foreach (var word in words) {
				if (results.Count >= count)
					return;

				if (word.Length <= prefix.Length)
					continue;

				if (!word.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
					continue;

				if (Contains(results, word))
					continue;

				results.Add(word);
			}
		}

		private static bool Contains(List<string> values, string value) {
			foreach (var existing in values) {
				if (string.Equals(existing, value, StringComparison.OrdinalIgnoreCase))
					return true;
			}

			return false;
		}
	}
}
