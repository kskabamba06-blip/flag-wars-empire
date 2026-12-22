using UnityEngine;

namespace Wars
{
    // Everything that walks, drives, flies or swims. All of it looks at -z.
    public static partial class Models
    {
        // ---------- People. Cloth gets the first colour of the figure, skin the second one ----------

        private enum Hat { Hair, Scarf, Straw, Helmet, Soldier, Turban, Knight, Fur, Cap, Tall }

        private static void Person(Shape s, Hat hat, int seed, Color legs, bool dress = false, float armSwing = 0.65f)
        {
            Color hair = new[] { C("2B211C"), C("4A3020"), C("1F1B1A"), C("6E4A2A"), C("8C8C8C") }[seed % 5];
            s.Shade(0.8f, 1.2f);
            foreach (int side in new[] { -1, 1 })
            {
                s.Limb(0.84f, 0f, dress ? 0.35f : 0.62f, side < 0 ? 0f : Mathf.PI);
                s.Use(legs).Box(side * 0.13f, 0.1f, 0f, 0.2f, 0.76f, 0.22f, false);
                s.Use(C("3A2C24")).Box(side * 0.13f, 0f, -0.05f, 0.21f, 0.13f, 0.33f, true, true);
                s.Limb(1.36f, 0f, armSwing, side < 0 ? Mathf.PI : 0f);
                s.Use(C("F2F2F2"), Mat.Cloth).Beam(V(side * 0.33f, 1.38f, 0f), V(side * 0.41f, 0.93f, -0.03f), 0.16f, 0.14f);
                s.Use(White, Mat.Skin).Box(side * 0.41f, 0.79f, -0.04f, 0.13f, 0.15f, 0.14f, true, true);
            }
            s.Still();
            if (dress) s.Use(White, Mat.Cloth).Taper(0f, 0.22f, 0f, 0.78f, 0.62f, 0.72f, 0.5f, 0.34f);
            s.Use(White, Mat.Cloth).Taper(0f, dress ? 0.9f : 0.8f, 0f, 0.5f, 0.32f, dress ? 0.56f : 0.66f, 0.62f, 0.34f);
            if (!dress) s.Use(C("4A3524")).Box(0f, 0.8f, 0f, 0.53f, 0.08f, 0.35f);
            s.Use(White, Mat.Skin).Cylinder(0f, 1.44f, 0f, 0.1f, 0.1f, 0.1f, 6, false).Ball(0f, 1.74f, 0f, 0.25f, 0.27f, 0.25f, 10);
            s.Use(C("20242A")).Box(-0.09f, 1.74f, -0.235f, 0.05f, 0.08f, 0.04f, true, true).Box(0.09f, 1.74f, -0.235f, 0.05f, 0.08f, 0.04f, true, true);
            switch (hat)
            {
                case Hat.Hair:
                    s.Use(hair).Ball(0f, 1.79f, 0.04f, 0.27f, 0.26f, 0.265f, 10, 0.52f).Box(0f, 1.62f, 0.17f, 0.42f, 0.2f, 0.12f, true, true);
                    if (seed % 3 == 1) s.Box(0f, 1.5f, -0.18f, 0.3f, 0.14f, 0.12f, true, true); // a beard
                    break;
                case Hat.Scarf:
                    s.Use(new[] { C("F5EFE4"), C("E58FB0"), C("7FA9D8"), C("C9A5E0"), C("8CC7A5") }[seed % 5]).Ball(0f, 1.77f, 0.05f, 0.29f, 0.29f, 0.28f, 10, 0.55f).Taper(0f, 1.38f, 0.04f, 0.6f, 0.44f, 0.34f, 0.46f, 0.36f, 0.04f);
                    break;
                case Hat.Straw:
                    s.Use(C("E6C36A"), Mat.Thatch).Cylinder(0f, 1.9f, 0f, 0.52f, 0.5f, 0.05f, 12, true, true).Cylinder(0f, 1.94f, 0f, 0.26f, 0.2f, 0.17f, 10);
                    break;
                case Hat.Helmet:
                    s.Use(Yellow).Ball(0f, 1.82f, 0f, 0.29f, 0.24f, 0.29f, 10, 0.5f).Cylinder(0f, 1.8f, -0.03f, 0.34f, 0.34f, 0.04f, 10, true, true);
                    break;
                case Hat.Soldier:
                    s.Use(White, Mat.Cloth).Ball(0f, 1.8f, 0.01f, 0.31f, 0.27f, 0.32f, 10, 0.55f).Box(0f, 1.79f, -0.27f, 0.36f, 0.05f, 0.14f, true, true);
                    s.Use(C("4A4F3E")).Box(0f, 0.96f, 0.23f, 0.42f, 0.46f, 0.18f, true, true).Box(0f, 1f, -0.18f, 0.44f, 0.24f, 0.08f, true, true);
                    break;
                case Hat.Turban:
                    s.Use(White, Mat.Cloth).Ball(0f, 1.92f, 0.02f, 0.31f, 0.17f, 0.31f, 10).Use(White).Ball(0f, 2f, 0.02f, 0.22f, 0.13f, 0.22f, 8);
                    s.Use(hair).Box(0f, 1.5f, -0.18f, 0.3f, 0.14f, 0.12f, true, true);
                    break;
                case Hat.Knight:
                    s.Use(C("C3CAD1"), Mat.Metal).Ball(0f, 1.8f, 0.01f, 0.29f, 0.3f, 0.3f, 10, 0.6f).Box(0f, 1.62f, -0.27f, 0.06f, 0.26f, 0.05f, true, true).Cylinder(0f, 2.06f, 0f, 0.05f, 0.01f, 0.2f, 6);
                    break;
                case Hat.Tall:
                    s.Use(C("22252B")).Cylinder(0f, 1.86f, 0f, 0.25f, 0.29f, 0.36f, 10).Box(0f, 1.86f, -0.27f, 0.34f, 0.04f, 0.16f, true, true).Use(Gold, Mat.Metal).Box(0f, 2.04f, -0.28f, 0.14f, 0.14f, 0.04f, true, true);
                    s.Use(White, Mat.Cloth).Cylinder(0f, 2.2f, -0.2f, 0.05f, 0.07f, 0.22f, 6);
                    break;
                case Hat.Fur:
                    s.Use(C("E9E2D4")).Blob(0f, 1.82f, 0.08f, 0.36f, 0.34f, 0.32f, 0.1f, seed).Use(White, Mat.Skin).Ball(0f, 1.74f, -0.1f, 0.21f, 0.23f, 0.18f, 8);
                    s.Use(C("20242A")).Box(-0.08f, 1.74f, -0.285f, 0.05f, 0.08f, 0.04f, true, true).Box(0.08f, 1.74f, -0.285f, 0.05f, 0.08f, 0.04f, true, true);
                    break;
                case Hat.Cap:
                    s.Use(White, Mat.Cloth).Cylinder(0f, 1.88f, 0f, 0.27f, 0.31f, 0.14f, 10).Use(C("22262B")).Box(0f, 1.87f, -0.26f, 0.36f, 0.04f, 0.18f, true, true);
                    break;
            }
        }

        private static void Rifle(Shape s)
        {
            s.Use(C("3A3F45"), Mat.Metal).Beam(V(-0.32f, 1.02f, -0.34f), V(0.34f, 1.24f, -0.42f), 0.07f).Beam(V(-0.32f, 1.02f, -0.34f), V(-0.62f, 0.92f, -0.31f), 0.045f);
            s.Use(C("6B4527")).Beam(V(0.2f, 1.18f, -0.4f), V(0.46f, 1.22f, -0.42f), 0.12f);
        }

        // ---------- Wheels ----------

        private static void Wheel(Shape s, float x, float y, float z, float r, float wide, Color rim)
        {
            s.Use(C("26282C")).Pipe(V(x - wide / 2f, y, z), V(x + wide / 2f, y, z), r, r, 12);
            float o = x > 0f ? wide / 2f + 0.01f : -wide / 2f - 0.01f;
            s.Use(rim, Mat.Metal).Pipe(V(x + o * 0.98f, y, z), V(x + o * 1.06f, y, z), r * 0.6f, r * 0.55f, 10);
        }

        private static void Lights(Shape s, float x, float y, float zFront, float zBack, float size)
        {
            foreach (int side in new[] { -1, 1 })
            {
                s.Use(C("FFF1C9"), Mat.Lamp, 2.2f).Box(side * x, y, zFront, size, size * 0.7f, 0.08f, true, true);
                s.Use(C("E8372C"), Mat.Lamp, 1.2f).Box(side * x, y, zBack, size, size * 0.7f, 0.08f, true, true);
            }
        }

