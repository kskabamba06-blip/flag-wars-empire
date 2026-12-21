using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Draws the village of "From Zero" from close by: houses, farms, trees, and people who walk to their work.</summary>
    public class VillageView
    {
        private const float Horizon = 0.3f;
        public static readonly string[] PlacePictures = { "tent", "farm", "well", "workshop", "lab", "clinic", "market", "barracks", "watchtower", "armoury", "range", "factory", "airfield", "port", "missiles" };
        // There are three lands next to each other: the farms (x from 0 to 1), the town (1 to 2) and the army (2 to 3). The player goes from one to the next with arrows.
        public const int Lands = 3, Town = 1;
        public static readonly string[] LandNames = { "Farms", "Town", "Army" };
        public const int MinePlace = 30;
        /// <summary>The land on the screen.</summary>
        public int Land = Town;
        private float camera = Town, lastTime = -1f;

        // Where everything stands: y goes from the horizon (0) to the bottom (1). Every building stands behind its street.
        private const float Row0 = 0.1f, Row1 = 0.365f, Row2 = 0.645f, Front = 0.87f;
        private static readonly Vector2[] Spots = { default, new Vector2(0.43f, Row2), new Vector2(1.345f, Row2), new Vector2(1.385f, Row1), new Vector2(1.9f, Row1), new Vector2(1.66f, Row1), new Vector2(1.68f, Row2), new Vector2(2.42f, Row1),
            // the army: the wall at the back, the rest in front of it
            new Vector2(2.955f, 0.02f), new Vector2(2.215f, Row1), new Vector2(2.13f, Row2), new Vector2(2.44f, Row2), new Vector2(2.71f, Row2), new Vector2(2.72f, 0.105f), new Vector2(2.68f, Row1) };
        private static readonly Vector2 FireSpot = new Vector2(1.42f, 0.635f), PoleSpot = new Vector2(1.475f, 0.625f), PalaceSpot = new Vector2(1.5f, Row0), StadiumSpot = new Vector2(1.24f, Row0), MineSpot = new Vector2(0.9f, Row2), DrillSpot = new Vector2(0.9f, Row1);
        // The fields of the farm: a bigger farm has more of them.
        private static readonly Vector2[] Fields = { new Vector2(0.69f, Row2), new Vector2(0.43f, Row1), new Vector2(0.17f, Row2), new Vector2(0.69f, Row1), new Vector2(0.3f, 0.885f), new Vector2(0.5f, 0.885f), new Vector2(0.7f, 0.885f) };
        // The houses, from the middle of the town to its edges, then the ones on the horizon and between the farms.
        private static readonly Vector2[] houses =
        {
            new Vector2(1.54f, Row2), new Vector2(1.46f, Row1), new Vector2(1.52f, Row1), new Vector2(1.25f, Row1), new Vector2(1.75f, Row1), new Vector2(1.77f, Row2), new Vector2(1.21f, Row2), new Vector2(1.4f, Row0), new Vector2(1.61f, Row0),
            new Vector2(1.67f, Row0), new Vector2(1.35f, Row0), new Vector2(1.73f, Row0), new Vector2(1.15f, Row2), new Vector2(1.89f, Row2), new Vector2(1.19f, Row1), new Vector2(1.79f, Row0), new Vector2(1.95f, Row2), new Vector2(1.85f, Row0),
            new Vector2(1.09f, Row2), new Vector2(1.91f, Row0), new Vector2(0.4f, Row0), new Vector2(0.62f, Row0),
            new Vector2(1.435f, 0.03f), new Vector2(1.575f, 0.03f), new Vector2(1.64f, 0.03f), new Vector2(1.375f, 0.03f), new Vector2(1.7f, 0.03f), new Vector2(1.76f, 0.03f), new Vector2(1.82f, 0.03f), new Vector2(1.88f, 0.03f),
        };
        private static readonly Color[] Skins = { new Color(0.95f, 0.8f, 0.67f), new Color(0.8f, 0.6f, 0.43f), new Color(0.55f, 0.37f, 0.25f), new Color(0.88f, 0.71f, 0.53f) };
        private static readonly Color[] Clothes = { new Color(0.45f, 0.65f, 0.25f), new Color(0.25f, 0.55f, 0.85f), new Color(0.6f, 0.42f, 0.25f), new Color(0.45f, 0.45f, 0.5f), new Color(0.95f, 0.6f, 0.15f), new Color(0.93f, 0.93f, 0.97f), new Color(0.35f, 0.4f, 0.25f), new Color(0.7f, 0.5f, 0.7f) };
        public static readonly Color[] TankColors = { new Color(0.45f, 0.5f, 0.32f), new Color(0.82f, 0.7f, 0.46f), new Color(0.88f, 0.9f, 0.93f), new Color(0.35f, 0.42f, 0.52f), new Color(0.72f, 0.22f, 0.2f) };

        private struct Thing { public string Picture, Name; public Vector2 At; public float Size; public Color Tint; public int Place; public bool Flip; }

        private readonly Homeland home;
        private readonly List<Vector2> plants = new List<Vector2>();
        private readonly List<Thing> things = new List<Thing>();
        private readonly List<(Rect r, int place)> clickable = new List<(Rect, int)>();
        private Texture2D ground, streets, plain;
        private int groundGreen = -1, streetsOf;

        public VillageView(Homeland home)
        {
            this.home = home;
            var random = new System.Random(FreeLand.All.IndexOf(home.Land) + 5);
            // Trees and rocks stand between the buildings, never on a street or in front of one.
            bool Free(Vector2 p)
            {
                foreach (var s in Spots) if (s != default && Away(p, s) < 0.065f) return false;
                foreach (var s in houses) if (Away(p, s) < (s.y < Row0 ? 0.018f : 0.034f)) return false;
                foreach (var s in Fields) if (Away(p, s) < 0.08f) return false;
                if (Away(p, PalaceSpot) < 0.07f || Away(p, StadiumSpot) < 0.08f || Away(p, FireSpot) < 0.05f || Away(p, PoleSpot) < 0.03f) return false;
                if (Away(p, MineSpot) < 0.08f || Away(p, DrillSpot) < 0.07f) return false;
                foreach (float x in CrossAt) if (p.y > StreetAt[0] && p.y < StreetAt[2] && Mathf.Abs(p.x % 1f - CrossX(x, p.y)) < 0.028f) return false;
                foreach (var s in plants) if (Away(p, s) < 0.024f) return false;
                return true;
            }
            for (int tries = 0; tries < 9000 && plants.Count < 46 * Lands; tries++)
            {
                float x = 0.01f + 0.98f * (float)random.NextDouble(), y = (float)random.NextDouble();
                int band = tries / Lands % 5, land = tries % Lands;
                var p = new Vector2(x, band == 0 ? 0.01f + 0.1f * y : band == 1 ? Row1 - 0.05f * y : band == 2 ? Row2 - 0.06f * y : x > 0.12f && x < 0.88f ? 0.97f + 0.03f * y : 0.9f + 0.1f * y);
                if (land != Town && band > 2 && x > 0.12f && x < 0.9f) continue; // the tanks and the front fields
                p.x += land;
                if (Free(p)) plants.Add(p);
            }
        }

        private static float Away(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, (a.y - b.y) * 0.6f).magnitude;

        /// <summary>From 0 (day) to 1 (night).</summary>
        private static float Dark(float time) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Cos(time / 70f * Mathf.PI * 2f) * -1.6f - 0.5f));

        private Vector2 On(Rect r, Vector2 p) => new Vector2(r.x + (p.x - camera) * r.width, r.y + r.height * (Horizon + (1f - Horizon) * p.y));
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
            camera = lastTime < 0f || Mathf.Abs(Land - camera) < 0.001f ? Land : Mathf.Lerp(camera, Land, 1f - Mathf.Exp(-7f * Mathf.Clamp(time - lastTime, 0f, 0.1f)));
            lastTime = time;
            for (int land = 0; land < Lands; land++) // every second picture is turned around, so the hills fit together
                if (Mathf.Abs(land - camera) < 1f) GUI.DrawTextureWithTexCoords(new Rect(r.x + (land - camera) * r.width, r.y, r.width + 1f, r.height), ground, land % 2 == 1 ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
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

            int road = s.Levels[0] >= Homeland.CityLevel ? 2 : s.Levels[0] >= Homeland.TownLevel ? 1 : 0;
            if (road > 0)
            {
                if (streets == null || streetsOf != road)
                {
                    if (streets != null) Object.Destroy(streets);
                    streetsOf = road;
                    if (plain != null) Object.Destroy(plain);
                    plain = VillageArt.Streets(road == 2, StreetAt, CrossAt, CrossX, Near, new Vector2(-9f, 0f)); // without the square of the town
                    streets = VillageArt.Streets(road == 2, StreetAt, CrossAt, CrossX, Near, new Vector2((Spots[2].x + PoleSpot.x) / 2f - Town, 0.622f));
                }
                for (int land = 0; land < Lands; land++)
                    if (Mathf.Abs(land - camera) < 1f) GUI.DrawTexture(new Rect(r.x + (land - camera) * r.width, r.y + r.height * Horizon, r.width, r.height * (1f - Horizon)), land == Town ? streets : plain, ScaleMode.StretchToFill);
            }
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
                        if (t.Place == 0 || t.Place > 1 && t.Place < Homeland.Places && !t.Picture.StartsWith("tank") && t.Picture != "work" || t.Picture == "palace" || t.Picture == "stadium")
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
                bool tank = t.Picture.StartsWith("tank"), building = t.Place >= 0 && !tank || t.Picture == "palace" || t.Picture == "stadium";
                Ui.MapText(new Rect(at.x - 110f, building ? at.y + 1f : at.y - size * (tank ? 1.02f : 1.94f) - 17f, 220f, 20f), t.Name, building ? 14 : 13, building ? 1f : 0.9f, building ? (Color?)null : new Color(1f, 0.95f, 0.75f));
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
            void Put(string picture, Vector2 at, float size, int place = -1, string name = null, Color? tint = null, bool flip = false)
            {
                if (Mathf.Abs(at.x - camera - 0.5f) < 0.65f) Add(new Thing { Picture = picture, At = at, Size = size, Place = place, Name = name, Tint = tint ?? Color.white, Flip = flip });
            }
            void Add(Thing thing) => things.Add(thing);

            int level = s.Levels[0], count = Mathf.Clamp(2 + level * 2, 3, houses.Length);
            for (int i = 0; i < count; i++)
            {
                string look = HouseLook(home.Land, Mathf.Max(1, level - i / 6)); // the houses in the middle are the newest ones
                Put(look, houses[i], look == "sky" ? 1.05f : look == "flats" || look == "tower" ? 0.9f : 0.68f, 0);
            }
            for (int i = 1; i < Homeland.Places; i++)
            {
                if (s.Building == i) { Put("work", Spots[i], 0.9f, i, Homeland.PlaceNames[i]); if (s.Levels[i] > 0 && i != 1) continue; if (i != 1) continue; }
                if (s.Levels[i] == 0 && i != 1 && i != 2) continue;
                bool farm = i == 1;
                string picture = farm && s.Levels[i] < 7 && home.Knows("Greenhouse") ? "greenhouse" : VillageArt.Look(PlacePictures[i], s.Levels[i]);
                float big = farm ? 1.15f : i == 2 ? 0.62f : i == (int)Place.Wall ? 0.5f : i == (int)Place.Airfield || i == (int)Place.Port ? 1.2f : 0.85f;
                Put(picture, Spots[i], big + Mathf.Min(0.24f, s.Levels[i] * 0.02f), i, Homeland.PlaceNames[i]);
                if (i == (int)Place.Wall) // a wall along the back, with a tower at each end
                {
                    for (float x = 2.2f; x < 2.93f; x += 0.0255f) Put("wall", new Vector2(x, 0.005f), 0.42f);
                    Put(picture, new Vector2(2.165f, 0.02f), 0.5f + Mathf.Min(0.24f, s.Levels[i] * 0.02f), i);
                }
                if (farm) for (int k = 0; k < Mathf.Min(Fields.Length, s.Levels[1] / 2); k++) Put("farm", Fields[k], 1.05f, i);
            }
            for (int k = 5; k < 9; k++) if (s.Mines[k]) { Put("mine", MineSpot, 1f, MinePlace, "Mine"); break; }
            if (s.DeepOpen) Put("drill", DrillSpot, 1.15f, MinePlace, "Giant drill");
            if (s.Building == 0) Put("work", houses[Mathf.Min(count, houses.Length - 1)], 0.7f, 0);
            if (level >= Homeland.TownLevel) Put("palace", PalaceSpot, 1.15f + (level >= Homeland.CityLevel ? 0.25f : 0f), -1, "Palace");
            if (level >= Homeland.StadiumLevel) Put("stadium", StadiumSpot, 1.5f, -1, "Stadium");
            if (level >= Homeland.CityLevel && home.Knows("Truck")) // on the right side of the street: to the right in the near lane, to the left in the far lane
                for (int lane = 0; lane < StreetAt.Length * 2; lane++)
                {
                    bool left = lane % 2 == 1;
                    float street = StreetAt[lane / 2], y = street + StreetHalf * Near(street) * (left ? -0.12f : 0.72f);
                    int cars = (level >= 12 ? 3 : 2) * Lands;
                    for (int i = 0; i < cars; i++) // all cars in a lane drive equally fast, so they never touch
                    {
                        float x = Mathf.Repeat(time * (0.01f + 0.0015f * (lane % 3)) * Near(street) + (i + 0.25f * (i % 2)) / cars + lane * 0.17f, 1f) * (Lands + 0.2f) - 0.1f;
                        int kind = (lane * 2 + i) % 5;
                        Put(kind == 2 ? "bus" : kind == 4 ? "truck" : "car", new Vector2(left ? Lands - x : x, y), kind == 2 ? 0.58f : kind == 4 ? 0.52f : 0.42f, -1, null, CarColors[(lane + i * 2) % CarColors.Length], left);
                    }
                }
            if (home.Knows("Drone") && s.Levels[(int)Place.Airfield] > 0) Put("plane", new Vector2(3.3f - Mathf.Repeat(time * 0.08f, 3.6f), -0.06f), 0.35f, -1, null, null, true);
            Put("fire", FireSpot, 0.3f + 0.015f * Mathf.Sin(time * 11f));
            Put("pole", PoleSpot, 1f);
            int tanks = s.Tank.Made ? 3 + Mathf.Min(3, s.Levels[(int)Place.TankFactory] / 2) : 0;
            string tank = "tank" + Mathf.Clamp(s.Tank.Gun, 1, 3) + Mathf.Clamp(s.Tank.Armour, 1, 3);
            for (int i = 0; i < tanks; i++) // they stand in line on the field in front
                Put(tank, new Vector2(2.83f - i * 0.125f, Front), 0.72f + s.Tank.Size * 0.05f, 7, i == 0 ? s.Tank.Name : null, TankColors[Mathf.Clamp(s.Tank.Colour, 0, TankColors.Length - 1)]);
            if (home.Knows("Aircraft")) Put("plane", new Vector2(Mathf.Repeat(time * 0.05f, 3.6f) - 0.3f, -0.12f), 0.6f);

            string plant = home.Land.Id == "byrd" ? "pine" : home.Land.Id == "siga" ? "tree" : "palm", rock = home.Land.Cold ? "ice" : "rock";
            int trees = ((home.Land.Id == "siga" ? 24 : home.Land.Id == "byrd" ? 2 : 3) + s.Green * 3) * Lands;
            for (int i = 0; i < plants.Count; i++)
                if (i < trees) Put(plant, plants[i], (plants[i].y < 0.8f ? 0.48f : 0.6f) + 0.2f * Mathf.Repeat(i * 0.37f, 1f));
                else if (i < trees + 9 * Lands) Put(rock, plants[i], 0.35f + 0.2f * Mathf.Repeat(i * 0.61f, 1f));

            // People go to work and back. The ten leaders have names.
            int people = Mathf.Min(66, 10 + (int)(11f * Mathf.Log10(Mathf.Max(1f, (float)s.People / 10f))));
            if (s.People < 10) people = (int)s.People;
            for (int i = 0; i < people; i++)
            {
                var who = s.Leaders[i % s.Leaders.Count];
                int job = who.Job < 0 ? 7 : who.Job;
                Vector2 from = houses[i % Mathf.Min(count, 22)] + new Vector2(0.012f, 0.02f), to = WorkOf(job, i);
                float way = Walk(from, to, level >= Homeland.TownLevel), t = Mathf.Repeat(time * 0.02f / way * (0.8f + 0.07f * (i % 5)) + i * 0.37f, 2.6f);
                float along = t < 1f ? t : t < 1.3f ? 1f : t < 2.3f ? 2.3f - t : 0f; // there, work, back, rest
                bool walks = t < 1f || t >= 1.3f && t < 2.3f;
                Vector2 at = OnWalk(along * way);
                at.y += 0.006f * (i % 3 - 1);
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
                case 3: return MineSpot + new Vector2(around.x * 0.7f, 0.045f);
                case 4: return (home.S.Building > 0 && home.S.Building < Homeland.Places ? Spots[home.S.Building] : houses[6]) + new Vector2(around.x * 0.6f, 0.03f);
                case 5: return Spots[4] + new Vector2(around.x * 0.7f, 0.05f);
                case 6:
                    int army = 7 + i % 8; // soldiers also train at the other army buildings
                    if (army == 7 || home.S.Levels[army] == 0 || army == (int)Place.Wall || army == (int)Place.Port) army = 7;
                    return Spots[army] + new Vector2(around.x, 0.06f + around.y * 0.4f);
                default: return FireSpot + around * 0.7f;
            }
        }

        private static readonly Color[] CarColors = { new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.95f, 0.95f), new Color(0.95f, 0.75f, 0.15f), new Color(0.25f, 0.25f, 0.28f) };

        // Three streets from left to right, and three that cross them and get narrower towards the horizon.
        private static readonly float[] StreetAt = { 0.17f, 0.435f, 0.72f }, CrossAt = { 0.29f, 0.575f, 0.81f };
        private const float StreetHalf = 0.03f;
        /// <summary>Where a crossing street is at this height.</summary>
        private static float CrossX(float x, float y) => 0.5f + (x - 0.5f) * (0.82f + 0.4f * y);

        // People walk on the pavement: down to the street, along it, over a crossing street, and up to the door.
        private readonly List<Vector2> steps = new List<Vector2>();
        private float Walk(Vector2 from, Vector2 to, bool town)
        {
            steps.Clear();
            steps.Add(from);
            if (town)
            {
                int a = StreetOf(from.y), b = StreetOf(to.y);
                float ya = Pavement(a), yb = Pavement(b);
                steps.Add(new Vector2(from.x, ya));
                if (a != b)
                {
                    float best = 9f, cross = CrossAt[0];
                    int land = 0;
                    for (int k = 0; k < Lands; k++)
                        foreach (float x in CrossAt)
                        {
                            float far = Mathf.Abs(from.x - k - x) + Mathf.Abs(to.x - k - x);
                            if (far < best) { best = far; cross = x; land = k; }
                        }
                    steps.Add(new Vector2(land + CrossX(cross, ya) - 0.02f, ya));
                    steps.Add(new Vector2(land + CrossX(cross, yb) - 0.02f, yb));
                }
                steps.Add(new Vector2(to.x, yb));
            }
            steps.Add(to);
            float length = 0f;
            for (int i = 1; i < steps.Count; i++) length += Away(steps[i - 1], steps[i]);
            return Mathf.Max(0.05f, length);
        }

        private Vector2 OnWalk(float far)
        {
            for (int i = 1; i < steps.Count; i++)
            {
                float part = Away(steps[i - 1], steps[i]);
                if (far <= part && part > 0f) return Vector2.Lerp(steps[i - 1], steps[i], far / part);
                far -= part;
            }
            return steps[steps.Count - 1];
        }

        private static int StreetOf(float y) => y < 0.27f ? 0 : y < 0.55f ? 1 : 2;
        private static float Pavement(int street) => StreetAt[street] - StreetHalf * Near(StreetAt[street]) - 0.008f;

        /// <summary>How a house looks at a level: from a tent to a skyscraper.</summary>
        public static string HouseLook(FreeLand land, int level) =>
            level >= 14 ? "sky" : level >= 11 ? "tower" : level >= 7 ? "flats" : level >= 4 ? "brick" : level >= 2 && land.Id == "tawil" ? "mud" : land.Id == "byrd" ? "igloo" : land.Id == "siga" ? "cabin" : "tent";

        /// <summary>What stands at this spot of the screen: a place of Homeland, the mine, or -1.</summary>
        public int At(Vector2 p)
        {
            for (int i = clickable.Count - 1; i >= 0; i--) if (clickable[i].r.Contains(p)) return clickable[i].place;
            return -1;
        }
    }
}
