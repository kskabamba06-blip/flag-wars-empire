using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // Everything that moves in the town: people, cars, animals, ships, planes, smoke and lights.
    public partial class Town3D
    {
        private static readonly Color[] Skins = { C("F2CCAB"), C("CC996E"), C("8C5E40"), C("E0B587") };
        private static readonly Color[] Clothes = { C("73A640"), C("408CD9"), C("996B40"), C("737380"), C("F29926"), C("EDEDF7"), C("71805A"), C("B380B3") };
        private static readonly Color[] CarColors = { C("D93A35"), C("3373D9"), C("F2F2F2"), C("F2BF26"), C("45464D"), C("3E9A5B") };

        private class Man { public int Key = -1; public TownWay Way; public Vector2 Work; }
        private readonly List<Man> men = new List<Man>();
        private readonly List<(Vector3 at, string name)> named = new List<(Vector3, string)>();
        private bool paintGround;

        private static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        private void Live(float time, float dt)
        {
            Turning(time);
            People(time);
            March(time);
            Cars(time);
            Animals(time);
            if (wet) Ships(time);
            Planes(time);
            Smoke(time);
            Lights(time);
            Weather(time);
            if (hover != null && hover.R != null) { var b = hover.Box; puffs.Flat(new Vector3(b.center.x, 0.35f, b.center.z), b.size.x * 0.68f, b.size.z * 0.68f, new Color(1f, 0.85f, 0.35f, 0.75f + 0.15f * Mathf.Sin(time * 5f)), 0f, 0.15f, 2); }
        }

        // ---------- Things that turn, and new buildings that jump up ----------

        private void Turning(float time)
        {
            foreach (var (id, axis, speed) in spins) if (things.TryGetValue(id, out var t) && t.R != null) t.R.transform.localRotation = Quaternion.Euler(0f, t.Turn, 0f) * Quaternion.AngleAxis(time * speed % 360f, axis);
            foreach (var t in things.Values)
            {
                if (t.Born < 0f || t.R == null) continue;
                float a = (time - t.Born) / 0.8f;
                if (a >= 1.6f) { t.Born = -99f; t.R.transform.localScale = Vector3.one * t.Size; continue; }
                float u = Mathf.Clamp01(a) - 1f;
                t.R.transform.localScale = Vector3.one * (t.Size * Mathf.Max(0.02f, 1f + 2.4f * u * u * u + 1.4f * u * u));
                if (t.Place < 0 || t.Box.size.x < 3f) continue;
                for (int i = 0; i < 16; i++) // dust
                {
                    float w = i * 0.3927f, out1 = 0.5f + a * 0.34f;
                    var p = new Vector3(t.Box.center.x + Mathf.Cos(w) * t.Box.size.x * out1, 0.8f + a * 1.6f, t.Box.center.z + Mathf.Sin(w) * t.Box.size.z * out1);
                    puffs.Add(p, 1.6f + a * 1.6f, Lit(C("D9C7A6"), 0.55f * (1f - a / 1.6f)), 1f, 1, i);
                }
            }
            if (flagR == null || flagShown == Flag) return;
            var picture = FlagLibrary.Get(Flag);
            if (picture == null) return;
            flagShown = Flag;
            flagMat.SetTexture("_MainTex", picture);
            flagR.transform.localScale = new Vector3(3.6f * Mathf.Clamp(picture.width / (float)picture.height, 0.8f, 2f) / 1.6f, 3.6f, 3.6f);
        }

        // ---------- People ----------

        private static Quaternion Facing(Vector2 way) => way.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(new Vector3(-way.x, 0f, -way.y));

        private float FloorAt(Vector2 p) { byte c = walk.At(p.x, p.y); return town && c == TownWalk.Path ? 0.16f : 0.03f; }

        private void Figure(string model, Vector2 at, Vector2 way, float size, Color paint, Color skin, float step, float walks, float lift = 0f)
        {
            crowd.Add(Models.Get(model), Matrix4x4.TRS(new Vector3(at.x, FloorAt(at) + lift, at.y), Facing(way), Vector3.one * size), paint, skin, step, walks);
        }

        private string BodyOf(int job, bool woman, int i)
        {
            if (job == 6) return "soldier";
            if (kind == 2 && level < 12 && i % 4 != 3) return "eskimo";
            if (woman) return "woman/1/" + i % 5;
            if (job == 0) return "farmer";
            if (job == 4) return "builder";
            if (job == 5) return "doctor";
            return kind == 0 && i % 2 == 0 ? "nomad" : "man/1/" + i % 5;
        }

        private const float FigureSize = 1.4f;

        private void People(float time)
        {
            named.Clear();
            if (doors.Count == 0) return;
            int people = Plan.People < 10 ? (int)Plan.People : Mathf.Min(town ? 84 : 40, 10 + (int)(12f * Mathf.Log10(Mathf.Max(1f, (float)Plan.People / 10f))));
            while (men.Count < people) men.Add(new Man());
            int quick = Application.isPlaying ? 2 : 999; // new ways are found one after the other, so nothing stops for a moment
            bool all = true;
            for (int i = 0; i < people; i++)
            {
                var m = men[i];
                bool leader = i < Plan.Names.Count, woman = leader ? Homeland.IsWoman(Plan.Names[i]) : i % 2 == 1;
                int job = Plan.Jobs.Count > 0 ? Plan.Jobs[i % Plan.Jobs.Count] : i % 7, home = i % doors.Count;
                if (job < 0) job = 7;
                int key = job * 1000 + home + 1;
                if (m.Key != key)
                {
                    if (quick-- > 0)
                    {
                        m.Key = key;
                        m.Work = WorkOf(job, i);
                        m.Way = walk.Find(doors[home] + new Vector2(Rnd(i, 1) * 3f - 1.5f, -Rnd(i, 2)), m.Work);
                        walk.Tread(m.Way);
                    }
                    else all = false;
                    if (m.Way == null) continue;
                }
                const float v = 2.4f;
                float work = 12f + i % 7, rest = 5f + i % 4, go = m.Way.Length / v, t = Mathf.Repeat(time + Rnd(i, 7) * 97f + 40f, go * 2f + work + rest), step = time * 7f + i, walks = 1f, lift = 0f;
                Vector2 at, way;
                Vector2 On(float s, float to) // on the right side of the path
                {
                    Vector2 a = m.Way.Soft(s), d = m.Way.Soft(s + 0.9f * to) - m.Way.Soft(s - 0.9f * to);
                    way = d;
                    d.Normalize();
                    return a + new Vector2(d.y, -d.x) * (0.25f + 0.3f * (i % 3));
                }
                if (t < go) at = On(t * v, 1f);
                else if (t < go + work)
                {
                    at = m.Work;
                    if (job == 0 || job == 2) { float a = time * 0.55f + i; at += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f; way = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)); walks = 0.7f; step *= 0.6f; }
                    else
                    {
                        walks = 0f;
                        float busy = job == 3 || job == 4 ? 5f : 1.3f, a = i * 2.4f + Mathf.Sin(time * busy) * (busy > 2f ? 0.25f : 0.5f);
                        lift = busy > 2f ? Mathf.Abs(Mathf.Sin(time * busy)) * 0.1f : 0f;
                        way = job == 7 ? new Vector2(0f, -11.4f) - at : new Vector2(Mathf.Sin(a) * 0.5f, 1f);
                    }
                }
                else if (t < go * 2f + work) at = On(m.Way.Length - (t - go - work) * v, -1f);
                else
                {
                    if (!leader && dark > 0.5f) continue; // asleep
                    at = m.Way.At(0f);
                    way = new Vector2(Mathf.Sin(i + time * 0.4f), -1f);
                    walks = 0f;
                }
                Color paint = woman && !leader ? Color.Lerp(Clothes[(i * 3 + 1) % 8], Clothes[job], 0.35f) : Clothes[job];
                paint = Color.Lerp(paint, i % 3 == 0 ? Color.white : i % 3 == 1 ? Color.black : CarColors[i % CarColors.Length], leader ? 0f : 0.05f + 0.14f * Rnd(i, 9));
                Figure(BodyOf(job, woman, i), at, way, FigureSize * (0.94f + 0.03f * (i % 5)), paint, Skins[i * 7 % Skins.Length], step, walks, lift);
                if (leader) named.Add((new Vector3(at.x, 3.5f, at.y), Plan.Names[i]));
            }
            if (!all || !paintGround) return;
            paintGround = false;
            ground.Colour((x, z) =>
            {
                float bare = town ? 0f : 1f - Smooth(6f, 11f, new Vector2(x, (z + 10.5f) * 1.15f).magnitude);
                float lawn = town && Mathf.Abs(x) < 8.5f && z > 13f && z < 33f ? 1f : 0f;
                return new Vector2(Mathf.Max(bare, walk.Worn(x, z)), lawn);
            });
        }

        private Vector2 WorkOf(int job, int i)
        {
            float a = i * 2.4f;
            var around = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 Before(int place, float wide, Vector2 other) => (fronts.TryGetValue(place, out var f) ? f : other) + new Vector2(around.x * wide, -Mathf.Abs(around.y) * 1.3f);
            switch (job)
            {
                case 0:
                    int fields = Mathf.Min(Fields.Length, Plan.Levels[1] / 2);
                    if (fields > 0 && i % 4 != 0) { var f = Fields[i % fields]; return new Vector2(f.x + around.x * 8f, f.y + around.y * 5f); }
                    return Before(1, 5f, Spots[1]);
                case 1: return Before(2, 2.6f, Spots[2]);
                case 2: return plantsNow[(i * 5 + 2) % plantsNow.Count] + new Vector2(1.8f, -0.8f);
                case 3: return Before(VillageView.MinePlace, 4f, MineSpot + new Vector2(0f, -12f));
                case 4: return Before(Plan.Building >= 0 && Plan.Building < Homeland.Places ? Plan.Building : 0, 4f, doors[doors.Count - 1]);
                case 5: return Before((int)Place.Lab, 4f, Spots[(int)Place.Lab]);
                case 6:
                    int army = 7 + i % 8; // soldiers also train at the other army buildings
                    if (Plan.Levels[army] == 0 || army == (int)Place.Wall || army == (int)Place.Port) army = 7;
                    return Before(army, 5f, new Vector2(94.5f, 16f));
                default: return new Vector2(0f, -11.4f) + around * (3.2f + i % 3);
            }
        }

        // Soldiers march around the field next to the barracks.
        private TownWay march;
        private void March(float time)
        {
            int soldiers = Plan.Levels[(int)Place.Barracks] > 0 ? Mathf.Min(36, (int)(8f * Mathf.Log10(1f + (float)Plan.Soldiers))) : 0;
            if (soldiers < 4) return;
            march ??= Ring(Parade.x - 15f, Parade.x + 15f, Parade.y - 4f, Parade.y + 4f, 0f, 3.5f);
            for (int i = 0; i < soldiers; i++)
            {
                float s = time * 2f - i / 4 * 1.7f;
                Vector2 at = Around(march, s), way = Around(march, s + 0.6f) - Around(march, s - 0.6f);
                Vector2 side = new Vector2(way.y, -way.x).normalized;
                Figure("soldier", at + side * ((i % 4 - 1.5f) * 1.35f), way, FigureSize, Clothes[6], Skins[i * 7 % Skins.Length], time * 7f, 1f, 0.03f);
            }
        }

        // ---------- Cars ----------

        // A way in a circle with round corners. out moves it away from the middle.
        private static TownWay Ring(float x0, float x1, float z0, float z1, float out1, float round)
        {
            x0 -= out1; x1 += out1; z0 -= out1; z1 += out1;
            var p = new List<Vector2>();
            void Corner(float x, float z, float from) { for (int i = 0; i <= 6; i++) { float a = (from + i * 15f) * Mathf.Deg2Rad; p.Add(new Vector2(x + Mathf.Cos(a) * round, z + Mathf.Sin(a) * round)); } }
            Corner(x1 - round, z0 + round, -90f);
            Corner(x1 - round, z1 - round, 0f);
            Corner(x0 + round, z1 - round, 90f);
            Corner(x0 + round, z0 + round, 180f);
            p.Add(p[0]);
            return new TownWay(p);
        }

        private static Vector2 Around(TownWay w, float s) => w.At(Mathf.Repeat(s, w.Length));

        private TownWay[] rings;
        private void Cars(float time)
        {
            if (!town) return;
            if (rings == null)
            {
                rings = new TownWay[StreetAt.Length - 1]; // each ring uses the right lanes of the streets around it
                for (int j = 0; j < rings.Length; j++) rings[j] = Ring(CrossAt[0], CrossAt[CrossAt.Length - 1], StreetAt[j], StreetAt[j + 1], 1.75f, 4.5f);
            }
            bool motors = Plan.Truck;
            int cars = motors ? city ? level >= 12 ? 17 : 12 : 6 : 4;
            float speed = motors ? 8.5f : 2.6f;
            for (int r = 0; r < rings.Length; r++)
            {
                float length = rings[r].Length;
                for (int i = 0; i < cars; i++) // all in a ring are equally fast, so they never touch
                {
                    float s = time * speed + length * (i + 0.25f * (i % 3)) / cars + r * 131f;
                    Vector2 at = Around(rings[r], s), way = Around(rings[r], s + 1.6f) - Around(rings[r], s - 1.6f);
                    int what = (int)(Rnd(i, r + 3) * 8.99f);
                    string model = !motors ? "cart" : what == 3 ? "bus" : what == 5 ? "truck/1/" + i % 2 : "car/1/" + what % 3;
                    crowd.Add(Models.Get(model), Matrix4x4.TRS(new Vector3(at.x, 0.06f, at.y), Facing(way), Vector3.one * 1.18f), CarColors[(int)(Rnd(i, r + 11) * 5.99f)], Skins[1], time * 6f, motors ? 0f : 0.8f);
                    if (!motors || look.Lamps < 0.1f) continue;
                    way.Normalize();
                    puffs.Flat(new Vector3(at.x + way.x * 7f, 0.24f, at.y + way.y * 7f), 2.1f, 5f, new Color(1f, 0.93f, 0.7f, 0.42f * look.Lamps), Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
                }
            }
            if (!motors || Plan.Levels[1] < 2) return;
            float drive = Mathf.PingPong(time * 1.6f, 21f) - 10.5f, to = Mathf.Repeat(time * 1.6f, 42f) < 21f ? 1f : -1f; // a tractor on the first field
            crowd.Add(Models.Get("tractor"), Matrix4x4.TRS(new Vector3(Fields[0].x + drive, 0.25f, Fields[0].y - 1.5f), Facing(new Vector2(to, 0f)), Vector3.one * 1.3f), C("D8473D"), Color.white);
        }

        // ---------- Animals ----------

        private void Animals(float time)
        {
            if (Plan.Levels[1] >= 1)
                for (int i = 0; i < 8; i++)
                {
                    float a = time * (0.07f + 0.012f * (i % 3)) + i * 2.1f, b = time * (0.09f + 0.01f * (i % 4)) + i * 1.7f;
                    var at = new Vector2(Paddock.x + Mathf.Sin(a) * 7.6f, Paddock.y - 0.5f + Mathf.Cos(b) * 4.8f);
                    var way = new Vector2(Mathf.Cos(a) * 7.6f * 0.08f, -Mathf.Sin(b) * 4.8f * 0.1f);
                    string animal = kind == 0 ? i % 3 == 0 ? "camel" : "goat" : kind == 1 ? i % 3 == 0 ? "sheep" : "cow/1/" + i % 2 : i % 2 == 0 ? "penguin" : "husky";
                    crowd.Add(Models.Get(animal), Matrix4x4.TRS(new Vector3(at.x, 0.05f, at.y), Facing(way), Vector3.one * (animal == "camel" ? 1.15f : 1.3f)), Color.white, Color.white, time * 4.5f + i, 0.7f);
                }
            for (int i = 0; i < 6; i++) // chickens in front of the barn
            {
                if (kind == 2) break;
                float a = time * 0.3f + i * 1.9f;
                var at = new Vector2(-166f + i * 1.7f + Mathf.Sin(a) * 1.4f, -14.6f + Mathf.Cos(a * 0.8f) * 0.9f);
                Figure("chicken", at, new Vector2(Mathf.Cos(a), -Mathf.Sin(a * 0.8f)), 1.5f, Color.white, Color.white, time * 9f + i, 0.8f, Mathf.Abs(Mathf.Sin(time * 3f + i)) * 0.05f);
            }
            if (dark < 0.7f)
                for (int i = 0; i < 9; i++) // birds
                {
                    float a = time * 0.16f + (i < 5 ? 0f : 2.6f) - i % 5 * 0.09f, r = 58f + i % 5 * 3f * (i % 2 == 0 ? 1f : -1f), h = 27f + 4f * Mathf.Sin(time * 0.2f + i / 5) + i % 3;
                    var p = new Vector3(LandAt[landNow] + Mathf.Cos(a) * r * 1.2f, h, 48f + Mathf.Sin(a) * r * 0.6f);
                    crowd.Add(Models.Get("bird"), Matrix4x4.TRS(p, Facing(new Vector2(-Mathf.Sin(a) * 1.2f, Mathf.Cos(a) * 0.6f)), new Vector3(1.7f, 1.7f * (0.4f + 1.6f * Mathf.Sin(time * 9f + i * 1.3f)), 1.7f)), Color.white, Color.white);
                }
        }

        // ---------- Ships ----------

        private float Lane(float z) => kind == 1 ? TownLand.River(z) + 6f : 246f;

        private void Ship(string model, float x, float z, Vector2 way, float size, float time, bool moves, Color paint)
        {
            float bob = Mathf.Sin(time * 1.1f + x) * 0.13f;
            var turned = Facing(way) * Quaternion.Euler(Mathf.Sin(time * 0.9f + z) * 1.2f, 0f, Mathf.Sin(time * 0.8f + x) * 2f);
            crowd.Add(Models.Get(model), Matrix4x4.TRS(new Vector3(x, TownLand.WaterAt + bob, z), turned, Vector3.one * size), paint, Color.white);
            if (!moves) return;
            way.Normalize();
            float half = Models.Get(model).bounds.size.z * size * 0.5f;
            for (int k = 0; k < 9; k++) // the white water behind it
            {
                float back = half * 0.7f + k * 2.6f;
                foreach (int side in new[] { -1, 1 })
                    puffs.Flat(new Vector3(x - way.x * back + way.y * side * (0.8f + k * 0.34f), TownLand.WaterAt + 0.12f, z - way.y * back - way.x * side * (0.8f + k * 0.34f)), 1f + k * 0.16f, 1.9f, Lit(Color.white, 0.34f * (1f - k / 9f)), Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 1f);
            }
        }

        private void Ships(float time)
        {
            int port = Plan.Levels[(int)Place.Port];
            Color navy = C("8E9AA6");
            for (int i = 0; i < 2 + (port > 0 ? 1 : 0); i++)
            {
                bool up = i % 2 == 0;
                float s = Mathf.Repeat(time * (4.2f + i * 0.7f) + i * 210f + 150f, 640f) - 170f, z = up ? s : 300f - s, side = up ? 9f : -7f;
                float x = Lane(z) + side + i / 2 * 5f, next = Lane(z + 1f) + side + i / 2 * 5f;
                string model = i == 2 ? "cargo" : port >= 7 || level >= 10 ? i == 0 ? "cargo" : "fishing" : i == 0 ? "sailship" : "fishing";
                Ship(model, x, z, new Vector2(next - x, 1f) * (up ? 1f : -1f), model == "cargo" ? 1.3f : 1.45f, time, true, i == 0 ? C("C4473D") : C("3D7FC1"));
            }
            if (port >= 1) Ship("warship", 221f, 22f, new Vector2(0f, 1f), 1.5f, time, false, navy);
            if (port >= 5) Ship("warship", 221f, -14f, new Vector2(0f, 1f), 1.5f, time, false, navy);
            if (port >= 8) Ship("submarine", 216f, 48f, new Vector2(0.1f, 1f), 1.4f, time, false, navy);
            if (port >= 11) Ship("carrier", kind == 1 ? 243f : 262f, 40f, new Vector2(-0.12f, 1f), 1.6f, time, false, navy);
        }

        // ---------- Planes ----------

        private void Fly(string model, float angle, Vector3 middle, float rx, float rz, float size, Color paint, bool trail)
        {
            Vector3 P(float a) => middle + new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a * 2f) * 3f, Mathf.Sin(a) * rz);
            Vector3 at = P(angle), way = (P(angle + 0.02f) - P(angle - 0.02f)).normalized;
            crowd.Add(Models.Get(model), Matrix4x4.TRS(at, Quaternion.LookRotation(-way) * Quaternion.Euler(0f, 0f, 24f), Vector3.one * size), paint, Color.white);
            if (!trail) return;
            for (int k = 1; k < 26; k++) { Vector3 b = P(angle - k * 0.014f); puffs.Add(b + Vector3.down * 0.3f, 0.5f + k * 0.07f, Lit(Color.white, 0.4f * (1f - k / 26f)), 1f, 0); }
        }

        private void Planes(float time)
        {
            int field = Plan.Levels[(int)Place.Airfield];
            if (Plan.Plane)
            {
                Fly("jet", time * 0.24f, new Vector3(0f, 43f, 150f), 250f, 62f, 1.5f, C("AEBBC6"), true);
                if (field >= 4) Fly("jet", time * 0.24f - 0.075f, new Vector3(0f, 41f, 158f), 250f, 62f, 1.5f, C("AEBBC6"), true);
                if (field >= 9) Fly("bomber", -time * 0.13f, new Vector3(40f, 52f, 190f), 280f, 70f, 1.4f, C("6F7B86"), false);
            }
            if (field <= 0) return;
            if (Plan.Drone) Fly("wardrone", time * 0.16f, new Vector3(120f, 29f, 44f), 62f, 38f, 1.3f, C("C9CED3"), false);
            if (field < 7) return;
            float w = time * 0.11f; // a helicopter over the army
            Vector3 h = new Vector3(135f + Mathf.Cos(w) * 46f, 21f + Mathf.Sin(w * 3f) * 1.5f, 10f + Mathf.Sin(w) * 30f);
            var turned = Quaternion.LookRotation(new Vector3(Mathf.Sin(w) * 46f, 0f, -Mathf.Cos(w) * 30f)) * Quaternion.Euler(7f, 0f, 0f);
            crowd.Add(Models.Get("heli"), Matrix4x4.TRS(h, turned, Vector3.one * 1.35f), C("7B8A5E"), Color.white);
            crowd.Add(Models.Get("rotor"), Matrix4x4.TRS(h + turned * new Vector3(0f, 2.35f, 0f), turned * Quaternion.Euler(0f, time * 1300f % 360f, 0f), Vector3.one * 1.35f), Color.white, Color.white);
        }

        // ---------- Smoke, fire and light ----------

        private void Smoke(float time)
        {
            int n = 0;
            foreach (var t in things.Values)
            {
                n++;
                if (t.Tops == null || t.Tops.Length == 0 || t.R == null) continue;
                bool works = t.Model.StartsWith("workshop") || t.Model.StartsWith("factory");
                for (int c = 0; c < t.Tops.Length; c++)
                {
                    Vector4 top = t.Tops[c];
                    float much = top.w;
                    if (much < 1f && (n + c) % 2 == 0) continue; // not every house has a fire
                    Vector3 from = t.R.transform.TransformPoint(top);
                    int puffsHere = much > 1f ? 9 : 5;
                    for (int k = 0; k < puffsHere; k++)
                    {
                        float up = Mathf.Repeat(time * (much > 1f ? 0.085f : 0.12f) + k / (float)puffsHere + n * 0.37f, 1f);
                        var p = from + new Vector3((up * up * 5.5f + Mathf.Sin(up * 5f + n + k) * 0.3f) * much, up * 7.5f * much, up * 1.2f);
                        puffs.Add(p, (0.32f + up * 1.7f) * much, Lit(works ? C("A9A7A4") : C("ECECEC"), 0.6f * (1f - up) * Smooth(0f, 0.12f, up)), 1f, 1, k + n);
                    }
                }
            }
            if (!city)
            {
                var fire = new Vector3(0f, town ? 0.75f : 0.6f, -11.4f);
                for (int k = 0; k < 9; k++)
                {
                    float up = Mathf.Repeat(time * 1.1f + k / 9f, 1f), w = k * 2.4f;
                    puffs.Add(fire + new Vector3(Mathf.Cos(w) * 0.5f * (1f - up), up * 2.5f, Mathf.Sin(w) * 0.5f * (1f - up)), 0.95f * (1f - up * 0.7f), new Color(1f, 0.62f - up * 0.3f, 0.16f, 0.75f * (1f - up)), 0.25f, 0);
                }
                for (int k = 0; k < 6; k++) { float up = Mathf.Repeat(time * 0.16f + k / 6f, 1f); puffs.Add(fire + new Vector3(up * up * 3.5f, 2f + up * 9f, up), 0.7f + up * 1.9f, Lit(C("8C8883"), 0.4f * (1f - up)), 1f, 1, k); }
                puffs.Flat(new Vector3(0f, town ? 0.24f : 0.12f, -11.4f), 13f + Mathf.Sin(time * 9f) * 0.5f, 13f, new Color(1f, 0.56f, 0.2f, 0.16f + 0.55f * dark));
            }
            if (Plan.Strife)
                for (int c = 0; c < 4; c++) // houses burn
                {
                    var from = c == 0 ? new Vector3(-24f, 4f, 70f) : c == 1 ? new Vector3(62f, 3f, 34f) : c == 2 ? new Vector3(-62f, 3f, -2f) : new Vector3(100f, 3f, 34f);
                    for (int k = 0; k < 14; k++)
                    {
                        float up = Mathf.Repeat(time * 0.07f + k / 14f + c * 0.23f, 1f);
                        puffs.Add(from + new Vector3(up * up * 16f + Mathf.Sin(up * 6f + k) * 0.8f, up * 27f, up * 3f), 1.6f + up * 5.5f, Lit(C("35302D"), 0.8f * (1f - up) * Smooth(0f, 0.08f, up)), 1f, 1, k + c);
                    }
                    for (int k = 0; k < 7; k++) { float up = Mathf.Repeat(time * 0.9f + k / 7f + c * 0.3f, 1f); puffs.Add(from + new Vector3(Mathf.Sin(k * 2.4f) * 1.5f, up * 3.6f - 1f, -1.5f), 1.7f * (1f - up * 0.6f), new Color(1f, 0.5f - up * 0.25f, 0.12f, 0.7f * (1f - up)), 0.2f, 0); }
                }
        }

        private void Lights(float time)
        {
            float on = look.Lamps;
            if (on < 0.05f) return;
            var warm = new Color(1f, 0.79f, 0.45f, 0.5f * on);
            foreach (var l in lampsAt)
            {
                puffs.Flat(new Vector3(l.x, 0.26f, l.y), 6.2f, 6.2f, warm);
                puffs.Add(new Vector3(l.x, 5.5f, l.y), 1.1f, new Color(1f, 0.85f, 0.55f, 0.75f * on), 0f, 0);
            }
            // light falls out of the windows of the houses
            foreach (var t in things.Values) if (t.R != null && t.Place >= 0 && !t.Above && Plan.Lamp && t.Box.size.y > 3f && t.Box.size.y < 40f && t.Box.min.y > -3f) puffs.Flat(new Vector3(t.Box.center.x, 0.22f, t.Box.min.z + 0.5f), t.Box.size.x * 0.6f, 5f, new Color(1f, 0.75f, 0.42f, 0.2f * on));
        }

        private void Weather(float time)
        {
            if (kind == 1) return;
            Vector3 middle = new Vector3(spot.x, 0f, spot.y);
            float room = Mathf.Min(120f, far);
            if (kind == 2)
                for (int i = 0; i < 170; i++) // snowflakes
                {
                    float y = Mathf.Repeat(Rnd(i, 3) * 50f - time * (2.6f + Rnd(i, 4)), 50f);
                    puffs.Add(middle + new Vector3((Rnd(i, 1) - 0.5f) * room * 1.7f + Mathf.Sin(time * 0.7f + i) * 1.5f, y * room / 120f, (Rnd(i, 2) - 0.5f) * room * 1.2f), 0.0024f * room, Lit(Color.white, 0.85f), 1f, 0);
                }
            else
                for (int i = 0; i < 9; i++) // dust in the wind
                {
                    float x = Mathf.Repeat(Rnd(i, 1) * 330f + time * (5f + i % 3), 330f) - 165f, fade = Mathf.Clamp01((165f - Mathf.Abs(x)) / 50f);
                    puffs.Add(middle + new Vector3(x, 3f, (Rnd(i, 2) - 0.35f) * 150f), 15f + i % 3 * 4f, Lit(C("E8CB98"), 0.1f * fade), 1f, 1, i);
                }
        }
    }
}
