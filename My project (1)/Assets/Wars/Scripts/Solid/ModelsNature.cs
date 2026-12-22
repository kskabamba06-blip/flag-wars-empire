using UnityEngine;

namespace Wars
{
    // Trees, stones, animals and small things that stand around.
    public static partial class Models
    {
        private static void Tree(Shape s, int seed)
        {
            Color trunk = C("7A5333"), a = seed % 3 == 0 ? Leaf2 : Leaf1, b = Mix(a, C("9CCB5A"), 0.35f);
            float high = 1.9f + Rnd(seed, 3) * 0.8f;
            s.Use(trunk).Cylinder(0f, 0f, 0f, 0.3f, 0.2f, high + 0.8f, 7, false);
            s.Beam(V(0f, high, 0f), V(0.9f, high + 1.1f, 0.2f), 0.16f, 0.08f).Beam(V(0f, high - 0.2f, 0f), V(-0.8f, high + 0.9f, -0.3f), 0.15f, 0.08f);
            s.Use(a, Mat.Leaf).Blob(0f, high + 1.7f, 0f, 1.9f, 1.6f, 1.9f, 0.2f, seed);
            s.Use(b, Mat.Leaf).Blob(-0.5f, high + 2.6f, -0.4f, 1.35f, 1.15f, 1.35f, 0.2f, seed + 11);
            s.Use(Dark(a, 0.1f), Mat.Leaf).Blob(1.1f, high + 1.2f, 0.5f, 1.2f, 0.95f, 1.2f, 0.2f, seed + 23).Blob(-1.2f, high + 1.15f, 0.4f, 1.1f, 0.9f, 1.1f, 0.2f, seed + 31);
        }

        private static void Pine(Shape s, int seed, bool snow)
        {
            float high = 6.5f + Rnd(seed, 2) * 2.4f;
            Color leaf = Mix(Pine1, C("5B9455"), Rnd(seed, 5) * 0.6f);
            s.Use(C("6B4A30")).Cylinder(0f, 0f, 0f, 0.28f, 0.16f, high * 0.4f, 6, false);
            const int rings = 4;
            for (int i = 0; i < rings; i++)
            {
                float y = high * (0.16f + 0.2f * i), r = 2.1f * (1f - i * 0.2f), up = high * 0.33f;
                s.Use(Mix(leaf, Color.white, i * 0.03f), Mat.Leaf);
                const int n = 9;
                for (int k = 0; k < n; k++)
                {
                    float a = (k + i * 0.5f) * Mathf.PI * 2f / n, b = (k + 1 + i * 0.5f) * Mathf.PI * 2f / n, ra = r * (k % 2 == 0 ? 1.08f : 0.84f), rb = r * (k % 2 == 1 ? 1.08f : 0.84f);
                    if (n % 2 == 1 && k == n - 1) rb = r * 1.08f;
                    Vector3 p = V(Mathf.Cos(a) * ra, y - 0.12f * ra, Mathf.Sin(a) * ra), q = V(Mathf.Cos(b) * rb, y - 0.12f * rb, Mathf.Sin(b) * rb), t = V(0f, y + up, 0f);
                    s.Tri(q, t, p);
                    s.Use(Dark(leaf, 0.35f), Mat.Leaf).Tri(p, V(0f, y + 0.25f, 0f), q);
                    s.Use(Mix(leaf, Color.white, i * 0.03f), Mat.Leaf);
                    if (!snow) continue;
                    Vector3 lift = V(0f, 0.06f, 0f);
                    s.Use(SnowWhite, Mat.Snow).Tri(Vector3.Lerp(q, t, 0.42f + 0.16f * Rnd(k, i)) + lift, t + lift, Vector3.Lerp(p, t, 0.42f + 0.16f * Rnd(k + 1, i)) + lift);
                    s.Use(Mix(leaf, Color.white, i * 0.03f), Mat.Leaf);
                }
            }
        }

