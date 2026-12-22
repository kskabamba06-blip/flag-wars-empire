using UnityEngine;

namespace Wars
{
    // The buildings of the army land.
    public static partial class Models
    {
        private static readonly Color ArmyWall = C("8E9A72"), ArmyDark = C("5C6649"), ArmyRoof = C("6B7556"), Bunker = C("A9AA9E");

        // Black and yellow stripes over a gate.
        private static void Stripes(Shape s, float x, float y, float z, float wide, float high)
        {
            int n = Mathf.RoundToInt(wide / 0.5f);
            for (int i = 0; i < n; i++)
            {
                float x0 = x - wide / 2f + i * wide / n, x1 = x0 + wide / n, lean = high * 0.7f;
                s.Use(i % 2 == 0 ? Yellow : Black).Quad(V(x0, y, z), V(Mathf.Min(x + wide / 2f, x0 + lean), y + high, z), V(Mathf.Min(x + wide / 2f, x1 + lean), y + high, z), V(x1, y, z));
            }
        }

        private static void AddArmy()
        {
            All["barracks"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    Lot(s, 14f, 13f, C("B8AB8A"), Mat.Plain, 0.06f);
                    foreach (float x in new[] { -3.4f, 3.4f }) // two long round huts
                    {
                        const int n = 8;
                        for (int i = 0; i < n; i++)
                        {
                            float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n;
                            Vector3 P(float w, float z) => V(x - Mathf.Cos(w) * 2.8f, Mathf.Sin(w) * 3.1f, z);
                            s.Use(ArmyWall, Mat.Ribs).Quad(P(a, -3f), P(a, 5.4f), P(b, 5.4f), P(b, -3f), 8.4f, 1.1f, 0f, i * 1.1f);
                            s.Use(Light(ArmyWall, 0.25f)).Tri(P(a, -3f), P(b, -3f), V(x, 0f, -3f)).Tri(P(b, 5.4f), P(a, 5.4f), V(x, 0f, 5.4f));
                        }
                        s.Door(x, 0f, -3.02f, 1.2f, 2f, ArmyDark).Window(x - 1.6f, 0.9f, -3f, 0.8f, 0.8f, White, false).Window(x + 1.6f, 0.9f, -3f, 0.8f, 0.8f, White, false);
                        Star(s, x, 2.6f, -3.05f, 0.34f, Yellow);
                    }
                    Sandbags(s, 0f, -4.9f, 5.2f, 3);
                }
                else if (look == 2)
                {
                    Lot(s, 14.6f, 13.4f, C("B4AF9E"));
                    s.Use(ArmyWall, Mat.Windows, seed + 0.2f).Walls(-1.6f, 0.1f, 1.4f, 9.8f, 7f, 8.4f, 2, 2.4f).Use(ArmyDark).Box(-1.6f, 7.1f, 1.4f, 10.4f, 0.5f, 9f, true, true);
                    s.Use(ArmyRoof, Mat.Tiles).Hip(-1.6f, 7.6f, 1.4f, 10.4f, 2f, 9f, 0.1f, 4f);
                    s.Use(Light(ArmyWall, 0.12f)).Box(5.2f, 0.1f, 2f, 4f, 4.2f, 7f).Use(ArmyDark).Box(5.2f, 4.3f, 2f, 4.3f, 0.35f, 7.3f, true, true).Use(C("4C5247"), Mat.Ribs).Box(5.2f, 0.1f, -1.54f, 3f, 3.2f, 0.12f);
                    s.Use(Light(ArmyWall, 0.3f)).Box(-1.6f, 0.1f, -3.1f, 3f, 3.6f, 0.8f).Door(-1.6f, 0.1f, -3.52f, 1.6f, 2.5f, ArmyDark);
                    s.Use(ArmyDark).Box(-1.6f, 4.7f, -2.9f, 2.6f, 2.3f, 0.2f, true, true);
                    Star(s, -1.6f, 5.85f, -3.02f, 0.85f, Yellow);
                    Sandbags(s, 3.6f, -4.6f, 4.2f, 3);
                }
                else
                {
                    Lot(s, 16f, 14f, Concrete);
                    s.Use(ArmyWall, Mat.Windows, seed + 0.2f).Walls(0f, 0.1f, 1.6f, 14.4f, 7.2f, 9f, 2, 2.5f).Use(ArmyDark).Box(0f, 7.3f, 1.6f, 15f, 0.5f, 9.6f, true, true);
                    s.Use(C("7F9AAE"), Mat.Office, seed + 0.1f).Walls(-0.4f, 7.8f, 2f, 8f, 6.4f, 6.4f, 2, 1.9f).Use(ArmyDark).Box(-0.4f, 14.2f, 2f, 8.5f, 0.5f, 6.9f, true, true);
                    s.Use(Light(ArmyWall, 0.2f)).Box(0f, 0.1f, -3.4f, 4.4f, 7.9f, 1f).Use(C("4E6D84"), Mat.Glass, 3f).Box(0f, 0.1f, -3.96f, 3f, 3.2f, 0.2f).Use(ArmyDark).Box(0f, 3.4f, -4.5f, 5f, 0.35f, 2.2f, true, true);
                    Star(s, 0f, 5.8f, -3.95f, 1.15f, Yellow);
                    foreach (float x in new[] { -5.2f, 5.2f }) s.Use(C("4C5247"), Mat.Ribs).Box(x, 0.1f, -2.96f, 3.4f, 3.1f, 0.14f);
                    Dish(s, -5.4f, 7.8f, 2.4f, 1.8f, 25f);
                    Mast(s, 5.6f, 7.8f, 3f, 0.7f, 8f, 6, C("C9CED3"), 0.1f);
                    s.Use(C("FF4A3D"), Mat.Red).Ball(5.6f, 16.1f, 3f, 0.24f, 0.24f, 0.24f, 6);
                }
            };
            All["watchtower"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(Wood).Beam(V(a * 2f, 0f, b * 2f), V(a * 1.5f, 7f, b * 1.5f), 0.32f);
                    for (int i = 0; i < 2; i++) foreach (int k in new[] { -1, 1 }) { float y0 = 0.3f + i * 3.3f; s.Beam(V(-1.95f + i * 0.25f, y0, k * (1.95f - i * 0.25f)), V(1.7f - i * 0.2f, y0 + 3.2f, k * (1.7f - i * 0.2f)), 0.16f).Beam(V(k * (1.95f - i * 0.25f), y0, 1.95f - i * 0.25f), V(k * (1.7f - i * 0.2f), y0 + 3.2f, -1.7f + i * 0.2f), 0.16f); }
                    s.Use(C("B98452"), Mat.Planks).Box(0f, 7f, 0f, 4.6f, 0.3f, 4.6f, true, true).Box(0f, 7.3f, -2.2f, 4.6f, 1.2f, 0.14f).Box(0f, 7.3f, 2.2f, 4.6f, 1.2f, 0.14f).Box(-2.2f, 7.3f, 0f, 0.14f, 1.2f, 4.6f).Box(2.2f, 7.3f, 0f, 0.14f, 1.2f, 4.6f);
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(Wood).Box(a * 2.1f, 8.4f, b * 2.1f, 0.18f, 1.8f, 0.18f);
                    s.Use(C("D9B45B"), Mat.Thatch).Hip(0f, 10.2f, 0f, 4.6f, 2.1f, 4.6f, 0.5f, 0f);
                }
                else if (look == 2)
                {
                    s.Use(Stone, Mat.Blocks).Box(0f, 0f, 0f, 4.8f, 8.6f, 4.8f, false).Use(Light(Stone, 0.1f), Mat.Blocks).Taper(0f, 8.6f, 0f, 4.8f, 4.8f, 0.9f, 6f, 6f).Box(0f, 9.5f, 0f, 6f, 0.9f, 6f);
                    for (int i = 0; i < 4; i++) { float x = -2.55f + i * 1.7f; s.Box(x, 10.4f, -2.7f, 0.95f, 0.9f, 0.6f).Box(x, 10.4f, 2.7f, 0.95f, 0.9f, 0.6f).Box(-2.7f, 10.4f, x, 0.6f, 0.9f, 0.95f).Box(2.7f, 10.4f, x, 0.6f, 0.9f, 0.95f); }
                    s.Window(0f, 3f, -2.4f, 0.7f, 1.5f, C("8E8B84"), false).Window(0f, 6.2f, -2.4f, 0.7f, 1.5f, C("8E8B84"), false);
                    s.Use(C("FFF3C4"), Mat.Lamp, 3f).Pipe(V(0f, 11f, -2.6f), V(0f, 11f, -3f), 0.4f, 0.4f, 10);
                }
                else
                {
                    s.Use(C("A3ABB3")).Taper(0f, 0f, 0f, 4.4f, 4.4f, 11f, 2.8f, 2.8f).Use(C("5B646D")).Taper(0f, 11f, 0f, 2.8f, 2.8f, 1f, 5.6f, 5.6f, 0f, true);
                    s.Use(C("7FA9C4"), Mat.Glass, 3f).Taper(0f, 12f, 0f, 5f, 5f, 2f, 5.6f, 5.6f).Use(C("DDE1E5")).Box(0f, 14f, 0f, 6.4f, 0.5f, 6.4f, true, true);
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(C("5B646D")).Beam(V(a * 2.5f, 12f, b * 2.5f), V(a * 2.8f, 14f, b * 2.8f), 0.2f);
                    s.Use(White, Mat.Metal).Cylinder(0f, 14.5f, 0f, 0.3f, 0.3f, 0.7f, 8).Use(C("C9CED3"), Mat.Metal).Box(0f, 15.2f, 0f, 3.2f, 0.9f, 0.4f, true, true).Cylinder(2f, 14.5f, 2f, 0.06f, 0.03f, 4f, 5);
                    s.Use(C("FF4A3D"), Mat.Red).Ball(2f, 18.6f, 2f, 0.2f, 0.2f, 0.2f, 6);
                    for (int i = 0; i < 3; i++) s.Use(C("FFE2A0"), Mat.Lamp, 1.5f).Box(0f, 2.4f + i * 2.8f, -2.16f + i * 0.2f, 0.7f, 0.9f, 0.1f, true, true);
                }
            };
            All["wall"] = (s, look, seed) => // 12 metres of the wall
            {
                if (look == 1)
                {
                    s.Use(C("A9774A"), Mat.Planks).Box(0f, 0f, 0f, 12f, 3.6f, 0.5f);
                    for (int i = 0; i < 12; i++) s.Use(i % 2 == 0 ? Wood : C("96633A")).Cylinder(-5.5f + i, 0f, -0.32f, 0.4f, 0.4f, 4f, 7, false).Cylinder(-5.5f + i, 4f, -0.32f, 0.4f, 0.03f, 0.8f, 7, false);
                }
                else if (look == 2)
                {
                    s.Use(Stone, Mat.Blocks).Box(0f, 0f, 0f, 12f, 4.6f, 2f).Use(Light(Stone, 0.12f), Mat.Blocks).Box(0f, 4.6f, -0.2f, 12f, 0.5f, 2.6f, true, true);
                    for (int i = 0; i < 7; i++) s.Box(-5.14f + i * 1.714f, 5.1f, -1.2f, 1f, 0.95f, 0.6f);
                }
                else
                {
                    s.Use(C("AEB5BB")).Taper(0f, 0f, 0f, 12f, 2.6f, 5f, 12f, 1.4f).Use(C("5B646D")).Box(0f, 5f, 0f, 12f, 0.4f, 1.9f, true, true);
                    for (int i = 0; i < 4; i++) s.Use(C("8E979F")).Box(-4.5f + i * 3f, 0f, -1.1f, 0.5f, 4.9f, 0.6f);
                    for (int i = 0; i < 5; i++) s.Use(C("4A5058"), Mat.Metal).Beam(V(-5.4f + i * 2.7f, 5.4f, 0f), V(-5.4f + i * 2.7f, 6.7f, -0.6f), 0.1f);
                    for (int i = 0; i < 3; i++) s.Beam(V(-6f, 5.8f + i * 0.4f, -0.18f - i * 0.19f), V(6f, 5.8f + i * 0.4f, -0.18f - i * 0.19f), 0.05f);
                    foreach (float x in new[] { -3f, 3f }) s.Use(C("FFF3C4"), Mat.Lamp, 2.2f).Box(x, 4.2f, -1.02f, 0.8f, 0.3f, 0.25f, true, true);
                }
            };
            All["gate"] = (s, look, seed) =>
            {
                Color c = look == 1 ? Wood : look == 2 ? Stone : C("AEB5BB");
                Mat m = look == 1 ? Mat.Planks : look == 2 ? Mat.Blocks : Mat.Plain;
                foreach (float x in new[] { -4.4f, 4.4f }) s.Use(c, m).Box(x, 0f, 0f, 3.2f, 7.4f, 3.2f).Use(Light(c, 0.12f), m).Box(x, 7.4f, 0f, 3.8f, 0.8f, 3.8f, true, true);
                s.Use(c, m).Box(0f, 5.4f, 0f, 5.8f, 1.8f, 2.2f, true, true);
                s.Use(look == 3 ? C("4C565F") : DoorWood, look == 3 ? Mat.Ribs : Mat.Planks).Box(0f, 0f, 0.3f, 5.7f, 5.4f, 0.4f);
                if (look == 3) Stripes(s, 0f, 5.5f, -1.13f, 5.6f, 0.6f);
                Star(s, 0f, 6.5f, -1.15f, 0.6f, Yellow);
            };
            All["armoury"] = (s, look, seed) =>
            {
                if (look == 1)
                {
                    Lot(s, 12.4f, 12f, C("B8AB8A"), Mat.Plain, 0.06f);
                    s.Use(Stone, Mat.Blocks).Box(0f, 0f, 1f, 9.4f, 4.4f, 7f).Use(C("6E6A62"), Mat.Tiles).Hip(0f, 4.4f, 1f, 9.4f, 2.2f, 7f, 0.5f, 3f);
                    s.Use(C("4A3F36"), Mat.Planks).Box(0f, 0f, -2.58f, 2.6f, 2.9f, 0.2f).Use(C("33302C"), Mat.Metal).Box(0f, 0.7f, -2.7f, 2.7f, 0.2f, 0.08f).Box(0f, 2f, -2.7f, 2.7f, 0.2f, 0.08f);
                    foreach (float x in new[] { -3.1f, 3.1f }) { s.Use(C("D8DDE1"), Mat.Metal).Beam(V(x - 0.8f, 1.3f, -2.6f), V(x + 0.8f, 3.2f, -2.6f), 0.16f, 0.05f).Beam(V(x + 0.8f, 1.3f, -2.6f), V(x - 0.8f, 3.2f, -2.6f), 0.16f, 0.05f); s.Use(RedPaint).Push(V(x, 2.25f, -2.62f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one).Cylinder(0f, 0f, 0f, 0.55f, 0.5f, 0.12f, 14).Pop(); }
                    s.Push(4.8f, 0f, -4.4f); All["crates"](s, 2, 1); s.Pop();
                }
                else if (look == 2)
                {
                    Lot(s, 14f, 13f, C("B4AF9E"));
                    s.Use(C("9B968C"), Mat.Blocks).Box(0f, 0.1f, 1.2f, 11f, 6f, 8.4f).Use(C("5B5850")).Box(0f, 6.1f, 1.2f, 11.6f, 0.6f, 9f, true, true);
                    foreach (float x in new[] { -5f, 5f }) s.Use(C("ACA79C"), Mat.Blocks).Box(x, 0.1f, -2.6f, 2.6f, 8f, 2.6f).Use(C("5B5850")).Box(x, 8.1f, -2.6f, 3.1f, 0.5f, 3.1f, true, true).Window(x, 4.6f, -3.9f, 0.6f, 1.8f, C("5B5850"), false);
                    s.Use(C("4C4942"), Mat.Ribs).Box(0f, 0.1f, -3.1f, 4.8f, 4f, 0.2f); Stripes(s, 0f, 4.1f, -3.22f, 4.8f, 0.45f);
                    Star(s, 0f, 5.4f, -3.05f, 0.6f, Yellow);
                    s.Push(2.6f, 0.1f, -5f); All["crates"](s, 2, 1); s.Pop();
                }
                else
                {
                    Lot(s, 15.4f, 14f, Concrete);
                    s.Use(C("9AA2AA")).Taper(0f, 0.1f, 1.4f, 14.4f, 10f, 5.6f, 11.6f, 7.4f).Use(C("4B5157")).Box(0f, 5.7f, 1.4f, 12f, 0.5f, 7.8f, true, true).Use(C("AAB2B9")).Box(0f, 6.2f, 1.8f, 7f, 3f, 5f).Use(C("4B5157")).Box(0f, 9.2f, 1.8f, 7.5f, 0.45f, 5.5f, true, true);
                    s.Use(C("7FA9C4"), Mat.Office, seed + 0.1f).Quad(V(-3f, 6.8f, -0.74f), V(-3f, 8.6f, -0.74f), V(3f, 8.6f, -0.74f), V(3f, 6.8f, -0.74f), 5f, 1f);
                    s.Use(C("3F464D"), Mat.Ribs).Box(0f, 0.1f, -3.2f, 5.6f, 4.4f, 1f).Use(C("9AA2AA")).Box(-3.2f, 0.1f, -3.3f, 0.9f, 5f, 1.6f).Box(3.2f, 0.1f, -3.3f, 0.9f, 5f, 1.6f); Stripes(s, 0f, 4.5f, -3.75f, 5.6f, 0.55f);
                    foreach (float x in new[] { -5.2f, 5.2f }) { s.Push(V(x, 1.4f, -3.42f), Quaternion.Euler(16f, 0f, 0f), Vector3.one); s.Use(C("5B646C")).Box(0f, 0f, 0f, 2.2f, 2.2f, 0.12f, true, true); Star(s, 0f, 1.1f, -0.1f, 0.75f, Yellow); s.Pop(); }
                    s.Use(C("FF4A3D"), Mat.Red).Ball(3.2f, 9.95f, 0f, 0.26f, 0.26f, 0.26f, 6);
                }
            };
            All["range"] = (s, look, seed) =>
            {
                void Target(float x, float z, float size)
                {
                    s.Use(DarkWood).Box(x - size * 0.6f, 0f, z + 0.05f, 0.12f, 1.2f, 0.12f).Box(x + size * 0.6f, 0f, z + 0.05f, 0.12f, 1.2f, 0.12f);
                    for (int i = 0; i < 4; i++) s.Use(i % 2 == 0 ? White : RedPaint).Push(V(x, 1f + size, z - i * 0.02f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one).Cylinder(0f, 0f, 0f, size * (1f - i * 0.25f), size * (1f - i * 0.25f), 0.06f, 16).Pop();
                }
                Lot(s, 15f, 14f, look == 1 ? C("D2B987") : Concrete, look == 1 ? Mat.Crop : Mat.Pavement, 0.08f);
                if (look == 1)
                {
                    for (int i = 0; i < 4; i++) Target(-4.8f + i * 3.2f, 3.4f, 0.95f);
                    s.Use(C("C6A874"), Mat.Crop).Blob(0f, 0f, 6f, 7.4f, 3f, 2f, 0.1f, 4, -0.1f);
                    Sandbags(s, -3.6f, -3.6f, 5f, 3); Sandbags(s, 3.6f, -3.6f, 5f, 3);
                    s.Use(Wood).Box(-6.4f, 0f, -5f, 0.16f, 2.8f, 0.16f).Box(6.4f, 0f, -5f, 0.16f, 2.8f, 0.16f);
                }
                else if (look == 2)
                {
                    s.Use(ArmyWall).Box(0f, 0.08f, 5.2f, 14f, 6f, 1f).Box(-6.8f, 0.08f, 1.6f, 0.5f, 5f, 7f).Box(6.8f, 0.08f, 1.6f, 0.5f, 5f, 7f).Use(ArmyDark).Box(0f, 6.1f, 4.4f, 14.6f, 0.4f, 3f, true, true);
                    for (int i = 0; i < 4; i++) { Target(-4.8f + i * 3.2f, 4.2f, 1.15f); s.Use(C("C9CED3")).Box(-4.8f + i * 3.2f + 1.6f, 0.08f, -3f, 0.14f, 2f, 1.6f); }
                    s.Use(C("7B6A4C"), Mat.Planks).Box(0f, 0.9f, -3.2f, 13f, 0.16f, 0.8f, true, true);
                    for (int i = 0; i < 4; i++) s.Use(WarmLamp, Mat.Lamp, 2f).Box(-4.8f + i * 3.2f, 5.8f, 3.2f, 1.2f, 0.12f, 0.3f, true, true);
                }
                else
                {
                    s.Use(C("4A5560")).Box(0f, 0.08f, 2f, 14f, 7f, 8f).Use(C("7F8C98")).Box(0f, 7.1f, 2f, 14.6f, 0.6f, 8.6f, true, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -4.5f + i * 4.5f;
                        s.Use(C("1E7F96"), Mat.Screen, 1f).Quad(V(x - 1.9f, 1f, -2.04f), V(x - 1.9f, 6.2f, -2.04f), V(x + 1.9f, 6.2f, -2.04f), V(x + 1.9f, 1f, -2.04f));
                        s.Use(C("BFF3FF"), Mat.Screen, 2f).Push(V(x, 5f, -2.1f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one).Cylinder(0f, 0f, 0f, 0.5f, 0.5f, 0.05f, 12).Pop().Quad(V(x - 1.1f, 1.8f, -2.12f), V(x - 0.8f, 4.2f, -2.12f), V(x + 0.8f, 4.2f, -2.12f), V(x + 1.1f, 1.8f, -2.12f));
                    }
                    s.Use(C("38E0FF"), Mat.Lamp, 1.6f).Box(0f, 6.7f, -2.1f, 13.6f, 0.2f, 0.1f, true, true);
                    for (int i = 0; i < 3; i++) s.Use(C("DADFE3")).Box(-4.5f + i * 4.5f, 0.08f, -4.6f, 2.4f, 1f, 0.7f, true, true);
                }
            };
            All["factory"] = (s, look, seed) =>
            {
                float w = look == 1 ? 17f : 19f, d = 11f, h = look == 1 ? 5.6f : look == 2 ? 6.6f : 7.6f;
                Color wall = look == 1 ? C("9AA3AC") : look == 2 ? C("8A97A4") : C("E6EBEF"), roof = look == 3 ? C("3E6E9E") : C("6B7682");
                Lot(s, 21f, 15.5f, C("B9BCBD"));
                s.Use(wall, look == 1 ? Mat.Brick : Mat.Ribs).Box(0f, 0.1f, 1.4f, w, h, d);
                int teeth = look == 1 ? 4 : 5;
                for (int i = 0; i < teeth; i++)
                {
                    float each = w / teeth, x0 = -w / 2f + i * each, x1 = x0 + each, y = h + 0.1f, up = 2f, z0 = 1.4f - d / 2f, z1 = 1.4f + d / 2f;
                    s.Use(roof, Mat.Ribs).Quad(V(x0, y + up, z0 - 0.2f), V(x0, y + up, z1 + 0.2f), V(x1, y, z1 + 0.2f), V(x1, y, z0 - 0.2f));
                    s.Use(wall).Tri(V(x0, y, z0), V(x0, y + up - 0.05f, z0), V(x1, y, z0)).Tri(V(x1, y, z1), V(x0, y + up - 0.05f, z1), V(x0, y, z1)).Use(C("BFE0EE"), Mat.Glass, 1f + i).Quad(V(x0, y, z1), V(x0, y + up, z1), V(x0, y + up, z0), V(x0, y, z0));
                }
                float zf = 1.4f - d / 2f;
                // the big gate where the tanks come out
                s.Use(C("23282D")).Quad(V(-6.4f, 0.12f, zf - 0.03f), V(-6.4f, 4.7f, zf - 0.03f), V(-0.6f, 4.7f, zf - 0.03f), V(-0.6f, 0.12f, zf - 0.03f));
                s.Use(C("FFE2A0"), Mat.Lamp, 1.3f).Box(-3.5f, 4.3f, zf - 0.1f, 4.4f, 0.2f, 0.1f, true, true);
                Stripes(s, -3.5f, 4.72f, zf - 0.08f, 6f, 0.55f);
                s.Use(C("55595E")).Flat(-3.5f, 0.13f, -5.2f, 5.8f, 4.4f);
                for (int i = 0; i < 3; i++) s.Window(2f + i * 2.4f, 1.4f, zf, 1.6f, 2.2f, C("DADFE3"));
                Star(s, 5f, h - 0.7f, zf - 0.08f, 0.85f, Yellow);
                if (look == 1) Stack(s, 6.6f, 5f, 5f, 0.9f, 10f, C("A65F44"), true);
                else if (look == 2) { Stack(s, 4.6f, 6f, 5f, 0.85f, 11f, C("A65F44"), true); Stack(s, 7.4f, 6f, 5f, 0.85f, 12.5f, C("A65F44"), true); }
                else
                {
                    s.Use(C("DFE4E8"), Mat.Metal).Cylinder(7.4f, 7f, 5f, 0.7f, 0.6f, 9f, 12).Use(RedPaint).Cylinder(7.4f, 14.6f, 5f, 0.66f, 0.64f, 0.9f, 12, false);
                    s.Use(Yellow, Mat.Metal).Box(-7.4f, 0.1f, -5.6f, 0.4f, 7f, 0.4f).Box(0.4f, 0.1f, -5.6f, 0.4f, 7f, 0.4f).Box(-3.5f, 7f, -5.6f, 8.6f, 0.6f, 0.6f, true, true).Use(C("33383D")).Box(-4.4f, 6.5f, -5.6f, 0.9f, 0.5f, 0.9f, true, true);
                    s.Use(C("7F9AAE"), Mat.Office, seed + 0.1f).Quad(V(1f, 5f, zf - 0.05f), V(1f, 6.8f, zf - 0.05f), V(8.6f, 6.8f, zf - 0.05f), V(8.6f, 5f, zf - 0.05f), 7f, 1f);
                }
            };
            All["hangar"] = (s, look, seed) =>
            {
                Color c = look == 1 ? C("9DAAB6") : look == 2 ? C("8FA3B5") : C("DCE4EA");
                const int n = 12;
                float w = 7f, h = 6.6f, z0 = -6f, z1 = 6f;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n;
                    Vector3 P(float q, float r, float z) => V(-Mathf.Cos(q) * w * r, Mathf.Sin(q) * h * r, z);
                    s.Use(c, Mat.Ribs).Quad(P(a, 1f, z0), P(a, 1f, z1), P(b, 1f, z1), P(b, 1f, z0), 12f, 1.6f, 0f, i * 1.6f);
                    s.Use(Light(c, 0.35f)).Quad(P(a, 0.9f, z0 - 0.05f), P(a, 1.03f, z0 - 0.05f), P(b, 1.03f, z0 - 0.05f), P(b, 0.9f, z0 - 0.05f)).Use(C("4B545C")).Quad(P(b, 0.92f, z0), P(b, 0.92f, z1 - 0.2f), P(a, 0.92f, z1 - 0.2f), P(a, 0.92f, z0));
                    s.Use(Dark(c, 0.15f), Mat.Ribs).Tri(P(b, 1f, z1), P(a, 1f, z1), V(0f, 0f, z1)).Use(C("5C666F")).Tri(P(a, 0.92f, z1 - 0.25f), P(b, 0.92f, z1 - 0.25f), V(0f, 0f, z1 - 0.25f));
                }
                s.Use(C("8E9498"), Mat.Pavement).Flat(0f, 0.05f, -1f, 13f, 14f);
                s.Use(C("FFF3C4"), Mat.Lamp, 1.6f);
                for (int i = 0; i < 3; i++) s.Box(0f, 5.6f, -3.6f + i * 3.4f, 5f, 0.12f, 0.3f, true, true);
                if (look > 1) Stripes(s, 0f, 6.75f, z0 - 0.1f, 3f, 0.4f);
            };
            All["runway"] = (s, look, seed) =>
            {
                s.Use(C("5E636A"), Mat.Road, 2f).Box(0f, 0f, 0f, 88f, 0.12f, 15f);
                for (int i = 0; i < 11; i++) s.Use(White).Flat(-35f + i * 7f, 0.14f, 0f, 3.6f, 0.45f);
                foreach (float x in new[] { -41f, 41f }) for (int i = 0; i < 6; i++) s.Use(White).Flat(x, 0.14f, -5.5f + i * 2.2f, 4.4f, 1.1f);
                s.Flat(0f, 0.14f, -7f, 86f, 0.25f).Flat(0f, 0.14f, 7f, 86f, 0.25f);
                for (int i = 0; i < 18; i++) foreach (float z in new[] { -7.8f, 7.8f }) s.Use(i % 3 == 0 ? C("7FD0FF") : C("FFF3C4"), Mat.Lamp, 3f).Box(-42.5f + i * 5f, 0f, z, 0.4f, 0.4f, 0.4f);
            };
            All["control"] = (s, look, seed) =>
            {
                s.Use(C("E9EDF0")).Cylinder(0f, 0f, 0f, 2f, 1.7f, 12f, 12, false).Use(C("D8473D")).Cylinder(0f, 8.4f, 0f, 1.84f, 1.8f, 1.2f, 12, false).Use(C("E9EDF0")).Cylinder(0f, 12f, 0f, 1.7f, 3.4f, 1f, 12, false).Use(C("6FA0BE"), Mat.Office, 1.1f).Cylinder(0f, 13f, 0f, 3.2f, 3.9f, 2.3f, 12, false, false, 12f);
                s.Use(C("E9EDF0")).Cylinder(0f, 15.3f, 0f, 4.2f, 4f, 0.5f, 12).Use(C("8A97A4"), Mat.Metal).Cylinder(0f, 15.8f, 0f, 0.12f, 0.05f, 4f, 6).Use(C("FF4A3D"), Mat.Red).Ball(0f, 19.9f, 0f, 0.24f, 0.24f, 0.24f, 6);
                s.Use(C("DCE4EA"), Mat.Windows, 1.2f).Walls(3.8f, 0f, 1f, 6f, 4f, 5f, 1, 2f).Use(C("8A97A4")).Box(3.8f, 4f, 1f, 6.4f, 0.3f, 5.4f, true, true);
            };
            All["radar"] = (s, look, seed) => // turns
            {
                s.Use(C("DDE3E8"), Mat.Metal).Cylinder(0f, 0f, 0f, 0.3f, 0.25f, 1.6f, 8).Push(V(0f, 2.2f, 0f), Quaternion.Euler(-62f, 0f, 0f), Vector3.one).Turned(0f, 0f, 16, 0.1f, -0.6f, 1.6f, -0.2f, 2.6f, 0.6f).Use(C("AEB8C1"), Mat.Metal).Turned(0f, 0f, 16, 2.6f, 0.6f, 1.6f, -0.12f, 0.1f, -0.5f).Beam(V(0f, -0.5f, 0f), V(0f, 1.7f, 0f), 0.12f).Pop();
            };
            All["port"] = (s, look, seed) => // the water is on the right (+x), the ground is at y = 0
            {
                Color deck = look == 1 ? C("A9743F") : C("B9BDBF");
                Mat m = look == 1 ? Mat.Planks : Mat.Pavement;
                s.Use(deck, m).Box(2f, -0.2f, 0f, 16f, 0.6f, look == 1 ? 6f : 13f, true, true);
                for (int i = 0; i < 5; i++) foreach (int k in new[] { -1, 1 }) s.Use(DarkWood).Cylinder(-4f + i * 3.4f, -2.4f, k * (look == 1 ? 2.8f : 6.2f), 0.28f, 0.28f, 3.4f, 7);
                if (look == 1)
                {
                    s.Use(C("C08E58"), Mat.Planks).Box(-3.6f, 0.4f, 0.6f, 4f, 3f, 3.6f).Use(C("4F7FA6"), Mat.Tiles).Gable(-3.6f, 3.4f, 0.6f, 4f, 1.5f, 3.6f, 0.4f, C("C08E58"), Mat.Planks).Door(-3.6f, 0.4f, -1.22f, 1f, 1.9f, C("3E6B8C"));
                    s.Push(3f, 0.4f, 1.4f); All["crates"](s, 1, 1); s.Pop();
                }
                else
                {
                    // a big crane that loads the ships
                    float cx = 5.4f, high = look == 2 ? 11f : 15f;
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Use(look == 2 ? Yellow : C("2F7FC1"), Mat.Metal).Beam(V(cx + a * 2.2f, 0.4f, b * 3f), V(cx + a * 1.4f, high, b * 2f), 0.42f);
                    s.Box(cx, high, 0f, 4f, 0.8f, 5f, true, true).Beam(V(cx - 7f, high + 0.8f, 0f), V(cx + 12f, high + 0.8f, 0f), 0.7f).Beam(V(cx, high + 0.8f, 0f), V(cx, high + 5f, 0f), 0.4f).Beam(V(cx, high + 5f, 0f), V(cx + 11f, high + 1.2f, 0f), 0.14f).Beam(V(cx, high + 5f, 0f), V(cx - 6.6f, high + 1.2f, 0f), 0.14f);
                    s.Use(White).Box(cx + 2.2f, high - 1.4f, 0f, 1.6f, 1.6f, 1.8f, true, true).Use(C("33383D")).Beam(V(cx + 7.6f, high - 5f, 0f), V(cx + 7.6f, high + 0.6f, 0f), 0.09f).Use(C("D8473D"), Mat.Ribs).Box(cx + 7.6f, high - 6.6f, 0f, 2.2f, 1.6f, 4f, true, true);
                    Color[] boxes = { C("D8473D"), C("2F7FC1"), C("F2B92E"), C("3E9A5B"), C("E07B2A") };
                    for (int i = 0; i < (look == 2 ? 5 : 9); i++) s.Use(boxes[i % 5], Mat.Ribs).Box(-4.4f + i % 3 * 2.5f, 0.4f + i / 3 * 1.7f, 4.4f, 2.3f, 1.6f, 3.4f);
                    s.Use(C("E6EBEF"), Mat.Windows, 2.2f).Walls(-3.4f, 0.4f, -3.6f, 5f, look == 2 ? 3.6f : 7f, 4.4f, look == 2 ? 1 : 2, 2.2f).Use(C("3E6E9E")).Box(-3.4f, look == 2 ? 4f : 7.4f, -3.6f, 5.5f, 0.4f, 4.9f, true, true);
                }
            };
            All["lighthouse"] = (s, look, seed) =>
            {
                s.Use(C("9C948A")).Blob(0f, 0f, 0f, 3.4f, 1.3f, 3.2f, 0.2f, 5, -0.4f);
                for (int i = 0; i < 5; i++) s.Use(i % 2 == 0 ? White : RedPaint).Cylinder(0f, 0.8f + i * 2f, 0f, 1.7f - i * 0.16f, 1.54f - i * 0.16f, 2f, 14, false);
                s.Use(C("4A5058")).Cylinder(0f, 10.8f, 0f, 1.5f, 1.5f, 0.25f, 14, true, true).Use(C("FFF3C4"), Mat.Lamp, 3.4f).Cylinder(0f, 11.05f, 0f, 0.8f, 0.8f, 1.3f, 12, false).Use(RedPaint).Cylinder(0f, 12.35f, 0f, 1.2f, 0.1f, 1f, 14, false, true);
            };
            All["missiles"] = (s, look, seed) =>
            {
                Lot(s, 16f, 14f, C("A9AAA4"));
                s.Use(C("6E7270")).Disc(-4f, 0.14f, 0.6f, 2.6f, 20).Disc(1.4f, 0.14f, 0.6f, 2.6f, 20);
                foreach (float x in new[] { -4f, 1.4f }) for (int i = 0; i < 12; i++) if (i % 2 == 0) { float a = i * Mathf.PI / 6f, b = a + Mathf.PI / 6f; Vector3 P(float w, float r) => V(x + Mathf.Cos(w) * r, 0.16f, 0.6f + Mathf.Sin(w) * r); s.Use(Yellow).Quad(P(b, 2.2f), P(b, 2.55f), P(a, 2.55f), P(a, 2.2f)); }
                if (look >= 2)
                    foreach (float x in new[] { -4f, 1.4f })
                    {
                        Mast(s, x + 1.7f, 0.1f, 1.4f, 0.8f, look == 2 ? 7f : 9f, look == 2 ? 5 : 7, RedPaint, 0.12f);
                        for (int i = 0; i < 3; i++) s.Use(RedPaint, Mat.Metal).Beam(V(x + 1.4f, 2.4f + i * 2f, 1.2f), V(x + 0.4f, 2.4f + i * 2f, 0.7f), 0.14f);
                    }
                s.Use(Bunker).Taper(5.6f, 0.1f, 2f, 4.4f, 6.4f, look == 1 ? 2.6f : 3.6f, 3.6f, 5.2f).Use(C("4C5247"), Mat.Ribs).Box(5.6f, 0.1f, -1.2f, 2f, 2f, 0.5f);
                if (look == 3) { s.Use(White, Mat.Metal).Ball(5.6f, 4f, 2.2f, 1.7f, 1.7f, 1.7f, 14); s.Use(C("7F9AAE"), Mat.Office, 2.1f).Quad(V(4.1f, 1.6f, -1.02f), V(4.2f, 2.9f, -0.85f), V(7f, 2.9f, -0.85f), V(7.1f, 1.6f, -1.02f), 4f, 1f); }
                Sandbags(s, 5.6f, -4.4f, 4.2f, 2);
                foreach (float x in new[] { -7.4f, 7.4f }) { s.Use(C("4A5058"), Mat.Metal).Cylinder(x, 0f, -6f, 0.12f, 0.1f, 5f, 6).Use(C("FFF3C4"), Mat.Lamp, 2.6f).Box(x, 4.8f, -5.8f, 1f, 0.6f, 0.3f, true, true); }
            };
        }
    }
}
