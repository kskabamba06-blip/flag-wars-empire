using UnityEngine;

namespace Wars
{
    // Models for the world map. They are only as big as a finger on the screen, so they have few corners and strong forms.
    public static partial class Models
    {
        // A tiny figure, about 2 metres tall like the big ones. Cloth gets the colour of its country.
        private static void Little(Shape s, Color legs, Color hat, int head) // head: 0 = helmet, 1 = steel helmet, 2 = hair, 3 = tall hat, 4 = turban
        {
            s.Shade(0.75f, 1.4f);
            foreach (int side in new[] { -1, 1 })
            {
                s.Limb(0.84f, 0f, 0.62f, side < 0 ? 0f : Mathf.PI).Use(legs).Box(side * 0.15f, 0f, 0f, 0.24f, 0.86f, 0.28f, false);
                s.Limb(1.36f, 0f, 0.6f, side < 0 ? Mathf.PI : 0f).Use(C("F2F2F2"), Mat.Cloth).Box(side * 0.42f, 0.82f, 0f, 0.18f, 0.58f, 0.22f, false, true);
            }
            s.Still().Use(White, Mat.Cloth).Taper(0f, 0.8f, 0f, 0.56f, 0.36f, 0.68f, 0.68f, 0.4f);
            s.Use(White, Mat.Skin).Box(0f, 1.48f, -0.02f, 0.4f, 0.34f, 0.38f, false);
            if (head == 3) s.Use(hat).Cylinder(0f, 1.76f, 0f, 0.27f, 0.25f, 0.42f, 6).Use(Gold).Box(0f, 1.86f, -0.26f, 0.16f, 0.16f, 0.04f);
            else if (head == 4) s.Use(White, Mat.Cloth).Nut(0f, 1.92f, 0f, 0.36f, 0.24f, 0.36f, 0f);
            else if (head == 1) s.Use(hat, Mat.Metal).Taper(0f, 1.74f, 0f, 0.52f, 0.52f, 0.36f, 0.12f, 0.12f);
            else s.Use(hat, head == 0 ? Mat.Cloth : Mat.Plain).Taper(0f, 1.74f, 0f, 0.56f, 0.56f, 0.26f, 0.34f, 0.34f);
        }

        private static void LittleHorse(Shape s, Color c, bool camel)
        {
            s.Shade(0.75f, 1.6f);
            for (int i = 0; i < 4; i++) s.Limb(1f, i < 2 ? -0.6f : 0.6f, 0.5f, i == 0 || i == 3 ? 0f : Mathf.PI).Use(Dark(c)).Box(i % 2 == 0 ? -0.22f : 0.22f, 0f, i < 2 ? -0.6f : 0.6f, 0.18f, 1f, 0.2f, false);
            s.Still().Use(c).Box(0f, 0.95f, 0f, 0.62f, 0.62f, 1.6f, true, true);
            if (camel) s.Taper(0f, 1.55f, 0.05f, 0.5f, 0.7f, 0.4f, 0.2f, 0.2f);
            s.Beam(V(0f, 1.3f, -0.7f), V(0f, camel ? 2.15f : 1.95f, -1.15f), 0.36f, 0.28f).Box(0f, camel ? 2f : 1.8f, -1.35f, 0.3f, 0.3f, 0.6f, true, true).Beam(V(0f, 1.4f, 0.8f), V(0f, 0.8f, 1.05f), 0.16f, 0.08f);
        }

