using UnityEngine;

namespace Wars
{
    // The buildings of the farms and the town. Most have three looks: the first is simple, the last one is modern.
    public static partial class Models
    {
        // Rows of plants on brown earth. wide goes from left to right.
        private static void Rows(Shape s, float x, float z, float wide, float deep, int kind, int seed)
        {
            s.Use(kind == 5 ? C("8A6238") : C("9A6F42"), Mat.Crop).Box(x, 0f, z, wide, 0.14f, deep);
            int rows = Mathf.RoundToInt(deep / 1.5f);
            for (int r = 0; r < rows; r++)
            {
                float pz = z - deep / 2f + (r + 0.5f) * deep / rows;
                s.Use(C("7D5631"), Mat.Crop).Taper(x, 0.12f, pz, wide - 0.6f, 0.8f, 0.2f, wide - 0.7f, 0.35f);
                if (kind == 0) // wheat
                {
                    int n = Mathf.RoundToInt(wide / 1.6f);
                    for (int i = 0; i < n; i++) s.Use(Mix(C("E8C25A"), C("D9A93F"), Rnd(r, i + seed)), Mat.Leaf).Nut(x - wide / 2f + (i + 0.5f) * wide / n, 0.62f, pz, wide / n * 0.64f, 0.64f, 0.54f, 0.16f, i + r * 3);
                }
                else if (kind < 5)
                {
                    int n = Mathf.RoundToInt(wide / 1.3f);
                    for (int i = 0; i < n; i++)
                    {
                        float px = x - wide / 2f + (i + 0.5f) * wide / n, size = 0.42f + Rnd(r + seed, i) * 0.12f;
                        s.Use(kind == 2 ? C("5C9E4A") : Mix(C("6DB24E"), C("8CC65C"), Rnd(r, i)), Mat.Leaf).Nut(px, 0.46f, pz, size * 1.06f, size * (kind == 3 ? 1.6f : 0.9f), size * 1.06f, 0.22f, i + r * 5);
                        if (kind == 2) s.Use(C("E2503B")).Box(px + 0.2f, 0.62f, pz - 0.34f, 0.17f, 0.17f, 0.17f, true, true).Box(px - 0.22f, 0.44f, pz - 0.36f, 0.15f, 0.15f, 0.15f, true, true);
                        if (kind == 3) s.Use(C("F0C93C")).Box(px + 0.12f, 0.8f, pz - 0.34f, 0.12f, 0.3f, 0.12f, true, true);
                        if (kind == 4) s.Use(C("F28A2E")).Nut(px + 0.3f, 0.36f, pz - 0.28f, 0.27f, 0.22f, 0.27f, 0.08f, i);
                    }
                }
            }
        }

        private static void Silo(Shape s, float x, float z, float r, float high, Color c)
        {
            s.Use(c, Mat.Ribs).Cylinder(x, 0f, z, r, r, high, 16, false);
            s.Use(Light(c, 0.3f), Mat.Metal).Ball(x, high, z, r, r * 0.55f, r, 16, 0.5f);
            for (int i = 1; i < 4; i++) s.Use(Dark(c, 0.15f)).Cylinder(x, high * i / 4f, z, r + 0.05f, r + 0.05f, 0.14f, 16, false);
            s.Use(C("6C7680"), Mat.Metal).Beam(V(x + r * 0.7f, 0f, z - r * 0.85f), V(x + r * 0.7f, high, z - r * 0.85f), 0.07f).Beam(V(x + r * 0.7f - 0.4f, 0f, z - r * 0.95f), V(x + r * 0.7f - 0.4f, high, z - r * 0.95f), 0.07f);
            for (int i = 0; i < 8; i++) s.Beam(V(x + r * 0.7f, high * (i + 0.5f) / 8f, z - r * 0.85f), V(x + r * 0.7f - 0.4f, high * (i + 0.5f) / 8f, z - r * 0.95f), 0.05f);
        }

        // A glass house for plants, with a round roof.
        private static void GlassHouse(Shape s, float x, float z, float wide, float deep, int seed)
        {
            s.Push(x, 0f, z);
            s.Use(C("DAD6CC")).Box(0f, 0f, 0f, wide, 0.5f, deep, false);
            s.Use(C("7D5631"), Mat.Crop).Flat(0f, 0.3f, 0f, wide - 0.3f, deep - 0.3f);
            const int n = 8;
            float r = deep / 2f - 0.1f, high = deep * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n;
                Vector3 P(float px, float w) => V(px, 0.5f + Mathf.Sin(w) * high, -Mathf.Cos(w) * r);
                s.Use(C("CFEDEA"), Mat.Glass, 1f + (seed + i) % 5).Quad(P(-wide / 2f, a), P(-wide / 2f, b), P(wide / 2f, b), P(wide / 2f, a), 1f, 1f);
                s.Use(C("CFEDEA"), Mat.Glass, 2f).Tri(V(-wide / 2f, 0.5f, 0f), P(-wide / 2f, b), P(-wide / 2f, a)).Tri(P(wide / 2f, a), P(wide / 2f, b), V(wide / 2f, 0.5f, 0f));
                int ribs = Mathf.RoundToInt(wide / 2f);
                s.Use(White);
                for (int k = 0; k <= ribs; k++) { float px = -wide / 2f + wide * k / ribs; s.Beam(P(px, a), P(px, b), 0.12f); }
                if (i % 2 == 0) s.Beam(P(-wide / 2f, a), P(wide / 2f, a), 0.1f);
            }
            s.Use(C("4E8D6B")).Box(-wide / 2f - 0.02f, 0f, 0f, 0.14f, 2.1f, 1.3f, true, true);
            s.Pop();
        }

        // The wheel of a windmill is its own model, because it turns.
        private static void WindTower(Shape s, float x, float z)
        {
            s.Push(x, 0f, z);
            s.Use(C("F1E7D3"), Mat.Blocks).Cylinder(0f, 0f, 0f, 2.7f, 1.9f, 8.2f, 12);
            s.Use(C("A84632"), Mat.Tiles).Cylinder(0f, 8.2f, 0f, 2.25f, 0.15f, 2.4f, 12, false);
            s.Door(0f, 0f, -2.62f, 1.2f, 2.1f, DoorWood).Window(0f, 4.2f, -2.27f, 0.9f, 1.1f, White).Window(0f, 6.4f, -2.04f, 0.7f, 0.8f, White);
            s.Use(DarkWood).Pipe(V(0f, 8f, -1.5f), V(0f, 8f, -2.9f), 0.17f, 0.17f, 8);
            s.Pop();
        }