        private static void Glasses(Shape s, float y0, float y1, float x0, float x1, float f0, float f1, float b0, float b1)
        {
            // the glass of a car: wide and low at its foot, narrower at the roof
            Color g = C("4E6D84");
            s.Use(g, Mat.Glass).Quad(V(-x0, y0, f0), V(-x1, y1, f1), V(x1, y1, f1), V(x0, y0, f0));
            s.Quad(V(x0, y0, b0), V(x1, y1, b1), V(-x1, y1, b1), V(-x0, y0, b0));
            s.Quad(V(-x0, y0, b0), V(-x1, y1, b1), V(-x1, y1, f1), V(-x0, y0, f0));
            s.Quad(V(x0, y0, f0), V(x1, y1, f1), V(x1, y1, b1), V(x0, y0, b0));
        }

        // ---------- Tanks ----------

        /// <summary>The lower half of a tank. armour goes from 1 to 3.</summary>
        private static void TankHull(Shape s, int armour)
        {
            Color track = C("34373A"), wheel = C("B9BDB8");
            float w = 1.02f + armour * 0.06f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (w + 0.36f);
                // the track: a long loop around the wheels
                Vector3[] loop = { V(x, 0.02f, -2.45f), V(x, 0.02f, 2.35f), V(x, 0.45f, 3.05f), V(x, 0.86f, 2.8f), V(x, 0.92f, -2.75f), V(x, 0.62f, -3.15f) };
                for (int i = 0; i < loop.Length; i++)
                {
                    Vector3 a = loop[i], b = loop[(i + 1) % loop.Length];
                    int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.3f));
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, k / (float)n), q = Vector3.Lerp(a, b, (k + 0.8f) / n), h = V(0.31f, 0f, 0f);
                        Vector3 up = Vector3.Cross(q - p, Vector3.right).normalized;
                        s.Use(k % 2 == 0 ? track : C("454A4D"));
                        Vector3 t = up * 0.07f;
                        s.Quad(p - h - t, q - h - t, q + h - t, p + h - t).Quad(p + h + t, q + h + t, q - h + t, p - h + t);
                        s.Quad(p - h + t, q - h + t, q - h - t, p - h - t).Quad(p + h - t, q + h - t, q + h + t, p + h + t);
                    }
                }
                for (int i = 0; i < 6; i++) { float z = -2.15f + i * 0.86f; s.Use(C("2C2F31")).Pipe(V(x - 0.24f, 0.44f, z), V(x + 0.24f, 0.44f, z), 0.4f, 0.4f, 12); s.Use(White, Mat.Paint).Pipe(V(x + side * 0.24f, 0.44f, z), V(x + side * 0.27f, 0.44f, z), 0.27f, 0.25f, 10); s.Use(wheel, Mat.Metal).Pipe(V(x + side * 0.26f, 0.44f, z), V(x + side * 0.31f, 0.44f, z), 0.1f, 0.09f, 8); }
                foreach (float z in new[] { -2.8f, 2.72f }) { s.Use(C("2C2F31")).Pipe(V(x - 0.22f, 0.6f, z), V(x + 0.22f, 0.6f, z), 0.29f, 0.29f, 10); s.Use(White, Mat.Paint).Pipe(V(x + side * 0.22f, 0.6f, z), V(x + side * 0.25f, 0.6f, z), 0.18f, 0.17f, 8); }
                // the shelf over the track
                s.Use(White, Mat.Paint).Box(x, 0.98f, -0.1f, 0.68f, 0.07f, 5.9f, true, true);
                s.Quad(V(x - 0.34f, 0.72f, -3.42f), V(x - 0.34f, 1.05f, -3.05f), V(x + 0.34f, 1.05f, -3.05f), V(x + 0.34f, 0.72f, -3.42f));
                if (armour >= 2) // plates that hang over the wheels
                    for (int i = 0; i < 5; i++) { s.Use(i % 2 == 0 ? White : C("EDEDED"), Mat.Paint).Box(x + side * 0.36f, armour >= 3 ? 0.38f : 0.52f, -2.3f + i * 1.12f, 0.07f, armour >= 3 ? 0.66f : 0.5f, 1.08f, true, true); s.Use(C("8E938F"), Mat.Metal).Box(x + side * 0.4f, 0.86f, -2.3f + i * 1.12f, 0.03f, 0.05f, 0.2f, true, true); }
                s.Use(C("FFF1C9"), Mat.Lamp, 2.4f).Box(side * 0.92f, 1.06f, -2.98f, 0.24f, 0.17f, 0.1f, true, true);
                s.Use(C("E8372C"), Mat.Lamp, 1.2f).Box(side * 1f, 0.95f, 3.06f, 0.2f, 0.12f, 0.06f, true, true);
            }
            // the body with its sloping front
            s.Use(White, Mat.Paint);
            float front = -3.25f, back = 3.02f;
            s.Quad(V(-w, 0.62f, front), V(-w, 1.28f, -1.75f), V(w, 1.28f, -1.75f), V(w, 0.62f, front)); // upper front
            s.Quad(V(-w, 0.28f, -2.65f), V(-w, 0.62f, front), V(w, 0.62f, front), V(w, 0.28f, -2.65f)); // lower front
            s.Quad(V(-w, 1.28f, -1.75f), V(-w, 1.28f, back), V(w, 1.28f, back), V(w, 1.28f, -1.75f)); // deck
            s.Quad(V(w, 0.34f, back - 0.25f), V(w, 1.28f, back), V(-w, 1.28f, back), V(-w, 0.34f, back - 0.25f)); // back
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * w;
                Vector3 a = V(x, 0.28f, -2.65f), a2 = V(x, 0.62f, front), c2 = V(x, 1.28f, -1.75f), d = V(x, 1.28f, back), e = V(x, 0.34f, back - 0.25f);
                if (side < 0) s.Quad(e, d, c2, a).Tri(a, c2, a2); else s.Quad(a, c2, d, e).Tri(a2, c2, a);
            }
            s.Use(C("3E4346"), Mat.Ribs).Flat(0f, 1.3f, 2.25f, 1.7f, 1.2f); // where the engine breathes
            s.Use(C("8E938F"), Mat.Metal).Pipe(V(-0.5f, 0.85f, 3f), V(-0.5f, 0.85f, 3.35f), 0.12f, 0.13f, 8).Pipe(V(0.5f, 0.85f, 3f), V(0.5f, 0.85f, 3.35f), 0.12f, 0.13f, 8);
            s.Use(C("DADADA"), Mat.Paint).Cylinder(-0.55f, 1.28f, -1.35f, 0.3f, 0.3f, 0.06f, 10); // the driver's hatch
            s.Use(C("5E4630"), Mat.Planks).Box(1.28f, 1.05f, 1.3f, 0.5f, 0.32f, 1.1f).Use(C("7B7F72")).Box(-1.3f, 1.05f, 1.6f, 0.5f, 0.3f, 1.5f);
            if (armour >= 3) for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) s.Use(i % 2 == 0 ? White : C("E4E4E4"), Mat.Paint).Push(V((i - 2) * 0.42f, 0.76f + k * 0.26f, -2.97f + k * 0.6f), Quaternion.Euler(-66f, 0f, 0f), Vector3.one).Box(0f, 0f, 0f, 0.38f, 0.5f, 0.12f, true, true).Pop();
        }

        /// <summary>The turret with its gun. It turns around the middle at y = 1.28.</summary>
        private static void TankTurret(Shape s, int gun, int armour)
        {
            float big = 0.92f + armour * 0.06f, h = 0.66f + armour * 0.05f;
            s.Use(C("4A4E50")).Cylinder(0f, 1.24f, 0.25f, 1.08f, 1.05f, 0.1f, 18);
            // a flat turret with a wedge in front
            float y0 = 1.33f, y1 = y0 + h;
            Vector3[] low = { V(-0.62f, y0, -1.62f), V(0.62f, y0, -1.62f), V(1.22f, y0, -0.55f), V(1.2f, y0, 1.25f), V(0.85f, y0, 1.75f), V(-0.85f, y0, 1.75f), V(-1.2f, y0, 1.25f), V(-1.22f, y0, -0.55f) };
            Vector3[] top = { V(-0.45f, y1, -0.95f), V(0.45f, y1, -0.95f), V(0.86f, y1, -0.3f), V(0.88f, y1, 1.12f), V(0.62f, y1, 1.5f), V(-0.62f, y1, 1.5f), V(-0.88f, y1, 1.12f), V(-0.86f, y1, -0.3f) };
            for (int i = 0; i < 8; i++) { low[i].x *= big; top[i].x *= big; }
            s.Use(White, Mat.Paint);
            for (int i = 0; i < 8; i++) { int k = (i + 1) % 8; s.Quad(low[i], top[i], top[k], low[k]); }
            s.Quad(top[7], top[2], top[1], top[0]).Quad(top[6], top[3], top[2], top[7]).Quad(top[5], top[4], top[3], top[6]);
            // the gun: longer and thicker with each step
            float length = 2.9f + gun * 0.55f, r = 0.085f + gun * 0.018f, y = 1.68f, z = -1.2f;
            s.Use(C("E2E2E2"), Mat.Paint).Box(0f, y - 0.27f, -1.32f, 0.66f, 0.54f, 0.5f, true, true).Pipe(V(0f, y, -1.5f), V(0f, y, -1.86f), 0.23f, 0.17f, 12);
            s.Use(White, Mat.Paint).Pipe(V(0f, y, z), V(0f, y, z - length), r * 1.12f, r, 12);
            float thick = z - length * 0.52f;
            s.Pipe(V(0f, y, thick + 0.32f), V(0f, y, thick - 0.32f), r * 1.75f, r * 1.75f, 12); // the thicker part in the middle
            s.Use(C("55595C"), Mat.Metal);
            if (gun == 1) s.Pipe(V(0f, y, z - length + 0.02f), V(0f, y, z - length - 0.16f), r * 1.3f, r * 1.3f, 12);
            else
            {
                float e = z - length;
                s.Pipe(V(0f, y, e + 0.02f), V(0f, y, e - 0.52f), r * 1.55f, r * 1.55f, 12);
                s.Use(C("26292B")).Box(0f, y - r * 0.5f, e - 0.15f, r * 3.4f, r, 0.1f, true, true).Box(0f, y - r * 0.5f, e - 0.36f, r * 3.4f, r, 0.1f, true, true);
            }
            s.Use(C("141618")).Pipe(V(0f, y, z - length - (gun == 1 ? 0.165f : 0.525f)), V(0f, y, z - length - (gun == 1 ? 0.17f : 0.53f)), r * 0.8f, r * 0.8f, 10);
            // hatches, a machine gun, an antenna, smoke pipes and a basket
            s.Use(C("DADADA"), Mat.Paint).Cylinder(-0.42f, y1, 0.45f, 0.34f, 0.32f, 0.2f, 12).Cylinder(0.45f, y1, 0.35f, 0.3f, 0.3f, 0.07f, 12);
            s.Use(C("4E6D84"), Mat.Glass).Box(-0.42f, y1 + 0.04f, 0.1f, 0.24f, 0.1f, 0.06f, true, true).Box(0.45f, y1, -0.3f, 0.3f, 0.2f, 0.22f, true, true);
            s.Use(C("3A3E41"), Mat.Metal).Box(-0.42f, y1 + 0.3f, 0.3f, 0.13f, 0.14f, 0.55f, true, true).Pipe(V(-0.42f, y1 + 0.38f, 0.05f), V(-0.42f, y1 + 0.4f, -0.75f), 0.035f, 0.03f, 6).Box(-0.42f, y1 + 0.18f, 0.4f, 0.07f, 0.16f, 0.07f);
            s.Cylinder(0.72f, y1, 1.15f, 0.03f, 0.012f, 2.3f, 5);
            foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 3; i++) s.Use(C("55595C"), Mat.Metal).Pipe(V(side * (1.02f + 0.06f * i) * big, 1.72f, -0.55f + i * 0.2f), V(side * (1.18f + 0.06f * i) * big, 1.86f, -0.72f + i * 0.2f), 0.06f, 0.06f, 7);
            s.Use(C("6E726A"));
            foreach (float up in new[] { 1.42f, 1.72f }) s.Beam(V(-0.95f, up, 2.12f), V(0.95f, up, 2.12f), 0.05f).Beam(V(-0.95f, up, 1.55f), V(-0.95f, up, 2.12f), 0.05f).Beam(V(0.95f, up, 1.55f), V(0.95f, up, 2.12f), 0.05f);
            foreach (float x in new[] { -0.95f, -0.3f, 0.3f, 0.95f }) s.Beam(V(x, 1.42f, 2.12f), V(x, 1.72f, 2.12f), 0.05f);
            s.Use(C("8A7B5C")).Pipe(V(-0.7f, 1.6f, 1.9f), V(0.5f, 1.6f, 1.9f), 0.16f, 0.16f, 8);
            if (armour >= 2) foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 3; i++) s.Use(i % 2 == 0 ? White : C("E6E6E6"), Mat.Paint).Push(V(side * 1.14f * big, 1.4f, -0.05f + i * 0.5f), Quaternion.Euler(0f, 0f, side * 26f), Vector3.one).Box(0f, 0f, 0f, 0.12f, 0.46f, 0.45f, true, true).Pop();
            if (armour >= 3) foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 2; i++) s.Use(i % 2 == 0 ? White : C("E6E6E6"), Mat.Paint).Push(V(side * (0.62f + 0.32f * i) * big, 1.42f, -1.42f + i * 0.5f), Quaternion.Euler(-34f, side * -30f, 0f), Vector3.one).Box(0f, 0f, 0f, 0.42f, 0.44f, 0.12f, true, true).Pop();
        }

        private static void AddMovers()
        {
            All["man"] = (s, look, seed) => Person(s, Hat.Hair, seed, new[] { C("3F4A5A"), C("5A4A3C"), C("30343A"), C("6B6250") }[seed % 4]);
            All["woman"] = (s, look, seed) => Person(s, Hat.Scarf, seed, C("5A4A5C"), true);
            All["farmer"] = (s, look, seed) => Person(s, Hat.Straw, seed, C("5A6E8C"));
            All["builder"] = (s, look, seed) => { Person(s, Hat.Helmet, seed, C("4A5568")); s.Use(C("FF8B2B")).Box(0f, 0.9f, 0f, 0.6f, 0.45f, 0.36f); };
            All["nomad"] = (s, look, seed) => Person(s, Hat.Turban, seed, C("D9CDB4"), true);
            All["eskimo"] = (s, look, seed) => Person(s, Hat.Fur, seed, C("6B4F3A"));
            All["leader"] = (s, look, seed) =>
            {
                Person(s, Hat.Cap, seed, C("2B3340"));
                s.Use(Gold).Box(-0.3f, 1.42f, 0f, 0.18f, 0.06f, 0.3f, true, true).Box(0.3f, 1.42f, 0f, 0.18f, 0.06f, 0.3f, true, true).Box(0f, 1.1f, -0.18f, 0.05f, 0.05f, 0.03f).Box(0f, 1.24f, -0.18f, 0.05f, 0.05f, 0.03f);
                Star(s, 0f, 1.95f, -0.33f, 0.09f, Gold);
            };
            All["doctor"] = (s, look, seed) => { Person(s, Hat.Hair, seed, C("5C7FA8")); Cross(s, 0.12f, 1.2f, -0.2f, 0.16f, C("2FA55A")); };
            All["soldier"] = (s, look, seed) => { Person(s, Hat.Soldier, seed, C("4B523F"), false, 0.18f); Rifle(s); };

            // Soldiers of the old times
            All["sword"] = (s, look, seed) =>
            {
                Person(s, Hat.Knight, seed, C("6E6A64"), false, 0.4f);
                s.Limb(1.36f, 0f, 0.4f, Mathf.PI);
                s.Use(C("DCE3E8"), Mat.Metal).Beam(V(-0.44f, 0.9f, -0.12f), V(-0.5f, 1.55f, -0.78f), 0.07f, 0.03f).Use(Gold).Beam(V(-0.58f, 0.98f, -0.18f), V(-0.32f, 0.98f, -0.18f), 0.06f);
                s.Limb(1.36f, 0f, 0.15f, 0f);
                s.Use(White, Mat.Cloth).Push(V(0.44f, 1.02f, -0.24f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one).Cylinder(0f, 0f, 0f, 0.36f, 0.33f, 0.07f, 14).Pop();
                s.Use(Gold, Mat.Metal).Ball(0.44f, 1.02f, -0.32f, 0.1f, 0.1f, 0.06f, 8);
            };
            All["spear"] = (s, look, seed) =>
            {
                Person(s, Hat.Knight, seed, C("6E6A64"), false, 0.2f);
                s.Limb(1.36f, 0f, 0.2f, Mathf.PI);
                s.Use(C("7A5333")).Beam(V(-0.42f, 0.05f, 0.02f), V(-0.46f, 2.7f, -0.35f), 0.06f).Use(C("DCE3E8"), Mat.Metal).Beam(V(-0.46f, 2.7f, -0.35f), V(-0.465f, 3.05f, -0.4f), 0.12f, 0.01f);
                s.Limb(1.36f, 0f, 0.1f, 0f);
                s.Use(White, Mat.Cloth).Box(0.42f, 0.55f, -0.26f, 0.56f, 0.95f, 0.07f, true, true).Use(Gold, Mat.Metal).Ball(0.42f, 1.05f, -0.31f, 0.09f, 0.09f, 0.05f, 8);
            };
            All["archer"] = (s, look, seed) =>
            {
                Person(s, Hat.Hair, seed, C("6B5A44"), false, 0.12f);
                for (int i = 0; i < 6; i++) // the bow
                {
                    float a = (i / 6f - 0.5f) * 2.4f, b = ((i + 1) / 6f - 0.5f) * 2.4f;
                    s.Use(C("7A4A24")).Beam(V(0.42f, 1.15f + Mathf.Sin(a) * 0.75f, -0.2f - Mathf.Cos(a) * 0.4f), V(0.42f, 1.15f + Mathf.Sin(b) * 0.75f, -0.2f - Mathf.Cos(b) * 0.4f), 0.055f);
                }
                s.Use(White).Beam(V(0.42f, 0.45f, -0.34f), V(0.42f, 1.85f, -0.34f), 0.015f);
                s.Use(C("7A4A24")).Pipe(V(-0.12f, 0.95f, 0.26f), V(0.14f, 1.6f, 0.3f), 0.11f, 0.12f, 7);
                for (int i = 0; i < 3; i++) s.Use(RedPaint).Beam(V(0.1f + i * 0.05f, 1.55f, 0.3f), V(0.14f + i * 0.05f, 1.78f, 0.31f), 0.04f);
            };
            All["rider"] = (s, look, seed) =>
            {
                Color c = new[] { C("7A4A2B"), C("3A2B24"), C("C9B59A"), C("9A6236") }[seed % 4];
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                    {
                        s.Limb(1.1f, b * 0.68f, 0.75f, (a > 0 ? 0.5f : 0f) + (b > 0 ? Mathf.PI : 0f));
                        s.Use(Dark(c, 0.15f)).Box(a * 0.22f, 0f, b * 0.68f, 0.16f, 1.1f, 0.18f, false, true);
                    }
                s.Still();
                s.Use(c).Box(0f, 1.02f, 0f, 0.6f, 0.68f, 1.8f, true, true).Beam(V(0f, 1.45f, -0.75f), V(0f, 2.1f, -1.25f), 0.42f, 0.32f).Box(0f, 1.95f, -1.5f, 0.28f, 0.34f, 0.72f, true, true);
                s.Use(Dark(c, 0.5f)).Beam(V(0f, 1.75f, -0.72f), V(0f, 2.36f, -1.2f), 0.14f).Beam(V(0f, 1.55f, 0.9f), V(0f, 0.75f, 1.2f), 0.18f, 0.08f);
                s.Use(White, Mat.Cloth).Box(0f, 1.35f, 0.12f, 0.68f, 0.4f, 0.95f, true).Use(Gold).Box(0f, 1.32f, 0.12f, 0.7f, 0.06f, 0.98f);
                s.Push(0f, 0.95f, 0.1f);
                foreach (int side in new[] { -1, 1 }) s.Use(C("4A4038")).Beam(V(side * 0.18f, 0.86f, 0f), V(side * 0.4f, 0.25f, -0.18f), 0.2f, 0.16f);
                s.Use(White, Mat.Cloth).Taper(0f, 0.8f, 0f, 0.5f, 0.34f, 0.66f, 0.62f, 0.34f);
                foreach (int side in new[] { -1, 1 }) s.Use(White, Mat.Cloth).Beam(V(side * 0.33f, 1.36f, 0f), V(side * 0.36f, 0.95f, -0.3f), 0.16f, 0.13f);
                s.Use(White, Mat.Skin).Ball(0f, 1.74f, 0f, 0.25f, 0.27f, 0.25f, 10).Use(C("20242A")).Box(-0.09f, 1.74f, -0.235f, 0.05f, 0.08f, 0.04f, true, true).Box(0.09f, 1.74f, -0.235f, 0.05f, 0.08f, 0.04f, true, true);
                s.Use(C("C3CAD1"), Mat.Metal).Ball(0f, 1.8f, 0.01f, 0.29f, 0.3f, 0.3f, 10, 0.6f).Cylinder(0f, 2.06f, 0f, 0.05f, 0.01f, 0.2f, 6);
                s.Use(C("7A5333")).Beam(V(-0.42f, 0.7f, 1f), V(-0.42f, 1.35f, -2.2f), 0.06f).Use(C("DCE3E8"), Mat.Metal).Beam(V(-0.42f, 1.35f, -2.2f), V(-0.42f, 1.43f, -2.6f), 0.11f, 0.01f);
                s.Pop();
            };
            All["cannon"] = (s, look, seed) =>
            {
                Wheel(s, -0.75f, 0.68f, 0f, 0.68f, 0.14f, C("8A5A33")); Wheel(s, 0.75f, 0.68f, 0f, 0.68f, 0.14f, C("8A5A33"));
                s.Use(C("7A5333"), Mat.Planks).Beam(V(-0.28f, 0.75f, -0.2f), V(-0.2f, 0.12f, 1.9f), 0.2f).Beam(V(0.28f, 0.75f, -0.2f), V(0.2f, 0.12f, 1.9f), 0.2f).Box(0f, 0.6f, 0f, 1.4f, 0.14f, 0.18f, true, true);
                s.Use(C("4B4F54"), Mat.Metal).Pipe(V(0f, 0.9f, 0.7f), V(0f, 1.25f, -1.5f), 0.27f, 0.17f, 12).Pipe(V(0f, 1.22f, -1.35f), V(0f, 1.27f, -1.6f), 0.23f, 0.23f, 12).Ball(0f, 0.88f, 0.76f, 0.2f, 0.2f, 0.2f, 8);
            };
            All["catapult"] = (s, look, seed) =>
            {
                foreach (float x in new[] { -0.9f, 0.9f }) foreach (float z in new[] { -1.1f, 1.1f }) Wheel(s, x, 0.42f, z, 0.42f, 0.16f, Wood);
                s.Use(Wood, Mat.Planks).Box(-0.65f, 0.4f, 0f, 0.22f, 0.24f, 3.2f, true, true).Box(0.65f, 0.4f, 0f, 0.22f, 0.24f, 3.2f, true, true).Box(0f, 0.42f, -1.3f, 1.4f, 0.2f, 0.2f, true, true).Box(0f, 0.42f, 1.3f, 1.4f, 0.2f, 0.2f, true, true);
                s.Beam(V(-0.65f, 0.6f, -0.5f), V(-0.65f, 1.9f, 0f), 0.16f).Beam(V(0.65f, 0.6f, -0.5f), V(0.65f, 1.9f, 0f), 0.16f).Beam(V(-0.8f, 1.85f, 0f), V(0.8f, 1.85f, 0f), 0.18f);
                s.Beam(V(0f, 0.6f, 0.1f), V(0f, 1.2f, 2.3f), 0.17f, 0.12f).Use(DarkWood).Cylinder(0f, 1.2f, 2.35f, 0.18f, 0.32f, 0.2f, 9).Use(C("8D8A84")).Blob(0f, 1.5f, 2.35f, 0.26f, 0.25f, 0.26f, 0.15f, 1);
            };

            // Cars
            All["car"] = (s, look, seed) =>
            {
                if (seed % 3 == 0) // a small car
                {
                    s.Use(White, Mat.Paint).Box(0f, 0.36f, 0f, 1.74f, 0.52f, 4f, true, true);
                    s.Taper(0f, 0.86f, 0f, 1.74f, 4f, 0.1f, 1.62f, 3.8f);
                    Glasses(s, 0.94f, 1.4f, 0.79f, 0.64f, -1.05f, -0.45f, 1.55f, 0.98f);
                    s.Use(White, Mat.Paint).Box(0f, 1.4f, 0.27f, 1.32f, 0.06f, 1.5f, true, true);
                    foreach (int k in new[] { -1, 1 }) s.Beam(V(k * 0.77f, 0.94f, 0.3f), V(k * 0.64f, 1.42f, 0.3f), 0.07f);
                }
                else if (seed % 3 == 1) // a big family car
                {
                    s.Use(White, Mat.Paint).Box(0f, 0.42f, 0f, 1.86f, 0.66f, 4.5f, true, true).Taper(0f, 1.08f, 0f, 1.86f, 4.5f, 0.1f, 1.74f, 4.3f);
                    Glasses(s, 1.16f, 1.72f, 0.84f, 0.72f, -0.95f, -0.45f, 2.05f, 1.85f);
                    s.Use(White, Mat.Paint).Box(0f, 1.72f, 0.7f, 1.48f, 0.07f, 2.4f, true, true);
                    foreach (int k in new[] { -1, 1 }) foreach (float z in new[] { 0.25f, 1.3f }) s.Beam(V(k * 0.82f, 1.16f, z), V(k * 0.71f, 1.74f, z), 0.08f);
                    s.Use(C("30353A")).Box(0f, 0.36f, 0f, 1.92f, 0.16f, 4.56f, true, true).Box(-0.6f, 1.8f, 0.7f, 0.06f, 0.06f, 2.1f).Box(0.6f, 1.8f, 0.7f, 0.06f, 0.06f, 2.1f);
                }
                else // a pickup
                {
                    s.Use(White, Mat.Paint).Box(0f, 0.45f, -0.9f, 1.82f, 0.62f, 2.9f, true, true).Box(0f, 0.45f, 1.45f, 1.82f, 0.3f, 1.9f, true, true).Box(-0.86f, 0.7f, 1.45f, 0.1f, 0.42f, 1.9f).Box(0.86f, 0.7f, 1.45f, 0.1f, 0.42f, 1.9f).Box(0f, 0.7f, 2.36f, 1.82f, 0.42f, 0.1f);
                    Glasses(s, 1.07f, 1.62f, 0.82f, 0.7f, -1.1f, -0.65f, 0.52f, 0.45f);
                    s.Use(White, Mat.Paint).Box(0f, 1.62f, -0.1f, 1.44f, 0.07f, 1.2f, true, true);
                    s.Use(C("C9A36B"), Mat.Planks).Box(0.2f, 0.76f, 1.3f, 1f, 0.5f, 0.9f);
                }
                float r = seed % 3 == 0 ? 0.34f : 0.39f, zf = seed % 3 == 0 ? 1.25f : 1.42f;
                foreach (float x in new[] { -0.82f, 0.82f }) { Wheel(s, x, r, -zf, r, 0.22f, C("C9CED3")); Wheel(s, x, r, zf, r, 0.22f, C("C9CED3")); }
                float half = seed % 3 == 0 ? 2f : seed % 3 == 1 ? 2.25f : 2.36f;
                Lights(s, 0.66f, 0.66f, -half - 0.01f, seed % 3 == 2 ? 2.42f : half + 0.01f, 0.3f);
                s.Use(C("2A2E33")).Box(0f, 0.44f, -half - 0.02f, 1f, 0.16f, 0.06f, true, true);
            };
            All["bus"] = (s, look, seed) =>
            {
                s.Use(White, Mat.Paint).Box(0f, 0.42f, 0f, 2.4f, 1.05f, 9.4f, true, true).Box(0f, 2.35f, 0f, 2.4f, 0.4f, 9.4f, true, true);
                s.Use(C("4E6D84"), Mat.Glass).Box(0f, 1.47f, 0f, 2.34f, 0.88f, 9.3f);
                for (int i = 0; i < 8; i++) { float z = -4.5f + i * 1.28f; s.Use(White, Mat.Paint).Box(-1.17f, 1.47f, z, 0.08f, 0.88f, 0.13f).Box(1.17f, 1.47f, z, 0.08f, 0.88f, 0.13f); }
                s.Use(White).Box(0f, 0.95f, 0f, 2.44f, 0.14f, 9.44f, true, true);
                s.Use(C("FFD35E"), Mat.Lamp, 1.6f).Box(0f, 2.42f, -4.72f, 1.5f, 0.26f, 0.06f, true, true);
                foreach (float x in new[] { -1.08f, 1.08f }) { Wheel(s, x, 0.48f, -3f, 0.48f, 0.28f, C("C9CED3")); Wheel(s, x, 0.48f, 2.8f, 0.48f, 0.28f, C("C9CED3")); }
                Lights(s, 0.9f, 0.7f, -4.72f, 4.72f, 0.36f);
            };
            All["truck"] = (s, look, seed) =>
            {
                s.Use(C("3A3F45")).Box(0f, 0.55f, 0.3f, 1.2f, 0.25f, 6.6f, true, true);
                s.Use(White, Mat.Paint).Box(0f, 0.65f, -2.55f, 2.2f, 1.05f, 1.7f, true, true);
                Glasses(s, 1.7f, 2.4f, 1.05f, 0.95f, -3.4f, -3.1f, -1.72f, -1.74f);
                s.Use(White, Mat.Paint).Box(0f, 2.4f, -2.42f, 1.95f, 0.1f, 1.4f, true, true);
                if (seed % 2 == 0) s.Use(C("F1EFE8"), Mat.Ribs).Box(0f, 0.85f, 1.1f, 2.3f, 2.1f, 5.1f, true, true);
                else
                {
                    s.Use(C("A9743F"), Mat.Planks).Box(0f, 0.85f, 1.1f, 2.3f, 0.2f, 5.1f, true, true).Box(-1.1f, 1f, 1.1f, 0.12f, 0.8f, 5.1f).Box(1.1f, 1f, 1.1f, 0.12f, 0.8f, 5.1f).Box(0f, 1f, 3.6f, 2.3f, 0.8f, 0.12f);
                    for (int i = 0; i < 6; i++) Crate(s, (i % 2 - 0.5f) * 1.05f, 1.05f, -0.7f + i / 2 * 1.4f, 0.95f, i % 3 == 0 ? Wood : C("C89560"));
                }
                foreach (float x in new[] { -0.98f, 0.98f }) foreach (float z in new[] { -2.4f, 1.6f, 2.8f }) Wheel(s, x, 0.5f, z, 0.5f, 0.3f, C("C9CED3"));
                Lights(s, 0.85f, 0.8f, -3.42f, 3.68f, 0.32f);
            };
            All["armytruck"] = (s, look, seed) =>
            {
                Color g = C("6E7A52");
                s.Use(C("3A3F35")).Box(0f, 0.6f, 0.3f, 1.2f, 0.25f, 6.6f, true, true);
                s.Use(g).Box(0f, 0.7f, -2.9f, 2f, 0.85f, 1.3f, true, true).Box(0f, 0.7f, -1.7f, 2.2f, 1f, 1.2f, true, true);
                Glasses(s, 1.7f, 2.35f, 1.05f, 0.98f, -2.3f, -2.15f, -1.12f, -1.12f);
                s.Use(g).Box(0f, 2.35f, -1.65f, 2.05f, 0.1f, 1.15f, true, true).Box(0f, 0.9f, 1.3f, 2.3f, 0.7f, 4.7f, true, true);
                s.Use(C("8B8A62"));
                for (int i = 0; i < 8; i++) { float a = Mathf.PI * i / 8f, b = Mathf.PI * (i + 1) / 8f; Vector3 P(float w, float z) => V(-Mathf.Cos(w) * 1.15f, 1.6f + Mathf.Sin(w) * 1.1f, z); s.Quad(P(a, -1.05f), P(a, 3.65f), P(b, 3.65f), P(b, -1.05f)); s.Tri(P(a, -1.05f), P(b, -1.05f), V(0f, 1.6f, -1.05f)).Tri(P(b, 3.65f), P(a, 3.65f), V(0f, 1.6f, 3.65f)); }
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -2.5f, 1.3f, 2.6f }) Wheel(s, x, 0.54f, z, 0.54f, 0.32f, C("6B7050"));
                Lights(s, 0.75f, 0.95f, -3.57f, 3.68f, 0.28f);
            };
            All["cart"] = (s, look, seed) =>
            {
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { s.Limb(0.85f, -2.1f + b * 0.45f, 0.5f, a == b ? 0f : Mathf.PI); s.Use(C("6E5140")).Box(a * 0.18f, 0f, -2.1f + b * 0.45f, 0.13f, 0.85f, 0.14f, false, true); }
                s.Still().Use(C("8A6A50")).Box(0f, 0.8f, -2.1f, 0.5f, 0.55f, 1.3f, true, true).Beam(V(0f, 1.2f, -2.65f), V(0f, 1.6f, -3f), 0.32f, 0.25f).Box(0f, 1.48f, -3.2f, 0.24f, 0.3f, 0.6f, true, true);
                s.Use(Wood, Mat.Planks).Box(0f, 0.75f, 0.6f, 1.6f, 0.14f, 2.6f, true, true).Box(-0.76f, 0.85f, 0.6f, 0.1f, 0.5f, 2.6f).Box(0.76f, 0.85f, 0.6f, 0.1f, 0.5f, 2.6f).Beam(V(-0.4f, 0.8f, -0.6f), V(-0.35f, 1f, -2.6f), 0.08f).Beam(V(0.4f, 0.8f, -0.6f), V(0.35f, 1f, -2.6f), 0.08f);
                Wheel(s, -0.95f, 0.62f, 0.7f, 0.62f, 0.14f, C("A06C3E")); Wheel(s, 0.95f, 0.62f, 0.7f, 0.62f, 0.14f, C("A06C3E"));
                s.Use(C("E2BE5C"), Mat.Thatch).Blob(0f, 1.2f, 0.6f, 0.78f, 0.55f, 1.2f, 0.12f, seed, -0.4f);
            };
            All["tractor"] = (s, look, seed) =>
            {
                s.Use(C("D8473D"), Mat.Metal).Box(0f, 0.75f, -0.95f, 0.85f, 0.75f, 1.9f, true, true).Box(0f, 0.7f, 0.55f, 1.1f, 0.55f, 1.2f, true, true);
                s.Use(C("2E3236")).Box(0f, 0.85f, -1.92f, 0.7f, 0.5f, 0.06f, true, true).Cylinder(0.25f, 1.5f, -1.2f, 0.07f, 0.06f, 0.9f, 7);
                s.Use(C("7FA9C4"), Mat.Glass).Box(0f, 1.5f, 0.5f, 1.1f, 0.85f, 1.15f).Use(C("D8473D")).Box(0f, 2.35f, 0.5f, 1.35f, 0.12f, 1.4f, true, true);
                Wheel(s, -0.8f, 0.8f, 0.7f, 0.8f, 0.4f, Yellow); Wheel(s, 0.8f, 0.8f, 0.7f, 0.8f, 0.4f, Yellow); Wheel(s, -0.62f, 0.45f, -1.45f, 0.45f, 0.26f, Yellow); Wheel(s, 0.62f, 0.45f, -1.45f, 0.45f, 0.26f, Yellow);
                Lights(s, 0.3f, 1.25f, -1.95f, 1.2f, 0.16f);
            };

            All["tank"] = (s, look, seed) => { TankHull(s, Mathf.Clamp(seed == 0 ? 1 : seed, 1, 3)); TankTurret(s, Mathf.Clamp(look, 1, 3), Mathf.Clamp(seed == 0 ? 1 : seed, 1, 3)); };
            All["tankhull"] = (s, look, seed) => TankHull(s, Mathf.Clamp(look, 1, 3));
            All["tankturret"] = (s, look, seed) => TankTurret(s, Mathf.Clamp(look, 1, 3), Mathf.Clamp(seed == 0 ? 1 : seed, 1, 3));

            // Things that fly
            All["jet"] = (s, look, seed) =>
            {
                Color g = C("DDE1E4");
                s.Use(White, Mat.Paint).Pipe(V(0f, 0f, -5.4f), V(0f, 0f, -3.6f), 0.06f, 0.48f, 10).Pipe(V(0f, 0f, -3.6f), V(0f, 0f, 3.6f), 0.5f, 0.58f, 10).Pipe(V(0f, 0f, 3.6f), V(0f, 0f, 4.7f), 0.58f, 0.42f, 10);
                s.Use(C("22262B")).Pipe(V(0f, 0f, 4.7f), V(0f, 0f, 4.72f), 0.36f, 0.36f, 10).Use(C("FF9A3D"), Mat.Fire, 1.8f).Pipe(V(0f, 0f, 4.72f), V(0f, 0f, 6f), 0.3f, 0.04f, 8);
                s.Use(C("3F5F78"), Mat.Glass).Ball(0f, 0.42f, -2.7f, 0.33f, 0.34f, 1.05f, 10);
                foreach (int k in new[] { -1, 1 })
                {
                    s.Use(White, Mat.Paint);
                    Wing(s, k, V(0.45f, 0f, -1.4f), V(4.1f, 0f, 1.9f), V(4.1f, 0f, 2.6f), V(0.45f, 0f, 2.6f), 0.09f);
                    Wing(s, k, V(0.45f, 0.05f, 3f), V(2.1f, 0.05f, 4.4f), V(2.1f, 0.05f, 4.9f), V(0.45f, 0.05f, 4.5f), 0.07f);
                    s.Push(V(k * 0.42f, 0.35f, 0f), Quaternion.Euler(0f, 0f, k * -16f), Vector3.one).Box(0f, 0f, 3.75f, 0.1f, 1.55f, 1.2f, true, true).Pop();
                    s.Use(C("C9CDD1"), Mat.Metal).Pipe(V(k * 2.6f, -0.25f, 0.2f), V(k * 2.6f, -0.25f, 2.6f), 0.1f, 0.1f, 7).Pipe(V(k * 2.6f, -0.25f, 0.2f), V(k * 2.6f, -0.25f, -0.2f), 0.1f, 0.01f, 7);
                    s.Use(C("3A3F45")).Box(k * 0.62f, -0.32f, -1.1f, 0.42f, 0.5f, 1.2f, true, true).Use(g, Mat.Paint).Box(k * 0.62f, -0.35f, 0.6f, 0.46f, 0.55f, 2.4f, true, true);
                }
            };
            All["bomber"] = (s, look, seed) =>
            {
                s.Use(White, Mat.Paint).Ball(0f, 0f, -5.2f, 0.95f, 0.95f, 1.6f, 12).Pipe(V(0f, 0f, -5.2f), V(0f, 0f, 3f), 0.95f, 0.95f, 12, false).Pipe(V(0f, 0f, 3f), V(0f, 0.5f, 7f), 0.95f, 0.25f, 12);
                s.Use(C("3F5F78"), Mat.Glass).Box(0f, 0.35f, -5.9f, 1.2f, 0.42f, 0.7f, true, true);
                foreach (int k in new[] { -1, 1 })
                {
                    s.Use(White, Mat.Paint);
                    Wing(s, k, V(0.8f, 0.2f, -2.2f), V(8.4f, 0.6f, 0.8f), V(8.4f, 0.6f, 1.9f), V(0.8f, 0.2f, 1.2f), 0.2f);
                    Wing(s, k, V(0.2f, 0.5f, 5.2f), V(3f, 0.6f, 6.3f), V(3f, 0.6f, 7f), V(0.2f, 0.5f, 6.8f), 0.12f);
                    foreach (float x in new[] { 2.9f, 5.3f }) { float z = -1.7f + (x - 2.9f) * 0.42f; s.Use(C("C9CDD1"), Mat.Metal).Pipe(V(k * x, -0.2f, z - 0.9f), V(k * x, -0.2f, z + 1.1f), 0.38f, 0.3f, 10).Use(C("22262B")).Pipe(V(k * x, -0.2f, z - 0.91f), V(k * x, -0.2f, z - 0.92f), 0.31f, 0.31f, 10); }
                }
                s.Use(White, Mat.Paint).Quad(V(-0.06f, 0.6f, 4.6f), V(-0.06f, 2.9f, 6.5f), V(-0.06f, 2.9f, 7.4f), V(-0.06f, 0.6f, 7f)).Quad(V(0.06f, 0.6f, 7f), V(0.06f, 2.9f, 7.4f), V(0.06f, 2.9f, 6.5f), V(0.06f, 0.6f, 4.6f)).Beam(V(0f, 0.6f, 4.6f), V(0f, 2.9f, 6.5f), 0.12f);
            };
            All["heli"] = (s, look, seed) =>
            {
                s.Use(White, Mat.Paint).Ball(0f, 0f, -0.6f, 0.85f, 0.95f, 1.9f, 12).Pipe(V(0f, 0.25f, 0.9f), V(0f, 0.55f, 5.4f), 0.42f, 0.14f, 9);
                s.Use(C("3F5F78"), Mat.Glass).Ball(0f, 0.12f, -1.35f, 0.72f, 0.72f, 1.25f, 12);
                s.Use(White, Mat.Paint).Box(0f, 0.8f, 0f, 0.8f, 0.4f, 1.6f, true, true).Beam(V(0f, 0.5f, 5.1f), V(0f, 1.7f, 5.7f), 0.2f, 0.12f);
                s.Use(C("3A3F45"), Mat.Metal).Cylinder(0f, 1.15f, 0f, 0.1f, 0.1f, 0.4f, 7);
                foreach (int k in new[] { -1, 1 }) { s.Beam(V(k * 0.8f, -1.3f, -1.6f), V(k * 0.8f, -1.3f, 1.3f), 0.1f).Beam(V(k * 0.5f, -0.7f, -0.9f), V(k * 0.8f, -1.3f, -0.9f), 0.08f).Beam(V(k * 0.5f, -0.7f, 0.7f), V(k * 0.8f, -1.3f, 0.7f), 0.08f); s.Use(C("7B8078"), Mat.Metal).Pipe(V(k * 1.3f, -0.4f, -0.5f), V(k * 1.3f, -0.4f, 0.7f), 0.2f, 0.2f, 8).Beam(V(k * 0.6f, -0.1f, 0.1f), V(k * 1.35f, -0.2f, 0.1f), 0.1f).Use(C("3A3F45"), Mat.Metal); }
            };
            All["rotor"] = (s, look, seed) => { for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2f; s.Use(C("33383D")).Beam(V(0f, 0f, 0f), V(Mathf.Cos(a) * 4.4f, 0f, Mathf.Sin(a) * 4.4f), 0.16f, 0.12f); } };
            All["drone"] = (s, look, seed) =>
            {
                s.Use(C("EDEFF1"), Mat.Paint).Ball(0f, 0f, 0f, 0.42f, 0.2f, 0.62f, 10).Use(C("22262B")).Ball(0f, -0.14f, -0.42f, 0.14f, 0.14f, 0.14f, 8);
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                {
                    s.Use(C("4A5058")).Beam(V(a * 0.2f, 0f, b * 0.25f), V(a * 1f, 0.05f, b * 1f), 0.09f).Cylinder(a, 0f, b, 0.09f, 0.09f, 0.22f, 7);
                    s.Use(C("A9B2BA"), Mat.Paint).Disc(a, 0.24f, b, 0.55f, 14).Disc(a, 0.235f, b, 0.55f, 14, true);
                }
                s.Use(C("38FF7A"), Mat.Red, 0.2f).Box(0f, 0.18f, 0f, 0.1f, 0.06f, 0.1f);
            };
            All["wardrone"] = (s, look, seed) =>
            {
                s.Use(White, Mat.Paint).Ball(0f, 0f, -1.6f, 0.36f, 0.36f, 0.9f, 10).Pipe(V(0f, 0f, -1.6f), V(0f, 0f, 1.9f), 0.35f, 0.22f, 10);
                foreach (int k in new[] { -1, 1 }) { s.Use(White, Mat.Paint); Wing(s, k, V(0.2f, 0.1f, -0.5f), V(4.6f, 0.15f, -0.1f), V(4.6f, 0.15f, 0.35f), V(0.2f, 0.1f, 0.6f), 0.07f); s.Beam(V(k * 0.1f, 0.1f, 1.6f), V(k * 0.85f, 0.75f, 2.2f), 0.12f, 0.06f); s.Use(C("7B8078"), Mat.Metal).Pipe(V(k * 1.6f, -0.12f, -0.5f), V(k * 1.6f, -0.12f, 0.5f), 0.08f, 0.08f, 7); }
                s.Use(C("33383D")).Beam(V(-0.6f, 0f, 2f), V(0.6f, 0f, 2f), 0.06f);
            };
            All["missile"] = (s, look, seed) =>
            {
                // stands up, so that it can turn into its way
                s.Use(C("F2F3F4"), Mat.Paint).Cylinder(0f, 0f, 0f, 0.42f, 0.42f, 5.4f, 12, false).Use(RedPaint).Cylinder(0f, 5.4f, 0f, 0.42f, 0.02f, 1.3f, 12, false).Cylinder(0f, 4.4f, 0f, 0.43f, 0.43f, 0.25f, 12, false).Cylinder(0f, 1.3f, 0f, 0.43f, 0.43f, 0.18f, 12, false);
                for (int i = 0; i < 4; i++) { s.Push(0f, 0f, 0f, i * 90f); s.Use(C("4A5058")).Quad(V(0.4f, 0f, 0.03f), V(0.4f, 1.3f, 0.03f), V(1f, 0.35f, 0.03f), V(1f, -0.1f, 0.03f)).Quad(V(1f, -0.1f, -0.03f), V(1f, 0.35f, -0.03f), V(0.4f, 1.3f, -0.03f), V(0.4f, 0f, -0.03f)); s.Pop(); }
                s.Use(C("2A2E33")).Cylinder(0f, -0.35f, 0f, 0.36f, 0.28f, 0.35f, 10, false, true);
            };
            All["shell"] = (s, look, seed) => s.Use(C("FFD27A"), Mat.Fire, 1.6f).Ball(0f, 0f, 0f, 0.3f, 0.3f, 0.6f, 8);
            All["arrow"] = (s, look, seed) => { s.Use(C("8A6238")).Beam(V(0f, 0f, 0.7f), V(0f, 0f, -0.6f), 0.05f); s.Use(C("DCE3E8"), Mat.Metal).Beam(V(0f, 0f, -0.6f), V(0f, 0f, -0.85f), 0.11f, 0.01f); s.Use(White).Box(0f, -0.09f, 0.6f, 0.03f, 0.18f, 0.24f, true, true).Box(0f, -0.015f, 0.6f, 0.18f, 0.03f, 0.24f, true, true); };

            // Ships: the water is at y = 0
            All["warship"] = (s, look, seed) =>
            {
                Hull(s, 13f, 1.55f, 1.5f, C("8C98A4"), C("7F3A33"));
                s.Use(C("AAB4BD")).Box(0f, 1.5f, 1.2f, 2.1f, 1.1f, 5f, true).Box(0f, 2.6f, 0.4f, 1.7f, 0.9f, 2.6f, true).Use(C("4E6D84"), Mat.Glass).Box(0f, 2.85f, -0.95f, 1.6f, 0.38f, 0.12f, true, true);
                Mast(s, 0f, 3.5f, 0.6f, 0.5f, 2.2f, 3, C("7B8794"), 0.07f);
                s.Use(C("DDE2E6")).Ball(0f, 5.9f, 0.6f, 0.32f, 0.32f, 0.32f, 8).Use(C("5E6872")).Taper(0f, 2.6f, 2.6f, 1.1f, 1.2f, 1.2f, 0.8f, 0.9f, 0.2f);
                foreach (float z in new[] { -3.1f, 4.9f })
                {
                    float d = z < 0f ? -1f : 1f;
                    s.Use(C("98A3AE")).Taper(0f, 1.5f, z, 1.4f, 1.5f, 0.75f, 1f, 1.1f).Use(C("6E7984"), Mat.Metal).Pipe(V(-0.25f, 1.9f, z + d * 0.4f), V(-0.25f, 2.15f, z + d * 2.1f), 0.1f, 0.08f, 7).Pipe(V(0.25f, 1.9f, z + d * 0.4f), V(0.25f, 2.15f, z + d * 2.1f), 0.1f, 0.08f, 7);
                }
                s.Use(White, Mat.Paint).Box(-0.78f, 1.5f, -4.9f, 0.05f, 0.05f, 0.05f);
            };
            All["carrier"] = (s, look, seed) =>
            {
                Hull(s, 24f, 2.7f, 2.6f, C("7F8B97"), C("7F3A33"));
                s.Use(C("5E6670")).Box(0f, 2.6f, 0.4f, 7.2f, 0.4f, 23f, true, true).Use(White).Flat(-0.6f, 3.02f, 0.4f, 0.16f, 20f);
                for (int i = 0; i < 8; i++) s.Use(Yellow).Flat(-0.6f, 3.025f, -8.4f + i * 2.5f, 0.3f, 1.1f);
                s.Use(C("AAB4BD")).Box(2.9f, 3f, 1.5f, 1.2f, 2f, 4.4f, true).Box(2.9f, 5f, 1.2f, 1f, 1f, 2.2f, true).Use(C("4E6D84"), Mat.Glass).Box(2.9f, 5.3f, 0.05f, 0.9f, 0.4f, 0.12f, true, true);
                Mast(s, 2.9f, 6f, 1.5f, 0.5f, 2f, 3, C("7B8794"), 0.07f);
                foreach (var p in new[] { V(-2.4f, 0f, -6f), V(-2.4f, 0f, -1f), V(-2.4f, 0f, 4f), V(-2.4f, 0f, 8.6f), V(2.2f, 0f, 7f) })
                {
                    s.Push(p.x, 3.35f, p.z, 25f, 0.42f);
                    s.Use(C("C9D0D6")).Pipe(V(0f, 0f, -4.5f), V(0f, 0f, -2f), 0.05f, 0.5f, 7).Pipe(V(0f, 0f, -2f), V(0f, 0f, 3.6f), 0.5f, 0.4f, 7);
                    foreach (int k in new[] { -1, 1 }) Wing(s, k, V(0.4f, 0f, -0.8f), V(3.4f, 0f, 1.6f), V(3.4f, 0f, 2.3f), V(0.4f, 0f, 2.3f), 0.12f);
                    s.Box(0f, 0.3f, 2.9f, 0.12f, 1.4f, 1f);
                    s.Pop();
                }
            };
            All["cargo"] = (s, look, seed) =>
            {
                Hull(s, 17f, 2.1f, 1.9f, new[] { C("2F6C9E"), C("9E3A33"), C("2F7A5E") }[seed % 3], C("7F3A33"));
                s.Use(C("A9743F"), Mat.Planks).Flat(0f, 1.92f, -0.5f, 3.4f, 13f);
                Color[] boxes = { C("D8473D"), C("2F7FC1"), C("F2B92E"), C("3E9A5B"), C("E2E5E8"), C("E07B2A") };
                for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++) for (int h = 0; h < 1 + (int)(Rnd(seed + i, k) * 2.8f); h++) s.Use(boxes[(i * 5 + k * 3 + h * 2 + seed) % 6], Mat.Ribs).Box((i - 1) * 1.12f, 1.9f + h * 1.05f, -5.4f + k * 2.5f, 1.05f, 1f, 2.35f, true);
                s.Use(White).Box(0f, 1.9f, 6f, 3.2f, 3.1f, 2.1f, true).Use(C("4E6D84"), Mat.Glass).Box(0f, 4.1f, 4.92f, 2.9f, 0.5f, 0.1f, true, true).Use(RedPaint).Cylinder(0f, 5f, 6.4f, 0.45f, 0.4f, 1.2f, 9);
            };
            All["fishing"] = (s, look, seed) =>
            {
                Hull(s, 6.4f, 1.05f, 0.9f, seed % 2 == 0 ? C("3D7FC1") : C("3E9A5B"), C("A0453A"));
                s.Use(White).Box(0f, 0.9f, 0.9f, 1.2f, 1.2f, 1.5f, true).Use(C("4E6D84"), Mat.Glass).Box(0f, 1.45f, 0.12f, 1f, 0.42f, 0.08f, true, true).Use(RedPaint).Box(0f, 2.1f, 0.9f, 1.4f, 0.1f, 1.7f, true, true);
                s.Use(DarkWood).Beam(V(0f, 0.9f, -0.7f), V(0f, 3.6f, -0.7f), 0.1f).Beam(V(0f, 3.4f, -0.7f), V(0f, 1.8f, -2.8f), 0.05f);
            };
            All["sailship"] = (s, look, seed) =>
            {
                Hull(s, 11f, 1.6f, 1.6f, C("8A5A33"), C("5F3D22"));
                s.Use(Wood, Mat.Planks).Flat(0f, 1.62f, 0f, 2.6f, 8f).Box(0f, 1.6f, 4.1f, 2.7f, 1.1f, 2f, true).Beam(V(0f, 1.6f, -5f), V(0f, 2.7f, -7.4f), 0.16f, 0.08f);
                for (int i = 0; i < 5; i++) s.Use(C("2A2420")).Box(-1.5f, 0.85f, -2.6f + i * 1.25f, 0.2f, 0.3f, 0.35f, true, true).Box(1.5f, 0.85f, -2.6f + i * 1.25f, 0.2f, 0.3f, 0.35f, true, true);
                foreach (float z in new[] { -2.6f, 0.6f, 3.5f })
                {
                    float high = z == 0.6f ? 8f : 6.4f;
                    s.Use(DarkWood).Cylinder(0f, 1.6f, z, 0.14f, 0.08f, high, 7);
                    for (int k = 0; k < 2; k++)
                    {
                        float y = 2.7f + k * high * 0.36f, h = high * 0.32f, w = (z == 0.6f ? 2.3f : 1.8f) * (1f - k * 0.2f);
                        s.Use(DarkWood).Beam(V(-w, y + h, z), V(w, y + h, z), 0.09f);
                        for (int a = 0; a < 4; a++) // a sail that is full of wind
                        {
                            float t0 = a / 4f, t1 = (a + 1) / 4f, d0 = -0.7f * Mathf.Sin(t0 * Mathf.PI), d1 = -0.7f * Mathf.Sin(t1 * Mathf.PI), y0 = y + h * t0, y1 = y + h * t1;
                            s.Use(White, Mat.Cloth).Quad(V(-w, y0, z + d0), V(-w, y1, z + d1), V(w, y1, z + d1), V(w, y0, z + d0)).Quad(V(w, y0, z + d0 + 0.03f), V(w, y1, z + d1 + 0.03f), V(-w, y1, z + d1 + 0.03f), V(-w, y0, z + d0 + 0.03f));
                        }
                    }
                }
            };
            All["submarine"] = (s, look, seed) =>
            {
                s.Use(C("3C4650")).Ball(0f, -0.25f, -4f, 0.95f, 0.95f, 2f, 12).Pipe(V(0f, -0.25f, -4f), V(0f, -0.25f, 3.4f), 0.95f, 0.95f, 12, false).Pipe(V(0f, -0.25f, 3.4f), V(0f, -0.25f, 6f), 0.95f, 0.2f, 12);
                s.Taper(0f, 0.6f, -0.9f, 0.8f, 2.2f, 1.2f, 0.6f, 1.7f).Cylinder(0.1f, 1.8f, -1f, 0.06f, 0.06f, 0.9f, 6).Box(0f, 1.15f, -0.9f, 2.3f, 0.08f, 0.6f, true, true);
            };
        }

        private static void Wing(Shape s, int side, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick)
        {
            Vector3 up = Vector3.up * thick / 2f;
            a.x *= side; b.x *= side; c.x *= side; d.x *= side;
            if (side > 0) { s.Quad(a + up, d + up, c + up, b + up).Quad(b - up, c - up, d - up, a - up).Quad(a - up, a + up, b + up, b - up).Quad(b - up, b + up, c + up, c - up).Quad(c - up, c + up, d + up, d - up); }
            else { s.Quad(b + up, c + up, d + up, a + up).Quad(a - up, d - up, c - up, b - up).Quad(b - up, b + up, a + up, a - up).Quad(c - up, c + up, b + up, b - up).Quad(d - up, d + up, c + up, c - up); }
        }

        // The body of a ship: pointed in front (-z), with its red foot under the water line.
        private static void Hull(Shape s, float length, float half, float deck, Color c, Color foot)
        {
            const int n = 10;
            float W(float t, float k) => half * k * (t < 0.42f ? Mathf.Pow(Mathf.Sin(t / 0.42f * Mathf.PI / 2f), 0.75f) : t > 0.86f ? 1f - (t - 0.86f) * 1.6f : 1f);
            float D(float t) => deck + (t < 0.3f ? (0.3f - t) * (0.3f - t) * deck * 6f : 0f);
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 P(float t, float y, float k, float lean) => V(side * W(t, k), y, (t - 0.5f) * length + lean * (1f - t) * 1.2f);
                    Vector3 a = P(t0, D(t0), 1f, 0f), b = P(t1, D(t1), 1f, 0f), a1 = P(t0, 0.12f, 0.88f, 1f), b1 = P(t1, 0.12f, 0.88f, 1f), a2 = P(t0, -0.6f, 0.7f, 1.4f), b2 = P(t1, -0.6f, 0.7f, 1.4f);
                    if (side < 0) { s.Use(c).Quad(b1, b, a, a1); s.Use(foot).Quad(b2, b1, a1, a2); }
                    else { s.Use(c).Quad(a1, a, b, b1); s.Use(foot).Quad(a2, a1, b1, b2); }
                    Vector3 m0 = V(0f, D(t0) - 0.02f, a.z), m1 = V(0f, D(t1) - 0.02f, b.z);
                    s.Use(Light(c, 0.25f));
                    if (side < 0) s.Quad(a, b, m1, m0); else s.Quad(m0, m1, b, a);
                }
            }
            float w = W(1f, 1f), w1 = W(1f, 0.88f);
            s.Use(c).Quad(V(w1, 0.12f, length / 2f), V(w, deck, length / 2f), V(-w, deck, length / 2f), V(-w1, 0.12f, length / 2f));
        }
    }
}