        private static void AddSmall()
        {
            All["small"] = (s, look, seed) =>
            {
                switch (look)
                {
                    case 1: // a soldier of today
                        Little(s, C("4B523C"), White, 0);
                        s.Use(C("2F3338"), Mat.Metal).Beam(V(0.36f, 1f, -0.2f), V(-0.42f, 1.22f, -0.42f), 0.12f);
                        s.Use(C("4A4F3E")).Box(0f, 0.95f, 0.28f, 0.42f, 0.44f, 0.2f, true, true);
                        break;
                    case 2: // a sword and a round shield
                        Little(s, C("6A5A48"), C("C3CAD1"), 1);
                        s.Use(C("DDE3E8"), Mat.Metal).Beam(V(-0.45f, 0.95f, -0.2f), V(-0.62f, 1.75f, -0.62f), 0.12f, 0.05f);
                        s.Use(White, Mat.Cloth).Pipe(V(0.46f, 1.12f, -0.2f), V(0.52f, 1.12f, -0.28f), 0.4f, 0.4f, 8).Use(Gold).Pipe(V(0.5f, 1.12f, -0.26f), V(0.55f, 1.12f, -0.36f), 0.12f, 0.12f, 5);
                        break;
                    case 3: // an archer
                        Little(s, C("6B5138"), C("4A3020"), 2);
                        s.Use(C("7A5333")).Beam(V(0.42f, 0.55f, -0.3f), V(0.5f, 1.1f, -0.55f), 0.07f).Beam(V(0.5f, 1.1f, -0.55f), V(0.42f, 1.75f, -0.3f), 0.07f);
                        s.Use(C("8A5A34")).Beam(V(-0.12f, 0.95f, 0.26f), V(0.2f, 1.65f, 0.26f), 0.16f);
                        break;
                    case 4: // a rifle and a tall hat, like in the time of Napoleon
                        Little(s, C("F0ECE2"), C("22252B"), 3);
                        s.Use(C("6B4527")).Beam(V(-0.4f, 0.95f, -0.18f), V(-0.4f, 2f, -0.3f), 0.09f).Use(C("DDE3E8"), Mat.Metal).Beam(V(-0.4f, 2f, -0.3f), V(-0.4f, 2.4f, -0.34f), 0.05f, 0.02f);
                        break;
                    case 5: // a rider with a lance
                    case 6: // on a camel
                        LittleHorse(s, look == 6 ? C("C9A26A") : seed % 3 == 0 ? C("7A4A2A") : seed % 3 == 1 ? C("3E2F28") : C("D8CDBD"), look == 6);
                        s.Push(0f, 0.75f, 0.1f);
                        Little(s, C("6A5A48"), look == 6 ? White : C("C3CAD1"), look == 6 ? 4 : 1);
                        s.Pop().Use(C("7A5333")).Beam(V(-0.5f, 1.6f, 0.7f), V(-0.5f, 2.5f, -1.9f), 0.08f).Use(C("DDE3E8"), Mat.Metal).Beam(V(-0.5f, 2.5f, -1.9f), V(-0.5f, 2.63f, -2.3f), 0.14f, 0.02f);
                        break;
                    case 7: // a cannon
                        s.Use(C("5A3D25")).Pipe(V(-0.75f, 0.6f, 0f), V(-0.6f, 0.6f, 0f), 0.6f, 0.6f, 9).Pipe(V(0.6f, 0.6f, 0f), V(0.75f, 0.6f, 0f), 0.6f, 0.6f, 9).Beam(V(0f, 0.6f, 0.1f), V(0f, 0.15f, 1.7f), 0.3f, 0.2f);
                        s.Use(C("4A5058"), Mat.Metal).Pipe(V(0f, 0.72f, 0.7f), V(0f, 1.05f, -1.5f), 0.28f, 0.2f, 8);
                        break;
                    case 8: // a tank
                        s.Shade(0.7f, 2f);
                        foreach (int side in new[] { -1, 1 })
                        {
                            s.Use(C("2E3134")).Taper(side * 1.35f, 0f, 0f, 0.7f, 5.6f, 1f, 0.7f, 6.6f);
                            for (int i = 0; i < 4; i++) s.Use(C("8D928C"), Mat.Metal).Pipe(V(side * 1.7f, 0.5f, -1.95f + i * 1.3f), V(side * 1.76f, 0.5f, -1.95f + i * 1.3f), 0.42f, 0.42f, 7);
                        }
                        s.Use(White, Mat.Paint).Taper(0f, 0.75f, 0f, 3.3f, 6.2f, 0.65f, 3f, 5.4f).Taper(0f, 1.4f, 0.5f, 2.5f, 3.2f, 0.9f, 1.6f, 2.1f);
                        s.Use(C("E6E6E6"), Mat.Paint).Pipe(V(0f, 1.85f, -0.7f), V(0f, 1.98f, -4.9f), 0.17f, 0.14f, 7).Pipe(V(0f, 1.96f, -4.5f), V(0f, 1.99f, -5.1f), 0.23f, 0.23f, 7);
                        s.Use(C("3A3F36")).Cylinder(-0.35f, 2.3f, 0.8f, 0.36f, 0.32f, 0.22f, 7);
                        break;
                    case 9: // a gun on wheels
                        s.Use(C("2E3134")).Pipe(V(-1f, 0.6f, 0f), V(-0.75f, 0.6f, 0f), 0.6f, 0.6f, 9).Pipe(V(0.75f, 0.6f, 0f), V(1f, 0.6f, 0f), 0.6f, 0.6f, 9);
                        s.Use(White, Mat.Paint).Box(0f, 0.6f, 0f, 1.5f, 0.4f, 1.2f, true, true).Quad(V(-1.1f, 0.6f, -0.7f), V(-0.9f, 1.8f, -0.4f), V(0.9f, 1.8f, -0.4f), V(1.1f, 0.6f, -0.7f)).Quad(V(1.1f, 0.6f, -0.68f), V(0.9f, 1.8f, -0.38f), V(-0.9f, 1.8f, -0.38f), V(-1.1f, 0.6f, -0.68f));
                        s.Pipe(V(0f, 1.1f, 0.6f), V(0f, 2.5f, -3.4f), 0.2f, 0.13f, 7).Use(C("5D6258")).Beam(V(-0.2f, 0.6f, 0.3f), V(-1f, 0.1f, 2.6f), 0.2f).Beam(V(0.2f, 0.6f, 0.3f), V(1f, 0.1f, 2.6f), 0.2f);
                        break;
                }
            };

            // A little city: look 1 = mud houses long ago, 2 = red roofs and a castle, 3 = chimneys, 4 = towers of glass. The seed has the size in it: 1, 2 or 3 + 10 x kind.
            All["city"] = (s, look, seed) =>
            {
                int size = Mathf.Clamp(seed % 10, 1, 3), kind = seed / 10, homes = size == 3 ? 11 : size == 2 ? 7 : 4;
                float room = size == 3 ? 6f : size == 2 ? 4.6f : 3.2f;
                s.Shade(0.72f, 3f);
                Color[] walls = look == 1 ? new[] { C("D6AF78"), C("C79C64"), C("E0C08D") } : look == 2 ? new[] { C("F0E4CB"), C("E2CFA9"), C("D9C7B2") } : look == 3 ? new[] { C("B8674C"), C("D9C3A0"), C("A9785E") } : new[] { C("E9E4DA"), C("CDD6DC"), C("E3C9A8") };
                Color[] roofs = look == 2 ? new[] { C("C4533A"), C("A8452F"), C("8E5A3C") } : new[] { C("7E4A3C"), C("5E6670"), C("8A5A44") };
                for (int i = 0; i < homes; i++)
                {
                    float a = i * 2.4f + kind, r = room * Mathf.Sqrt((i + 0.6f) / homes), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r * 0.8f, w = 1.5f + Rnd(seed, i) * 0.7f, middle = 1f - r / (room + 1f);
                    Color wall = walls[(i + kind) % 3];
                    if (look == 4 && (i < 1 + size * 2))
                    {
                        float high = (3.2f + 6.5f * middle + 2.4f * Rnd(seed, i + 7)) * (0.55f + size * 0.17f);
                        Color glass = i % 3 == 0 ? C("6FA8D8") : i % 3 == 1 ? C("8FA9C4") : C("7FC4C4");
                        s.Use(glass, Mat.Office, i + 0.1f).Walls(x, 0f, z, w * 1.1f, high, w * 1.1f, Mathf.Max(3, Mathf.RoundToInt(high * 0.9f)), 0.55f).Use(White).Box(x, high, z, w * 1.16f, 0.16f, w * 1.16f, true, true);
                        if (i == 0) s.Use(White, Mat.Metal).Cylinder(x, high, z, 0.1f, 0.03f, 1.8f, 4);
                        continue;
                    }
                    float h = look == 1 ? 1.1f + Rnd(seed, i + 3) * 0.8f : look >= 3 ? 1.9f + Rnd(seed, i + 3) * 1.6f : 1.4f + Rnd(seed, i + 3) * 0.7f;
                    if (look >= 3) s.Use(wall, Mat.Windows, i).Walls(x, 0f, z, w, h, w * 0.9f, Mathf.Max(2, Mathf.RoundToInt(h)), 0.6f); else s.Use(wall).Box(x, 0f, z, w, h, w * 0.9f, look == 1);
                    if (look == 1) s.Use(Dark(wall, 0.45f)).Box(x, 0f, z - w * 0.46f, 0.4f, 0.75f, 0.05f);
                    else s.Use(roofs[(i + kind) % 3]).Gable(x, h, z, w, 0.85f, w * 0.9f, 0.16f, wall);
                }
                if (look == 2) // a castle with a flag
                {
                    s.Use(C("B4B1AA")).Box(0f, 0f, 1.2f, 1.7f, 3.4f, 1.7f).Box(0f, 3.4f, 1.2f, 2f, 0.4f, 2f, true, true);
                    if (size > 1) foreach (int side in new[] { -1, 1 }) s.Use(C("A9A69F")).Cylinder(side * 1.5f, 0f, 1.6f, 0.6f, 0.56f, 2.7f, 7).Use(C("4E6FA5")).Cylinder(side * 1.5f, 2.7f, 1.6f, 0.74f, 0.02f, 1.3f, 7);
                }
                if (look == 3) for (int i = 0; i < size; i++) { s.Use(C("9C5A45")).Cylinder(-room * 0.5f + i * room * 0.5f, 0f, room * 0.55f, 0.34f, 0.24f, 4.6f, 6); s.Top(-room * 0.5f + i * room * 0.5f, 4.7f, room * 0.55f, 0.6f); }
                if (look <= 2 && size == 3) // a wall around it
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6f, b = (i + 1) * Mathf.PI / 6f, r = room + 1.3f;
                        Vector3 p = V(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.85f), q = V(Mathf.Cos(b) * r, 0f, Mathf.Sin(b) * r * 0.85f);
                        Color stone = look == 1 ? C("C09A66") : C("A9A69F");
                        if (i != 8) s.Use(stone).Beam(p + V(0f, 0.4f, 0f), q + V(0f, 0.4f, 0f), 0.8f);
                        s.Use(Light(stone, 0.12f)).Box(p.x, 0f, p.z, 0.8f, 1.6f, 0.8f);
                    }
            };

