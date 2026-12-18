using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Wars
{
    /// <summary>One country in a historic year.</summary>
    public class Power
    {
        public string Id, Name, Flag, Land;
        public double People; // millions (0 = work it out from the land)
        public double Money;  // billions a year (0 = work it out from the people)
        public double Army;   // thousands (0 = work it out)
        public int Strength;  // 1 to 100 (0 = work it out)
    }

    /// <summary>
    /// A year from history: who owned which land, who was friends with whom, and which wars were on.
    /// The borders follow today's provinces, so they are close to the real old borders but not exact.
    /// </summary>
    public class Era
    {
        /// <summary>Years before Christ are below zero: -334 is 334 BC.</summary>
        public int Year;
        public int Month = 1;
        /// <summary>Before guns: the armies fight with swords, bows and catapults.</summary>
        public bool Old;
        public string Title, About;
        /// <summary>The world of today: the map already knows its borders, people and money.</summary>
        public bool IsToday => Year == Cities.Today;
        /// <summary>The world's people then, as a part of today's.</summary>
        public double PeopleShare;
        /// <summary>Millions of money a year for each million people, where nothing better is known.</summary>
        public double MoneyPerMillion;
        /// <summary>How far guns and missiles reach, in degrees.</summary>
        public float Range;
        /// <summary>Later countries take land from earlier ones.</summary>
        public readonly List<Power> Powers = new List<Power>();
        /// <summary>"GBR FRA RUS": all friends of each other.</summary>
        public string[] Friends = { };
        /// <summary>When wars break out, in months after the start. 0 = already on.</summary>
        public (int month, string from, string to)[] Wars = { };
        public Dictionary<string, string> OldNames = new Dictionary<string, string>();
        /// <summary>The flags of countries that are not in Powers.</summary>
        public Dictionary<string, string> Flags = new Dictionary<string, string>();

        /// <summary>A year as people write it, for example "334 BC".</summary>
        public string YearText(int later = 0)
        {
            int year = Year + later;
            if (Year < 0 && year >= 0) year++; // there was no year zero
            return year < 0 ? -year + " BC" : year.ToString();
        }

        public Power Find(string id) => Powers.Find(p => p.Id == id && p.Name != null);

        internal Era Add(string id, string name, string flag, double people, double money, double army, int strength, string land)
        {
            Powers.Add(new Power { Id = id, Name = name, Flag = flag ?? (Old ? "" : null), People = people, Money = money, Army = army, Strength = strength, Land = land });
            return this;
        }

        /// <summary>Changes a country that is already in the list: for a year made from another year. Null and -1 keep what was there.</summary>
        internal Era Change(string id, string name = null, string flag = null, double people = -1, double money = -1, double army = -1, int strength = -1, string land = null)
        {
            var p = Find(id);
            if (p == null) { Debug.LogWarning($"[Wars] {Year}: no country {id} to change."); return this; }
            if (name != null) p.Name = name;
            if (flag != null) p.Flag = flag;
            if (people >= 0) p.People = people;
            if (money >= 0) p.Money = money;
            if (army >= 0) p.Army = army;
            if (strength >= 0) p.Strength = strength;
            if (land != null) p.Land = land;
            return this;
        }

        /// <summary>Takes a country out of the list, with its extra land. Its land goes to the ones before it.</summary>
        internal Era Drop(string id)
        {
            Powers.RemoveAll(p => p.Id == id);
            return this;
        }

        /// <summary>More land for a country that is already in the list, taken from the ones after it.</summary>
        internal Era More(string id, string land)
        {
            Powers.Add(new Power { Id = id, Land = land });
            return this;
        }

        /// <summary>
        /// Land is written as: FRA (all of today's France), FRA@x1,y1,x2,y2 (the provinces with their middle in that box),
        /// FRA=Moselle+Bas-Rhin (provinces by name, _ for a space) or $GROUP (a list in History.Groups).
        /// </summary>
        public List<MapRegion> LandOf(Power p, List<MapRegion> all)
        {
            var found = new List<MapRegion>();
            foreach (string word in Words(p.Land))
            {
                string country = word;
                string[] names = null;
                Rect box = default;
                int at = word.IndexOf('@'), equals = word.IndexOf('=');
                if (at > 0)
                {
                    country = word.Substring(0, at);
                    var n = Array.ConvertAll(word.Substring(at + 1).Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
                    box = Rect.MinMaxRect(n[0], n[1], n[2], n[3]);
                }
                else if (equals > 0)
                {
                    country = word.Substring(0, equals);
                    names = word.Substring(equals + 1).Replace('_', ' ').Split('+');
                }
                int before = found.Count;
                foreach (var r in all)
                {
                    if (r.OriginalOwner.Id != country) continue;
                    if (at > 0 && !box.Contains(r.Center)) continue;
                    if (names != null && Array.IndexOf(names, r.OriginalName) < 0) continue;
                    found.Add(r);
                }
                if (found.Count == before) Debug.LogWarning($"[Wars] {Year}: no land found for \"{word}\" ({p.Id}).");
            }
            return found;
        }

        private static IEnumerable<string> Words(string land)
        {
            foreach (string word in land.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word[0] != '$') { yield return word; continue; }
                foreach (string inside in Words(History.Groups[word])) yield return inside;
            }
        }
    }
}
