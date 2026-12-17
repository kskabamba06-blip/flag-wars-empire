using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The language of the game. All words in the code are English; right before something is drawn, Lang finds it in
    /// Resources/Lang/(code).txt. A line there is: English = translation. {0} and {1} stand for a name, {0#} for a number.
    /// A translation with | has two forms: the first for 3 to 10, the second for every other number.
    /// </summary>
    public static class Lang
    {
        public static readonly string[] Codes = { "en", "ar" };
        public static readonly string[] Names = { "English", "العربية" };

        /// <summary>Goes up when the language changes, so that things drawn once can be drawn again.</summary>
        public static int Version { get; private set; }
        public static string Code { get; private set; } = "en";
        public static bool RightToLeft => Code == "ar";

        private class Template
        {
            public string[] Parts; // the English words around the places
            public int[] Numbers;  // which place comes after each part
            public bool[] Digits;  // only a number fits there
            public string Text;
            public int Letters;
        }

        private static readonly Dictionary<string, string> words = new Dictionary<string, string>();
        private static readonly List<Template> templates = new List<Template>();
        private static readonly Dictionary<string, string> found = new Dictionary<string, string>();
        private static Font bold, normal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            bold = normal = null;
            string code = PlayerPrefs.GetString("Language", "");
            if (code == "") code = Application.systemLanguage == SystemLanguage.Arabic ? "ar" : "en";
            Read(Array.IndexOf(Codes, code) >= 0 ? code : "en");
        }

        public static void Use(string code)
        {
            PlayerPrefs.SetString("Language", code);
            PlayerPrefs.Save();
            Read(code);
        }

        private static void Read(string code)
        {
            Code = code;
            Version++;
            words.Clear();
            templates.Clear();
            found.Clear();
            shaped.Clear();
            var file = code == "en" ? null : Resources.Load<TextAsset>("Lang/" + code);
            if (file == null) return;
            foreach (string raw in file.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int at = line.IndexOf(" = ", StringComparison.Ordinal);
                if (at <= 0 || line[0] == '#') continue;
                string english = line.Substring(0, at), other = line.Substring(at + 3);
                if (english.Contains("{0")) templates.Add(MakeTemplate(english, other));
                else words[english] = other;
            }
            templates.Sort((a, b) => b.Letters.CompareTo(a.Letters)); // the most exact one first
        }

        private static Template MakeTemplate(string english, string other)
        {
            var parts = new List<string>();
            var numbers = new List<int>();
            var digits = new List<bool>();
            int from = 0;
            for (int open; (open = english.IndexOf('{', from)) >= 0;)
            {
                int close = english.IndexOf('}', open);
                parts.Add(english.Substring(from, open - from));
                numbers.Add(english[open + 1] - '0');
                digits.Add(english[close - 1] == '#');
                from = close + 1;
            }
            parts.Add(english.Substring(from));
            int letters = 0;
            foreach (string p in parts) letters += p.Length;
            return new Template { Parts = parts.ToArray(), Numbers = numbers.ToArray(), Digits = digits.ToArray(), Text = other, Letters = letters };
        }

        /// <summary>These words in the player's language, or the same words when there is no translation.</summary>
        public static string T(string english)
        {
            if (Code == "en" || string.IsNullOrEmpty(english)) return english;
            if (found.TryGetValue(english, out string known)) return known;
            if (found.Count > 4000) found.Clear(); // numbers change all the time
            return found[english] = Find(english, 0) ?? english;
        }

        private static string Find(string text, int deep)
        {
            if (words.TryGetValue(text, out string exact)) return exact;
            if (!HasLetters(text)) return text;
            if (deep > 6) return null;
            if (text.StartsWith("the ", StringComparison.Ordinal) && words.TryGetValue(text.Substring(4), out exact)) return exact;

            foreach (var t in templates)
            {
                string made = Fill(t, text, deep);
                if (made != null) return made;
            }

            // A longer text: every sentence or part by itself.
            foreach (string between in new[] { "\n", "   ", ". ", "! ", "? ", "; ", ", " })
            {
                int at = text.IndexOf(between, StringComparison.Ordinal);
                while (between == ". " && at > 0 && ShortWord(text, at)) at = text.IndexOf(between, at + 2, StringComparison.Ordinal);
                if (at <= 0 || at + between.Length >= text.Length) continue;
                bool sentence = between[0] == '.' || between[0] == '!' || between[0] == '?';
                int cut = sentence ? at + 1 : at;
                string first = Find(text.Substring(0, cut), deep + 1);
                if (first == null) continue;
                string rest = text.Substring(at + between.Length).TrimStart();
                string comma = RightToLeft && between == ", " ? "، " : between == "   " ? "     " : between;
                return first + (sentence ? " " : comma) + (Find(rest, deep + 1) ?? rest);
            }
            return null;
        }

        // The dot in "Solomon Is. wants" or "Dem. Rep. Congo" doesn't end a sentence.
        private static bool ShortWord(string text, int dot)
        {
            foreach (string word in new[] { " Is", "Rep", "Dem" })
                if (dot >= word.Length && string.CompareOrdinal(text, dot - word.Length, word, 0, word.Length) == 0) return true;
            return false;
        }

        private static string Fill(Template t, string text, int deep)
        {
            string head = t.Parts[0], tail = t.Parts[t.Parts.Length - 1];
            if (text.Length < t.Letters + t.Numbers.Length || !text.StartsWith(head, StringComparison.Ordinal) || !text.EndsWith(tail, StringComparison.Ordinal)) return null;
            var names = new string[4];
            int from = head.Length;
            for (int i = 0; i < t.Numbers.Length; i++)
            {
                bool last = i == t.Numbers.Length - 1;
                int to = last ? text.Length - tail.Length : text.IndexOf(t.Parts[i + 1], from, StringComparison.Ordinal);
                if (to <= from) return null;
                if (!last && !t.Digits[i]) // "Bosnia and Herz. and Montenegro": a name may have the next words in it
                    for (int more = to; more > 0; more = text.IndexOf(t.Parts[i + 1], more + 1, StringComparison.Ordinal))
                        if (words.ContainsKey(text.Substring(from, more - from))) { to = more; break; }
                string name = text.Substring(from, to - from);
                if (t.Digits[i] ? !IsNumber(name) : !IsName(name)) return null;
                names[t.Numbers[i]] = name;
                from = to + t.Parts[i + 1].Length;
            }
            string made = t.Text;
            int bar = made.IndexOf('|');
            if (bar >= 0)
            {
                bool few = int.TryParse(names[0], out int n) && n % 100 >= 3 && n % 100 <= 10;
                made = few ? made.Substring(0, bar) : made.Substring(bar + 1);
            }
            for (int i = 0; i < names.Length; i++)
                if (names[i] != null) made = made.Replace("{" + i + "}", Find(names[i], deep + 1) ?? names[i]);
            return made;
        }

        private static bool IsNumber(string s) => s.Length <= 24 && (char.IsDigit(s[0]) || (s.Length > 1 && "$+-".IndexOf(s[0]) >= 0)) && s.IndexOf(", ", StringComparison.Ordinal) < 0;

        // A name may have a dot in it, like "N. Cyprus", but never two sentences.
        private static bool IsName(string s)
        {
            if (s.Length > 70 || s.IndexOf("   ", StringComparison.Ordinal) >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf("! ", StringComparison.Ordinal) >= 0 || s.IndexOf("? ", StringComparison.Ordinal) >= 0) return false;
            int dot = s.IndexOf(". ", StringComparison.Ordinal);
            return dot < 0 || dot <= 3 || words.ContainsKey(s);
        }

        private static bool HasLetters(string s)
        {
            foreach (char c in s)
                if (char.IsLetter(c)) return true;
            return false;
        }

        // ---------- Arabic letters ----------

        private static readonly Dictionary<string, string> shaped = new Dictionary<string, string>();

        // For every letter from U+0621: its first form in the list of joined forms, and how many forms it has.
        private static readonly int[] Forms =
        {
            0xFE80, 1, 0xFE81, 2, 0xFE83, 2, 0xFE85, 2, 0xFE87, 2, 0xFE89, 4, 0xFE8D, 2, 0xFE8F, 4, 0xFE93, 2, 0xFE95, 4, 0xFE99, 4, 0xFE9D, 4, 0xFEA1, 4,
            0xFEA5, 4, 0xFEA9, 2, 0xFEAB, 2, 0xFEAD, 2, 0xFEAF, 2, 0xFEB1, 4, 0xFEB5, 4, 0xFEB9, 4, 0xFEBD, 4, 0xFEC1, 4, 0xFEC5, 4, 0xFEC9, 4, 0xFECD, 4,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x0640, 5, 0xFED1, 4, 0xFED5, 4, 0xFED9, 4, 0xFEDD, 4, 0xFEE1, 4, 0xFEE5, 4, 0xFEE9, 4, 0xFEED, 2, 0xFEEF, 2, 0xFEF1, 4,
        };

        public static bool IsArabic(string s)
        {
            if (s == null) return false;
            foreach (char c in s)
                if (c >= 0x0600 && c <= 0x06FF) return true;
            return false;
        }

        private static int FormsOf(char c) => c >= 0x0621 && c <= 0x064A ? Forms[(c - 0x0621) * 2 + 1] : 0;
        private static bool IsMark(char c) => c >= 0x064B && c <= 0x0652;

        /// <summary>One line of Arabic the way it has to be drawn: letters joined, and from right to left.</summary>
        public static string Shape(string line)
        {
            if (!IsArabic(line)) return line;
            if (shaped.TryGetValue(line, out string known)) return known;
            if (shaped.Count > 4000) shaped.Clear();
            return shaped[line] = Turn(Join(line));
        }

        private static string Join(string s)
        {
            var clean = new StringBuilder();
            foreach (char c in s)
                if (!IsMark(c)) clean.Append(c);
            var made = new StringBuilder();
            bool before = false; // the letter before this one reaches out to it
            for (int i = 0; i < clean.Length; i++)
            {
                char c = clean[i];
                int forms = FormsOf(c);
                if (forms == 0) { made.Append(c); before = false; continue; }
                if (c == 'ل' && i + 1 < clean.Length)
                {
                    int la = "آأإا".IndexOf(clean[i + 1]);
                    if (la >= 0)
                    {
                        made.Append((char)(0xFEF5 + la * 2 + (before ? 1 : 0)));
                        before = false;
                        i++;
                        continue;
                    }
                }
                bool after = forms >= 4 && i + 1 < clean.Length && FormsOf(clean[i + 1]) >= 2;
                bool left = before && forms >= 2;
                if (forms == 5) made.Append(c);
                else if (!left && !after) made.Append(c); // alone: fonts have this one under the letter itself
                else made.Append((char)(Forms[(c - 0x0621) * 2] + (left ? after ? 3 : 1 : 2)));
                before = after || (forms == 5 && i + 1 < clean.Length);
            }
            return made.ToString();
        }

        // Turns the line around, but numbers and English words keep their own direction.
        private static string Turn(string s)
        {
            var parts = new List<string>();
            for (int i = 0; i < s.Length;)
            {
                int start = i;
                if (StartsLeft(s, i))
                {
                    int end = i + 1;
                    for (int k = i + 1; k < s.Length; k++)
                    {
                        if (IsLeft(s[k])) end = k + 1;
                        else if (s[k] == '%' && k == end) end = k + 1;
                        else if (IsRight(s[k])) break;
                    }
                    parts.Add(s.Substring(start, end - start));
                    i = end;
                    continue;
                }
                parts.Add(Mirror(s[i]).ToString());
                i++;
            }
            parts.Reverse();
            return string.Concat(parts);
        }

        private static bool IsRight(char c) => (c >= 0x0600 && c <= 0x06FF) || (c >= 0xFB50 && c <= 0xFEFC);
        private static bool IsLeft(char c) => char.IsDigit(c) || (char.IsLetter(c) && !IsRight(c));
        private static bool StartsLeft(string s, int i)
        {
            for (; i < s.Length && "+-$".IndexOf(s[i]) >= 0; i++) { }
            return i < s.Length && IsLeft(s[i]);
        }

        private static char Mirror(char c) => c == '(' ? ')' : c == ')' ? '(' : c == '<' ? '>' : c == '>' ? '<' : c == '«' ? '»' : c == '»' ? '«' : c;

        /// <summary>The font with Arabic letters (Cairo, free under the SIL Open Font License).</summary>
        public static Font ArabicFont(bool thick)
        {
            if (bold == null) bold = Resources.Load<Font>("Fonts/Cairo-Bold");
            if (normal == null) normal = Resources.Load<Font>("Fonts/Cairo-SemiBold");
            return thick ? bold : normal;
        }
    }
}