        private static void Palm(Shape s, int seed)
        {
            float lean = 0.5f + Rnd(seed, 1) * 0.9f, high = 5.2f + Rnd(seed, 2) * 1.6f;
            Vector3 last = Vector3.zero;
            for (int i = 1; i <= 7; i++)
            {
                float t = i / 7f;
                Vector3 p = V(lean * t * t, high * t, 0f);
                s.Use(i % 2 == 0 ? C("A07A4B") : C("8D6A3F")).Pipe(last, p, 0.26f - 0.1f * (t - 1f / 7f), 0.23f - 0.1f * t, 7, false);
                last = p;
            }
            for (int i = 0; i < 9; i++) // long leaves that hang down
            {
                float a = i * Mathf.PI * 2f / 9f + Rnd(seed, i) * 0.4f, length = 2.7f + Rnd(seed, i + 9) * 0.6f, lift = i % 2 == 0 ? 0.75f : 0.3f;
                Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = V(-way.z, 0f, way.x);
                Vector3 At(float t) => last + way * (length * t) + Vector3.up * (lift * Mathf.Sin(t * 2.2f) * 1.3f - 1.5f * t * t);
                for (int k = 0; k < 4; k++)
                {
                    float t0 = k / 4f, t1 = (k + 1) / 4f, w0 = 0.45f * Mathf.Sin(Mathf.PI * (0.2f + 0.75f * t0)), w1 = k == 3 ? 0.02f : 0.45f * Mathf.Sin(Mathf.PI * (0.2f + 0.75f * t1));
                    Vector3 p0 = At(t0), p1 = At(t1), drop = Vector3.down * 0.18f;
                    s.Use(k % 2 == 0 ? C("5DA345") : C("6BB24D"), Mat.Leaf);
                    s.Quad(p0, p1, p1 + side * w1 + drop, p0 + side * w0 + drop).Quad(p0 - side * w0 + drop, p1 - side * w1 + drop, p1, p0);
                    s.Use(C("4A8838"), Mat.Leaf);
                    s.Quad(p0 + side * w0 + drop, p1 + side * w1 + drop, p1, p0).Quad(p0, p1, p1 - side * w1 + drop, p0 - side * w0 + drop);
                }
            }
            for (int i = 0; i < 4; i++) s.Use(C("B5702E")).Blob(last.x + Mathf.Cos(i * 1.6f) * 0.25f, last.y - 0.25f, Mathf.Sin(i * 1.6f) * 0.25f, 0.17f, 0.24f, 0.17f, 0.05f, i);
        }

