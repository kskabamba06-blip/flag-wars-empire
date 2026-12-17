using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>The six ways to fight, and the land each of them is good or bad on.</summary>
    public static class Ways
    {
        public const int Lands = 7;
        public const int Flat = 0, Mountains = 1, Forest = 2, Desert = 3, City = 4, Snow = 5, Coast = 6;

        public static readonly string[] Names = { "Balanced", "Fast attack", "Strong defence", "Guerrilla", "Naval attack", "Air attack" };
        public static readonly string[] Tips =
        {
            "A bit of everything.", "Pushes hard, but is weak when attacked.", "Hard to beat, but slow to take land.",
            "Loses few troops and is hard to pin down.", "Sends many ships to land behind the enemy.", "Fires many more missiles.",
        };
        public static readonly string[] LandTips =
        {
            "It works the same on every kind of land.",
            "Strong on flat land and in deserts. Weak in mountains, forests, cities and snow.",
            "Strong in cities, mountains and snow. Weak in deserts.",
            "Strong in mountains and forests. Weak on flat land and in deserts.",
            "Strong near the sea. Weak far away from it.",
            "Strong over deserts and flat land. Weak over forests and in snow.",
        };
        private static readonly string[] LandNames = { "flat land", "mountains", "forest", "desert", "cities", "snow", "coast" };

        // How much better (+) or worse (-) a way of fighting is on each land: flat, mountains, forest, desert, city, snow, coast.
        private static readonly float[][] Fits =
        {
            new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f },
            new[] { 0.3f, -0.7f, -0.45f, 0.4f, -0.35f, -0.3f, 0f },
            new[] { 0f, 0.35f, 0.1f, -0.2f, 0.55f, 0.3f, 0f },
            new[] { -0.45f, 0.9f, 0.7f, -0.4f, 0.15f, 0.1f, 0f },
            new[] { -0.2f, -0.4f, -0.3f, -0.2f, 0f, -0.1f, 0.7f },
            new[] { 0.15f, -0.1f, -0.6f, 0.5f, 0.1f, -0.4f, 0.1f },
        };

        /// <summary>How well this way of fighting works on this mix of land: about -0.7 (terrible) to 0.9 (perfect).</summary>
        public static float Fit(WarStrategy way, float[] land)
        {
            float sum = 0f, all = 0f;
            var fits = Fits[(int)way];
            for (int i = 0; i < Lands; i++) { sum += fits[i] * land[i]; all += land[i]; }
            return sum / Mathf.Max(1f, all);
        }

        /// <summary>The way that works best here. There are no air attacks before there were planes.</summary>
        public static WarStrategy Best(float[] land, bool planes, bool losing = false)
        {
            var best = WarStrategy.Balanced;
            float most = float.MinValue;
            for (int i = 0; i < Fits.Length; i++)
            {
                var way = (WarStrategy)i;
                if (way == WarStrategy.AirAttack && !planes) continue;
                float good = Fit(way, land);
                if (way == WarStrategy.StrongDefence) good += losing ? 0.25f : -0.1f; // it hardly takes land
                if (way == WarStrategy.NavalAttack) good -= 0.1f;
                if (good > most) { most = good; best = way; }
            }
            return best;
        }

        /// <summary>What lies here, without cities and the sea. The rest is flat land.</summary>
        public static void At(Vector2 at, float season, float[] into)
        {
            into[Mountains] = Ground.Mountain(at);
            into[Forest] = Ground.Forest(at);
            float low = 1f - into[Mountains]; // high up, the mountains matter more than sand or snow
            into[Desert] = Ground.Desert(at) * low;
            into[Snow] = season < 0f ? 0f : Ground.Snow(at, season) * low;
            into[City] = into[Coast] = 0f;
            FillFlat(into);
        }

        internal static void FillFlat(float[] land)
        {
            float most = 0f;
            for (int i = 1; i < Coast; i++) most = Mathf.Max(most, land[i]);
            land[Flat] = 1f - Mathf.Min(1f, most);
        }

        /// <summary>The land in words, the biggest part first: "55% mountains, 30% forest".</summary>
        public static string Describe(float[] land)
        {
            float all = 0f;
            var order = new List<int>();
            for (int i = 0; i < Lands; i++) { all += land[i]; order.Add(i); }
            order.Sort((a, b) => land[b].CompareTo(land[a]));
            var parts = new List<string>();
            foreach (int i in order)
            {
                int part = Mathf.RoundToInt(100f * land[i] / Mathf.Max(0.01f, all));
                if (part >= 5 && parts.Count < 4) parts.Add(part + "% " + LandNames[i]);
            }
            return string.Join(", ", parts);
        }
    }
}
