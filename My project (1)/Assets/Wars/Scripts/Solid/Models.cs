using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// All 3D models of the game. Each one is built from simple forms when it is needed for the first time, so there are no model files.
    /// The front looks at -z, the ground is at y = 0, and everything is in metres. A name can have a look and a number behind it: "clinic/2/5" is look 2, kind 5.
    /// </summary>
    public static partial class Models
    {
        private static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

        public static Mesh Get(string name)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            var parts = name.Split('/');
            int look = parts.Length > 1 ? int.Parse(parts[1]) : 1, seed = parts.Length > 2 ? int.Parse(parts[2]) : 0;
            var s = new Shape();
            if (All.TryGetValue(parts[0], out var build)) build(s, look, seed);
            else { Debug.LogWarning("[Wars] There is no model " + name); s.Use(Color.magenta).Box(0f, 0f, 0f, 4f, 4f, 4f); }
            tops[name] = s.Tops.ToArray();
            return made[name] = s.Done(name);
        }

        private static readonly Dictionary<string, Vector4[]> tops = new Dictionary<string, Vector4[]>();
        /// <summary>The tops of the chimneys of a model, where smoke comes out; w = how much.</summary>
        public static Vector4[] Tops(string name) { Get(name); return tops[name]; }

        public static bool Has(string name) => All.ContainsKey(name);

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        private static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
        private static Color Dark(Color c, float by = 0.25f) => Color.Lerp(c, Color.black, by);
        private static Color Light(Color c, float by = 0.25f) => Color.Lerp(c, Color.white, by);
        private static float Rnd(int seed, int k) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f + k * 78.233f) * 43758.547f, 1f);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly Color Wood = C("A06C3E"), DarkWood = C("6B4527"), DoorWood = C("6E4224"), Mud = C("D2A46C"), Bricks = C("C06A4B"), Stone = C("B4B1AA"), Plaster = C("F2E8D5"), Steel = C("8894A2"),
            White = C("F7F5F0"), Black = C("25272B"), Concrete = C("C3C5C6"), Leaf1 = C("5FA544"), Leaf2 = C("7DBB4E"), Pine1 = C("3F7D4B"), Olive = C("7B8A5E"), Yellow = C("F2B92E"), RedPaint = C("D8473D"), BluePaint = C("3D7FC1"),
            Grass = C("7FB04F"), Earth = C("9A7148"), WarmLamp = C("FFC66B"), GlassTint = C("9CCBE6"), Asphalt = C("5C6068"), Paving = C("CFC8BC"), SnowWhite = C("F2F7FC"), Gold = C("F3C445");

        private static readonly Color[] Roofs = { C("C4563D"), C("A84632"), C("8A5A44"), C("5E6F80"), C("B5713A"), C("7A4B52") };
        private static readonly Color[] HouseWalls = { C("C06A4B"), C("F2E3C6"), C("E9D2B0"), C("D98F6B"), C("DDE5EA"), C("E8C9A0"), C("C8D7C0") };

        private static readonly Dictionary<string, Action<Shape, int, int>> All = new Dictionary<string, Action<Shape, int, int>>();

        static Models()
        {
            AddHomes();
            AddPlaces();
            AddArmy();
            AddNature();
            AddMovers();
            AddSmall();
            AddBattle();
            AddTown();
        }

        // ---------- Parts that many buildings share ----------

        // The piece of land a building stands on: a low pavement or a garden with a fence.
        private static void Lot(Shape s, float wide, float deep, Color c, Mat mat = Mat.Pavement, float high = 0.12f)
        {
            s.Use(c, mat).Flat(0f, high, 0f, wide, deep);
            s.Use(Dark(c, 0.15f)).Box(0f, 0f, 0f, wide, high, deep, false);
        }

        private static void Fence(Shape s, float wide, float deep, float gate, Color c, float high = 0.9f)
        {
            s.Use(c);
            void Side(Vector3 a, Vector3 b)
            {
                float length = (b - a).magnitude;
                int posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f));
                for (int i = 0; i <= posts; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)posts); s.Box(p.x, 0f, p.z, 0.14f, high, 0.14f); }
                s.Beam(a + Vector3.up * high * 0.45f, b + Vector3.up * high * 0.45f, 0.08f);
                s.Beam(a + Vector3.up * high * 0.85f, b + Vector3.up * high * 0.85f, 0.08f);
            }
            float w = wide / 2f, d = deep / 2f;
            Side(V(-w, 0f, -d), V(-w, 0f, d));
            Side(V(w, 0f, d), V(w, 0f, -d));
            Side(V(-w, 0f, d), V(w, 0f, d));
            if (gate < wide) { Side(V(-w, 0f, -d), V(-gate / 2f, 0f, -d)); Side(V(gate / 2f, 0f, -d), V(w, 0f, -d)); }
        }

        private static void Hedge(Shape s, float x, float z, float wide, float deep, float high = 0.8f, int seed = 1)
        {
            int along = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(wide, deep) / 1.1f));
            for (int i = 0; i < along; i++)
            {
                float t = (i + 0.5f) / along - 0.5f;
                s.Use(i % 2 == 0 ? Leaf1 : C("6BAF4A"), Mat.Leaf).Blob(x + (wide > deep ? t * wide : 0f), high * 0.45f, z + (wide > deep ? 0f : t * deep), 0.72f, high * 0.62f, 0.72f, 0.16f, seed + i, -0.7f);
            }
        }

        private static void Bush(Shape s, float x, float z, float size, Color c, int seed = 1) => s.Use(c, Mat.Leaf).Blob(x, size * 0.45f, z, size * 0.75f, size * 0.6f, size * 0.75f, 0.2f, seed, -0.7f);

        private static void Flowers(Shape s, float x, float z, float wide, float deep, int count, int seed)
        {
            Color[] colors = { C("F25C54"), C("F7B32B"), C("F7F7FF"), C("E377C2"), C("8E7CC3") };
            for (int i = 0; i < count; i++)
            {
                float px = x + (Rnd(seed, i) - 0.5f) * wide, pz = z + (Rnd(seed, i + 50) - 0.5f) * deep;
                s.Use(Leaf1, Mat.Leaf).Box(px, 0.1f, pz, 0.07f, 0.32f, 0.07f);
                s.Use(colors[(i + seed) % colors.Length]).Blob(px, 0.48f, pz, 0.14f, 0.1f, 0.14f, 0f, i);
            }
        }

        private static void SmallTree(Shape s, float x, float z, float size, int seed)
        {
            s.Push(x, 0.05f, z, seed * 40f, size);
            Tree(s, seed);
            s.Pop();
        }

        private static void Chimney(Shape s, float x, float y, float z, float high, Color c, float wide = 0.7f)
        {
            s.Use(c, Mat.Brick).Box(x, y, z, wide, high, wide);
            s.Use(Dark(c, 0.3f)).Box(x, y + high, z, wide + 0.18f, 0.18f, wide + 0.18f, true, true);
            s.Top(x, y + high + 0.2f, z, 0.5f);
        }

        // A tall round chimney with red and white rings.
        private static void Stack(Shape s, float x, float y, float z, float r, float high, Color c, bool rings)
        {
            s.Use(c, Mat.Brick).Cylinder(x, y, z, r, r * 0.72f, high, 12);
            s.Use(C("3A3A3D")).Disc(x, y + high + 0.02f, z, r * 0.6f, 12);
            s.Top(x, y + high, z, 1.4f);
            if (!rings) return;
            s.Use(RedPaint).Cylinder(x, y + high * 0.82f, z, r * 0.79f, r * 0.76f, high * 0.07f, 12, false);
            s.Use(White).Cylinder(x, y + high * 0.89f, z, r * 0.78f, r * 0.75f, high * 0.05f, 12, false);
            s.Use(RedPaint).Cylinder(x, y + high * 0.94f, z, r * 0.77f, r * 0.74f, high * 0.062f, 12, false);
        }

        // A roof with an edge around it, boxes for the air and sometimes a water tank: makes flat roofs less empty.
        private static void FlatRoof(Shape s, float x, float y, float z, float wide, float deep, Color edge, int seed)
        {
            s.Use(Dark(edge, 0.12f)).Flat(x, y + 0.02f, z, wide, deep);
            s.Use(edge);
            s.Box(x, y, z - deep / 2f, wide + 0.3f, 0.55f, 0.3f, true, true).Box(x, y, z + deep / 2f, wide + 0.3f, 0.55f, 0.3f, true, true);
            s.Box(x - wide / 2f, y, z, 0.3f, 0.55f, deep, true, true).Box(x + wide / 2f, y, z, 0.3f, 0.55f, deep, true, true);
            for (int i = 0; i < 3; i++)
            {
                float px = x + (Rnd(seed, i) - 0.5f) * (wide - 2.4f), pz = z + (Rnd(seed, i + 9) - 0.5f) * (deep - 2.4f), size = 0.8f + Rnd(seed, i + 20) * 0.7f;
                s.Use(C("D5D8DA"), Mat.Ribs).Box(px, y, pz, size * 1.3f, size * 0.8f, size);
            }
        }

        private static void Awning(Shape s, float x, float y, float z, float wide, float deep, Color a, Color b, int stripes)
        {
            float each = wide / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float x0 = x - wide / 2f + i * each, x1 = x0 + each;
                s.Use(i % 2 == 0 ? a : b).Quad(V(x0, y - deep * 0.32f, z - deep), V(x0, y, z), V(x1, y, z), V(x1, y - deep * 0.32f, z - deep));
                s.Quad(V(x0, y - deep * 0.32f - 0.26f, z - deep), V(x0, y - deep * 0.32f, z - deep), V(x1, y - deep * 0.32f, z - deep), V(x1, y - deep * 0.32f - 0.26f, z - deep));
                s.Quad(V(x1, y - deep * 0.32f - 0.02f, z - deep), V(x1, y - 0.02f, z), V(x0, y - 0.02f, z), V(x0, y - deep * 0.32f - 0.02f, z - deep));
            }
        }

        // A white dish that listens to the sky. It is open in front, so both sides are drawn.
        private static void Dish(Shape s, float x, float y, float z, float r, float turn)
        {
            s.Use(C("C9D0D6"), Mat.Metal).Cylinder(x, y, z, r * 0.12f, r * 0.09f, r * 1.2f, 8);
            s.Push(new Vector3(x, y + r * 1.35f, z), Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(-52f, 0f, 0f), Vector3.one);
            s.Use(White).Turned(0f, 0f, 16, r * 0.05f, 0f, r * 0.62f, r * 0.16f, r, r * 0.5f);
            s.Use(C("DCE3E8")).Turned(0f, 0f, 16, r, r * 0.5f, r * 0.62f, r * 0.17f, r * 0.05f, r * 0.01f);
            s.Use(C("7D8892"), Mat.Metal);
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2f / 3f; s.Beam(V(Mathf.Cos(a) * r * 0.9f, r * 0.42f, Mathf.Sin(a) * r * 0.9f), V(0f, r * 0.95f, 0f), r * 0.04f); }
            s.Ball(0f, r * 0.95f, 0f, r * 0.1f, r * 0.1f, r * 0.1f, 7).Pop();
        }

        // A street lamp.
        private static void LampPost(Shape s, float x, float z, float turn)
        {
            s.Push(x, 0f, z, turn);
            s.Use(C("4A5058"), Mat.Metal).Cylinder(0f, 0f, 0f, 0.16f, 0.1f, 5.2f, 6);
            s.Beam(V(0f, 5.1f, 0f), V(0f, 5.5f, -1.5f), 0.12f);
            s.Box(0f, 5.36f, -1.7f, 0.4f, 0.16f, 0.8f, true, true);
            s.Use(WarmLamp, Mat.Lamp, 2.6f).Box(0f, 5.28f, -1.7f, 0.32f, 0.08f, 0.66f, true, true);
            s.Pop();
        }

        private static void Star(Shape s, float x, float y, float z, float size, Color c)
        {
            s.Use(c);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI * 0.4f, b = a + Mathf.PI * 0.2f, d = a - Mathf.PI * 0.2f;
                Vector3 P(float w, float r) => V(x + Mathf.Cos(w) * r, y + Mathf.Sin(w) * r, z);
                s.Tri(P(b, size * 0.42f), P(a, size), P(d, size * 0.42f));
                s.Tri(P(b, size * 0.42f), P(d, size * 0.42f), V(x, y, z));
            }
        }

        // A green cross on a wall.
        private static void Cross(Shape s, float x, float y, float z, float size, Color c)
        {
            s.Use(White).Box(x, y - size * 0.5f, z + 0.04f, size, size, 0.1f, true, true);
            s.Use(c, Mat.Lamp, 1.3f).Box(x, y - size * 0.36f, z - 0.02f, size * 0.26f, size * 0.72f, 0.12f, true, true);
            s.Box(x, y - size * 0.13f, z - 0.02f, size * 0.72f, size * 0.26f, 0.12f, true, true);
        }

        private static void Crate(Shape s, float x, float y, float z, float size, Color c) => s.Use(c, Mat.Planks).Box(x, y, z, size, size * 0.85f, size);

        private static void Barrel(Shape s, float x, float y, float z, Color c) { s.Use(c, Mat.Metal).Cylinder(x, y, z, 0.36f, 0.36f, 1f, 9); s.Use(Dark(c, 0.3f)).Cylinder(x, y + 0.48f, z, 0.38f, 0.38f, 0.08f, 9, false); }

        private static void Sandbags(Shape s, float x, float z, float wide, int rows)
        {
            for (int r = 0; r < rows; r++)
            {
                int count = Mathf.RoundToInt(wide / 0.85f) - r % 2;
                for (int i = 0; i < count; i++) s.Use(Mix(C("CDB98C"), C("B7A274"), Rnd(r, i))).Blob(x + (i - (count - 1) / 2f) * 0.85f, 0.2f + r * 0.32f, z, 0.5f, 0.21f, 0.32f, 0.05f, i + r * 5);
            }
        }

        // The iron grid of cranes and high masts.
        private static void Mast(Shape s, float x, float y, float z, float wide, float high, int steps, Color c, float thick = 0.12f)
        {
            float w = wide / 2f, each = high / steps;
            s.Use(c, Mat.Metal);
            foreach (float a in new[] { -w, w }) foreach (float b in new[] { -w, w }) s.Box(x + a, y, z + b, thick, high, thick);
            for (int i = 0; i < steps; i++)
            {
                float y0 = y + i * each, y1 = y0 + each;
                bool odd = i % 2 == 1;
                s.Beam(V(x + (odd ? -w : w), y0, z - w), V(x + (odd ? w : -w), y1, z - w), thick * 0.7f);
                s.Beam(V(x + (odd ? w : -w), y0, z + w), V(x + (odd ? -w : w), y1, z + w), thick * 0.7f);
                s.Beam(V(x - w, y0, z + (odd ? -w : w)), V(x - w, y1, z + (odd ? w : -w)), thick * 0.7f);
                s.Beam(V(x + w, y0, z + (odd ? w : -w)), V(x + w, y1, z + (odd ? -w : w)), thick * 0.7f);
            }
        }

        // ---------- Homes ----------

        private static void AddHomes()
        {
            All["tent"] = (s, look, seed) =>
            {
                Color cloth = seed % 3 == 0 ? C("E8CB96") : seed % 3 == 1 ? C("D9B07A") : C("EFE0C0");
                s.Use(C("B98C58")).Flat(0f, 0.03f, 0f, 8.6f, 8f);
                // a wide tent with two poles
                Vector3 a = V(-3.4f, 0.05f, -2.8f), b = V(3.4f, 0.05f, -2.8f), c = V(3.4f, 0.05f, 2.8f), d = V(-3.4f, 0.05f, 2.8f), t0 = V(-2f, 3.3f, 0f), t1 = V(2f, 3.3f, 0f);
                Vector3 m0 = V(-3f, 1.5f, -2f), m1 = V(3f, 1.5f, -2f), m2 = V(3f, 1.5f, 2f), m3 = V(-3f, 1.5f, 2f);
                s.Use(Light(cloth, 0.05f)).Quad(m0, t0, t1, m1).Quad(m2, t1, t0, m3);
                s.Use(cloth).Tri(m3, t0, m0).Tri(m1, t1, m2);
                s.Use(Dark(cloth, 0.12f)).Quad(c, m2, m3, d).Quad(d, m3, m0, a).Quad(b, m1, m2, c);
                s.Quad(a, m0, V(-0.9f, 1.72f, -2.05f), V(-1.3f, 0.05f, -2.8f)).Quad(V(1.3f, 0.05f, -2.8f), V(0.9f, 1.72f, -2.05f), m1, b);
                s.Quad(m0, m0, V(-0.9f, 1.72f, -2.05f), V(-0.9f, 1.5f, -2.0f));
                s.Use(C("4A3524")).Quad(V(-1.3f, 0.05f, -2.6f), V(-0.9f, 1.75f, -1.95f), V(0.9f, 1.75f, -1.95f), V(1.3f, 0.05f, -2.6f));
                s.Use(RedPaint);
                for (int i = 0; i < 3; i++) s.Beam(Vector3.Lerp(m0, t0, 0.2f + i * 0.3f) + V(0f, 0.03f, -0.03f), Vector3.Lerp(m1, t1, 0.2f + i * 0.3f) + V(0f, 0.03f, -0.03f), 0.1f);
                s.Use(DarkWood).Cylinder(-2f, 0f, 0f, 0.08f, 0.06f, 3.7f, 6).Cylinder(2f, 0f, 0f, 0.08f, 0.06f, 3.7f, 6);
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) s.Use(C("C9B48A")).Beam(V(x * 3f, 1.5f, z * 2f), V(x * 4.2f, 0f, z * 3.8f), 0.05f);
                Crate(s, 3.2f, 0f, -3.5f, 0.8f, Wood);
                s.Use(C("B5643C")).Turned(-3.1f, -3.5f, 9, 0.2f, 0f, 0.42f, 0.35f, 0.34f, 0.65f, 0.18f, 0.8f, 0.24f, 0.92f);
                s.Use(RedPaint).Flat(0f, 0.06f, -3.4f, 2.4f, 1.5f);
                s.Use(Gold).Flat(0f, 0.07f, -3.4f, 2f, 1.1f);
                s.Use(RedPaint).Flat(0f, 0.08f, -3.4f, 1.6f, 0.7f);
            };
            All["igloo"] = (s, look, seed) =>
            {
                Color ice = C("EAF4FB");
                s.Use(ice, Mat.Blocks).Ball(0f, 0f, 0.6f, 3.3f, 3.1f, 3.3f, 18, 0.5f);
                s.Push(V(0f, 0f, -3.2f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
                s.Pop();
                for (int i = 0; i < 9; i++) // the arch over the way in
                {
                    float a = Mathf.PI * i / 9f, b = Mathf.PI * (i + 1) / 9f;
                    Vector3 P(float w, float r, float z) => V(-Mathf.Cos(w) * r, Mathf.Sin(w) * r * 1.15f, z);
                    s.Use(C("D8EAF5"), Mat.Blocks).Quad(P(a, 1.45f, -3.9f), P(a, 1.45f, -1.6f), P(b, 1.45f, -1.6f), P(b, 1.45f, -3.9f));
                    s.Use(C("C6DDEC")).Quad(P(a, 1.05f, -3.9f), P(a, 1.45f, -3.9f), P(b, 1.45f, -3.9f), P(b, 1.05f, -3.9f));
                    s.Use(C("8FB4CE")).Quad(P(b, 1.05f, -3.9f), P(b, 1.05f, -2.4f), P(a, 1.05f, -2.4f), P(a, 1.05f, -3.9f));
                }
                s.Use(C("24384A")).Disc(0f, 0.02f, -2.6f, 1f, 10);
                s.Use(C("2B4256")).Quad(V(-1f, 0f, -2.7f), V(-0.7f, 1.2f, -2.7f), V(0.7f, 1.2f, -2.7f), V(1f, 0f, -2.7f));
                s.Use(WarmLamp, Mat.Lamp, 1.6f).Box(1.7f, 1.5f, -3.4f, 0.25f, 0.35f, 0.25f, true, true);
                s.Use(DarkWood).Cylinder(1.7f, 0f, -3.4f, 0.06f, 0.06f, 1.6f, 5);
                s.Use(SnowWhite, Mat.Snow).Blob(-2.9f, 0.1f, -2.4f, 1.2f, 0.6f, 0.9f, 0.15f, seed).Blob(3f, 0.1f, 1.5f, 1f, 0.7f, 1.2f, 0.15f, seed + 4);
                s.Use(Wood, Mat.Planks).Box(-3.2f, 0.25f, -3.5f, 1.8f, 0.1f, 0.6f).Use(DarkWood).Box(-3.2f, 0f, -3.75f, 2.1f, 0.12f, 0.1f).Box(-3.2f, 0f, -3.25f, 2.1f, 0.12f, 0.1f); // a sledge
            };
            All["mud"] = (s, look, seed) =>
            {
                Color wall = Mix(Mud, C("E3BE8D"), Rnd(seed, 1));
                Lot(s, 10f, 9.4f, C("C99E69"), Mat.Plain, 0.06f);
                s.Use(wall).Taper(-0.8f, 0f, 0.6f, 6.2f, 5.6f, 3.1f, 5.8f, 5.2f);
                s.Use(Dark(wall, 0.1f)).Box(-0.8f, 3.1f, 0.6f, 6.1f, 0.35f, 5.5f);
                s.Use(wall).Taper(2.6f, 0f, 1.6f, 2.8f, 3.4f, 4.7f, 2.5f, 3.1f);
                s.Use(Dark(wall, 0.1f)).Box(2.6f, 4.7f, 1.6f, 2.8f, 0.3f, 3.4f);
                for (int i = 0; i < 4; i++) s.Use(DarkWood).Pipe(V(-3f + i * 1.4f, 2.75f, -2.5f), V(-3f + i * 1.4f, 2.75f, -1.9f), 0.12f, 0.12f, 6);
                s.Use(DoorWood, Mat.Planks).Box(-0.9f, 0f, -2.22f, 1.25f, 2.1f, 0.14f);
                s.Window(-2.8f, 1.2f, -2.05f, 0.8f, 0.9f, DarkWood).Window(1f, 1.2f, -2.05f, 0.8f, 0.9f, DarkWood).Window(2.6f, 3f, -0.02f, 0.7f, 0.9f, DarkWood);
                Awning(s, -0.9f, 2.6f, -2.15f, 2.4f, 1.3f, seed % 2 == 0 ? RedPaint : BluePaint, White, 6);
                s.Use(DarkWood).Beam(V(-2f, 0f, -3.4f), V(-2f, 2.2f, -3.4f), 0.09f).Beam(V(0.2f, 0f, -3.4f), V(0.2f, 2.2f, -3.4f), 0.09f);
                s.Use(C("B5643C")).Turned(2.2f, -2.4f, 9, 0.25f, 0f, 0.5f, 0.4f, 0.4f, 0.8f, 0.2f, 0.95f, 0.28f, 1.1f).Turned(3.2f, -2.1f, 9, 0.18f, 0f, 0.36f, 0.3f, 0.28f, 0.6f, 0.15f, 0.7f, 0.2f, 0.8f);
                s.Use(wall).Box(-4.7f, 0f, 0f, 0.35f, 1.1f, 9f).Box(4.7f, 0f, 0f, 0.35f, 1.1f, 9f).Box(0f, 0f, 4.5f, 9.7f, 1.1f, 0.35f);
            };
            All["cabin"] = (s, look, seed) =>
            {
                Color wood = Mix(Wood, C("B98A5C"), Rnd(seed, 2)), roof = seed % 2 == 0 ? C("6F8A46") : C("7C5A3C");
                Lot(s, 10.5f, 10f, Grass, Mat.Crop, 0.05f);
                s.Use(Stone, Mat.Blocks).Box(0f, 0f, 0.4f, 6.9f, 0.5f, 5.9f);
                for (int i = 0; i < 8; i++) // round logs, one on the other
                {
                    float y = 0.66f + i * 0.34f;
                    s.Use(i % 2 == 0 ? wood : Dark(wood, 0.08f)).Pipe(V(-3.6f, y, -2.3f), V(3.6f, y, -2.3f), 0.19f, 0.19f, 7).Pipe(V(-3.6f, y, 3.1f), V(3.6f, y, 3.1f), 0.19f, 0.19f, 7);
                    s.Pipe(V(-3.2f, y + 0.17f, -2.7f), V(-3.2f, y + 0.17f, 3.5f), 0.19f, 0.19f, 7).Pipe(V(3.2f, y + 0.17f, -2.7f), V(3.2f, y + 0.17f, 3.5f), 0.19f, 0.19f, 7);
                }
                s.Use(roof, Mat.Tiles).Gable(0f, 3.4f, 0.4f, 7f, 2.5f, 6f, 0.7f, wood, Mat.Planks);
                s.Door(-1.2f, 0.5f, -2.45f, 1.2f, 2.1f, DoorWood);
                s.Window(1.4f, 1.3f, -2.42f, 1.2f, 1.1f, White);
                s.Use(Wood, Mat.Planks).Box(-1.2f, 0f, -3.3f, 2.4f, 0.4f, 1.6f);
                Chimney(s, 2.2f, 3.6f, 1.8f, 2.7f, C("9C8F86"), 0.9f);
                for (int i = 0; i < 6; i++) s.Use(i % 2 == 0 ? Wood : DarkWood).Pipe(V(3.7f, 0.25f + i / 3 * 0.45f, -1.6f + i % 3 * 0.5f), V(4.9f, 0.25f + i / 3 * 0.45f, -1.6f + i % 3 * 0.5f), 0.22f, 0.22f, 7);
                SmallTree(s, -4.2f, 3.2f, 0.8f, seed);
                Bush(s, 3.9f, -3.6f, 1f, Leaf1, seed);
                Flowers(s, 1.6f, -3.2f, 2.6f, 0.7f, 7, seed);
            };
            All["brick"] = (s, look, seed) =>
            {
                Color wall = HouseWalls[seed % HouseWalls.Length], roof = Roofs[(seed * 5 + 1) % Roofs.Length];
                Mat of = seed % HouseWalls.Length == 0 || seed % HouseWalls.Length == 3 ? Mat.Brick : Mat.Plain;
                Lot(s, 11.4f, 14f, Grass, Mat.Crop, 0.08f);
                s.Use(Paving, Mat.Pavement).Flat(-1.6f, 0.1f, -4.8f, 1.5f, 4.4f);
                int kind = seed % 3;
                if (kind == 0) // two floors and a gable
                {
                    s.Use(wall, of).Box(0f, 0.08f, 1.2f, 7.6f, 5.6f, 6.6f);
                    s.Use(roof, Mat.Tiles).Gable(0f, 5.68f, 1.2f, 7.6f, 2.9f, 6.6f, 0.55f, wall, of);
                    s.Door(-1.6f, 0.1f, -2.12f, 1.2f, 2.2f, C("3E6B5C"));
                    s.Use(roof, Mat.Tiles).Gable(-1.6f, 2.8f, -2.6f, 2.2f, 0.7f, 1.6f, 0.1f, White).Use(White).Box(-2.5f, 0.1f, -3.2f, 0.16f, 2.7f, 0.16f).Box(-0.7f, 0.1f, -3.2f, 0.16f, 2.7f, 0.16f);
                    s.Window(1.7f, 1f, -2.1f, 1.7f, 1.35f, White).Window(-2.3f, 3.7f, -2.1f, 1.2f, 1.25f, White).Window(0.2f, 3.7f, -2.1f, 1.2f, 1.25f, White).Window(2.5f, 3.7f, -2.1f, 1.2f, 1.25f, White);
                    Chimney(s, 2.6f, 6.6f, 2.2f, 2.6f, C("9C5A45"));
                }
                else if (kind == 1) // an L with two gables
                {
                    s.Use(wall, of).Box(-0.7f, 0.08f, 1.8f, 8f, 3.4f, 5.4f);
                    s.Use(roof, Mat.Tiles).Gable(-0.7f, 3.48f, 1.8f, 8f, 2.5f, 5.4f, 0.5f, wall, of);
                    s.Push(1.9f, 0f, -0.4f, 90f);
                    s.Use(wall, of).Box(0f, 0.08f, 0f, 6f, 3.4f, 4.2f);
                    s.Use(roof, Mat.Tiles).Gable(0f, 3.48f, 0f, 6f, 2.2f, 4.2f, 0.45f, White);
                    s.Pop();
                    s.Window(1.9f, 1f, -3.4f, 2.2f, 1.5f, White).Window(1.9f, 3.9f, -3.42f, 0.8f, 0.8f, White, false);
                    s.Door(-1.6f, 0.1f, -0.92f, 1.2f, 2.2f, C("8A3B34"));
                    s.Window(-3.6f, 1.1f, -0.9f, 1.3f, 1.25f, White);
                    Chimney(s, -3.2f, 4.6f, 2.6f, 2.4f, C("9C5A45"));
                }
                else // a hipped roof and a garage
                {
                    s.Use(wall, of).Box(-1.2f, 0.08f, 1.4f, 7f, 5.4f, 6f);
                    s.Use(roof, Mat.Tiles).Hip(-1.2f, 5.48f, 1.4f, 7f, 2.5f, 6f, 0.6f, 1.6f);
                    s.Use(Light(wall, 0.2f), of).Box(3.6f, 0.08f, 1f, 3.2f, 2.8f, 5f);
                    s.Use(C("7D858C")).Box(3.6f, 2.88f, 1f, 3.5f, 0.2f, 5.3f, true, true);
                    s.Use(White, Mat.Ribs).Box(3.6f, 0.1f, -1.54f, 2.5f, 2.2f, 0.1f);
                    s.Use(C("A9A59C")).Flat(3.6f, 0.1f, -4.2f, 2.8f, 5.2f);
                    s.Door(-1.6f, 0.1f, -1.62f, 1.2f, 2.2f, C("35506B"));
                    s.Window(-3.4f, 1f, -1.6f, 1.4f, 1.35f, White).Window(0.6f, 1f, -1.6f, 1.4f, 1.35f, White).Window(-3.4f, 3.6f, -1.6f, 1.3f, 1.25f, White).Window(-1.4f, 3.6f, -1.6f, 1.3f, 1.25f, White).Window(0.6f, 3.6f, -1.6f, 1.3f, 1.25f, White);
                }
                Hedge(s, -3.9f, -6.7f, 3f, 0.8f, 0.8f, seed);
                Hedge(s, kind == 2 ? 1.2f : 2.6f, -6.7f, kind == 2 ? 2.2f : 5f, 0.8f, 0.8f, seed + 3);
                Hedge(s, -5.4f, 0f, 0.8f, 12.5f, 0.8f, seed + 7);
                SmallTree(s, kind == 1 ? -4f : 4.4f, 5.4f, 0.95f, seed);
                Flowers(s, 0.6f, -4.7f, 2.4f, 1.6f, 8, seed);
            };
            All["flats"] = (s, look, seed) =>
            {
                Color wall = seed % 4 == 0 ? C("F1E4CC") : seed % 4 == 1 ? C("E7B99A") : seed % 4 == 2 ? C("CFD9DF") : C("E9D9A8"), trim = seed % 4 == 1 ? C("9C5A45") : C("9AA3A8");
                int floors = 5 + seed % 3;
                float high = floors * 3f;
                Lot(s, 12.6f, 13.5f, C("BDB9B0"));
                s.Use(Dark(wall, 0.35f)).Box(0f, 0.12f, 0.6f, 10.6f, 3.2f, 8.6f);
                s.Use(GlassTint, Mat.Office, seed + 0.1f).Quad(V(-5f, 0.4f, -3.74f), V(-5f, 2.9f, -3.74f), V(5f, 2.9f, -3.74f), V(5f, 0.4f, -3.74f), 6f, 1f);
                Awning(s, 0f, 3.25f, -3.7f, 9.6f, 1.2f, seed % 2 == 0 ? C("3E8E7E") : RedPaint, White, 10);
                s.Use(wall, Mat.Windows, seed + 0.1f).Walls(0f, 3.32f, 0.6f, 10.4f, high, 8.4f, floors, 2.6f);
                for (int f = 0; f < floors; f++) // balconies
                    foreach (float x in new[] { -3.9f, 3.9f })
                    {
                        s.Use(Light(wall, 0.3f)).Box(x, 3.35f + f * 3f, -4.1f, 2.5f, 0.16f, 1.1f, true, true);
                        s.Use(trim, Mat.Ribs).Box(x, 3.5f + f * 3f, -4.6f, 2.5f, 0.85f, 0.08f).Box(x - 1.22f, 3.5f + f * 3f, -4.1f, 0.08f, 0.85f, 1f).Box(x + 1.22f, 3.5f + f * 3f, -4.1f, 0.08f, 0.85f, 1f);
                    }
                FlatRoof(s, 0f, 3.32f + high, 0.6f, 10.6f, 8.6f, Light(wall, 0.15f), seed);
                s.Use(C("B9845A"), Mat.Planks).Cylinder(2.8f, 3.9f + high, 1.8f, 1.1f, 1.1f, 1.9f, 10).Use(C("6B4A35")).Cylinder(2.8f, 5.8f + high, 1.8f, 1.25f, 0.1f, 0.8f, 10);
                Hedge(s, -5.4f, -5.9f, 1.2f, 0.9f, 0.8f, seed);
                Hedge(s, 5.4f, -5.9f, 1.2f, 0.9f, 0.8f, seed + 5);
            };
            All["tower"] = (s, look, seed) =>
            {
                Color wall = seed % 3 == 0 ? C("7FA3C7") : seed % 3 == 1 ? C("D8C7AE") : C("A8B4BE");
                int floors = 7 + seed * 3 % 4;
                float high = floors * 2.9f;
                Lot(s, 12.8f, 13f, Paving);
                s.Use(C("5B6672")).Box(0f, 0.12f, 0.5f, 10.8f, 4f, 9f);
                s.Use(GlassTint, Mat.Office, seed + 0.1f).Quad(V(-4.9f, 0.4f, -4.04f), V(-4.9f, 3.7f, -4.04f), V(4.9f, 3.7f, -4.04f), V(4.9f, 0.4f, -4.04f), 5f, 1f);
                if (seed % 2 == 0)
                {
                    s.Use(wall, Mat.Windows, seed + 0.2f).Walls(0f, 4.12f, 0.5f, 9.4f, high, 7.8f, floors, 2.3f);
                    s.Use(Light(wall, 0.35f));
                    foreach (float x in new[] { -4.75f, 4.75f }) foreach (float z in new[] { -3.45f, 4.45f }) s.Box(x, 4.12f, z, 0.7f, high + 0.6f, 0.7f);
                }
                else
                {
                    s.Use(wall, Mat.Windows, seed).Walls(-2.4f, 4.12f, 0.5f, 4.6f, high, 7.8f, floors, 2.3f);
                    s.Use(C("7FB4D6"), Mat.Office, seed + 0.1f).Walls(2.3f, 4.12f, 0.9f, 4.8f, high - 4.35f, 7f, floors - 1, 2.2f);
                    s.Use(Light(wall, 0.2f)).Box(2.3f, high - 0.23f, 0.9f, 5f, 0.4f, 7.2f, true, true);
                }
                FlatRoof(s, seed % 2 == 0 ? 0f : -2.4f, 4.12f + high, 0.5f, seed % 2 == 0 ? 9.6f : 4.8f, 8f, Light(wall, 0.2f), seed);
                s.Use(Steel, Mat.Metal).Cylinder(-1.4f, 4.6f + high, 1.5f, 0.12f, 0.06f, 3f, 5);
                s.Use(C("FF4A3D"), Mat.Red, seed * 0.3f).Ball(-1.4f, 7.7f + high, 1.5f, 0.22f, 0.22f, 0.22f, 6);
                SmallTree(s, -5.4f, -5.2f, 0.7f, seed);
                SmallTree(s, 5.4f, -5.2f, 0.7f, seed + 2);
            };
            All["sky"] = (s, look, seed) =>
            {
                Color glass = seed % 4 == 0 ? C("6FA8D8") : seed % 4 == 1 ? C("7FC4C4") : seed % 4 == 2 ? C("9AA9C9") : C("5E8FBF");
                Lot(s, 13f, 13.4f, Paving);
                s.Use(C("49525C")).Box(0f, 0.12f, 0.4f, 11.6f, 4.6f, 10f);
                s.Use(GlassTint, Mat.Office, seed + 0.1f).Quad(V(-5.4f, 0.4f, -4.64f), V(-5.4f, 4.2f, -4.64f), V(5.4f, 4.2f, -4.64f), V(5.4f, 0.4f, -4.64f), 5f, 1f);
                float top;
                if (seed % 3 == 0) // steps
                {
                    float[] wide = { 9.8f, 7.8f, 5.6f }, high = { 16f, 10f, 6.5f };
                    top = 4.7f;
                    for (int i = 0; i < 3; i++)
                    {
                        s.Use(glass, Mat.Office, seed + i).Walls(0f, top, 0.4f, wide[i], high[i], wide[i] * 0.88f, Mathf.RoundToInt(high[i] / 3f), 1.9f);
                        top += high[i];
                        s.Use(White).Box(0f, top, 0.4f, wide[i] + 0.35f, 0.5f, wide[i] * 0.88f + 0.35f, true, true);
                        top += 0.3f;
                    }
                }
                else if (seed % 3 == 1) // round
                {
                    top = 36f;
                    s.Use(glass, Mat.Office, seed + 0.1f);
                    const int sides = 16;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                        Vector3 P(float w, float y, float r) => V(Mathf.Cos(w) * r, y, 0.4f + Mathf.Sin(w) * r);
                        s.Quad(P(a, 4.7f, 4.7f), P(a, 25f, 4.9f), P(b, 25f, 4.9f), P(b, 4.7f, 4.7f), 1f, 7f, i * 1f);
                        s.Quad(P(a, 25f, 4.9f), P(a, 34f, 3.2f), P(b, 34f, 3.2f), P(b, 25f, 4.9f), 1f, 3f, i * 1f, 7f);
                    }
                    s.Use(White).Cylinder(0f, 33.8f, 0.4f, 3.35f, 3.2f, 0.7f, sides);
                    for (int i = 1; i < 4; i++) s.Cylinder(0f, 4.7f + i * 6.7f, 0.4f, 5.05f, 5.05f, 0.35f, sides);
                }
                else // a slanted roof
                {
                    top = 50f;
                    float w = 4.7f, d = 4.1f, z0 = 0.4f - d, z1 = 0.4f + d;
                    s.Use(glass, Mat.Office, seed);
                    s.Quad(V(-w, 4.7f, z0), V(-w, 28f, z0), V(w, 35f, z0), V(w, 4.7f, z0), 5f, 9f);
                    s.Quad(V(w, 4.7f, z1), V(w, 35f, z1), V(-w, 28f, z1), V(-w, 4.7f, z1), 5f, 9f, 30f);
                    s.Quad(V(-w, 4.7f, z1), V(-w, 28f, z1), V(-w, 28f, z0), V(-w, 4.7f, z0), 4f, 8f, 60f);
                    s.Quad(V(w, 4.7f, z0), V(w, 35f, z0), V(w, 35f, z1), V(w, 4.7f, z1), 4f, 10f, 90f);
                    s.Use(C("E9EEF2"), Mat.Metal).Quad(V(-w, 28.02f, z0), V(-w, 28.02f, z1), V(w, 35.02f, z1), V(w, 35.02f, z0));
                    s.Use(White).Beam(V(-w, 4.7f, z0), V(-w, 28f, z0), 0.35f).Beam(V(w, 4.7f, z0), V(w, 35f, z0), 0.35f).Beam(V(-w, 28f, z0), V(w, 35f, z0), 0.35f);
                    top = 32.5f;
                }
                s.Use(White, Mat.Metal).Cylinder(0f, top - 1f, 0.4f, 0.3f, 0.08f, 5.6f, 6);
                s.Use(C("FF4A3D"), Mat.Red, seed * 0.27f).Ball(0f, top + 4.7f, 0.4f, 0.28f, 0.28f, 0.28f, 6);
                foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f }) SmallTree(s, x, -5.8f, 0.62f, seed + (int)x);
            };
        }
    }
}
