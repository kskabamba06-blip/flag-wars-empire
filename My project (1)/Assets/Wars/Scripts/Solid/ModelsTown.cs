using UnityEngine;

namespace Wars
{
    // Small things that bring the town to life: market stalls, the arm of a crane and a ball.
    public static partial class Models
    {
        private static void AddTown()
        {
            // A stall of the market. The cloth has the paint of the figure.
            All["stall"] = (s, look, seed) =>
            {
                foreach (float x in new[] { -1.5f, 1.5f }) { s.Use(Wood).Box(x, 0f, -0.9f, 0.12f, 2.5f, 0.12f).Box(x, 0f, 0.9f, 0.12f, 3f, 0.12f); }
                s.Use(C("B98A5A"), Mat.Planks).Box(0f, 0f, -0.7f, 3f, 1f, 0.9f);
                for (int i = 0; i < 6; i++) s.Use(i % 2 == 0 ? White : C("F7F2E6"), i % 2 == 0 ? Mat.Paint : Mat.Plain).Quad(V(-1.8f + i * 0.6f, 2.35f, -1.6f), V(-1.8f + i * 0.6f, 3.05f, 1.1f), V(-1.2f + i * 0.6f, 3.05f, 1.1f), V(-1.2f + i * 0.6f, 2.35f, -1.6f)).Quad(V(-1.2f + i * 0.6f, 2.33f, -1.6f), V(-1.2f + i * 0.6f, 3.03f, 1.1f), V(-1.8f + i * 0.6f, 3.03f, 1.1f), V(-1.8f + i * 0.6f, 2.33f, -1.6f)).Box(-1.5f + i * 0.6f, 2.12f, -1.6f, 0.6f, 0.25f, 0.04f, true, true);
                Color[] goods = { C("E2583A"), C("F0A32C"), C("7CB342"), C("F4D35E"), C("8E5BB5"), C("C98B4E") };
                for (int b = 0; b < 3; b++)
                {
                    float x = -1f + b;
                    s.Use(C("8C6239"), Mat.Planks).Box(x, 1f, -0.72f, 0.86f, 0.14f, 0.74f, true, true);
                    for (int k = 0; k < 6; k++) s.Use(goods[(b * 2 + seed) % 6]).Ball(x - 0.27f + k % 3 * 0.27f, 1.22f, -0.9f + k / 3 * 0.33f, 0.15f, 0.14f, 0.15f, 6);
                }
                Crate(s, -1f, 0f, 0.5f, 0.7f, Wood);
                s.Use(C("C9A86A")).Blob(0.9f, 0.3f, 0.6f, 0.42f, 0.5f, 0.4f, 0.1f, seed, -0.3f);
            };
            // The arm of a crane. It turns around 0, 0, 0, which stands on top of the mast.
            All["cranearm"] = (s, look, seed) =>
            {
                Color yellow = C("F2B632");
                s.Use(yellow, Mat.Metal).Beam(V(2.8f, 0f, 0f), V(-11.2f, 0f, 0f), 0.3f).Beam(V(0f, 1.7f, 0f), V(-9.6f, 0.1f, 0f), 0.08f).Beam(V(0f, 1.7f, 0f), V(2.6f, 0.1f, 0f), 0.08f).Box(0f, -0.3f, 0f, 0.8f, 2f, 0.8f);
                s.Use(C("7F8890")).Box(2.4f, -1.1f, 0f, 1.2f, 1.2f, 1.2f, true, true).Use(C("DCE6EC")).Box(-0.7f, -0.9f, 0f, 0.7f, 0.9f, 0.9f, true, true);
            };
            // What hangs on it, 1 long down to the load.
            All["craneload"] = (s, look, seed) => s.Use(C("B0694A"), Mat.Brick).Box(0f, -1f, 0f, 1.4f, 0.9f, 1f, true, true).Use(C("33383D")).Beam(V(-0.6f, -0.1f, 0f), V(0f, 0.7f, 0f), 0.05f).Beam(V(0.6f, -0.1f, 0f), V(0f, 0.7f, 0f), 0.05f);
            All["cranemast"] = (s, look, seed) => Mast(s, 0f, 0f, 0f, 1f, 15f, 9, C("F2B632"), 0.14f);
            All["toyball"] = (s, look, seed) => { s.Use(White, Mat.Paint).Ball(0f, 0f, 0f, 0.26f, 0.26f, 0.26f, 9).Use(White).Ball(0f, 0f, 0f, 0.272f, 0.09f, 0.272f, 9); };
        }
    }
}