        private static void AddPlaces()
        {
            // ---------- The farms ----------
            All["field"] = (s, look, seed) => { Rows(s, 0f, 0f, 24f, 17f, look - 1, seed); Fence(s, 25.4f, 18.4f, 3f, C("B98A5A"), 0.8f); };
            All["paddock"] = (s, look, seed) =>
            {
                s.Use(Grass, Mat.Crop).Box(0f, 0f, 0f, 21f, 0.1f, 15f);
                Fence(s, 21f, 15f, 3f, C("C89A66"), 1f);
                s.Use(Wood, Mat.Planks).Box(6.5f, 0f, 4.6f, 3.4f, 0.55f, 1f).Use(C("5DB0D6"), Mat.Paint).Flat(6.5f, 0.57f, 4.6f, 3.1f, 0.75f);
                s.Use(C("E2BE5C"), Mat.Thatch).Blob(-7f, 0.4f, 4.7f, 1.6f, 1.2f, 1.3f, 0.14f, seed, -0.4f);
            };
            All["farm"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    s.Use(C("B8854F"), Mat.Planks).Box(0f, 0f, 0f, 9f, 3.8f, 8f);
                    s.Use(C("D9B45B"), Mat.Thatch).Gable(0f, 3.8f, 0f, 9f, 3.6f, 8f, 0.8f, C("B8854F"), Mat.Planks);
                    s.Use(C("5F3D22"), Mat.Planks).Box(0f, 0f, -4.05f, 3f, 3f, 0.14f);
                    s.Use(C("E9DCC5")).Beam(V(-1.45f, 0.1f, -4.16f), V(1.45f, 2.9f, -4.16f), 0.16f).Beam(V(1.45f, 0.1f, -4.16f), V(-1.45f, 2.9f, -4.16f), 0.16f);
                    s.Window(-3.2f, 1.4f, -4f, 1f, 1f, White).Window(3.2f, 1.4f, -4f, 1f, 1f, White);
                    s.Use(C("E2BE5C"), Mat.Thatch).Pipe(V(5.6f, 0.7f, -2.5f), V(7f, 0.7f, -2.5f), 0.7f, 0.7f, 12).Pipe(V(5.7f, 0.7f, -0.9f), V(7.1f, 0.7f, -0.9f), 0.7f, 0.7f, 12).Pipe(V(5.65f, 1.9f, -1.7f), V(7.05f, 1.9f, -1.7f), 0.7f, 0.7f, 12);
                    return;
                }
                Color red = look == 2 ? C("C0453A") : C("EDF1F3"), roof = look == 2 ? C("6A3B35") : C("3E6E9E");
                s.Use(red, look == 2 ? Mat.Planks : Mat.Ribs).Box(0f, 0f, 0f, 11f, 4.6f, 9.4f);
                // the round shoulder of a big barn
                float[] w = { 4.9f, 3.7f, 0f }, h = { 4.6f, 7f, 8.5f };
                for (int i = 0; i < 2; i++)
                {
                    s.Use(roof, look == 2 ? Mat.Tiles : Mat.Ribs).Quad(V(-5.9f, h[i], -w[i]), V(-5.9f, h[i + 1], -w[i + 1]), V(5.9f, h[i + 1], -w[i + 1]), V(5.9f, h[i], -w[i])).Quad(V(5.9f, h[i], w[i]), V(5.9f, h[i + 1], w[i + 1]), V(-5.9f, h[i + 1], w[i + 1]), V(-5.9f, h[i], w[i]));
                    s.Use(red, look == 2 ? Mat.Planks : Mat.Ribs).Quad(V(-5.5f, h[i], w[i]), V(-5.5f, h[i + 1], w[i + 1]), V(-5.5f, h[i + 1], -w[i + 1]), V(-5.5f, h[i], -w[i])).Quad(V(5.5f, h[i], -w[i]), V(5.5f, h[i + 1], -w[i + 1]), V(5.5f, h[i + 1], w[i + 1]), V(5.5f, h[i], w[i]));
                }
                s.Use(White).Box(0f, 0f, -4.76f, 3.8f, 3.6f, 0.12f).Use(Dark(red, 0.18f), Mat.Planks).Box(0f, 0.1f, -4.84f, 3.4f, 3.3f, 0.12f);
                s.Use(White).Beam(V(-1.65f, 0.15f, -4.94f), V(1.65f, 3.35f, -4.94f), 0.17f).Beam(V(1.65f, 0.15f, -4.94f), V(-1.65f, 3.35f, -4.94f), 0.17f).Box(0f, 0.1f, -4.94f, 0.17f, 3.3f, 0.1f);
                s.Window(-3.9f, 1.5f, -4.7f, 1.3f, 1.2f, White).Window(3.9f, 1.5f, -4.7f, 1.3f, 1.2f, White);
                Silo(s, 8f, 1.4f, 1.9f, 9f, C("DDE3EA"));
                if (look == 3) { Silo(s, 12.2f, 1.4f, 1.9f, 11f, C("DDE3EA")); s.Use(Steel, Mat.Metal).Beam(V(8f, 9.9f, 1.4f), V(12.2f, 11.9f, 1.4f), 0.4f); }
            };
            All["greenhouse"] = (s, look, seed) =>
            {
                GlassHouse(s, 0f, 0f, 13f, 6f, seed);
                Rows(s, 0f, 0f, 11.5f, 4.4f, 2, seed);
            };
            All["glasshouses"] = (s, look, seed) =>
            {
                for (int i = 0; i < 3; i++) { GlassHouse(s, 0f, (i - 1) * 6.6f, 22f, 6f, seed + i); Rows(s, 0f, (i - 1) * 6.6f, 20f, 4.4f, 1 + i % 2, seed + i); }
            };
            All["windmill"] = (s, look, seed) => WindTower(s, 0f, 0f);
            All["mast"] = (s, look, seed) => // a modern wind wheel
            {
                s.Use(White, Mat.Paint).Cylinder(0f, 0f, 0f, 0.7f, 0.34f, 21f, 12).Box(0f, 20.6f, 0.4f, 0.9f, 1f, 2.6f, true, true);
                s.Use(C("C9C1B2")).Cylinder(0f, 0f, 0f, 1.6f, 1.5f, 0.4f, 12);
            };
            All["sails"] = (s, look, seed) => // turns around its middle, in the plane that looks at you
            {
                if (look == 1)
                    for (int i = 0; i < 4; i++)
                    {
                        s.Push(Vector3.zero, Quaternion.Euler(0f, 0f, i * 90f), Vector3.one);
                        s.Use(DarkWood).Box(0f, 0f, 0f, 0.2f, 5.6f, 0.16f, true, true);
                        s.Use(C("F6F0E2")).Quad(V(0.1f, 1f, -0.02f), V(0.1f, 5.5f, -0.02f), V(1.5f, 5.5f, -0.14f), V(1.5f, 1f, -0.14f)).Quad(V(1.5f, 1f, -0.1f), V(1.5f, 5.5f, -0.1f), V(0.1f, 5.5f, 0.02f), V(0.1f, 1f, 0.02f));
                        s.Use(Wood);
                        for (int k = 0; k < 6; k++) s.Box(0.8f, 1f + k * 0.9f, -0.12f, 1.4f, 0.07f, 0.06f, true, true);
                        s.Pop();
                    }
                else
                    for (int i = 0; i < 3; i++)
                    {
                        s.Push(Vector3.zero, Quaternion.Euler(0f, 0f, i * 120f), Vector3.one);
                        s.Use(White, Mat.Paint).Quad(V(-0.25f, 0.4f, -0.05f), V(-0.12f, 8.6f, 0f), V(0.12f, 8.6f, 0f), V(0.55f, 0.9f, 0.1f)).Quad(V(0.55f, 0.9f, 0.14f), V(0.12f, 8.6f, 0.04f), V(-0.12f, 8.6f, 0.04f), V(-0.25f, 0.4f, 0.02f));
                        s.Use(RedPaint).Quad(V(-0.17f, 6.6f, -0.04f), V(-0.14f, 7.4f, -0.03f), V(0.19f, 7.4f, -0.02f), V(0.24f, 6.6f, -0.02f));
                        s.Pop();
                    }
                s.Use(C("DADFE3"), Mat.Metal).Ball(0f, 0f, -0.1f, 0.42f, 0.42f, 0.5f, 10);
            };
            All["mine"] = (s, look, seed) =>
            {
                Color stone = look == 1 ? C("B08A62") : look == 2 ? C("8E8C84") : C("93A7B7");
                s.Use(stone).Blob(-3f, 0f, 5f, 9f, 9.5f, 7.5f, 0.2f, 3, -0.3f).Use(Dark(stone, 0.08f)).Blob(6f, 0f, 6f, 8f, 7f, 6.5f, 0.22f, 9, -0.3f).Use(Light(stone, 0.08f)).Blob(-9.5f, 0f, 5.5f, 5.6f, 5f, 5f, 0.22f, 14, -0.3f);
                if (look == 3) s.Use(SnowWhite, Mat.Snow).Blob(-3f, 5f, 5f, 6.6f, 5f, 5.6f, 0.16f, 3, -0.2f).Blob(6f, 3.6f, 6f, 5.6f, 3.6f, 4.8f, 0.16f, 9, -0.2f);
                // the way in, held up by beams
                s.Push(1f, 0f, -2.6f);
                s.Use(stone).Taper(0f, 0f, 1.6f, 6.4f, 4.4f, 4.6f, 5.4f, 3.4f);
                s.Use(C("17110D")).Quad(V(-1.8f, 0f, -0.7f), V(-1.5f, 3f, -0.5f), V(1.5f, 3f, -0.5f), V(1.8f, 0f, -0.7f));
                s.Use(C("8A5A33"), Mat.Planks).Beam(V(-1.95f, 0f, -0.85f), V(-1.65f, 3.2f, -0.65f), 0.36f).Beam(V(1.95f, 0f, -0.85f), V(1.65f, 3.2f, -0.65f), 0.36f).Box(0f, 3.05f, -0.75f, 4.4f, 0.42f, 0.42f, true, true);
                s.Use(WarmLamp, Mat.Lamp, 2.4f).Box(0f, 2.68f, -1f, 0.3f, 0.34f, 0.3f, true, true);
                s.Pop();
                s.Use(C("6E6A66"), Mat.Metal).Box(0.45f, 0.08f, -6.6f, 0.09f, 0.12f, 7.6f).Box(1.55f, 0.08f, -6.6f, 0.09f, 0.12f, 7.6f);
                for (int i = 0; i < 9; i++) s.Use(DarkWood).Box(1f, 0f, -3.2f - i * 0.85f, 1.7f, 0.1f, 0.26f);
            };
            All["minecart"] = (s, look, seed) =>
            {
                s.Use(C("6B7079"), Mat.Metal).Taper(0f, 0.42f, 0f, 1f, 1.5f, 0.75f, 1.35f, 1.9f);
                foreach (float x in new[] { -0.55f, 0.55f }) foreach (float z in new[] { -0.55f, 0.55f }) s.Use(C("33373B")).Pipe(V(x - 0.06f, 0.36f, z), V(x + 0.06f, 0.36f, z), 0.24f, 0.24f, 10);
                s.Use(look == 1 ? C("4E4945") : C("C98A3A")).Blob(0f, 1.15f, 0f, 0.6f, 0.36f, 0.85f, 0.24f, seed);
            };
            All["drill"] = (s, look, seed) =>
            {
                s.Use(Concrete, Mat.Pavement).Box(0f, 0f, 0f, 12f, 0.35f, 10f);
                s.Use(C("16110E")).Disc(0f, 0.37f, 0f, 1.7f, 18).Use(Yellow).Cylinder(0f, 0.3f, 0f, 2f, 2f, 0.4f, 18, false).Cylinder(0f, 0.3f, 0f, 1.75f, 1.75f, 0.4f, 18, false);
                const float high = 17f;
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(Yellow, Mat.Metal).Beam(V(a * 3f, 0.35f, b * 3f), V(a * 0.7f, high, b * 0.7f), 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    float t0 = i / 6f, t1 = (i + 1) / 6f, w0 = Mathf.Lerp(3f, 0.7f, t0), w1 = Mathf.Lerp(3f, 0.7f, t1), y0 = Mathf.Lerp(0.35f, high, t0), y1 = Mathf.Lerp(0.35f, high, t1);
                    foreach (int k in new[] { -1, 1 })
                    {
                        s.Use(C("D99F1F"), Mat.Metal).Beam(V(-w0, y0, k * w0), V(w1, y1, k * w1), 0.14f).Beam(V(w0, y0, k * w0), V(-w1, y1, k * w1), 0.14f).Beam(V(k * w0, y0, -w0), V(k * w1, y1, w1), 0.14f).Beam(V(k * w0, y0, w0), V(k * w1, y1, -w1), 0.14f);
                        s.Beam(V(-w1, y1, k * w1), V(w1, y1, k * w1), 0.14f).Beam(V(k * w1, y1, -w1), V(k * w1, y1, w1), 0.14f);
                    }
                }
                s.Use(RedPaint).Box(0f, high, 0f, 2.1f, 0.6f, 2.1f, true, true).Use(C("FF4A3D"), Mat.Red).Ball(0f, high + 0.95f, 0f, 0.32f, 0.32f, 0.32f, 7);
                s.Use(White, Mat.Ribs).Box(4.4f, 0.35f, 3f, 2.8f, 2.6f, 3.4f).Use(BluePaint).Box(4.4f, 2.95f, 3f, 3.1f, 0.2f, 3.7f, true, true).Window(4.4f, 1.4f, 1.3f, 1.5f, 1f, C("DADADA"));
                s.Use(C("5E6B78"), Mat.Metal).Cylinder(-4.6f, 0.35f, 2.8f, 1f, 1f, 2.4f, 12).Cylinder(-4.6f, 0.35f, 0.2f, 0.8f, 0.8f, 1.8f, 12).Pipe(V(-4.6f, 1f, 2.8f), V(-1.6f, 0.6f, 0.4f), 0.17f, 0.17f, 8);
            };
            All["auger"] = (s, look, seed) => // the big screw, it turns and moves up and down
            {
                s.Use(C("C9CED4"), Mat.Metal).Cylinder(0f, 0f, 0f, 0.3f, 0.3f, 13f, 10);
                for (int i = 0; i < 44; i++)
                {
                    float a = i * 0.62f, b = a + 0.62f, y0 = i * 0.2f, y1 = y0 + 0.2f;
                    Vector3 P(float w, float y, float r) => V(Mathf.Cos(w) * r, y, Mathf.Sin(w) * r);
                    s.Use(i % 2 == 0 ? C("9AA5AF") : C("B6BFC7"), Mat.Metal).Quad(P(a, y0, 0.3f), P(b, y1, 0.3f), P(b, y1, 1.15f), P(a, y0, 1.15f)).Quad(P(a, y0 - 0.05f, 1.15f), P(b, y1 - 0.05f, 1.15f), P(b, y1 - 0.05f, 0.3f), P(a, y0 - 0.05f, 0.3f));
                }
                s.Use(RedPaint).Box(0f, 11.6f, 0f, 1.6f, 1.3f, 1.6f, true, true);
            };