        private static void AddNature()
        {
            All["tree"] = (s, look, seed) => Tree(s, seed);
            // Trees for a forest far away, with very few corners: 1 = round, 2 = pine, 3 = pine with snow.
            All["wood"] = (s, look, seed) =>
            {
                s.Shade(0.75f, 5f).Use(C("6E4B30")).Cylinder(0f, -0.5f, 0f, 0.3f, 0.22f, look == 1 ? 3.2f : 1.8f, 4, false);
                if (look == 1)
                {
                    Color c = seed % 3 == 0 ? Leaf2 : seed % 3 == 1 ? Leaf1 : C("6E9E3F");
                    s.Use(c, Mat.Leaf).Nut(0f, 4f, 0f, 2.5f, 2.3f, 2.5f, 0.24f, seed).Use(Light(c, 0.1f), Mat.Leaf).Nut(0.7f, 5.2f, -0.6f, 1.6f, 1.5f, 1.6f, 0.2f, seed + 5);
                    return;
                }
                Color p = Mix(Pine1, C("5B9455"), Rnd(seed, 5) * 0.7f);
                for (int i = 0; i < 3; i++)
                {
                    float y = 1.1f + i * 1.9f, r = 2.2f - i * 0.55f;
                    s.Use(p, Mat.Leaf).Cylinder(0f, y, 0f, r, 0.05f, 3.1f - i * 0.25f, 6, false);
                    if (look == 3) s.Use(SnowWhite, Mat.Snow).Cylinder(0f, y + 1.35f, 0f, r * 0.56f, 0.03f, 1.85f - i * 0.2f, 6, false);
                }
            };
            All["pine"] = (s, look, seed) => Pine(s, seed, look > 1);
            All["palm"] = (s, look, seed) => Palm(s, seed);
            All["bush"] = (s, look, seed) => { Bush(s, 0f, 0f, 1.1f, seed % 2 == 0 ? Leaf1 : Leaf2, seed); Bush(s, 0.7f, 0.3f, 0.8f, Leaf2, seed + 3); };
            All["cactus"] = (s, look, seed) =>
            {
                s.Use(C("5E9C57")).Cylinder(0f, 0f, 0f, 0.3f, 0.27f, 2.3f, 8, false).Ball(0f, 2.3f, 0f, 0.27f, 0.25f, 0.27f, 8, 0.5f);
                s.Pipe(V(0f, 1f, 0f), V(0.75f, 1.1f, 0f), 0.18f, 0.18f, 7).Cylinder(0.75f, 1.05f, 0f, 0.18f, 0.16f, 0.9f, 7, false).Ball(0.75f, 1.95f, 0f, 0.16f, 0.15f, 0.16f, 7, 0.5f);
                s.Pipe(V(0f, 0.7f, 0f), V(-0.65f, 0.8f, 0f), 0.16f, 0.16f, 7).Cylinder(-0.65f, 0.75f, 0f, 0.16f, 0.14f, 0.7f, 7, false).Ball(-0.65f, 1.45f, 0f, 0.14f, 0.13f, 0.14f, 7, 0.5f);
                s.Use(C("F06C9B")).Blob(0.1f, 2.6f, 0f, 0.14f, 0.12f, 0.14f, 0.1f, seed);
            };
            All["rock"] = (s, look, seed) =>
            {
                Color c = look == 1 ? C("B79A78") : look == 2 ? C("9A9C98") : C("9FB6C8");
                s.Use(c).Blob(0f, 0.35f, 0f, 1.5f, 1.1f, 1.2f, 0.32f, seed, -0.5f).Blob(1.3f, 0.2f, 0.5f, 0.8f, 0.6f, 0.7f, 0.3f, seed + 5, -0.5f).Blob(-1.1f, 0.15f, -0.7f, 0.6f, 0.45f, 0.6f, 0.3f, seed + 9, -0.5f);
                if (look == 3) s.Use(SnowWhite, Mat.Snow).Blob(0f, 0.85f, 0f, 1.2f, 0.65f, 0.95f, 0.2f, seed, -0.2f);
            };
            All["ice"] = (s, look, seed) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.3f + seed, r = i == 0 ? 0f : 0.9f, h = (i == 0 ? 3.4f : 1.4f + Rnd(seed, i) * 1.2f);
                    s.Use(i % 2 == 0 ? C("BFE3F5") : C("DDF1FB"), Mat.Paint);
                    s.Push(V(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(Mathf.Sin(a) * 14f, a * 40f, -Mathf.Cos(a) * 14f), Vector3.one);
                    s.Use(i % 2 == 0 ? C("BFE3F5") : C("DDF1FB")).Cylinder(0f, -0.2f, 0f, 0.62f, 0.5f, h * 0.72f, 6, false).Cylinder(0f, h * 0.72f - 0.2f, 0f, 0.5f, 0.02f, h * 0.34f, 6, false);
                    s.Pop();
                }
            };
            All["lamp"] = (s, look, seed) => LampPost(s, 0f, 0f, 0f);
            All["torch"] = (s, look, seed) =>
            {
                s.Use(DarkWood).Cylinder(0f, 0f, 0f, 0.09f, 0.07f, 2f, 6);
                s.Use(C("4A4A4A")).Cylinder(0f, 1.9f, 0f, 0.14f, 0.24f, 0.3f, 7);
                s.Use(C("FFB13D"), Mat.Fire, 1.8f).Blob(0f, 2.4f, 0f, 0.2f, 0.36f, 0.2f, 0.15f, seed);
            };
            All["fire"] = (s, look, seed) =>
            {
                for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f; s.Use(C("9C948A")).Blob(Mathf.Cos(a) * 1.05f, 0.12f, Mathf.Sin(a) * 1.05f, 0.27f, 0.22f, 0.24f, 0.2f, i); }
                for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; s.Use(i % 2 == 0 ? C("5C3A20") : C("40291A")).Beam(V(Mathf.Cos(a) * 0.75f, 0.08f, Mathf.Sin(a) * 0.75f), V(-Mathf.Cos(a) * 0.12f, 0.75f, -Mathf.Sin(a) * 0.12f), 0.17f); }
                s.Use(C("FF7A1F"), Mat.Fire, 1.5f).Blob(0f, 0.35f, 0f, 0.5f, 0.3f, 0.5f, 0.2f, 2);
            };
            All["bench"] = (s, look, seed) =>
            {
                s.Use(Wood, Mat.Planks).Box(0f, 0.42f, 0f, 1.7f, 0.08f, 0.5f, true, true).Box(0f, 0.6f, 0.24f, 1.7f, 0.42f, 0.07f, true, true);
                s.Use(C("4A5058")).Box(-0.65f, 0f, 0f, 0.09f, 0.42f, 0.45f).Box(0.65f, 0f, 0f, 0.09f, 0.42f, 0.45f);
            };
            All["pole"] = (s, look, seed) =>
            {
                s.Use(C("CFC8BC"), Mat.Blocks).Cylinder(0f, 0f, 0f, 2.1f, 2.1f, 0.35f, 16).Cylinder(0f, 0.35f, 0f, 1.4f, 1.4f, 0.35f, 16);
                s.Use(C("E9ECEF"), Mat.Metal).Cylinder(0f, 0.7f, 0f, 0.16f, 0.09f, 13.3f, 8);
                s.Use(Gold, Mat.Metal).Ball(0f, 14.1f, 0f, 0.26f, 0.26f, 0.26f, 8);
            };
            All["fountain"] = (s, look, seed) =>
            {
                s.Use(C("DAD3C6"), Mat.Blocks).Cylinder(0f, 0f, 0f, 3.6f, 3.6f, 0.75f, 20, false);
                s.Use(C("C9C1B2")).Cylinder(0f, 0.75f, 0f, 3.7f, 3.7f, 0.12f, 20);
                s.Use(C("4FA9CC"), Mat.Paint).Disc(0f, 0.9f, 0f, 3.2f, 20);
                s.Use(C("DAD3C6")).Turned(0f, 0f, 12, 0.7f, 0.8f, 0.4f, 1.2f, 0.3f, 2f, 1.5f, 2.35f, 1.6f, 2.5f);
                s.Use(C("7CC7E4"), Mat.Paint).Disc(0f, 2.48f, 0f, 1.45f, 14);
                s.Use(C("DAD3C6")).Turned(0f, 0f, 10, 0.25f, 2.45f, 0.18f, 3.2f, 0.6f, 3.4f, 0.62f, 3.5f);
                s.Use(C("D9F3FF"), Mat.Paint).Cylinder(0f, 3.4f, 0f, 0.16f, 0.05f, 1.1f, 7);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    s.Use(C("CDEFFC"), Mat.Paint).Beam(way * 1.5f + Vector3.up * 2.45f, way * 2f + Vector3.up * 1.8f, 0.09f).Beam(way * 2f + Vector3.up * 1.8f, way * 2.25f + Vector3.up * 0.9f, 0.09f);
                }
            };
            All["statue"] = (s, look, seed) => // a golden ball with a star: the sign of your country's glory
            {
                s.Use(C("DAD3C6"), Mat.Blocks).Box(0f, 0f, 0f, 3f, 0.4f, 3f).Box(0f, 0.4f, 0f, 1.9f, 2.6f, 1.9f);
                s.Use(C("C9C1B2")).Box(0f, 3f, 0f, 2.3f, 0.25f, 2.3f);
                s.Use(Gold, Mat.Metal).Ball(0f, 4.3f, 0f, 1.05f, 1.05f, 1.05f, 14);
                Star(s, 0f, 6f, 0f, 0.8f, Gold);
                s.Push(0f, 0f, 0f, 180f); Star(s, 0f, 6f, 0f, 0.8f, Gold); s.Pop();
            };
            All["haybale"] = (s, look, seed) => s.Use(C("E2BE5C"), Mat.Thatch).Pipe(V(-0.7f, 0.75f, 0f), V(0.7f, 0.75f, 0f), 0.75f, 0.75f, 12);
            All["crates"] = (s, look, seed) =>
            {
                Crate(s, -0.6f, 0f, 0f, 1.1f, Wood); Crate(s, 0.6f, 0f, 0.1f, 1f, C("B98452")); Crate(s, 0f, 0.94f, 0f, 0.9f, C("C89560"));
                Barrel(s, 1.7f, 0f, 0.1f, look == 2 ? Olive : BluePaint); Barrel(s, 1.6f, 0f, 0.95f, look == 2 ? Dark(Olive) : RedPaint);
            };
            All["heap"] = (s, look, seed) => // what the mine has brought up
            {
                Color c = look == 1 ? C("6E655B") : look == 2 ? C("B06A3A") : look == 3 ? C("D9B24A") : C("5C9CCB");
                s.Use(c).Blob(0f, 0.2f, 0f, 1.7f, 1.2f, 1.5f, 0.2f, seed, -0.3f).Blob(1f, 0.1f, -0.6f, 0.8f, 0.6f, 0.8f, 0.25f, seed + 3, -0.3f);
            };
            All["iceberg"] = (s, look, seed) =>
            {
                s.Use(C("E8F4FB")).Blob(0f, 0.4f, 0f, 6f, 3.6f, 4.4f, 0.24f, seed, -0.35f).Blob(3.4f, 0.2f, 1.4f, 3f, 2f, 2.8f, 0.24f, seed + 4, -0.35f);
                s.Use(C("A9D8EE")).Blob(0f, -0.5f, 0f, 6.6f, 1.1f, 5f, 0.1f, seed);
            };
            All["cloud"] = (s, look, seed) =>
            {
                for (int i = 0; i < 5; i++) s.Use(White).Blob((i - 2) * 3.1f, Rnd(seed, i) * 1.2f, (Rnd(seed, i + 7) - 0.5f) * 3f, 2.6f + Rnd(seed, i + 3) * 1.4f, 1.7f + Rnd(seed, i + 5) * 0.8f, 2.4f, 0.07f, seed + i, -0.55f);
            };

            // Animals
            All["cow"] = (s, look, seed) =>
            {
                Color c = seed % 2 == 0 ? C("F5F1EA") : C("8A5A3C"), spot = seed % 2 == 0 ? C("3A3330") : C("F0E6D8");
                Legs4(s, C("5C4A3E"), 0.75f, 0.28f, 0.62f, 0.13f);
                s.Still().Use(c).Box(0f, 0.7f, 0f, 0.75f, 0.75f, 1.7f, true, true);
                s.Use(spot).Box(0.05f, 0.95f, 0.3f, 0.78f, 0.52f, 0.5f).Box(-0.08f, 1.1f, -0.45f, 0.66f, 0.37f, 0.4f);
                s.Use(c).Box(0f, 1.15f, -1.05f, 0.42f, 0.45f, 0.6f, true, true).Use(C("E8B7A5")).Box(0f, 1.15f, -1.38f, 0.44f, 0.24f, 0.14f, true, true);
                s.Use(spot).Box(-0.3f, 1.5f, -0.9f, 0.22f, 0.12f, 0.12f, true, true).Box(0.3f, 1.5f, -0.9f, 0.22f, 0.12f, 0.12f, true, true);
                s.Use(C("E9E2D0")).Beam(V(-0.16f, 1.6f, -0.95f), V(-0.26f, 1.82f, -1f), 0.07f, 0.02f).Beam(V(0.16f, 1.6f, -0.95f), V(0.26f, 1.82f, -1f), 0.07f, 0.02f);
            };
            All["sheep"] = (s, look, seed) =>
            {
                Legs4(s, C("3B3532"), 0.45f, 0.2f, 0.36f, 0.09f);
                s.Still().Use(C("F6F1E7")).Blob(0f, 0.75f, 0f, 0.48f, 0.42f, 0.72f, 0.14f, seed);
                s.Use(C("3B3532")).Box(0f, 0.75f, -0.8f, 0.28f, 0.32f, 0.36f, true, true).Box(0f, 0.98f, -0.68f, 0.5f, 0.08f, 0.1f, true, true);
            };
            All["goat"] = (s, look, seed) =>
            {
                Color c = seed % 2 == 0 ? C("8D6B4E") : C("D8CDBE");
                Legs4(s, Dark(c), 0.55f, 0.18f, 0.4f, 0.08f);
                s.Still().Use(c).Box(0f, 0.52f, 0f, 0.42f, 0.45f, 1.05f, true, true).Box(0f, 0.9f, -0.68f, 0.26f, 0.32f, 0.42f, true, true);
                s.Use(C("4A4038")).Beam(V(-0.08f, 1.2f, -0.6f), V(-0.12f, 1.5f, -0.42f), 0.06f, 0.02f).Beam(V(0.08f, 1.2f, -0.6f), V(0.12f, 1.5f, -0.42f), 0.06f, 0.02f);
            };
            All["camel"] = (s, look, seed) =>
            {
                Color c = seed % 2 == 0 ? C("D3A366") : C("C08F56");
                Legs4(s, Dark(c, 0.12f), 1.25f, 0.27f, 0.72f, 0.12f);
                s.Still().Use(c).Blob(0f, 1.6f, 0f, 0.5f, 0.5f, 1.05f, 0.05f, 1).Blob(0f, 2.05f, 0.1f, 0.34f, 0.5f, 0.45f, 0.05f, 2);
                s.Beam(V(0f, 1.6f, -0.9f), V(0f, 1.75f, -1.5f), 0.32f, 0.26f).Beam(V(0f, 1.7f, -1.45f), V(0f, 2.5f, -1.75f), 0.26f, 0.2f).Box(0f, 2.4f, -1.95f, 0.26f, 0.3f, 0.55f, true, true);
                s.Use(RedPaint).Box(0f, 1.62f, 0.1f, 0.98f, 0.55f, 0.7f, true);
            };
            All["chicken"] = (s, look, seed) =>
            {
                s.Use(Yellow).Box(-0.07f, 0f, 0f, 0.04f, 0.2f, 0.04f).Box(0.07f, 0f, 0f, 0.04f, 0.2f, 0.04f);
                s.Use(seed % 2 == 0 ? White : C("B5642E")).Blob(0f, 0.36f, 0f, 0.2f, 0.19f, 0.28f, 0.08f, seed).Blob(0f, 0.6f, -0.24f, 0.11f, 0.14f, 0.11f, 0.05f, 2);
                s.Use(RedPaint).Box(0f, 0.72f, -0.24f, 0.04f, 0.09f, 0.12f).Use(Yellow).Box(0f, 0.58f, -0.37f, 0.05f, 0.05f, 0.08f);
            };
            All["husky"] = (s, look, seed) =>
            {
                Legs4(s, C("EDEFF2"), 0.4f, 0.13f, 0.34f, 0.08f);
                s.Still().Use(C("5F6B78")).Box(0f, 0.38f, 0f, 0.32f, 0.34f, 0.9f, true, true).Use(C("EDEFF2")).Box(0f, 0.6f, -0.56f, 0.28f, 0.3f, 0.32f, true, true).Use(C("5F6B78")).Box(0f, 0.82f, -0.5f, 0.3f, 0.12f, 0.2f, true, true);
                s.Beam(V(0f, 0.65f, 0.45f), V(0f, 0.95f, 0.62f), 0.13f, 0.07f);
            };
            All["penguin"] = (s, look, seed) =>
            {
                s.Use(C("26303B")).Turned(0f, 0f, 9, 0.2f, 0.05f, 0.3f, 0.35f, 0.24f, 0.75f, 0.17f, 0.95f, 0.18f, 1.1f, 0.02f, 1.24f);
                s.Use(White).Blob(0f, 0.45f, -0.09f, 0.22f, 0.36f, 0.24f, 0.03f, 1);
                s.Use(Yellow).Box(0f, 1f, -0.24f, 0.07f, 0.06f, 0.18f, true, true).Box(-0.1f, 0f, -0.12f, 0.12f, 0.05f, 0.22f).Box(0.1f, 0f, -0.12f, 0.12f, 0.05f, 0.22f);
                s.Use(C("26303B")).Beam(V(-0.26f, 0.8f, 0f), V(-0.4f, 0.4f, 0f), 0.08f, 0.05f).Beam(V(0.26f, 0.8f, 0f), V(0.4f, 0.4f, 0f), 0.08f, 0.05f);
            };
            All["bird"] = (s, look, seed) =>
            {
                s.Use(C("39424D")).Tri(V(0f, 0f, -0.12f), V(-0.75f, 0.25f, 0.1f), V(0f, 0f, 0.16f)).Tri(V(0f, 0f, 0.16f), V(0.75f, 0.25f, 0.1f), V(0f, 0f, -0.12f));
                s.Tri(V(0f, 0f, 0.16f), V(-0.75f, 0.25f, 0.1f), V(0f, 0f, -0.12f)).Tri(V(0f, 0f, -0.12f), V(0.75f, 0.25f, 0.1f), V(0f, 0f, 0.16f));
            };
        }

        // Four legs that walk, for animals that look at -z.
        private static void Legs4(Shape s, Color c, float high, float x, float z, float thick)
        {
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 })
                {
                    s.Limb(high, b * z, 0.5f, a == b ? 0f : Mathf.PI);
                    s.Use(c).Box(a * x, 0f, b * z, thick, high, thick, false, true);
                }
        }
    }
}