            AddLandmarks();
        }

        // Famous buildings, much simpler than the real ones, so that everybody knows the city at once.
        private static void AddLandmarks()
        {
            All["pyramids"] = (s, look, seed) =>
            {
                s.Shade(0.8f, 4f).Use(C("DDBB7B"), Mat.Blocks);
                s.Taper(-1f, 0f, 1f, 7f, 7f, 4.9f, 0.05f, 0.05f).Taper(4.4f, 0f, -1.4f, 4.6f, 4.6f, 3.2f, 0.05f, 0.05f).Taper(-5.2f, 0f, -1.8f, 3f, 3f, 2.1f, 0.05f, 0.05f);
            };
            All["irontower"] = (s, look, seed) => // Paris
            {
                s.Shade(0.85f, 4f).Use(C("8A6B4E"), Mat.Metal);
                Vector3 P(float side, float up) { float r = up < 3f ? Mathf.Lerp(2.3f, 1.15f, up / 3f) : up < 6f ? Mathf.Lerp(1.15f, 0.55f, (up - 3f) / 3f) : Mathf.Lerp(0.55f, 0.1f, (up - 6f) / 6f); return V(r * (side % 2 == 0 ? -1f : 1f), up, r * (side < 2 ? -1f : 1f)); }
                for (int i = 0; i < 4; i++) { s.Beam(P(i, 0f), P(i, 3f), 0.62f, 0.42f).Beam(P(i, 3f), P(i, 6f), 0.4f, 0.28f).Beam(P(i, 6f), P(i, 12f), 0.26f, 0.12f); }
                s.Box(0f, 2.9f, 0f, 3.1f, 0.4f, 3.1f, true, true).Box(0f, 5.9f, 0f, 1.7f, 0.34f, 1.7f, true, true).Box(0f, 11f, 0f, 0.6f, 0.3f, 0.6f, true, true);
                foreach (float z in new[] { -2f, 2f }) s.Beam(V(-1.8f, 1.3f, z), V(0f, 2.7f, z * 0.6f), 0.2f).Beam(V(1.8f, 1.3f, z), V(0f, 2.7f, z * 0.6f), 0.2f);
            };
            All["clocktower"] = (s, look, seed) => // London
            {
                s.Shade(0.8f, 4f).Use(C("D3B27A"), Mat.Blocks).Box(0f, 0f, 0f, 1.7f, 7f, 1.7f).Use(C("C9A568")).Box(0f, 7f, 0f, 2f, 2f, 2f, true, true);
                s.Use(White).Pipe(V(0f, 8f, -1f), V(0f, 8f, -1.06f), 0.75f, 0.75f, 12).Pipe(V(-1f, 8f, 0f), V(-1.06f, 8f, 0f), 0.75f, 0.75f, 12).Pipe(V(1f, 8f, 0f), V(1.06f, 8f, 0f), 0.75f, 0.75f, 12);
                s.Use(C("22262B")).Beam(V(0f, 8f, -1.1f), V(0f, 8.55f, -1.1f), 0.1f).Beam(V(0f, 8f, -1.1f), V(0.35f, 7.8f, -1.1f), 0.1f);
                s.Use(C("4B5A52")).Taper(0f, 9f, 0f, 2f, 2f, 2.4f, 0.1f, 0.1f).Use(Gold, Mat.Metal).Cylinder(0f, 11.3f, 0f, 0.1f, 0.03f, 0.8f, 5);
                s.Use(C("CDA96F"), Mat.Windows, 2.2f).Walls(3.6f, 0f, 0.2f, 5f, 2.6f, 1.7f, 2, 0.7f).Use(C("5E6670")).Gable(3.6f, 2.6f, 0.2f, 5f, 1.1f, 1.7f, 0.1f);
            };
            All["colosseum"] = (s, look, seed) => // Rome
            {
                s.Shade(0.75f, 3f);
                const int n = 20;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n, high = Mathf.Sin(a + 0.6f) > 0.35f ? 3.4f : 2.3f;
                    Vector3 P(float w, float y, float r) => V(Mathf.Cos(w) * r * 1.2f, y, Mathf.Sin(w) * r);
                    s.Use(C("D8BE92"), Mat.Windows, 3.1f).Quad(P(a, 0f, 3.6f), P(a, high, 3.6f), P(b, high, 3.6f), P(b, 0f, 3.6f), 1f, high > 3f ? 3f : 2f, i);
                    s.Use(C("C9AC7C")).Quad(P(a, high, 3.6f), P(a, high, 3f), P(b, high, 3f), P(b, high, 3.6f)).Use(C("B99A6B")).Quad(P(a, high, 3f), P(a, 0.4f, 1.6f), P(b, 0.4f, 1.6f), P(b, high, 3f));
                }
                s.Use(C("E3CB9A")).Disc(0f, 0.42f, 0f, 1.9f, 14);
            };
            All["torchlady"] = (s, look, seed) => // New York
            {
                Color green = C("7FBFA5");
                s.Shade(0.8f, 4f).Use(C("CFC3AC"), Mat.Blocks).Taper(0f, 0f, 0f, 4f, 4f, 1f, 3.6f, 3.6f).Taper(0f, 1f, 0f, 2.4f, 2.4f, 3f, 1.8f, 1.8f);
                s.Use(green).Cylinder(0f, 4f, 0f, 1f, 0.55f, 3.2f, 9).Taper(0f, 6.9f, 0f, 0.9f, 0.6f, 0.9f, 1.1f, 0.6f).Nut(0f, 8.2f, 0f, 0.42f, 0.5f, 0.42f, 0f);
                for (int i = 0; i < 5; i++) { float a = (i - 2) * 0.5f; s.Beam(V(0f, 8.5f, 0f), V(Mathf.Sin(a) * 0.95f, 8.5f + Mathf.Cos(a) * 0.9f, 0f), 0.12f, 0.03f); }
                s.Beam(V(-0.5f, 7.6f, 0f), V(-0.85f, 9.7f, -0.2f), 0.3f).Beam(V(0.5f, 7.5f, 0f), V(0.6f, 6.6f, -0.5f), 0.3f).Box(0.6f, 6.2f, -0.6f, 0.5f, 0.8f, 0.2f, true, true);
                s.Use(Gold, Mat.Lamp, 1.6f).Nut(-0.87f, 10.1f, -0.2f, 0.26f, 0.42f, 0.26f, 0f);
            };
            All["gate3"] = (s, look, seed) => // Berlin
            {
                s.Shade(0.8f, 3f).Use(C("DCCFB2"));
                for (int i = 0; i < 6; i++) s.Cylinder(-3f + i * 1.2f, 0f, -0.6f, 0.26f, 0.22f, 3.2f, 7).Cylinder(-3f + i * 1.2f, 0f, 0.6f, 0.26f, 0.22f, 3.2f, 7);
                s.Box(0f, 3.2f, 0f, 7.2f, 0.9f, 2f, true, true).Box(0f, 4.1f, 0f, 3.6f, 0.6f, 1.6f, true, true);
                s.Use(C("5E8F78"), Mat.Metal).Box(0f, 4.7f, 0f, 1f, 0.9f, 0.6f); for (int i = 0; i < 4; i++) s.Box(-0.75f + i * 0.5f, 4.7f, -0.9f, 0.26f, 0.7f, 0.8f);
            };
            All["glassneedle"] = (s, look, seed) => // Dubai
            {
                s.Shade(0.85f, 5f);
                for (int i = 0; i < 7; i++) { float r = 1.5f - i * 0.2f; s.Use(C("A9C3D6"), Mat.Office, i + 0.1f); for (int k = 0; k < 3; k++) { float a = k * Mathf.PI * 2f / 3f + 0.5f; if (i < 5) s.Cylinder(Mathf.Cos(a) * r * 0.7f, i == 0 ? 0f : i * 1.9f, Mathf.Sin(a) * r * 0.7f, r * 0.55f, r * 0.5f, k == i % 3 ? 1.2f : 1.95f, 6); } s.Cylinder(0f, i * 1.9f, 0f, r * 0.6f, r * 0.52f, 1.95f, 7); }
                s.Use(White, Mat.Metal).Cylinder(0f, 13.2f, 0f, 0.16f, 0.03f, 3.2f, 5);
            };
            All["shells"] = (s, look, seed) => // Sydney
            {
                s.Shade(0.85f, 3f).Use(C("C9B79C")).Box(0f, 0f, 0f, 8f, 0.7f, 3.4f);
                for (int i = 0; i < 5; i++)
                {
                    float x = -2.7f + i * 1.35f, r = i == 1 || i == 2 ? 2.3f : 1.6f;
                    s.Use(White).Tri(V(x - 0.4f, 0.7f, -1.4f), V(x + 0.5f, 0.7f + r, 0f), V(x + 1.7f, 0.7f, -1.2f)).Tri(V(x + 1.7f, 0.7f, 1.2f), V(x + 0.5f, 0.7f + r, 0f), V(x - 0.4f, 0.7f, 1.4f)).Use(C("6E8FA8")).Tri(V(x - 0.4f, 0.7f, 1.4f), V(x + 0.5f, 0.7f + r, 0f), V(x - 0.4f, 0.7f, -1.4f)).Use(C("E6E6E6")).Tri(V(x + 1.7f, 0.7f, -1.2f), V(x + 0.5f, 0.7f + r, 0f), V(x + 1.7f, 0.7f, 1.2f));
                }
            };
            All["redtower"] = (s, look, seed) => // Tokyo
            {
                s.Shade(0.85f, 4f);
                Vector3 P(int side, float up) { float r = Mathf.Lerp(2f, 0.14f, Mathf.Pow(up / 11f, 0.55f)); return V(r * (side % 2 == 0 ? -1f : 1f), up, r * (side < 2 ? -1f : 1f)); }
                for (int i = 0; i < 4; i++) for (int k = 0; k < 5; k++) s.Use(k % 2 == 0 ? C("E2512F") : White, Mat.Metal).Beam(P(i, k * 2.2f), P(i, (k + 1) * 2.2f), 0.42f - k * 0.06f, 0.36f - k * 0.06f);
                s.Use(White).Box(0f, 4.4f, 0f, 2f, 0.9f, 2f, true, true).Use(C("E2512F")).Box(0f, 7.6f, 0f, 1.1f, 0.5f, 1.1f, true, true);
            };
            All["longwall"] = (s, look, seed) => // Beijing
            {
                s.Shade(0.75f, 2.5f);
                Vector3 last = V(-6f, 0f, -0.6f);
                for (int i = 1; i <= 6; i++)
                {
                    Vector3 p = V(-6f + i * 2f, 0f, Mathf.Sin(i * 1.1f) * 1.4f);
                    s.Use(C("B9AC93"), Mat.Blocks).Beam(last + V(0f, 0.75f, 0f), p + V(0f, 0.75f, 0f), 1f);
                    if (i % 2 == 1) s.Use(C("A89B82"), Mat.Blocks).Box(p.x, 0f, p.z, 1.5f, 2.5f, 1.5f).Use(C("8E8370")).Box(p.x, 2.5f, p.z, 1.75f, 0.35f, 1.75f, true, true);
                    last = p;
                }
            };
            All["oldmill"] = (s, look, seed) => { s.Push(0f, 0f, 0f, 0f, 0.75f); All["windmill"](s, 1, seed); s.Pop().Push(0f, 6f, -2.2f, 0f, 0.75f); All["sails"](s, 1, seed); s.Pop(); }; // Amsterdam
        }
    }
}
