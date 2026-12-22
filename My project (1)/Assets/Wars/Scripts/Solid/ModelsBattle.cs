using UnityEngine;

namespace Wars
{
    // Models that only the battles need.
    public static partial class Models
    {
        private static void AddBattle()
        {
            // A soldier with a musket and a tall hat, from the time of Napoleon.
            All["musket"] = (s, look, seed) =>
            {
                Person(s, Hat.Tall, seed, C("E9E3D3"), false, 0.14f);
                foreach (int k in new[] { -1, 1 }) s.Use(White).Beam(V(k * 0.27f, 1.4f, -0.17f), V(-k * 0.2f, 0.86f, -0.2f), 0.07f, 0.07f);
                s.Use(C("6B4527")).Beam(V(-0.42f, 0.95f, -0.12f), V(0.02f, 1.32f, -0.95f), 0.08f).Use(C("9AA3AA"), Mat.Metal).Beam(V(0.02f, 1.34f, -0.95f), V(0.2f, 1.5f, -1.3f), 0.05f, 0.02f);
                s.Use(C("4A3524")).Box(0f, 1.0f, 0.25f, 0.46f, 0.4f, 0.17f, true, true).Use(C("B9AE98")).Pipe(V(-0.26f, 1.27f, 0.25f), V(0.26f, 1.27f, 0.25f), 0.09f, 0.09f, 7);
            };
            // A gun of the world wars and of today.
            All["howitzer"] = (s, look, seed) =>
            {
                Wheel(s, -1.05f, 0.62f, 0f, 0.62f, 0.26f, C("7C8265")); Wheel(s, 1.05f, 0.62f, 0f, 0.62f, 0.26f, C("7C8265"));
                s.Use(White, Mat.Paint).Box(0f, 0.55f, 0f, 1.9f, 0.22f, 0.4f, true, true);
                foreach (int k in new[] { -1, 1 }) s.Beam(V(k * 0.35f, 0.62f, 0.2f), V(k * 1.15f, 0.12f, 3.3f), 0.22f, 0.16f).Use(C("4A4F52")).Box(k * 1.15f, 0f, 3.35f, 0.42f, 0.42f, 0.12f, true, true).Use(White, Mat.Paint);
                s.Quad(V(-1f, 0.5f, -0.35f), V(-0.85f, 1.75f, -0.2f), V(-0.2f, 1.75f, -0.2f), V(-0.2f, 0.5f, -0.35f)).Quad(V(0.2f, 0.5f, -0.35f), V(0.2f, 1.75f, -0.2f), V(0.85f, 1.75f, -0.2f), V(1f, 0.5f, -0.35f));
                s.Quad(V(-0.2f, 0.5f, -0.33f), V(-0.2f, 1.75f, -0.18f), V(-0.85f, 1.75f, -0.18f), V(-1f, 0.5f, -0.33f)).Quad(V(1f, 0.5f, -0.33f), V(0.85f, 1.75f, -0.18f), V(0.2f, 1.75f, -0.18f), V(0.2f, 0.5f, -0.33f));
                s.Pipe(V(0f, 1.0f, 1.1f), V(0f, 1.75f, -1.2f), 0.23f, 0.17f, 10).Pipe(V(0f, 1.7f, -1.05f), V(0f, 2.65f, -4f), 0.13f, 0.1f, 10);
                s.Use(C("4A4F52"), Mat.Metal).Pipe(V(0f, 2.6f, -3.85f), V(0f, 2.76f, -4.35f), 0.17f, 0.17f, 10).Box(0f, 0.78f, 1.1f, 0.42f, 0.42f, 0.4f, true, true);
            };
            // Where the flag of a group hangs. Its foot is at 0, the flag at 3.4 to 4.6.
            All["banner"] = (s, look, seed) => s.Use(C("6E4B2C")).Cylinder(0f, 0f, 0f, 0.06f, 0.05f, 4.7f, 6, false).Use(Gold, Mat.Metal).Ball(0f, 4.75f, 0f, 0.13f, 0.16f, 0.13f, 7);
            All["ball"] = (s, look, seed) => s.Use(C("2B2D30"), Mat.Metal).Ball(0f, 0f, 0f, 0.2f, 0.2f, 0.2f, 7);
            All["bomb"] = (s, look, seed) => { s.Use(C("4B5148")).Ball(0f, 0f, 0f, 0.32f, 0.32f, 0.95f, 9).Use(C("33383A")).Box(0f, 0f, 1.05f, 0.7f, 0.06f, 0.4f, true, true).Box(0f, -0.35f, 1.05f, 0.06f, 0.7f, 0.4f, true, true); };
        }
    }
}