            // ---------- The town ----------
            All["well"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    s.Use(C("CDBB98"), Mat.Pavement).Cylinder(0f, 0f, 0f, 3.6f, 3.6f, 0.12f, 16);
                    s.Use(Stone, Mat.Blocks).Cylinder(0f, 0.1f, 0f, 1.6f, 1.5f, 1.1f, 14, false).Use(Light(Stone, 0.2f)).Cylinder(0f, 1.2f, 0f, 1.7f, 1.7f, 0.18f, 14);
                    s.Use(C("2C6FA8"), Mat.Paint).Disc(0f, 1.4f, 0f, 1.25f, 14);
                    s.Use(DarkWood).Box(-1.5f, 1.2f, 0f, 0.24f, 2.4f, 0.24f).Box(1.5f, 1.2f, 0f, 0.24f, 2.4f, 0.24f).Pipe(V(-1.5f, 2.9f, 0f), V(1.7f, 2.9f, 0f), 0.13f, 0.13f, 8);
                    s.Use(C("A84632"), Mat.Tiles).Gable(0f, 3.6f, 0f, 3.8f, 1.3f, 2.8f, 0.25f, Wood, Mat.Planks);
                    s.Use(C("D9C08A")).Beam(V(0.2f, 1.9f, 0f), V(0.2f, 2.9f, 0f), 0.05f).Use(Wood, Mat.Planks).Cylinder(0.2f, 1.5f, 0f, 0.25f, 0.32f, 0.45f, 9);
                    s.Use(Wood, Mat.Planks).Cylinder(2.4f, 0.1f, -1.4f, 0.32f, 0.4f, 0.55f, 9);
                }
                else if (look == 2)
                {
                    s.Use(Concrete, Mat.Pavement).Box(0f, 0f, 0f, 9f, 0.15f, 9f);
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(Steel, Mat.Metal).Beam(V(a * 2.4f, 0.1f, b * 2.4f), V(a * 1.7f, 8f, b * 1.7f), 0.28f);
                    for (int i = 0; i < 2; i++) foreach (int k in new[] { -1, 1 }) { float y0 = 0.4f + i * 3.7f, y1 = y0 + 3.6f, w0 = 2.35f - i * 0.35f, w1 = w0 - 0.32f; s.Beam(V(-w0, y0, k * w0), V(w1, y1, k * w1), 0.13f).Beam(V(w0, y0, k * w0), V(-w1, y1, k * w1), 0.13f).Beam(V(k * w0, y0, -w0), V(k * w1, y1, w1), 0.13f).Beam(V(k * w0, y0, w0), V(k * w1, y1, -w1), 0.13f); }
                    s.Use(C("5FA8D0"), Mat.Ribs).Cylinder(0f, 8f, 0f, 2.9f, 2.9f, 3.6f, 18, false, true).Use(C("3E7FA6")).Cylinder(0f, 11.6f, 0f, 3.1f, 0.2f, 1.5f, 18, false);
                    s.Use(White).Cylinder(0f, 9.4f, 0f, 2.94f, 2.94f, 0.7f, 18, false).Use(Steel, Mat.Metal).Cylinder(0f, 0.1f, 0f, 0.35f, 0.35f, 8f, 9);
                    s.Use(C("E4D9C4")).Box(3f, 0.15f, -2.8f, 2.4f, 2.3f, 2.4f).Use(C("3E7FA6")).Box(3f, 2.45f, -2.8f, 2.8f, 0.2f, 2.8f, true, true).Door(3f, 0.15f, -4.02f, 0.9f, 1.8f, C("3E6B8C"));
                }
                else
                {
                    s.Use(Concrete, Mat.Pavement).Box(0f, 0f, 0f, 12f, 0.15f, 12f);
                    foreach (var p in new[] { V(-3f, 0f, 2.6f), V(3f, 0f, 2.6f) })
                    {
                        s.Use(C("DDE6EC"), Mat.Ribs).Cylinder(p.x, 0.1f, p.z, 2.7f, 2.7f, 5.2f, 20, false).Use(C("5FA8D0"), Mat.Metal).Ball(p.x, 5.3f, p.z, 2.7f, 1.3f, 2.7f, 20, 0.5f);
                        s.Use(C("3E8FC0")).Cylinder(p.x, 3.6f, p.z, 2.75f, 2.75f, 0.8f, 20, false);
                    }
                    s.Use(C("4FA9CC"), Mat.Paint).Disc(-3f, 0.95f, -3.2f, 2.1f, 18).Use(C("E3E6E8")).Cylinder(-3f, 0.1f, -3.2f, 2.35f, 2.35f, 1f, 18, false).Cylinder(-3f, 0.1f, -3.2f, 2.1f, 2.1f, 1f, 18, false);
                    s.Use(C("E9F1F7")).Box(3f, 0.15f, -3f, 5f, 3.4f, 3.8f).Use(C("3E7FA6")).Box(3f, 3.55f, -3f, 5.4f, 0.3f, 4.2f, true, true);
                    s.Use(GlassTint, Mat.Office, seed + 0.1f).Quad(V(0.8f, 1.2f, -4.94f), V(0.8f, 2.9f, -4.94f), V(5.2f, 2.9f, -4.94f), V(5.2f, 1.2f, -4.94f), 4f, 1f);
                    s.Use(C("3E8FC0"), Mat.Metal).Pipe(V(-3f, 0.7f, -1f), V(-3f, 0.7f, 0f), 0.35f, 0.35f, 10).Pipe(V(0f, 1f, 2.6f), V(0.4f, 1f, 2.6f), 0.35f, 0.35f, 10);
                }
            };
            All["workshop"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    Lot(s, 14f, 13f, C("C4A57B"), Mat.Plain, 0.06f);
                    s.Use(C("C08E58"), Mat.Planks).Box(0f, 0f, 1f, 11f, 4.2f, 8f);
                    for (int i = 0; i < 3; i++) // the teeth of the roof
                    {
                        float x0 = -5.6f + i * 3.75f, x1 = x0 + 3.75f;
                        s.Use(C("8E5A38"), Mat.Tiles).Quad(V(x0, 6.2f, -3.3f), V(x0, 6.2f, 5.3f), V(x1, 4.2f, 5.3f), V(x1, 4.2f, -3.3f));
                        s.Use(C("C08E58"), Mat.Planks).Tri(V(x0, 4.2f, -3.02f), V(x0, 6.15f, -3.02f), V(x1, 4.2f, -3.02f)).Tri(V(x1, 4.2f, 5.02f), V(x0, 6.15f, 5.02f), V(x0, 4.2f, 5.02f));
                        s.Use(C("BFE0EE"), Mat.Glass, 1f + i).Quad(V(x0, 4.2f, 5.1f), V(x0, 6.15f, 5.1f), V(x0, 6.15f, -3.1f), V(x0, 4.2f, -3.1f));
                    }
                    Chimney(s, 3.9f, 3.5f, 2.6f, 5.4f, C("9C5A45"), 1.1f);
                    s.Use(C("5F3D22"), Mat.Planks).Box(-2.2f, 0f, -3.08f, 3.2f, 3.1f, 0.16f).Use(C("4A2F1B")).Box(-2.2f, 0f, -3.18f, 0.08f, 3.1f, 0.06f);
                    s.Window(2.4f, 1.3f, -3f, 1.6f, 1.4f, White);
                    s.Use(C("8D9298"), Mat.Metal).Box(4.4f, 0.75f, -4.5f, 1.2f, 0.3f, 0.5f, true, true).Use(DarkWood).Box(4.4f, 0f, -4.5f, 0.6f, 0.75f, 0.5f); // an anvil
                    for (int i = 0; i < 5; i++) s.Use(i % 2 == 0 ? Wood : C("B98452")).Pipe(V(-5.8f, 0.3f + i / 3 * 0.5f, -4.9f + i % 3 * 0.55f), V(-3.2f, 0.3f + i / 3 * 0.5f, -4.9f + i % 3 * 0.55f), 0.26f, 0.26f, 8);
                }
                else if (look == 2)
                {
                    Lot(s, 14.5f, 13.6f, C("B4AEA4"));
                    s.Use(C("B0694A"), Mat.Brick).Box(0f, 0.1f, 1.2f, 12.6f, 6.4f, 9f);
                    s.Use(C("E6DCCB")).Box(0f, 6.5f, 1.2f, 13f, 0.5f, 9.4f, true, true);
                    for (int i = 0; i < 3; i++) { float x0 = -6.2f + i * 4.13f, x1 = x0 + 4.13f; s.Use(C("6E4634"), Mat.Ribs).Quad(V(x0, 8.7f, -3.2f), V(x0, 8.7f, 5.6f), V(x1, 7f, 5.6f), V(x1, 7f, -3.2f)); s.Use(C("B0694A"), Mat.Brick).Tri(V(x0, 7f, -3.1f), V(x0, 8.65f, -3.1f), V(x1, 7f, -3.1f)); s.Use(C("BFE0EE"), Mat.Glass, 1f + i).Quad(V(x0, 7f, 5.5f), V(x0, 8.65f, 5.5f), V(x0, 8.65f, -3.1f), V(x0, 7f, -3.1f)); }
                    s.Use(C("5A6673"), Mat.Ribs).Box(-3.2f, 0.1f, -3.38f, 4.4f, 3.8f, 0.14f).Use(Yellow).Box(-3.2f, 3.9f, -3.4f, 4.8f, 0.25f, 0.22f, true, true);
                    for (int i = 0; i < 3; i++) s.Window(1.3f + i * 1.9f, 1.2f, -3.3f, 1.3f, 2f, C("E6DCCB"));
                    for (int i = 0; i < 5; i++) s.Window(-4.9f + i * 2.45f, 4.6f, -3.3f, 1.4f, 1.3f, C("E6DCCB"));
                    Stack(s, 4.4f, 6.8f, 3.6f, 0.85f, 9.5f, C("A65F44"), true);
                    s.Push(5.7f, 0.1f, -5.2f); All["crates"](s, 1, 2); s.Pop();
                }
                else
                {
                    Lot(s, 15f, 14f, Concrete);
                    s.Use(C("E8EDF1"), Mat.Ribs).Box(0f, 0.1f, 1.4f, 13f, 6f, 9.4f);
                    s.Use(C("E8892F")).Box(0f, 5.4f, 1.4f, 13.3f, 0.9f, 9.7f, true, true);
                    s.Use(C("7FB4D6"), Mat.Office, seed + 0.1f).Quad(V(-6f, 0.9f, -3.36f), V(-6f, 5f, -3.36f), V(0.4f, 5f, -3.36f), V(0.4f, 0.9f, -3.36f), 5f, 2f);
                    s.Use(C("4C565F"), Mat.Ribs).Box(3.7f, 0.1f, -3.34f, 4.6f, 4.2f, 0.12f).Use(Yellow).Box(3.7f, 4.3f, -3.36f, 5f, 0.25f, 0.2f, true, true);
                    foreach (float x in new[] { -4.8f, -2.6f }) { s.Use(C("DFE4E8"), Mat.Metal).Cylinder(x, 6.3f, 3.4f, 0.65f, 0.55f, x < -4f ? 7.6f : 6f, 12); s.Use(RedPaint).Cylinder(x, x < -4f ? 12.4f : 10.8f, 3.4f, 0.6f, 0.58f, 0.8f, 12, false); }
                    // a yellow crane that runs over the yard
                    s.Use(Yellow, Mat.Metal).Box(6.9f, 0.1f, -5.4f, 0.4f, 7.4f, 0.4f).Box(0.6f, 0.1f, -5.4f, 0.4f, 7.4f, 0.4f).Box(3.75f, 7.3f, -5.4f, 7.2f, 0.6f, 0.6f, true, true).Use(C("33383D")).Box(3f, 6.8f, -5.4f, 0.8f, 0.5f, 0.8f, true, true).Beam(V(3f, 3.4f, -5.4f), V(3f, 6.8f, -5.4f), 0.07f).Use(C("7F8890"), Mat.Metal).Box(3f, 2.7f, -5.4f, 1.8f, 0.7f, 0.9f, true, true);
                    for (int i = 0; i < 4; i++) s.Use(C("CBD3DA"), Mat.Ribs).Box(-1f + i * 1.9f, 6.3f, 0.6f, 1.2f, 0.7f, 1.2f);
                }
            };
            All["lab"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    Lot(s, 12f, 12f, C("C9CCC8"));
                    s.Use(C("E9EEF3")).Box(0f, 0.1f, 1f, 9.4f, 3.7f, 7.4f).Use(C("5C7FA8")).Box(0f, 3.8f, 1f, 9.8f, 0.3f, 7.8f, true, true);
                    s.Use(C("DDE5EC")).Cylinder(-2f, 4.1f, 1.4f, 2.6f, 2.6f, 1f, 18, false).Use(C("8AA9C9"), Mat.Metal).Ball(-2f, 5.1f, 1.4f, 2.6f, 2.5f, 2.6f, 18, 0.5f);
                    s.Use(C("24384A")).Push(V(-2f, 5.1f, 1.4f), Quaternion.Euler(0f, -25f, 0f), Vector3.one).Box(0f, 0.7f, -1.62f, 0.8f, 1.6f, 1.6f, true, true).Use(C("F2F4F6"), Mat.Metal).Pipe(V(0f, 1.1f, -1f), V(0f, 2.3f, -3f), 0.34f, 0.42f, 10).Pop();
                    s.Door(1.4f, 0.1f, -2.72f, 1.3f, 2.3f, C("3E6B8C"));
                    s.Window(-2.7f, 1.2f, -2.7f, 2.2f, 1.4f, White).Window(3.6f, 1.2f, -2.7f, 1.3f, 1.4f, White);
                    s.Use(C("7BE0B5"), Mat.Lamp, 1.6f).Cylinder(3.3f, 4.1f, 0f, 0.35f, 0.35f, 1.2f, 9).Use(C("5C7FA8")).Cylinder(3.3f, 5.3f, 0f, 0.4f, 0.4f, 0.15f, 9);
                }
                else if (look == 2)
                {
                    Lot(s, 13.6f, 13.4f, C("C9CCC8"));
                    s.Use(C("EAF0F5"), Mat.Windows, seed + 0.2f).Walls(0f, 0.1f, 1.2f, 11.4f, 7.2f, 8.6f, 2, 2.9f);
                    s.Use(C("5C7FA8")).Box(0f, 7.3f, 1.2f, 11.9f, 0.5f, 9.1f, true, true).Box(0f, 3.6f, 1.2f, 11.6f, 0.25f, 8.8f, true, true);
                    s.Use(C("DDE5EC")).Cylinder(-2.9f, 7.8f, 1.8f, 2.3f, 2.3f, 0.8f, 18, false).Use(C("8AA9C9"), Mat.Metal).Ball(-2.9f, 8.6f, 1.8f, 2.3f, 2.2f, 2.3f, 18, 0.5f);
                    Dish(s, 3.2f, 7.8f, 2f, 1.7f, 20f);
                    s.Use(C("4E6D84"), Mat.Glass).Box(0f, 0.1f, -3.2f, 2.6f, 2.9f, 0.5f).Use(C("5C7FA8")).Box(0f, 3f, -3.7f, 3.4f, 0.25f, 1.6f, true, true);
                    s.Use(C("7BE0B5"), Mat.Lamp, 1.6f).Cylinder(4.9f, 0.1f, -4.4f, 0.4f, 0.4f, 1.8f, 9);
                }
                else
                {
                    Lot(s, 14.4f, 13.6f, C("C9CCC8"));
                    s.Use(C("5E9ACB"), Mat.Office, seed + 0.1f).Walls(-3f, 0.1f, 2f, 6f, 21f, 7f, 7, 1.9f).Use(White).Box(-3f, 21.1f, 2f, 6.4f, 0.5f, 7.4f, true, true);
                    s.Use(C("EDF3F9"), Mat.Windows, seed + 0.2f).Walls(3.4f, 0.1f, 1.4f, 7f, 7f, 8.4f, 2, 2.4f).Use(C("5C7FA8")).Box(3.4f, 7.1f, 1.4f, 7.4f, 0.4f, 8.8f, true, true);
                    s.Use(White, Mat.Metal).Ball(4.4f, 8.6f, 2.2f, 2f, 2f, 2f, 16);
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; s.Use(C("5EE0C8"), Mat.Lamp, 1.5f).Beam(V(4.4f + Mathf.Cos(a) * 2.02f, 8.6f, 2.2f + Mathf.Sin(a) * 2.02f), V(4.4f + Mathf.Cos(a + 0.785f) * 2.02f, 8.6f, 2.2f + Mathf.Sin(a + 0.785f) * 2.02f), 0.12f); }
                    Dish(s, -3f, 21.6f, 2f, 2.3f, -20f);
                    s.Use(C("FF4A3D"), Mat.Red).Ball(-5.2f, 22f, -0.6f, 0.22f, 0.22f, 0.22f, 6);
                    s.Use(C("4E6D84"), Mat.Glass).Box(3.4f, 0.1f, -3f, 2.6f, 3f, 0.5f);
                }
            };
            All["clinic"] = (s, look, seed) =>
            {
                Color green = C("2FA55A");
                if (look == 1)
                {
                    Lot(s, 12f, 12f, C("CFCBC0"));
                    s.Use(White).Box(0f, 0.1f, 1f, 9.4f, 4f, 7.4f).Use(green).Box(0f, 4.1f, 1f, 9.8f, 0.35f, 7.8f, true, true).Box(0f, 0.1f, 1f, 9.5f, 0.5f, 7.5f, false);
                    s.Door(0f, 0.1f, -2.72f, 1.8f, 2.4f, C("6FA8C9"));
                    Awning(s, 0f, 3.1f, -2.7f, 3f, 1.4f, green, White, 6);
                    s.Window(-3.1f, 1.3f, -2.7f, 1.7f, 1.4f, White).Window(3.1f, 1.3f, -2.7f, 1.7f, 1.4f, White);
                    Cross(s, 0f, 5.6f, -2.4f, 2f, green);
                    s.Use(Steel).Box(-0.6f, 4.4f, -2.2f, 0.14f, 0.5f, 0.14f).Box(0.6f, 4.4f, -2.2f, 0.14f, 0.5f, 0.14f);
                }
                else if (look == 2)
                {
                    Lot(s, 13.8f, 13.4f, C("CFCBC0"));
                    s.Use(White, Mat.Windows, seed + 0.2f).Walls(0f, 0.1f, 1.4f, 12f, 10.2f, 8.4f, 3, 2.4f).Use(green).Box(0f, 10.3f, 1.4f, 12.4f, 0.5f, 8.8f, true, true);
                    s.Use(C("DDEBE2")).Box(0f, 0.1f, -3f, 3.8f, 10.9f, 1f);
                    Cross(s, 0f, 8.7f, -3.56f, 2.3f, green);
                    s.Use(C("6FA8C9"), Mat.Glass, 3f).Box(0f, 0.1f, -3.55f, 2.8f, 2.8f, 0.2f).Use(green).Box(0f, 3f, -4.1f, 4.6f, 0.3f, 2f, true, true).Box(-2f, 0.1f, -4.9f, 0.18f, 2.9f, 0.18f).Box(2f, 0.1f, -4.9f, 0.18f, 2.9f, 0.18f);
                }
                else
                {
                    Lot(s, 15f, 14f, C("CFCBC0"));
                    s.Use(C("F6FAFC"), Mat.Windows, seed + 0.2f).Walls(-3.2f, 0.1f, 1.8f, 7.6f, 17f, 8.4f, 5, 2.4f).Use(green).Box(-3.2f, 17.1f, 1.8f, 8f, 0.5f, 8.8f, true, true);
                    s.Use(C("F6FAFC"), Mat.Windows, seed + 1.2f).Walls(4f, 0.1f, 1.4f, 6.8f, 10.2f, 9f, 3, 2.3f).Use(green).Box(4f, 10.3f, 1.4f, 7.2f, 0.4f, 9.4f, true, true);
                    s.Use(C("7FC0B0"), Mat.Office, seed + 0.1f).Walls(0.4f, 0.1f, -1.8f, 2.6f, 13.6f, 3f, 4, 1.3f).Use(White).Box(0.4f, 13.7f, -1.8f, 2.9f, 0.4f, 3.3f, true, true);
                    Cross(s, -3.2f, 15.2f, -2.46f, 2.8f, green);
                    s.Use(C("6B737B")).Cylinder(4f, 10.7f, 1.4f, 3.1f, 3.1f, 0.25f, 20).Use(White).Flat(3.3f, 10.98f, 1.4f, 0.4f, 2.4f).Flat(4.7f, 10.98f, 1.4f, 0.4f, 2.4f).Flat(4f, 10.98f, 1.4f, 1.2f, 0.4f);
                    s.Use(C("6FA8C9"), Mat.Glass, 3f).Box(4f, 0.1f, -3.2f, 3.4f, 3f, 0.4f).Use(green).Box(4f, 3.2f, -4f, 5f, 0.3f, 2.4f, true, true).Box(1.9f, 0.1f, -5f, 0.2f, 3.1f, 0.2f).Box(6.1f, 0.1f, -5f, 0.2f, 3.1f, 0.2f);
                }
            };
            All["ambulance"] = (s, look, seed) =>
            {
                s.Use(White, Mat.Metal).Box(0f, 0.45f, 0.5f, 1.9f, 1.75f, 3.6f, true, true).Box(0f, 0.45f, -1.8f, 1.85f, 0.75f, 1.2f, true, true);
                Glasses(s, 1.2f, 1.95f, 0.9f, 0.82f, -2.1f, -1.5f, -1.3f, -1.3f);
                s.Use(C("2FA55A")).Box(0f, 0.95f, 0.5f, 1.94f, 0.22f, 3.62f);
                s.Use(C("3D8BFF"), Mat.Red, 0.3f).Box(-0.4f, 2.2f, -0.9f, 0.4f, 0.17f, 0.25f).Use(C("FF4A3D"), Mat.Red, 0.8f).Box(0.4f, 2.2f, -0.9f, 0.4f, 0.17f, 0.25f);
                foreach (float x in new[] { -0.85f, 0.85f }) { Wheel(s, x, 0.38f, -1.6f, 0.38f, 0.22f, C("C9CED3")); Wheel(s, x, 0.38f, 1.4f, 0.38f, 0.22f, C("C9CED3")); }
                Lights(s, 0.65f, 0.75f, -2.42f, 2.32f, 0.26f);
            };
            All["market"] = (s, look, seed) =>
            {
                Color[] fruit = { C("F39C2F"), C("D8402F"), C("7FBF4A"), C("F2D33C"), C("8E4FA0") };
                void Stall(float x, float z, Color a, int k)
                {
                    s.Push(x, 0.1f, z);
                    s.Use(Wood, Mat.Planks).Box(0f, 0f, -0.3f, 3f, 0.95f, 1.3f);
                    foreach (int i in new[] { -1, 1 }) s.Use(DarkWood).Box(i * 1.45f, 0f, 0.7f, 0.12f, 2.7f, 0.12f).Box(i * 1.45f, 0f, -1f, 0.12f, 2.2f, 0.12f);
                    Awning(s, 0f, 2.75f, 0.8f, 3.5f, 2.1f, a, White, 6);
                    for (int i = 0; i < 3; i++)
                    {
                        s.Use(C("C89560"), Mat.Planks).Box(-0.95f + i * 0.95f, 0.95f, -0.4f, 0.85f, 0.18f, 0.95f);
                        for (int q = 0; q < 6; q++) s.Use(fruit[(i + k) % 5]).Ball(-1.2f + i * 0.95f + q % 3 * 0.25f, 1.2f, -0.65f + q / 3 * 0.35f, 0.14f, 0.14f, 0.14f, 6);
                    }
                    s.Pop();
                }
                if (look == 1)
                {
                    Lot(s, 13f, 12.4f, C("D0BC98"));
                    Stall(-4f, 2.6f, C("D8473D"), 0); Stall(0f, 3.2f, C("3D7FC1"), 1); Stall(4f, 2.6f, C("3E9A5B"), 2); Stall(-3f, -2.4f, C("F2A32E"), 3); Stall(3f, -2.4f, C("9A5BB5"), 4);
                    s.Push(0f, 0.1f, -4.8f); All["crates"](s, 1, 1); s.Pop();
                }
                else if (look == 2)
                {
                    Lot(s, 14.4f, 13.4f, C("D0BC98"));
                    s.Use(C("F2E2C4")).Box(0f, 0.1f, 1.6f, 13f, 7f, 8f).Use(C("B07A44")).Box(0f, 7.1f, 1.6f, 13.5f, 0.5f, 8.5f, true, true).Box(0f, 3.7f, 1.6f, 13.2f, 0.25f, 8.2f, true, true);
                    Color[] shop = { C("D8473D"), C("2F7FC1"), C("3E9A5B") };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -4.3f + i * 4.3f;
                        s.Use(C("FFE2A8"), Mat.Glass, 1f + i * 2f).Quad(V(x - 1.7f, 0.5f, -2.46f), V(x - 1.7f, 2.9f, -2.46f), V(x + 1.7f, 2.9f, -2.46f), V(x + 1.7f, 0.5f, -2.46f), 1f, 1f);
                        Awning(s, x, 3.6f, -2.4f, 3.8f, 1.5f, shop[i], White, 7);
                        for (int q = 0; q < 6; q++) s.Use(fruit[(i + q / 3) % 5]).Ball(x - 1.1f + q * 0.44f, 1f, -3f, 0.2f, 0.2f, 0.2f, 6);
                        s.Use(Wood, Mat.Planks).Box(x, 0.1f, -3f, 3f, 0.8f, 0.8f);
                        s.Window(x - 0.9f, 4.7f, -2.4f, 1.2f, 1.5f, White).Window(x + 0.9f, 4.7f, -2.4f, 1.2f, 1.5f, White);
                    }
                    s.Use(shop[seed % 3]).Box(0f, 7.6f, -2.3f, 6f, 1.3f, 0.3f, true, true);
                    for (int i = 0; i < 5; i++) s.Use(C("FFF0C0"), Mat.Lamp, 1.8f).Ball(-2.4f + i * 1.2f, 8.25f, -2.5f, 0.28f, 0.28f, 0.1f, 8);
                }
                else
                {
                    Lot(s, 16f, 14f, Paving);
                    s.Use(C("F3F5F7")).Box(0f, 0.1f, 1.6f, 14.6f, 7.4f, 9f).Use(C("D8473D")).Box(0f, 7.5f, 1.6f, 15f, 0.6f, 9.4f, true, true);
                    s.Use(GlassTint, Mat.Office, seed + 0.1f).Quad(V(-7f, 0.4f, -2.95f), V(-7f, 6.6f, -2.95f), V(-2.4f, 6.6f, -2.95f), V(-2.4f, 0.4f, -2.95f), 4f, 2f).Quad(V(2.4f, 0.4f, -2.95f), V(2.4f, 6.6f, -2.95f), V(7f, 6.6f, -2.95f), V(7f, 0.4f, -2.95f), 4f, 2f, 9f);
                    s.Use(C("8FC4DC"), Mat.Office, seed + 1.1f).Cylinder(0f, 0.1f, -2.4f, 2.4f, 2.4f, 8.4f, 14, false, false, 8f).Use(White).Cylinder(0f, 8.5f, -2.4f, 2.7f, 2.7f, 0.4f, 14);
                    s.Use(C("A9DCEF"), Mat.Glass, 5f).Ball(0f, 8.1f, 2.2f, 4.4f, 3f, 3.4f, 18, 0.5f).Use(White);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6f; for (int k = 0; k < 8; k++) { float u = k * Mathf.PI / 8f, v = u + Mathf.PI / 8f; Vector3 P(float w) => V(Mathf.Cos(w) * Mathf.Cos(a) * 4.43f, 8.1f + Mathf.Sin(w) * 3.02f, 2.2f + Mathf.Cos(w) * Mathf.Sin(a) * 3.43f); s.Beam(P(u), P(v), 0.13f); } }
                    s.Use(Steel, Mat.Metal).Cylinder(-6.6f, 0.1f, -5f, 0.25f, 0.25f, 8f, 8).Use(C("F39C2F")).Box(-6.6f, 7.4f, -5f, 2.8f, 2f, 0.5f, true, true).Use(White, Mat.Lamp, 1.3f).Ball(-6.6f, 8.4f, -5.28f, 0.6f, 0.6f, 0.1f, 12);
                }
            };
            All["work"] = (s, look, seed) => // a place where something is being built
            {
                s.Use(C("C9A36B"), Mat.Crop).Box(0f, 0f, 0f, 13.4f, 0.1f, 12.4f);
                s.Use(Concrete).Box(0f, 0.1f, 1f, 9f, 0.4f, 7f).Box(-4.2f, 0.5f, 1f, 0.4f, 2.6f, 7f).Box(0f, 0.5f, 4.3f, 9f, 3.4f, 0.4f).Box(4.2f, 0.5f, 2.6f, 0.4f, 2f, 3.8f);
                for (int i = 0; i < 4; i++) s.Use(C("B0694A"), Mat.Brick).Box(-3f + i * 2f, 0.5f, 4f, 1.6f, 4.2f + Rnd(seed, i), 0.2f);
                for (int i = 0; i < 5; i++) foreach (float z in new[] { -3.4f, -2.2f }) s.Use(Wood).Box(-4.8f + i * 2.4f, 0f, z, 0.15f, 5.6f, 0.15f);
                for (int k = 1; k < 4; k++) { s.Use(C("C89A66"), Mat.Planks).Box(0f, k * 1.75f, -2.8f, 10f, 0.12f, 1.3f, true, true); s.Use(Wood).Beam(V(-4.8f, k * 1.75f - 1.7f, -3.45f), V(-2.4f, k * 1.75f, -3.45f), 0.1f).Beam(V(2.4f, k * 1.75f, -3.45f), V(4.8f, k * 1.75f - 1.7f, -3.45f), 0.1f); }
                Mast(s, 5.6f, 0f, 4.8f, 1f, 15f, 9, Yellow, 0.14f);
                s.Use(Yellow, Mat.Metal).Beam(V(8.4f, 15.3f, 4.8f), V(-5.6f, 15.3f, 4.8f), 0.3f).Beam(V(5.6f, 17f, 4.8f), V(-4f, 15.4f, 4.8f), 0.08f).Beam(V(5.6f, 17f, 4.8f), V(8.2f, 15.4f, 4.8f), 0.08f).Box(5.6f, 15f, 4.8f, 0.8f, 2f, 0.8f);
                s.Use(C("7F8890")).Box(8f, 14.2f, 4.8f, 1.2f, 1.2f, 1.2f, true, true).Use(C("33383D")).Beam(V(-3.4f, 15.2f, 4.8f), V(-3.4f, 8.2f, 4.8f), 0.06f).Use(C("B0694A"), Mat.Brick).Box(-3.4f, 7.2f, 4.8f, 1.4f, 1f, 1f, true, true);
                s.Use(C("D9B27C")).Blob(4.6f, 0.1f, -4.4f, 1.6f, 1.1f, 1.2f, 0.12f, seed, -0.3f);
                Crate(s, -5.4f, 0.1f, -4.8f, 1.1f, Wood);
            };
            All["palace"] = (s, look, seed) =>
            {
                Color wall = C("F5F0E4"), gold = Gold;
                bool big = look > 1;
                s.Use(C("DCD5C7"), Mat.Blocks).Box(0f, 0f, 0f, big ? 38f : 24f, 0.7f, 17f).Box(0f, 0.7f, 0.8f, big ? 34f : 21f, 0.7f, 14f);
                for (int i = 0; i < 6; i++) s.Use(C("E9E3D7")).Box(0f, 0f, -8.7f - i * 0.45f, 9f, 1.4f - i * 0.23f, 0.5f);
                s.Use(wall, Mat.Windows, 3.2f).Walls(0f, 1.4f, 1.6f, big ? 32f : 19f, 8f, 10.4f, 2, 2.7f).Use(C("E4DCCB")).Box(0f, 9.4f, 1.6f, big ? 33f : 20f, 0.7f, 11.4f, true, true).Use(wall).Box(0f, 10.1f, 1.6f, big ? 32f : 19f, 0.9f, 0.5f);
                // the front with its pillars
                s.Use(wall).Box(0f, 1.4f, -3.9f, 10.6f, 8.2f, 1.2f);
                for (int i = 0; i < 6; i++) { float x = -5.4f + i * 2.16f; s.Use(C("FBF8F0")).Cylinder(x, 1.4f, -6.6f, 0.55f, 0.46f, 7.6f, 12).Use(C("E4DCCB")).Box(x, 1.4f, -6.6f, 1.3f, 0.4f, 1.3f).Box(x, 8.7f, -6.6f, 1.2f, 0.4f, 1.2f, true, true); }
                s.Use(C("E4DCCB")).Box(0f, 9.1f, -5.6f, 13.2f, 0.9f, 4f, true, true);
                s.Use(C("FBF8F0")).Tri(V(-6.6f, 10f, -7.6f), V(0f, 12.6f, -7.6f), V(6.6f, 10f, -7.6f)).Use(C("D8D0BF")).Quad(V(-6.6f, 10f, -7.6f), V(-6.6f, 10f, -3.6f), V(0f, 12.6f, -3.6f), V(0f, 12.6f, -7.6f)).Quad(V(0f, 12.6f, -7.6f), V(0f, 12.6f, -3.6f), V(6.6f, 10f, -3.6f), V(6.6f, 10f, -7.6f));
                Star(s, 0f, 11f, -7.7f, 0.75f, gold);
                s.Use(DoorWood, Mat.Planks).Box(0f, 1.4f, -4.56f, 2.4f, 4.4f, 0.16f).Use(gold).Box(0f, 5.8f, -4.56f, 3f, 0.25f, 0.3f, true, true);
                foreach (float x in new[] { -3.4f, 3.4f }) s.Window(x, 3f, -4.5f, 1.4f, 2.6f, White);
                // the golden dome
                s.Use(wall).Cylinder(0f, 9.9f, 1.6f, 4.6f, 4.4f, 3f, 20);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; s.Use(C("FBF8F0")).Cylinder(Mathf.Cos(a) * 4.7f, 10.1f, 1.6f + Mathf.Sin(a) * 4.7f, 0.26f, 0.24f, 2.7f, 7, false); s.Use(C("5F87A6"), Mat.Glass, 1f + i).Push(V(0f, 0f, 1.6f), Quaternion.Euler(0f, i * 30f + 15f, 0f), Vector3.one).Box(0f, 10.6f, -4.45f, 0.9f, 1.7f, 0.2f, true, true).Pop(); }
                s.Use(gold, Mat.Metal).Cylinder(0f, 12.9f, 1.6f, 4.9f, 4.9f, 0.35f, 20).Ball(0f, 13.2f, 1.6f, 4.4f, 4.2f, 4.4f, 20, 0.5f).Cylinder(0f, 17.3f, 1.6f, 0.5f, 0.35f, 1.3f, 10).Cylinder(0f, 18.6f, 1.6f, 0.14f, 0.05f, 3f, 6);
                foreach (float x in big ? new[] { -15.4f, 15.4f } : new[] { -9f, 9f })
                {
                    s.Use(wall, Mat.Blocks).Cylinder(x, 1.4f, -2.6f, 2f, 1.9f, 10.6f, 14).Use(C("E4DCCB")).Cylinder(x, 12f, -2.6f, 2.3f, 2.3f, 0.5f, 14).Use(gold, Mat.Metal).Ball(x, 12.5f, -2.6f, 1.9f, 2f, 1.9f, 14, 0.5f).Cylinder(x, 14.4f, -2.6f, 0.1f, 0.04f, 1.5f, 6);
                    s.Window(x, 4f, -4.55f, 0.9f, 1.8f, White).Window(x, 8f, -4.5f, 0.9f, 1.8f, White);
                }
            };
            All["stadium"] = (s, look, seed) =>
            {
                const int n = 32;
                Vector3 P(float a, float r, float y) => V(Mathf.Cos(a) * (13f + r), y, Mathf.Sin(a) * (8f + r));
                Color[] seats = { C("3D7FC1"), C("E8ECEF"), C("D8473D") };
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                    bool front = Mathf.Sin((a + b) / 2f) < -0.45f; // the front is low, so that you can see the pitch
                    for (int k = 0; k < (front ? 2 : 3); k++) s.Use(seats[(i / 4 + k) % 3]).Quad(P(b, 2.4f + k * 2.2f, 1.2f + k * 2.3f), P(b, 4.5f + k * 2.2f, 3.1f + k * 2.3f), P(a, 4.5f + k * 2.2f, 3.1f + k * 2.3f), P(a, 2.4f + k * 2.2f, 1.2f + k * 2.3f)).Use(C("B7BDC3")).Quad(P(b, 4.5f + k * 2.2f, 3.1f + k * 2.3f), P(b, 4.6f + k * 2.2f, 3.5f + k * 2.3f), P(a, 4.6f + k * 2.2f, 3.5f + k * 2.3f), P(a, 4.5f + k * 2.2f, 3.1f + k * 2.3f));
                    s.Use(C("C9CED3")).Quad(P(b, 2.4f, 0f), P(b, 2.4f, 1.2f), P(a, 2.4f, 1.2f), P(a, 2.4f, 0f));
                    if (front)
                    {
                        s.Use(C("DDE2E6"), Mat.Windows, 4.2f).Quad(P(a, 7.2f, 0f), P(a, 7.6f, 4.9f), P(b, 7.6f, 4.9f), P(b, 7.2f, 0f), 1f, 1f, i).Use(White).Quad(P(a, 7.6f, 4.9f), P(a, 6.6f, 5.4f), P(b, 6.6f, 5.4f), P(b, 7.6f, 4.9f));
                        continue;
                    }
                    s.Use(C("DDE2E6"), Mat.Windows, 4.2f).Quad(P(a, 9f, 0f), P(a, 10f, 8.4f), P(b, 10f, 8.4f), P(b, 9f, 0f), 1f, 2f, i);
                    s.Use(White, Mat.Ribs).Quad(P(a, 10.6f, 9.2f), P(a, 4.6f, 10.6f), P(b, 4.6f, 10.6f), P(b, 10.6f, 9.2f)).Quad(P(b, 10.6f, 9.1f), P(b, 4.6f, 10.5f), P(a, 4.6f, 10.5f), P(a, 10.6f, 9.1f));
                    s.Use(C("8E98A2"), Mat.Metal).Beam(P(a, 9.8f, 7.5f), P(a, 10.4f, 9.3f), 0.25f);
                }
                for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; s.Use(C("C96A4A")).Tri(P(b, 2.4f, 0.08f), V(0f, 0.08f, 0f), P(a, 2.4f, 0.08f)); }
                for (int i = 0; i < 8; i++) s.Use(i % 2 == 0 ? C("5DAA49") : C("6BB956"), Mat.Crop).Flat(-9.6f + i * 2.74f, 0.12f, 0f, 2.76f, 11.6f);
                s.Use(White).Flat(0f, 0.14f, 0f, 0.16f, 11f).Flat(0f, 0.14f, -5.5f, 21f, 0.16f).Flat(0f, 0.14f, 5.5f, 21f, 0.16f).Flat(-10.5f, 0.14f, 0f, 0.16f, 11f).Flat(10.5f, 0.14f, 0f, 0.16f, 11f);
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f; s.Beam(V(Mathf.Cos(a) * 1.8f, 0.12f, Mathf.Sin(a) * 1.8f), V(Mathf.Cos(b) * 1.8f, 0.12f, Mathf.Sin(b) * 1.8f), 0.14f); }
                foreach (float x in new[] { -10.5f, 10.5f }) s.Use(White).Box(x, 0.1f, -1.2f, 0.14f, 1.4f, 0.14f).Box(x, 0.1f, 1.2f, 0.14f, 1.4f, 0.14f).Box(x, 1.5f, 0f, 0.14f, 0.14f, 2.5f, true, true);
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                {
                    s.Push(a * 17.6f, 0f, b * 13.6f, a * b > 0 ? 45f : -45f);
                    Mast(s, 0f, 0f, 0f, 0.8f, 16f, 8, C("B9C1C8"), 0.12f);
                    s.Use(C("4A5058")).Box(0f, 16f, 0f, 3.6f, 2.2f, 0.4f, true, true);
                    for (int i = 0; i < 8; i++) s.Use(C("FFFBEA"), Mat.Lamp, 3.2f).Ball(-1.3f + i % 4 * 0.87f, 16.6f + i / 4 * 1f, b > 0 ? -0.25f : 0.25f, 0.36f, 0.36f, 0.12f, 8);
                    s.Pop();
                }
            };
        }
    }
}
