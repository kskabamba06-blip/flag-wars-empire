using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Shows a battle in 3D: the field, the soldiers, fire and smoke, and the camera of the general.</summary>
    public class BattleView
    {
        public const int Layer = 29; // its own layer, so the camera of the map does not see it

        public readonly Battle Battle;
        public readonly BattleLand Land;
        public readonly Stage3D Stage;
        public readonly HashSet<Battle.Squad> Chosen = new HashSet<Battle.Squad>();
        /// <summary>True while the mouse is over a window or a button.</summary>
        public Func<bool> Blocked;
        public float Speed = 1f;
        /// <summary>The place under the pointer while the player chooses where the planes or riders go.</summary>
        public Vector2? Aim;
        private readonly Color[] team = new Color[2];
        private readonly Crowd army = new Crowd { Room = new Bounds(new Vector3(0f, 12f, 0f), new Vector3(300f, 70f, 260f)) }, still = new Crowd { Room = new Bounds(new Vector3(0f, 25f, 20f), new Vector3(420f, 110f, 380f)) }, woods = new Crowd { Room = new Bounds(Vector3.zero, Vector3.one * 3600f) };
        private readonly Puffs puffs = new Puffs();
        private readonly List<UnityEngine.Object> own = new List<UnityEngine.Object>();
        private readonly Material[] flags = new Material[2];
        private readonly List<MeshRenderer> cloths = new List<MeshRenderer>();
        private Mesh cloth;
        private readonly Vector4[] scars = new Vector4[70];
        private int scarCount;
        private float scarSeen = -1f, now, shake, dayAt, dark;
        private DayLook look;

        private const float Man = 1.3f; // a little bigger than life, so you can see them from far away
        private static readonly Color[] Skins = { C("F0C49B"), C("E0AC7E"), C("C68A5C"), C("8D5A3A"), C("F3D0AE") };
        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        private static float Rnd(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);

        public BattleView(BattlePlan plan, Color mine, Color theirs, string flag, string flagOfEnemy)
        {
            Battle = new Battle(plan);
            Land = new BattleLand(plan, Battle.Things);
            Battle.Height = Land.Height;
            Battle.Start();
            team[0] = mine;
            team[1] = theirs;
            Stage = new Stage3D("Battle 3D", Layer);
            Stage.Root.gameObject.AddComponent<BattleStep>().View = this;
            dark = plan.Night ? 0.86f : 0f;
            dayAt = new[] { 0.3f, 0.42f, 0.62f, 0.13f, 0.86f }[plan.Seed % 5]; // from early morning to the evening

            int kind = Land.Kind;
            var ground = new Material(Solid.Find("Wars/Ground")) { hideFlags = HideFlags.DontSave };
            ground.SetColor("_Base", kind == 1 ? C("9A8F5E") : kind == 0 ? C("E3BE83") : C("EDF4FA"));
            ground.SetColor("_Second", kind == 1 ? C("87744A") : kind == 0 ? C("CF9F62") : C("B9C6D2"));
            ground.SetColor("_Grass", kind == 1 ? C("7A9B48") : kind == 0 ? C("A6AC58") : C("DCE8F2"));
            ground.SetColor("_Rock", kind == 1 ? C("8B8C86") : kind == 0 ? C("B9764B") : C("7E8C9C"));
            ground.SetVector("_Kind", new Vector4(kind == 1 ? Mathf.Lerp(0.72f, 0.5f, plan.Land[Ways.Mountains]) : 0.03f, kind, 0f, 0f));
            own.Add(ground);
            Solid.Put(Stage.Root, Land.Ground, ground, Vector3.zero);
            if (Land.Water != null)
            {
                var water = new Material(Solid.Find("Wars/Water")) { hideFlags = HideFlags.DontSave };
                water.SetColor("_Deep", kind == 2 ? C("134A73") : C("12698F"));
                water.SetColor("_Shallow", kind == 2 ? C("7FC3D6") : C("4FC4C0"));
                own.Add(water);
                Solid.Put(Stage.Root, Land.Water, water, Vector3.zero, 0f, 1f, false);
            }
            foreach (var p in Land.Props)
                (p.Far ? woods : still).Add(Models.Get(p.Model), Matrix4x4.TRS(p.At, Quaternion.Euler(0f, p.Turn, 0f), Vector3.one * p.Size), Color.white, Color.white);
            MakeFlags(flag, flagOfEnemy);
            Place();
        }

        public void Destroy()
        {
            Hide();
            puffs.Destroy();
            Land.Destroy();
            foreach (var o in own) Solid.Kill(o);
            Stage.Destroy();
        }

        // ---------- On and off, like the town of From Zero ----------

        private int wanted = -99, maskBefore;
        private Camera mapCam;

        /// <summary>Call this as long as the battle should be on the screen.</summary>
        public void Want()
        {
            wanted = Time.frameCount;
            if (Stage.On && mapCam != null) return;
            Stage.On = true;
            mapCam = Camera.main;
            if (mapCam == null || mapCam == Stage.Cam) { mapCam = null; return; }
            maskBefore = mapCam.cullingMask;
            mapCam.cullingMask = 0;
        }

        public void Hide()
        {
            if (mapCam != null) mapCam.cullingMask = maskBefore;
            mapCam = null;
            if (Stage.Root != null) Stage.On = false;
        }

        public class BattleStep : MonoBehaviour
        {
            public BattleView View;
            private void LateUpdate()
            {
                if (View == null) return;
                if (Time.frameCount - View.wanted > 2) { View.Hide(); return; }
                Stage3D.Watch();
                View.Step(Time.unscaledTime, Mathf.Min(0.1f, Time.unscaledDeltaTime));
            }
        }

        // ---------- One moment ----------

        public void Step(float time, float dt)
        {
            now = time;
            Battle.Play(dt * Speed);
            MoveCamera(dt);
            look = Stage3D.Day(dayAt, dark, Land.Kind);
            Stage.Use(look, time, Land.Kind == 2 ? 1f : 0f);
            Stage3D.Prepare(Mathf.Clamp(far * 2f + 50f, 120f, 330f));
            army.Clear();
            puffs.Begin(Stage.Cam);
            Marks();
            Troops(dt);
            Fallen();
            Flying();
            Blasts(dt);
            Planes();
            Orders();
            Weather();
            still.Draw(Stage.Cam);
            woods.Draw(Stage.Cam, false);
            army.Draw(Stage.Cam);
            puffs.Draw(Stage.Cam);
            Hear();
        }

        private Color Lit(Color c, float alpha)
        {
            Color light = look.Above * 1.1f + look.Sun.linear * (look.SunPower * 0.62f), l = c.linear;
            Color r = new Color(l.r * light.r, l.g * light.g, l.b * light.b).gamma;
            r.a = alpha;
            return r;
        }

        private static Quaternion Facing(Vector2 way) => way.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(new Vector3(-way.x, 0f, -way.y));

        // ---------- The armies ----------

        private Color PaintOf(Arm arm, int side)
        {
            Color c = team[side];
            if (Battle.Plan.Age >= 2) c = Color.Lerp(c, C("6E7355"), arm == Arm.Foot ? 0.34f : 0.42f); // uniforms are not so bright today
            return c;
        }

        private void Troops(float dt)
        {
            int age = Battle.Plan.Age;
            for (int q = 0; q < Battle.Squads.Count; q++)
            {
                var s = Battle.Squads[q];
                if (!s.Alive) { if (q < cloths.Count) cloths[q].enabled = false; continue; }
                Color paint = PaintOf(s.Arm, s.Side);
                float clock = Battle.Clock;
                for (int i = 0; i < s.Men.Count; i++)
                {
                    var m = s.Men[i];
                    Vector3 at = Land.On(m.At);
                    float shot = clock - m.Shot, strike = clock - m.Strike;
                    Color skin = Skins[m.Seed % Skins.Length];
                    if (s.Arm == Arm.Tank) { TankAt(at, m, paint, shot, s); continue; }
                    if (s.Arm == Arm.Gun) { GunAt(at, m, paint, shot, age); continue; }
                    bool horse = s.Arm == Arm.Horse;
                    float lean = strike < 0.4f ? Mathf.Sin(strike / 0.4f * Mathf.PI) * 24f : shot < 0.25f ? -9f * (1f - shot / 0.25f) : horse ? 0f : m.Walk * 7f;
                    float bob = horse ? Mathf.Abs(Mathf.Sin(m.Step * 0.5f)) * 0.22f * m.Walk : 0f;
                    var turn = Facing(m.Way) * Quaternion.Euler(-lean, 0f, horse ? Mathf.Sin(m.Step) * 2f * m.Walk : 0f);
                    string model = horse ? "rider/1/" + m.Seed % 4 : s.Arm == Arm.Spear ? "spear/1/" + m.Seed % 5 : s.Arm == Arm.Bow ? "archer/1/" + m.Seed % 5 : age == 0 ? "sword/1/" + m.Seed % 5 : age == 1 ? "musket/1/" + m.Seed % 5 : "soldier/1/" + m.Seed % 5;
                    army.Add(Models.Get(model), Matrix4x4.TRS(at + Vector3.up * bob, turn, Vector3.one * (Man * (0.95f + 0.02f * (m.Seed % 6)))), Color.Lerp(paint, m.Seed % 2 == 0 ? Color.white : Color.black, 0.1f * Rnd(m.Seed, 3)), skin, m.Step, m.Walk);
                    if (s.Arm == Arm.Foot && age > 0 && shot < (age == 1 ? 2.6f : 0.1f)) GunSmoke(at, m.Aim, shot, age, m.Seed);
                    if (horse && m.Walk > 0.5f) Dust(at, m.Way, 0.9f, m.Seed, 1);
                }
                Flag(q, s);
            }
            for (int q = Battle.Squads.Count; q < cloths.Count; q++) cloths[q].enabled = false;
        }

        private void GunSmoke(Vector3 at, Vector2 aim, float t, int age, int seed)
        {
            var way = new Vector3(aim.x, 0f, aim.y);
            Vector3 tip = at + Vector3.up * (1.45f * Man) + way * (1.3f * Man);
            if (t < 0.09f) puffs.Add(tip, age == 1 ? 0.8f : 0.55f, new Color(1f, 0.8f, 0.4f, 1f), 0f, 0);
            if (age == 1) puffs.Add(tip + way * (0.6f + t * 0.8f) + Vector3.up * (t * 0.5f), 0.55f + t * 0.75f, Lit(C("E9E6DF"), 0.62f * (1f - t / 2.6f)), 1f, 1, seed, t * 0.4f);
        }

        private void Dust(Vector3 at, Vector2 way, float size, int seed, int many)
        {
            if (Land.Kind == 1 && Battle.Plan.Land[Ways.Forest] > 0.7f) return;
            Color c = Land.Kind == 2 ? C("F4F8FC") : Land.Kind == 0 ? C("DDBE8C") : C("B9A57C");
            for (int k = 0; k < many + 1; k++)
            {
                float t = Mathf.Repeat(now * 1.1f + seed * 0.37f + k * 0.5f, 1f);
                puffs.Add(at - new Vector3(way.x, 0f, way.y) * (1.2f * size + t * 3.6f) + Vector3.up * (0.3f + t * 1.1f) * size, (0.5f + t * 1.5f) * size, Lit(c, 0.4f * (1f - t)), 1f, 1, seed + k);
            }
        }

        private void TankAt(Vector3 at, Battle.Man m, Color paint, float shot, Battle.Squad s)
        {
            string gun = Battle.Plan.Age == 2 ? "1/1" : "3/2", hull = Battle.Plan.Age == 2 ? "tankhull/1" : "tankhull/2";
            float kick = shot < 0.5f ? Mathf.Sin(Mathf.Clamp01(shot / 0.5f) * Mathf.PI) : 0f;
            var up = Land.Up(m.At);
            var tilt = Quaternion.FromToRotation(Vector3.up, up);
            var aim = new Vector3(m.Aim.x, 0f, m.Aim.y);
            float shiver = m.Walk * 0.03f * Mathf.Sin(now * 31f + m.Seed);
            at += Vector3.up * shiver - aim * (kick * 0.35f);
            const float size = 1.12f;
            army.Add(Models.Get(hull), Matrix4x4.TRS(at, tilt * Facing(m.Way), Vector3.one * size), paint, Color.white);
            army.Add(Models.Get("tankturret/" + gun), Matrix4x4.TRS(at, tilt * Facing(m.Aim), Vector3.one * size), paint, Color.white);
            if (m.Walk > 0.3f) Dust(at, m.Way, 1.9f, m.Seed, 2);
            Vector3 back = at - new Vector3(m.Way.x, 0f, m.Way.y) * 3.6f + Vector3.up;
            float e = Mathf.Repeat(now * 0.9f + m.Seed * 0.1f, 1f);
            puffs.Add(back + Vector3.up * e * 1.6f, 0.4f + e * 0.8f, Lit(C("4A4A4A"), 0.35f * (1f - e)), 1f, 1, m.Seed);
            if (shot < 1.6f) Bang(at + Vector3.up * 1.95f + aim * 5.6f, aim, shot, 1.25f, m.Seed);
        }

        private void GunAt(Vector3 at, Battle.Man m, Color paint, float shot, int age)
        {
            string model = age == 0 ? "catapult/1" : age == 1 ? "cannon/1" : "howitzer/1";
            float kick = shot < 0.7f ? Mathf.Sin(Mathf.Clamp01(shot / 0.7f) * Mathf.PI) : 0f;
            var aim = new Vector3(m.Aim.x, 0f, m.Aim.y);
            var side = new Vector3(aim.z, 0f, -aim.x);
            army.Add(Models.Get(model), Matrix4x4.TRS(at - aim * kick * (age == 0 ? 0f : 0.7f), Facing(m.Aim) * Quaternion.Euler(age == 0 ? kick * -9f : 0f, 0f, 0f), Vector3.one * (age == 0 ? 1.45f : 1.35f)), paint, Color.white);
            string who = age == 0 ? "archer/1/" : age == 1 ? "musket/1/" : "soldier/1/";
            for (int k = 0; k < 3; k++) // the men who load it
            {
                if (m.Health < 4f - k && k > 0) continue;
                Vector3 p = at + side * (k == 0 ? 2.1f : k == 1 ? -2.1f : 1.2f) - aim * (k == 2 ? 3.4f : 0.9f);
                p.y = Land.Height(p.x, p.z);
                army.Add(Models.Get(who + (m.Seed + k) % 5), Matrix4x4.TRS(p, Facing(m.Aim) * Quaternion.Euler(0f, k == 0 ? 60f : k == 1 ? -60f : 0f, 0f), Vector3.one * Man), paint, Skins[(m.Seed + k) % 5], m.Step + k, m.Walk);
            }
            if (age > 0 && shot < 2.2f) Bang(at + Vector3.up * (age == 1 ? 1.7f : 3.6f) + aim * (age == 1 ? 2.3f : 6f), aim, shot, 1.3f, m.Seed);
        }

        private void Bang(Vector3 tip, Vector3 way, float t, float size, int seed)
        {
            if (t < 0.13f)
            {
                puffs.Add(tip, 2.6f * size, new Color(1f, 0.75f, 0.35f, 0.95f), 0f, 0);
                puffs.Line(tip, tip + way * 3.4f * size, 0.7f * size, new Color(1f, 0.85f, 0.5f, 1f));
            }
            for (int k = 0; k < 3; k++)
            {
                float grow = Mathf.Sqrt(t + 0.02f);
                puffs.Add(tip + way * (k * 0.9f + grow * 2.2f) * size + Vector3.up * t * 0.7f, (0.6f + grow * 1.3f) * size, Lit(C("DAD5CA"), 0.55f * Mathf.Clamp01(1f - t / 1.6f)), 1f, 1, seed + k);
            }
        }

        // ---------- The flags ----------

        private void MakeFlags(string mine, string theirs)
        {
            const int wide = 10, high = 4;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var corners = new List<int>();
            for (int k = 0; k <= high; k++) for (int i = 0; i <= wide; i++) { points.Add(new Vector3(1.6f * i / wide, k / (float)high, 0f)); uv.Add(new Vector2(i / (float)wide, k / (float)high)); }
            for (int k = 0; k < high; k++) for (int i = 0; i < wide; i++) { int a = k * (wide + 1) + i, b = a + wide + 1; corners.Add(a); corners.Add(b); corners.Add(b + 1); corners.Add(a); corners.Add(b + 1); corners.Add(a + 1); }
            cloth = new Mesh { name = "flag", hideFlags = HideFlags.DontSave };
            cloth.SetVertices(points);
            cloth.SetUVs(0, uv);
            cloth.SetTriangles(corners, 0);
            cloth.RecalculateNormals();
            cloth.bounds = new Bounds(new Vector3(0.8f, 0.5f, 0f), Vector3.one * 3f);
            own.Add(cloth);
            for (int side = 0; side < 2; side++)
            {
                flags[side] = new Material(Solid.Find("Wars/Cloth")) { hideFlags = HideFlags.DontSave };
                var picture = FlagLibrary.Get(side == 0 ? mine : theirs);
                if (picture != null) flags[side].SetTexture("_MainTex", picture);
                own.Add(flags[side]);
            }
        }

        private void Flag(int q, Battle.Squad s)
        {
            while (cloths.Count <= q) { cloths.Add(Solid.Put(Stage.Root, cloth, flags[Battle.Squads[cloths.Count].Side], Vector3.zero, 0f, 2.1f)); cloths[cloths.Count - 1].enabled = false; }
            var r = cloths[q];
            var m = s.Men[0];
            r.enabled = true;
            Vector3 foot = Land.On(m.At - m.Way * 1.1f);
            float size = s.Arm == Arm.Tank || s.Arm == Arm.Horse ? 1.5f : 1.25f;
            army.Add(Models.Get("banner"), Matrix4x4.TRS(foot, Quaternion.identity, new Vector3(size, size, size)), Color.white, Color.white);
            r.transform.localPosition = foot + Vector3.up * 3.35f * size;
            r.transform.localRotation = Quaternion.Euler(0f, turn, 0f); // it always shows its picture
            r.transform.localScale = Vector3.one * 1.3f * size;
        }

        // ---------- Those who fell, and those who run home ----------

        private void Fallen()
        {
            int age = Battle.Plan.Age;
            foreach (var b in Battle.Bodies)
            {
                float t = Battle.Clock - b.Born;
                Color paint = PaintOf(b.Arm, b.Side);
                bool runs = b.Seed < 0;
                int seed = runs ? -b.Seed : b.Seed;
                if (runs)
                {
                    if (t > 7f) continue;
                    Vector2 p = b.At + b.Way * (t * (b.Arm == Arm.Horse ? 11f : 6f)) + new Vector2(Mathf.Sin(seed), 0f) * t * 1.5f;
                    string runner = b.Arm == Arm.Horse ? "rider/1/" + seed % 4 : b.Arm == Arm.Tank ? "tank/1/1" : b.Arm == Arm.Gun || age == 0 ? "archer/1/" + seed % 5 : age == 1 ? "musket/1/" + seed % 5 : "soldier/1/" + seed % 5;
                    army.Add(Models.Get(runner), Matrix4x4.TRS(Land.On(p), Facing(b.Way), Vector3.one * (Man * Mathf.Clamp01((7f - t) * 0.8f))), paint, Skins[seed % 5], t * 11f + seed, 1f);
                    continue;
                }
                if (b.Arm == Arm.Tank || b.Arm == Arm.Gun) { Wreck(b, t, age); continue; }
                if (t > 9f) continue;
                float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f)), sink = Mathf.Max(0f, t - 6.5f) * 0.4f;
                string model = b.Arm == Arm.Horse ? "rider/1/" + seed % 4 : b.Arm == Arm.Spear ? "spear/1/" + seed % 5 : b.Arm == Arm.Bow ? "archer/1/" + seed % 5 : age == 0 ? "sword/1/" + seed % 5 : age == 1 ? "musket/1/" + seed % 5 : "soldier/1/" + seed % 5;
                var fall = b.Arm == Arm.Horse ? Quaternion.Euler(0f, 0f, down * 84f) : Quaternion.Euler(seed % 2 == 0 ? down * 86f : -down * 84f, 0f, (Rnd(seed, 5) - 0.5f) * 30f * down);
                army.Add(Models.Get(model), Matrix4x4.TRS(Land.On(b.At, 0.22f * down - sink), Facing(b.Way) * fall, Vector3.one * Man), Color.Lerp(paint, Color.black, 0.15f), Skins[seed % 5]);
            }
        }

        private void Wreck(Battle.Body b, float t, int age)
        {
            Vector3 at = Land.On(b.At);
            string model = b.Arm == Arm.Tank ? (age == 2 ? "tank/1/1" : "tank/3/2") : age == 0 ? "catapult/1" : age == 1 ? "cannon/1" : "howitzer/1";
            float tip = Mathf.Clamp01(t * 3f);
            army.Add(Models.Get(model), Matrix4x4.TRS(at - Vector3.up * 0.15f, Facing(b.Way) * Quaternion.Euler(0f, 0f, tip * (b.Arm == Arm.Tank ? 5f : 17f)), Vector3.one * (b.Arm == Arm.Tank ? 1.12f : 1.35f)), Color.Lerp(team[b.Side], C("1C1A18"), 0.86f * tip), Color.white);
            if (age == 0 || t > 60f) return;
            float strong = Mathf.Clamp01((60f - t) / 20f) * (b.Arm == Arm.Tank ? 1f : 0.5f);
            for (int k = 0; k < 7; k++) // black smoke that the wind takes along
            {
                float u = Mathf.Repeat(now * 0.22f + k / 7f + b.Seed * 0.13f, 1f);
                puffs.Add(at + new Vector3(u * u * 7f, 1.6f + u * 13f, 0f), 0.9f + u * 3.6f, Lit(C("26231F"), 0.72f * strong * (1f - u)), 1f, 1, k + b.Seed);
            }
            for (int k = 0; k < 4; k++)
            {
                float u = Mathf.Repeat(now * 1.3f + k * 0.25f, 1f);
                puffs.Add(at + new Vector3((Rnd(b.Seed, k) - 0.5f) * 1.8f, 1.3f + u * 2.2f, (Rnd(b.Seed, k + 9) - 0.5f) * 2.4f), 1.1f * (1f - u * 0.6f) * strong + 0.1f, new Color(1f, 0.5f - 0.25f * u, 0.12f, (1f - u) * 0.9f * strong), 0.1f, 1, k);
            }
        }

        // ---------- What flies ----------

        private void Flying()
        {
            int age = Battle.Plan.Age;
            foreach (var b in Battle.Shots)
            {
                float t = Mathf.Clamp01((Battle.Clock - b.Born) / b.Time);
                Vector3 from = Land.On(b.From, b.Arm == Arm.Tank ? 2.2f : b.Arm == Arm.Gun ? 2.4f : 1.8f), to = Land.On(b.To, b.Blast > 0f ? 0.3f : 1.2f);
                Vector3 At(float u) => Vector3.Lerp(from, to, u) + Vector3.up * (4f * b.High * u * (1f - u));
                Vector3 p = At(t), q = At(Mathf.Max(0f, t - 0.04f));
                if (b.Arm == Arm.Bow)
                {
                    if (t > 0f && t < 1f) army.Add(Models.Get("arrow"), Matrix4x4.TRS(p, Quaternion.LookRotation(q - p + Vector3.up * 0.0001f), Vector3.one * 1.2f), Color.white, Color.white);
                    continue;
                }
                if (b.Arm == Arm.Foot)
                {
                    if (age >= 2) puffs.Line(At(Mathf.Max(0f, t - 0.35f)), p, 0.09f, new Color(1f, 0.82f, 0.4f, 0.9f));
                    continue;
                }
                if (b.Arm == Arm.Tank) { puffs.Line(At(Mathf.Max(0f, t - 0.3f)), p, 0.22f, new Color(1f, 0.75f, 0.35f, 1f)); puffs.Add(p, 0.7f, new Color(1f, 0.8f, 0.45f, 1f), 0f, 0); continue; }
                army.Add(Models.Get(age == 0 ? "rock/2/1" : "ball"), Matrix4x4.TRS(p, Quaternion.Euler(now * 300f, 0f, 0f), Vector3.one * (age == 0 ? 0.42f : age == 1 ? 1.4f : 1.7f)), Color.white, Color.white);
                if (age > 0) puffs.Line(At(Mathf.Max(0f, t - 0.12f)), p, 0.16f, Lit(C("D8D4CC"), 0.4f), 1f);
            }
        }

        private void Blasts(float dt)
        {
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            foreach (var b in Battle.Booms)
            {
                float t = Battle.Clock - b.Born, big = b.Big;
                Vector3 at = Land.On(b.At);
                if (b.Born > scarSeen)
                {
                    scarSeen = b.Born;
                    scars[scarCount++ % scars.Length] = new Vector4(b.At.x, b.At.y, big * 2.6f, b.Fire ? 0.5f : 0.3f);
                    shake = Mathf.Min(1f, shake + 0.22f * big * Mathf.Clamp01(60f / (Stage.Cam.transform.position - at).magnitude));
                }
                float e = 1f - Mathf.Exp(-t * 5f);
                Color earth = Land.Kind == 0 ? C("C9A36B") : Land.Kind == 1 ? C("6E5A40") : C("D7DEE6");
                for (int k = 0; k < 9; k++) // earth that is thrown up
                {
                    float a = k * 2.4f + b.At.x, up = 0.7f + Rnd(k, (int)(b.At.y * 7f)), away = e * (1.2f + 2.6f * Rnd(k, 5)) * big;
                    float y = Mathf.Max(0f, (6.5f * up * t - 5.5f * t * t) * big);
                    if (t < 1.3f) puffs.Add(at + new Vector3(Mathf.Cos(a) * away, 0.4f + y, Mathf.Sin(a) * away), (0.55f + t) * big, Lit(earth, 0.85f * (1f - t / 1.3f)), 1f, 1, k);
                }
                for (int k = 0; k < 7; k++) // the smoke that stays
                {
                    float a = k * 0.9f + b.At.y, u = Mathf.Clamp01(t / 4f);
                    puffs.Add(at + new Vector3(Mathf.Cos(a) * (0.6f + e) * big + t * 0.6f, (0.6f + k * 0.35f * e + t * 1.3f) * big, Mathf.Sin(a) * (0.6f + e) * big), (0.8f + e * 1.5f + t * 0.5f) * big, Lit(b.Fire ? Color.Lerp(C("2B2826"), C("8E877D"), u) : earth, (b.Fire ? 0.75f : 0.5f) * (1f - u) * (1f - u)), 1f, 1, k + (int)b.At.x);
                }
                if (!b.Fire) continue;
                if (t < 0.16f) { puffs.Add(at + Vector3.up * big, 6.5f * big, new Color(1f, 0.85f, 0.55f, 1f - t / 0.16f), 0f, 0); puffs.Flat(at + Vector3.up * 0.3f, 11f * big, 11f * big, new Color(1f, 0.7f, 0.35f, 0.8f * (1f - t / 0.16f))); }
                if (t < 0.7f)
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.05f + b.At.x * 3f, u = t / 0.7f;
                        puffs.Add(at + new Vector3(Mathf.Cos(a) * e * 1.5f, 0.7f + e * (1.1f + 0.5f * Rnd(k, 3)) + u, Mathf.Sin(a) * e * 1.5f) * big, (1.7f - 0.9f * u) * big, new Color(1f, 0.62f - 0.35f * u, 0.18f - 0.1f * u, 1f - u), 0.25f, 1, k);
                    }
                if (t < 0.55f)
                    for (int k = 0; k < 8; k++) // sparks
                    {
                        float a = k * 0.785f + b.At.y;
                        var way = new Vector3(Mathf.Cos(a), 0.6f + Rnd(k, 7), Mathf.Sin(a));
                        Vector3 p = at + way * (t * 13f * big) + Vector3.down * (t * t * 7f);
                        puffs.Line(p, p - way * 0.9f * big, 0.1f, new Color(1f, 0.7f, 0.3f, 1f - t / 0.55f));
                    }
            }
        }

        // Planes that come to help. They fly over the place at the moment when the bombs come down.
        private void Planes()
        {
            int age = Battle.Plan.Age;
            foreach (var s in Battle.Strikes)
            {
                float t = Battle.Clock - s.Lands;
                if (t < 0f)
                {
                    Color c = s.Side == 0 ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.35f, 0.25f);
                    float r = 9f + Mathf.Sin(now * 9f) * 0.8f;
                    float a = -Mathf.Atan2(s.Way.y, s.Way.x) * Mathf.Rad2Deg;
                    puffs.Flat(Land.On(s.At, 1.2f), 24f, r, new Color(c.r, c.g, c.b, 0.85f), a, 0f, 2);
                }
                if (t < -3.6f || t > 5f) continue;
                var way = new Vector3(s.Way.x, 0f, s.Way.y);
                var side = new Vector3(-s.Way.y, 0f, s.Way.x);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = new Vector3(s.At.x, 27f + k * 3f, s.At.y) + way * ((t + 0.25f) * 62f - k * 9f) + side * (k * 13f - 6f) + Vector3.up * Mathf.Max(0f, t) * Mathf.Max(0f, t) * 2.2f;
                    var turned = Quaternion.LookRotation(-(way + Vector3.up * Mathf.Max(0f, t) * 0.08f)) * Quaternion.Euler(0f, 0f, Mathf.Sin(now * 2f + k) * 7f);
                    army.Add(Models.Get(age == 2 ? "bomber" : "jet"), Matrix4x4.TRS(p, turned, Vector3.one * (age == 2 ? 1.25f : 1.5f)), Color.Lerp(team[s.Side], C("8C9296"), 0.45f), Color.white);
                    foreach (int w in new[] { -1, 1 }) puffs.Line(p - way * 5f + side * w * 1f, p - way * 34f + side * w * 1f, 0.45f, new Color(1f, 1f, 1f, 0.3f), 0.8f);
                }
                if (t > -0.75f && t < 0.6f)
                    for (int k = 0; k < 7; k++)
                    {
                        float u = (t + 0.75f - k * 0.09f) / 0.75f;
                        if (u < 0f || u > 1f) continue;
                        Vector2 g = s.At + s.Way * ((k - 3) * 6.5f - (1f - u) * 14f);
                        army.Add(Models.Get("bomb"), Matrix4x4.TRS(Land.On(g, 25f * (1f - u * u)), Quaternion.LookRotation(Vector3.up * u - way * (1.2f - u)), Vector3.one * 1.5f), Color.white, Color.white);
                    }
            }
        }

        // ---------- Marks on the ground ----------

        private void Marks()
        {
            for (int i = 0; i < Mathf.Min(scarCount, scars.Length); i++)
            {
                var s = scars[i];
                puffs.Flat(Land.On(new Vector2(s.x, s.y), 0.25f), s.z, s.z, new Color(0.05f, 0.04f, 0.03f, s.w), 0f, 1f, 0);
            }
        }

        private static float WideOf(Battle.Squad s) => s.Kind.Apart > 5f ? 13f : s.Arm == Arm.Horse ? 11f : 9.5f;

        private void Orders()
        {
            foreach (var s in Battle.Squads)
            {
                if (!s.Alive) continue;
                bool chosen = Chosen.Contains(s);
                float r = WideOf(s);
                Vector3 at = Land.On(s.At - s.Way * 2f, 0.7f);
                Color c = s.Side == 0 ? new Color(0.35f, 0.75f, 1f, 0.2f) : new Color(1f, 0.25f, 0.2f, 0.26f);
                if (chosen) c = new Color(1f, 0.88f, 0.35f, 0.95f);
                puffs.Flat(at, r, r, c, 0f, 0f, 2);
                if (!chosen || s.Order == Order.Hold) continue;
                Vector2 goal = s.Order == Order.Attack && s.Target != null ? s.Target.At : s.Goal, way = goal - s.At;
                Color line = s.Order == Order.Attack ? new Color(1f, 0.35f, 0.2f, 0.9f) : new Color(1f, 0.9f, 0.4f, 0.9f);
                float length = way.magnitude;
                for (float d = r + Mathf.Repeat(now * 5f, 4f); d < length - 2f; d += 4f) puffs.Flat(Land.On(s.At + way / length * d, 0.8f), 0.85f, 0.85f, line);
                float beat = 3.4f + Mathf.Sin(now * 6f) * 0.4f;
                puffs.Flat(Land.On(goal, 0.8f), beat, beat, line, 0f, 0f, 2);
            }
            if (!(Aim is Vector2 a)) return;
            float turned = -Mathf.Atan2(0.28f, 0.96f) * Mathf.Rad2Deg, wave = 1f + 0.05f * Mathf.Sin(now * 7f);
            puffs.Flat(Land.On(a, 1f), Battle.Planes ? 24f * wave : 11f * wave, (Battle.Planes ? 9f : 11f) * wave, new Color(1f, 0.55f, 0.2f, 1f), Battle.Planes ? turned : 0f, 0f, 2);
            puffs.Flat(Land.On(a, 1f), Battle.Planes ? 22f : 10f, Battle.Planes ? 8f : 10f, new Color(1f, 0.45f, 0.15f, 0.25f), Battle.Planes ? turned : 0f);
        }

        // ---------- Weather ----------

        private void Weather()
        {
            if (Land.Kind != 2 && !(Land.Kind == 0 && Battle.Plan.Seed % 3 == 0)) return;
            bool sand = Land.Kind == 0;
            Vector3 eye = Stage.Cam.transform.position + Stage.Cam.transform.forward * 42f;
            int n = Stage3D.Slow > 0 || !Stage3D.Strong ? 60 : sand ? 40 : 190;
            for (int i = 0; i < n; i++)
            {
                float fall = sand ? 0.4f : 3.4f + 2f * Rnd(i, 1), wind = sand ? 16f : 2.2f;
                var p = new Vector3(Rnd(i, 2) * 90f + now * wind, -now * fall + Rnd(i, 3) * 50f, Rnd(i, 4) * 90f);
                p = new Vector3(Mathf.Repeat(p.x - eye.x, 90f) - 45f, Mathf.Repeat(p.y - eye.y, 50f) - 25f, Mathf.Repeat(p.z - eye.z, 90f) - 45f) + eye;
                if (sand) puffs.Add(p, 6f, Lit(C("E2C28E"), 0.1f), 1f, 1, i);
                else puffs.Add(p, 0.13f, Lit(Color.white, 0.9f), 1f, 0);
            }
        }

        // ---------- Sounds ----------

        private float nextGun, nextSword, nextBow, nextBig;
        private int boomsHeard, strikesHeard;
        private float boomAt = -1f;

        private void Hear()
        {
            float near = Mathf.Clamp(95f / far, 0.45f, 1f);
            float Pan() => UnityEngine.Random.Range(-0.6f, 0.6f);
            if (Battle.HeardGuns > 0 && now > nextGun) { WarSound.InBattle(Battle.Plan.Age == 1 ? "rifle" : UnityEngine.Random.value < 0.4f ? "gun" : "rifle", 4, 0.2f * near * Mathf.Min(1.5f, 0.7f + Battle.HeardGuns * 0.1f), Pan()); nextGun = now + UnityEngine.Random.Range(0.07f, 0.2f); }
            if (Battle.HeardSwords > 0 && now > nextSword) { WarSound.InBattle("sword", 6, 0.22f * near, Pan()); nextSword = now + UnityEngine.Random.Range(0.08f, 0.26f); }
            if (Battle.HeardArrows > 0 && now > nextBow) { WarSound.InBattle("arrows", 3, 0.32f * near, Pan()); nextBow = now + 0.45f; }
            if (Battle.HeardCannons > 0 && now > nextBig) { WarSound.InBattle(Battle.Plan.Age == 0 ? "thud" : "cannon", 3, 0.42f * near, Pan()); nextBig = now + 0.22f; }
            Battle.HeardGuns = Battle.HeardSwords = Battle.HeardArrows = Battle.HeardCannons = 0;
            float last = boomAt;
            foreach (var b in Battle.Booms) if (b.Born > last) { if (b.Born > boomAt + 0.06f) WarSound.InBattle(!b.Fire ? "thud" : b.Big > 2f ? "bigboom" : "boom", !b.Fire ? 3 : b.Big > 2f ? 2 : 4, 0.5f * near, Pan()); boomAt = b.Born; }
            if (Battle.Strikes.Count > strikesHeard) { strikesHeard = Battle.Strikes.Count; WarSound.InBattle("rocket", 2, 0.55f, Pan()); }
        }

        // ---------- The camera ----------

        private Vector2 spot = new Vector2(0f, -26f), spotGoal = new Vector2(0f, -26f);
        private float far = 150f, farGoal = 99f, turn, turnGoal, tilt, tiltGoal;
        private bool held;
        private Vector2 heldAt, heldGround;

        /// <summary>True while (and just after) the player moved the view with the left button, so it is not a click.</summary>
        public bool Dragged { get; private set; }

        /// <summary>For pictures: puts the camera somewhere at once.</summary>
        public void Look(float x, float z, float distance, float turned = 0f, float tilted = 0f)
        {
            spot = spotGoal = new Vector2(x, z);
            far = farGoal = distance;
            turn = turnGoal = turned;
            tilt = tiltGoal = tilted;
            shake = 0f;
            Place();
        }

        public void FlyTo(Vector2 at) => spotGoal = at;

        private void Place()
        {
            var cam = Stage.Cam;
            float close = Mathf.InverseLerp(18f, 170f, far), down = Mathf.Clamp(Mathf.Lerp(11f, 41f, Mathf.Pow(close, 0.8f)) + tilt, 5f, 80f);
            cam.fieldOfView = Mathf.Lerp(46f, 38f, close);
            cam.transform.rotation = Quaternion.Euler(down, turn, 0f);
            Vector3 at = Land.On(spot, 2f) - cam.transform.forward * far;
            at.y = Mathf.Max(at.y, Land.Height(at.x, at.z) + 3f);
            if (shake > 0.01f) at += new Vector3(Mathf.PerlinNoise(now * 23f, 0f) - 0.5f, Mathf.PerlinNoise(0f, now * 23f) - 0.5f, 0f) * (shake * 0.9f);
            cam.transform.position = at;
            cam.nearClipPlane = Mathf.Max(0.5f, far * 0.12f);
            cam.farClipPlane = 2800f;
        }

        public bool GroundAt(Vector2 pixel, out Vector2 p)
        {
            var ray = Stage.Cam.ScreenPointToRay(pixel);
            p = Vector2.zero;
            if (ray.direction.y > -0.02f) return false;
            float t = -ray.origin.y / ray.direction.y;
            for (int i = 0; i < 4; i++) // hills: step to the real height
            {
                Vector3 at = ray.GetPoint(t);
                p = new Vector2(at.x, at.z);
                t = (Land.Height(p.x, p.y) - ray.origin.y) / ray.direction.y;
            }
            return t < 700f;
        }

        private void MoveCamera(float dt)
        {
            if (Application.isPlaying) Hands(dt);
            float quick = 1f - Mathf.Exp(-(held ? 16f : 6f) * dt);
            spot = Vector2.Lerp(spot, spotGoal, quick);
            far = Mathf.Lerp(far, farGoal, 1f - Mathf.Exp(-4f * dt));
            turn = Mathf.LerpAngle(turn, turnGoal, quick);
            tilt = Mathf.Lerp(tilt, tiltGoal, quick);
            Place();
        }

        private void Hands(float dt)
        {
            Vector2 pointer = GameInput.PointerScreen, moved = GameInput.PointerDelta;
            bool blocked = Blocked != null && Blocked();
            if (GameInput.ClickPressed) { held = !blocked && GroundAt(pointer, out heldGround); heldAt = pointer; Dragged = false; }
            if (!GameInput.ClickHeld) held = false;
            if (held && (pointer - heldAt).sqrMagnitude > 140f) Dragged = true;
            if (held && Dragged && GroundAt(pointer, out Vector2 at)) { spotGoal += Vector2.ClampMagnitude(heldGround - at, 40f); spot = spotGoal; }
            if (!blocked && GameInput.DragHeld)
            {
                if (GameInput.ByTouch) { spotGoal -= Along(moved) * (far * 0.7f / Mathf.Max(1, Screen.height)); turnGoal += GameInput.Twist; }
                else { turnGoal += moved.x * 0.16f; tiltGoal = Mathf.Clamp(tiltGoal - moved.y * 0.12f, -24f, 40f); }
            }
            if (!GameInput.Typing && GameInput.Move != Vector2.zero) spotGoal += Along(GameInput.Move) * (far * 0.75f * dt);
            float wheel = blocked ? 0f : GameInput.Scroll;
            if (Mathf.Abs(wheel) > 0.001f)
            {
                float to = Mathf.Clamp(farGoal * Mathf.Pow(0.88f, wheel), 18f, 170f);
                if (GroundAt(pointer, out Vector2 p) && to < farGoal) spotGoal = Vector2.Lerp(p, spotGoal, to / farGoal);
                farGoal = to;
            }
            spotGoal = new Vector2(Mathf.Clamp(spotGoal.x, -Battle.Wide, Battle.Wide), Mathf.Clamp(spotGoal.y, -Battle.Deep, Battle.Deep));
        }

        private Vector2 Along(Vector2 screen) { float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); return new Vector2(screen.x * c + screen.y * s, -screen.x * s + screen.y * c); }

        /// <summary>Where a place of the field is in the window.</summary>
        public bool OnScreen(Vector3 p, out Vector2 gui)
        {
            Vector3 s = Stage.Cam.WorldToScreenPoint(p);
            gui = new Vector2(s.x / Ui.Scale, (Screen.height - s.y) / Ui.Scale);
            return s.z > 0f && gui.x > -60f && gui.y > -40f && gui.x < Ui.Width + 60f && gui.y < Ui.Height + 40f;
        }

        /// <summary>The group at this place of the screen, or null.</summary>
        public Battle.Squad At(Vector2 pixel)
        {
            Battle.Squad best = null;
            float most = Mathf.Max(34f, Screen.height * 0.04f);
            most *= most;
            foreach (var s in Battle.Squads)
            {
                if (!s.Alive) continue;
                foreach (var m in s.Men)
                {
                    Vector3 p = Stage.Cam.WorldToScreenPoint(Land.On(m.At, 1.4f));
                    if (p.z <= 0f) continue;
                    float d = ((Vector2)p - pixel).sqrMagnitude;
                    if (d < most) { most = d; best = s; }
                }
            }
            return best;
        }
    }
}
