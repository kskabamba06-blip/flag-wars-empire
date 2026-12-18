using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Draws the village of "From Zero" from close by: houses, farms, trees, and people who walk to their work.</summary>
    public class VillageView
    {
        private const float Horizon = 0.3f;
        public static readonly string[] PlacePictures = { "tent", "farm", "well", "workshop", "lab", "clinic", "market", "barracks", "watchtower", "armoury", "range", "factory", "airfield", "port", "missiles" };
        // Where everything stands: x goes from left to right, y from the horizon (0) to the bottom (1).
        private static readonly Vector2[] Spots = { default, new Vector2(0.27f, 0.62f), new Vector2(0.5f, 0.52f), new Vector2(0.71f, 0.3f), new Vector2(0.8f, 0.52f), new Vector2(0.6f, 0.24f), new Vector2(0.66f, 0.66f), new Vector2(0.21f, 0.28f),
            // the army: the wall at the back, the rest around the edges
            new Vector2(0.955f, 0.03f), new Vector2(0.07f, 0.38f), new Vector2(0.12f, 0.85f), new Vector2(0.93f, 0.64f), new Vector2(0.925f, 0.86f), new Vector2(0.93f, 0.18f), new Vector2(0.9f, 0.4f) };
        private static readonly Vector2 WonderSpot = new Vector2(0.4f, 0.1f), FireSpot = new Vector2(0.46f, 0.72f), PoleSpot = new Vector2(0.54f, 0.34f), PalaceSpot = new Vector2(0.6f, 0.07f), StadiumSpot = new Vector2(0.27f, 0.07f);
        private static readonly Color[] Skins = { new Color(0.95f, 0.8f, 0.67f), new Color(0.8f, 0.6f, 0.43f), new Color(0.55f, 0.37f, 0.25f), new Color(0.88f, 0.71f, 0.53f) };
        private static readonly Color[] Clothes = { new Color(0.45f, 0.65f, 0.25f), new Color(0.25f, 0.55f, 0.85f), new Color(0.6f, 0.42f, 0.25f), new Color(0.45f, 0.45f, 0.5f), new Color(0.95f, 0.6f, 0.15f), new Color(0.93f, 0.93f, 0.97f), new Color(0.35f, 0.4f, 0.25f), new Color(0.7f, 0.5f, 0.7f) };
        public static readonly Color[] TankColors = { new Color(0.45f, 0.5f, 0.32f), new Color(0.82f, 0.7f, 0.46f), new Color(0.88f, 0.9f, 0.93f), new Color(0.35f, 0.42f, 0.52f), new Color(0.72f, 0.22f, 0.2f) };

        private struct Thing { public string Picture, Name; public Vector2 At; public float Size; public Color Tint; public int Place; public bool Flip; }

        private readonly Homeland home;
        private readonly List<Vector2> houses = new List<Vector2>(), plants = new List<Vector2>();
        private readonly List<Thing> things = new List<Thing>();
        private readonly List<(Rect r, int place)> clickable = new List<(Rect, int)>();
        private Texture2D ground;
        private int groundGreen = -1;

        public VillageView(Homeland home)
        {
            this.home = home;
            var random = new System.Random(FreeLand.All.IndexOf(home.Land) + 5);
            bool Free(Vector2 p, float far)
            {
                foreach (var s in Spots) if (s != default && Away(p, s) < far + 0.035f) return false;
                foreach (var s in houses) if (Away(p, s) < far) return false;
                return Away(p, WonderSpot) > 0.09f && Away(p, FireSpot) > 0.06f && Away(p, PoleSpot) > 0.05f && Away(p, PalaceSpot) > 0.1f && Away(p, StadiumSpot) > 0.12f && p.y > 0.05f;
            }
            for (int tries = 0; tries < 6000 && houses.Count < 40; tries++)
            {
                float reach = 0.1f + houses.Count * 0.014f; // the village grows from the middle
                var p = new Vector2(0.48f + ((float)random.NextDouble() - 0.5f) * 2f * reach, 0.42f + ((float)random.NextDouble() - 0.5f) * 2f * Mathf.Min(0.36f, reach * 1.2f));
                if (Free(p, 0.062f)) houses.Add(p);
            }
            for (int tries = 0; tries < 2000 && plants.Count < 46; tries++)
            {
                var p = new Vector2(0.02f + 0.96f * (float)random.NextDouble(), 0.02f + 0.96f * (float)random.NextDouble());
                if (Free(p, 0.05f)) plants.Add(p);
            }
        }

        private static float Away(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, (a.y - b.y) * 0.6f).magnitude;

        /// <summary>From 0 (day) to 1 (night).</summary>
        private static float Dark(float time) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Cos(time / 70f * Mathf.PI * 2f) * -1.6f - 0.5f));

        private Vector2 On(Rect r, Vector2 p) => new Vector2(r.x + p.x * r.width, r.y + r.height * (Horizon + (1f - Horizon) * p.y));
        private static float Near(float y) => 0.55f + 0.65f * y;

        public void Draw(Rect r, float time, bool names)
        {
            var s = home.S;
            if (Event.current.type != EventType.Repaint) return;
            if (ground == null || groundGreen != s.Green)
            {
                if (ground != null) Object.Destroy(ground);
                groundGreen = s.Green;
                ground = VillageArt.Ground(home.Land, s.Green / 10f * 0.85f, Horizon);
            }
            GUI.DrawTexture(r, ground, ScaleMode.StretchToFill);
            float dark = Dark(time), unit = r.height * 0.1f;

            // The sun and the clouds
            float day = Mathf.Repeat(time / 70f + 0.25f, 1f) * 2f; // 0 to 1: across the sky
            if (day < 1f)
            {
                var sun = new Vector2(r.x + r.width * (0.1f + 0.8f * day), r.y + r.height * (0.26f - 0.2f * Mathf.Sin(day * Mathf.PI)));
                Ui.Icon(new Rect(sun.x - 90f, sun.y - 90f, 180f, 180f), "glow", Ui.Exact(new Color(1f, 0.93f, 0.6f, 0.7f)));
                Ui.Icon(new Rect(sun.x - 24f, sun.y - 24f, 48f, 48f), "dot", Ui.Exact(new Color(1f, 0.96f, 0.75f)));
            }
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Repeat(i * 0.23f + time * 0.0022f * (1f + i % 3 * 0.4f), 1.2f) - 0.1f, size = unit * (1.6f + i % 3 * 0.5f);
                Picture("cloud", new Vector2(r.x + x * r.width, r.y + r.height * (0.14f + 0.035f * (i % 3))), size, Color.white, false);
            }

            Roads(r, unit, time);
            Gather(time);
            things.Sort((a, b) => a.At.y.CompareTo(b.At.y));
            clickable.Clear();
            foreach (var t in things)
            {
                Vector2 at = On(r, t.At);
                float size = unit * t.Size * Near(t.At.y);
                Picture(t.Picture, at, size, t.Tint, t.Flip);
                if (t.Place >= 0) clickable.Add((new Rect(at.x - size * 0.9f, at.y - size * 1.6f, size * 1.8f, size * 1.7f), t.Place));
            }

            if (dark > 0.02f)
            {
                Ui.Fill(r, Ui.Exact(new Color(0.03f, 0.05f, 0.2f, 0.5f * dark)));
                if (home.Knows("Lamp"))
                    foreach (var t in things)
                        if (t.Place == 0 || t.Place > 1 && t.Place < Homeland.Places || t.Picture == "palace" || t.Picture == "stadium")
                        {
                            Vector2 at = On(r, t.At);
                            float size = unit * t.Size * Near(t.At.y) * 2.4f;
                            Ui.Icon(new Rect(at.x - size / 2f, at.y - size * 0.75f, size, size), "glow", Ui.Exact(new Color(1f, 0.85f, 0.4f, 0.6f * dark)));
                        }
            }
            Vector2 fire = On(r, FireSpot);
            float glow = unit * (3.2f + 0.3f * Mathf.Sin(time * 9f));
            if (dark > 0.1f) Ui.Icon(new Rect(fire.x - glow / 2f, fire.y - glow * 0.6f, glow, glow), "glow", Ui.Exact(new Color(1f, 0.6f, 0.2f, 0.75f * dark)));

            Vector2 pole = On(r, PoleSpot);
            float high = unit * 2f * Near(PoleSpot.y);
            var flag = FlagLibrary.Get(Flag);
            if (flag != null)
            {
                float w = high * 0.62f, h = high * 0.39f;
                for (int i = 0; i < 12; i++) // it waves
                    GUI.DrawTextureWithTexCoords(new Rect(pole.x + 2f + w * i / 12f, pole.y - high * 0.94f + Mathf.Sin(time * 4f + i * 0.5f) * 2.2f * i / 12f, w / 12f + 0.6f, h), flag, new Rect(i / 12f, 0f, 1f / 12f, 1f));
            }
            if (s.Fitnah.On)
                for (int i = 0; i < 6; i++)
                {
                    float up = Mathf.Repeat(time * 0.12f + i / 6f, 1f), size = unit * (1f + up * 2.4f);
                    Ui.Icon(new Rect(r.x + r.width * (0.82f + 0.03f * Mathf.Sin(i * 2f)) - size / 2f, r.y + r.height * (0.3f - up * 0.22f) - size / 2f, size, size), "glow", Ui.Exact(new Color(0.15f, 0.13f, 0.12f, 0.7f * (1f - up))));
                }

            if (!names) return;
            foreach (var t in things)
            {
                if (t.Name == null) continue;
                Vector2 at = On(r, t.At);
                float size = unit * t.Size * Near(t.At.y);
                bool building = t.Place >= 0 || t.Picture == "palace" || t.Picture == "stadium";
                Ui.MapText(new Rect(at.x - 110f, building ? at.y + 1f : at.y - size * 1.94f - 17f, 220f, 20f), t.Name, building ? 14 : 13, building ? 1f : 0.9f, building ? (Color?)null : new Color(1f, 0.95f, 0.75f));
            }
        }

        /// <summary>The flag on the pole.</summary>
        public string Flag = "";

        private static void Picture(string name, Vector2 ground, float size, Color tint, bool flip)
        {
            var old = GUI.color;
            GUI.color = Ui.Exact(tint);
            var r = new Rect(ground.x - size, ground.y - size * 1.94f, size * 2f, size * 2f);
            if (flip) GUI.DrawTextureWithTexCoords(r, VillageArt.Get(name), new Rect(1f, 0f, -1f, 1f));
            else GUI.DrawTexture(r, VillageArt.Get(name));
            GUI.color = old;
        }

        private void Gather(float time)
        {
            things.Clear();
            var s = home.S;
            void Put(string picture, Vector2 at, float size, int place = -1, string name = null, Color? tint = null, bool flip = false) =>
                things.Add(new Thing { Picture = picture, At = at, Size = size, Place = place, Name = name, Tint = tint ?? Color.white, Flip = flip });

            int level = s.Levels[0], count = Mathf.Clamp(2 + level * 2 + Mathf.Max(0, level - 8) * 2, 3, houses.Count);
            string first = home.Land.Id == "byrd" ? "igloo" : home.Land.Id == "siga" ? "cabin" : "tent";
            string second = home.Land.Id == "tawil" ? "mud" : first;
            for (int i = 0; i < count; i++)
            {
                int age = level - i / 3; // the houses in the middle are the newest ones
                Put(age >= 11 ? "tower" : age >= 8 ? "flats" : age >= 5 ? "brick" : age >= 2 ? second : first, houses[i], age >= 8 ? 0.95f : 0.68f, 0);
            }
            for (int i = 1; i < Homeland.Places; i++)
            {
                if (s.Building == i) { Put("work", Spots[i], 0.9f, i, Homeland.PlaceNames[i]); if (s.Levels[i] > 0 && i != 1) continue; if (i != 1) continue; }
                if (s.Levels[i] == 0 && i != 1 && i != 2) continue;
                bool farm = i == 1;
                string picture = farm && home.Knows("Greenhouse") ? "greenhouse" : PlacePictures[i];
                float big = farm ? 1.15f : i == 2 ? 0.62f : i == (int)Place.Wall ? 0.5f : i == (int)Place.Airfield || i == (int)Place.Port ? 1.25f : 0.85f;
                Put(picture, Spots[i], big + Mathf.Min(0.35f, s.Levels[i] * 0.03f), i, Homeland.PlaceNames[i]);
                if (i == (int)Place.Wall) // a wall along the back, with a tower at each end
                {
                    for (float x = 0.2f; x < 0.92f; x += 0.085f) Put("wall", new Vector2(x, 0.005f), 0.36f);
                    Put("watchtower", new Vector2(0.155f, 0.02f), 0.5f + Mathf.Min(0.35f, s.Levels[i] * 0.03f), i);
                }
                if (farm && s.Levels[1] >= 3) Put("farm", Spots[1] + new Vector2(-0.11f, 0.12f), 1.1f);
                if (farm && s.Levels[1] >= 6) Put("farm", Spots[1] + new Vector2(-0.12f, -0.1f), 1f);
            }
            if (s.Building == 0) Put("work", houses[Mathf.Min(count, houses.Count - 1)], 0.7f, 0);
            if (s.Building == Homeland.WonderPlace) Put("work", WonderSpot + new Vector2(0f, 0.01f), 1.7f, Homeland.WonderPlace);
            if (s.Wonder >= 0 && s.WonderStep > 0) Put("wonder" + s.Wonder + "-" + s.WonderStep, WonderSpot, 2.3f, Homeland.WonderPlace, Homeland.WonderNames[s.Wonder]);
            if (level >= Homeland.TownLevel) Put("palace", PalaceSpot, 1.1f + (level >= Homeland.CityLevel ? 0.3f : 0f), -1, "Palace");
            if (level >= Homeland.StadiumLevel) Put("stadium", StadiumSpot, 1.5f, -1, "Stadium");
            if (level >= Homeland.CityLevel && home.Knows("Truck")) // cars drive between the buildings
                for (int i = 0; i < 6 && ways.Count > 0; i++)
                {
                    var way = ways[i * 3 % ways.Count];
                    float phase = Mathf.Repeat(time * 0.03f * (1f + i * 0.17f) / Mathf.Max(0.1f, Away(way.a, way.b)) + i * 0.31f, 2f);
                    bool back = phase > 1f; // there and back again
                    var at = Vector2.Lerp(way.a, way.b, back ? 2f - phase : phase);
                    Put("car", at + new Vector2(0f, 0.008f), 0.2f, -1, null, CarColors[i % CarColors.Length], (way.b.x - way.a.x) * (back ? -1f : 1f) < 0f);
                }
            if (home.Knows("Drone") && s.Levels[(int)Place.Airfield] > 0) Put("plane", new Vector2(1.3f - Mathf.Repeat(time * 0.08f, 1.6f), -0.06f), 0.35f, -1, null, null, true);
            Put("fire", FireSpot, 0.3f + 0.015f * Mathf.Sin(time * 11f));
            Put("pole", PoleSpot, 1f);
            int tanks = s.Tank.Made ? 3 + Mathf.Min(3, s.Levels[(int)Place.TankFactory] / 2) : 0;
            for (int i = 0; i < tanks; i++) Put("tank", Spots[7] + new Vector2(0.015f + i % 3 * 0.055f - i / 3 * 0.05f, 0.09f + i % 3 * 0.02f + i / 3 * 0.07f), 0.42f + s.Tank.Size * 0.07f, 7, i == 1 ? s.Tank.Name : null, TankColors[Mathf.Clamp(s.Tank.Colour, 0, TankColors.Length - 1)]);
            if (home.Knows("Aircraft")) Put("plane", new Vector2(Mathf.Repeat(time * 0.05f, 1.6f) - 0.3f, -0.12f), 0.6f);

            string plant = home.Land.Id == "byrd" ? "pine" : home.Land.Id == "siga" ? "tree" : "palm", rock = home.Land.Cold ? "ice" : "rock";
            int trees = (home.Land.Id == "siga" ? 24 : home.Land.Id == "byrd" ? 2 : 3) + s.Green * 3;
            for (int i = 0; i < plants.Count; i++)
                if (i < trees) Put(plant, plants[i], 0.6f + 0.25f * Mathf.Repeat(i * 0.37f, 1f));
                else if (i < trees + 9) Put(rock, plants[i], 0.35f + 0.2f * Mathf.Repeat(i * 0.61f, 1f));

            // People go to work and back. The ten leaders have names.
            int people = Mathf.Min(44, 10 + (int)(8f * Mathf.Log10(Mathf.Max(1f, (float)s.People / 10f))));
            if (s.People < 10) people = (int)s.People;
            for (int i = 0; i < people; i++)
            {
                var who = s.Leaders[i % s.Leaders.Count];
                int job = who.Job < 0 ? 7 : who.Job;
                Vector2 from = houses[i % count] + new Vector2(0.012f, 0.02f), to = WorkOf(job, i);
                float way = Mathf.Max(0.05f, Away(from, to)), t = Mathf.Repeat(time * 0.02f / way * (0.8f + 0.07f * (i % 5)) + i * 0.37f, 2.6f);
                float along = t < 1f ? t : t < 1.3f ? 1f : t < 2.3f ? 2.3f - t : 0f; // there, work, back, rest
                bool walks = t < 1f || t >= 1.3f && t < 2.3f;
                Vector2 at = Vector2.Lerp(from, to, along);
                at.y += 0.02f * Mathf.Sin(along * Mathf.PI) * (i % 2 == 0 ? 1f : -1f);
                float size = 0.29f;
                var step = new Vector2(0f, walks ? -0.004f * Mathf.Abs(Mathf.Sin(time * 8f + i)) : 0f);
                bool leader = i < s.Leaders.Count, woman = leader ? Homeland.IsWoman(who.Name) : i % 2 == 1;
                string name = leader ? who.Name : null;
                Put("body", at + step, size, -1, name, Clothes[job]);
                Put("head", at + step + Vector2.up * 0.00001f, size, -1, null, Skins[i * 7 % Skins.Length]);
                Put(woman ? "scarf" : "hair", at + step + Vector2.up * 0.00002f, size, -1, null, woman ? Color.Lerp(Clothes[(i * 3 + 1) % 8], Color.white, 0.2f) : new Color(0.2f, 0.14f, 0.1f));
            }
        }

        private Vector2 WorkOf(int job, int i)
        {
            float a = i * 2.4f;
            var around = new Vector2(Mathf.Cos(a) * 0.045f, Mathf.Sin(a) * 0.05f);
            switch (job)
            {
                case 0: return Spots[1] + around;
                case 1: return Spots[2] + new Vector2(around.x * 0.6f, 0.04f);
                case 2: return plants[(i * 5 + 2) % plants.Count] + new Vector2(0.02f, 0.02f);
                case 3: return new Vector2(0.9f, 0.12f) + around * 0.6f;
                case 4: return (home.S.Building > 0 && home.S.Building < Homeland.Places ? Spots[home.S.Building] : home.S.Building == Homeland.WonderPlace ? WonderSpot : houses[Mathf.Min(houses.Count - 1, 6)]) + new Vector2(around.x * 0.6f, 0.03f);
                case 5: return Spots[4] + new Vector2(around.x * 0.7f, 0.05f);
                case 6:
                    int army = 7 + i % 8; // soldiers also train at the other army buildings
                    if (army == 7 || home.S.Levels[army] == 0 || army == (int)Place.Wall || army == (int)Place.Port) army = 7;
                    return Spots[army] + new Vector2(around.x, 0.06f + around.y * 0.4f);
                default: return FireSpot + around * 0.7f;
            }
        }

        private static readonly Color[] CarColors = { new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.95f, 0.95f), new Color(0.95f, 0.75f, 0.15f), new Color(0.25f, 0.25f, 0.28f) };
        private readonly List<(Vector2 a, Vector2 b)> ways = new List<(Vector2, Vector2)>();

        // Roads from the middle of the town to every building: sand in a town, asphalt in a city.
        private void Roads(Rect r, float unit, float time)
        {
            var s = home.S;
            ways.Clear();
            int level = s.Levels[0];
            if (level < Homeland.TownLevel) return;
            var middle = FireSpot + new Vector2(0.04f, -0.12f);
            void Way(Vector2 to) { if (Away(middle, to) > 0.05f) ways.Add((middle, to + new Vector2(0f, 0.035f))); }
            for (int i = 1; i < Homeland.Places; i++) if ((s.Levels[i] > 0 || i < 3) && i != (int)Place.Wall) Way(Spots[i]);
            Way(PalaceSpot);
            if (level >= Homeland.StadiumLevel) Way(StadiumSpot);
            if (s.WonderStep > 0) Way(WonderSpot);
            bool city = level >= Homeland.CityLevel;
            Color road = Ui.Exact(city ? new Color(0.33f, 0.34f, 0.36f) : new Color(0.78f, 0.68f, 0.5f, 0.9f)), side = Ui.Exact(city ? new Color(0.62f, 0.62f, 0.6f) : new Color(0.7f, 0.6f, 0.43f, 0.6f));
            foreach (var w in ways) Strip(r, w.a, w.b, unit * (city ? 0.32f : 0.24f), side);
            foreach (var w in ways) Strip(r, w.a, w.b, unit * (city ? 0.25f : 0.18f), road);
            if (city) foreach (var w in ways) Strip(r, w.a, w.b, unit * 0.025f, Ui.Exact(new Color(1f, 1f, 1f, 0.55f)));
        }

        // A flat band on the ground from a to b. It gets wider near the front.
        private void Strip(Rect r, Vector2 a, Vector2 b, float wide, Color color)
        {
            Vector2 p = On(r, a), q = On(r, b);
            float length = (q - p).magnitude, angle = Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, w = wide * Near((a.y + b.y) / 2f);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, p);
            Ui.Fill(new Rect(p.x, p.y - w / 2f, length, w), color);
            GUI.matrix = old;
        }

        /// <summary>What stands at this spot of the screen: a place of Homeland, the wonder, or -1.</summary>
        public int At(Vector2 p)
        {
            for (int i = clickable.Count - 1; i >= 0; i--) if (clickable[i].r.Contains(p)) return clickable[i].place;
            return -1;
        }
    }
}
