using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>
    /// The land around the town of "From Zero": flat where the town stands, hills and mountains behind it, and water on the right side.
    /// x goes to the right (east), z goes away from you (north), everything in metres.
    /// </summary>
    public class TownLand
    {
        public const float Left = -246f, Right = 200f, Front = -64f, Back = 98f, WaterAt = -1.15f;

        /// <summary>0 = desert, 1 = forest with a river, 2 = ice.</summary>
        public readonly int Kind;
        public readonly bool Wet;
        public readonly Mesh Ground, Water;

        private readonly float[] xs, zs, high, near;
        private readonly Color32[] colors;

        public TownLand(int kind, bool wet)
        {
            Kind = kind;
            Wet = wet;
            bool fine = Stage3D.Strong;
            xs = Lines(new[] { -1500f, 75f, -600f, 12f, Left, 2.5f, 250f, 12f, 600f, 75f, 1500f }, fine);
            zs = Lines(new[] { -500f, 40f, -140f, 8f, -76f, 2.5f, 104f, 5f, 224f, 12f, 640f, 60f, 1700f }, fine);
            int w = xs.Length, d = zs.Length;
            high = new float[w * d];
            near = new float[w * d];
            colors = new Color32[w * d];
            for (int k = 0; k < d; k++) for (int i = 0; i < w; i++) { near[k * w + i] = Shore(xs[i], zs[k]); high[k * w + i] = Height(xs[i], zs[k]); }

            var points = new Vector3[w * d];
            var normals = new Vector3[w * d];
            for (int k = 0; k < d; k++)
                for (int i = 0; i < w; i++)
                {
                    int n = k * w + i, l = Mathf.Max(0, i - 1), r = Mathf.Min(w - 1, i + 1), f = Mathf.Max(0, k - 1), b = Mathf.Min(d - 1, k + 1);
                    points[n] = new Vector3(xs[i], high[n], zs[k]);
                    normals[n] = new Vector3(-(high[k * w + r] - high[k * w + l]) / (xs[r] - xs[l]), 1f, -(high[b * w + i] - high[f * w + i]) / (zs[b] - zs[f])).normalized;
                }
            var corners = new List<int>(w * d * 6);
            for (int k = 0; k < d - 1; k++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = k * w + i, b = a + w;
                    if (high[a] < -5f && high[b] < -5f && high[a + 1] < -5f && high[b + 1] < -5f) continue; // deep under the water
                    corners.Add(a); corners.Add(b); corners.Add(b + 1);
                    corners.Add(a); corners.Add(b + 1); corners.Add(a + 1);
                }
            Ground = new Mesh { name = "ground", hideFlags = HideFlags.DontSave };
            if (points.Length > 65000) Ground.indexFormat = IndexFormat.UInt32;
            Ground.vertices = points;
            Ground.normals = normals;
            Colour(null);
            Ground.SetTriangles(corners, 0);
            Ground.RecalculateBounds();
            if (wet) Water = MakeWater();
        }

        // Lines that stand close together in the town and further apart in the distance: end, step, end, step, end ...
        private static float[] Lines(float[] parts, bool fine)
        {
            var l = new List<float>();
            for (int i = 0; i + 2 < parts.Length; i += 2)
            {
                float a = parts[i], b = parts[i + 2], step = parts[i + 1] * (fine ? 1f : 1.6f);
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / step));
                for (int k = 0; k < n; k++) l.Add(Mathf.Lerp(a, b, k / (float)n));
            }
            l.Add(parts[parts.Length - 1]);
            return l.ToArray();
        }

        private Mesh MakeWater()
        {
            int w = xs.Length, d = zs.Length;
            var points = new List<Vector3>();
            var tints = new List<Color32>();
            var corners = new List<int>();
            var index = new int[w * d];
            for (int i = 0; i < index.Length; i++) index[i] = -1;
            int Corner(int n)
            {
                if (index[n] >= 0) return index[n];
                index[n] = points.Count;
                points.Add(new Vector3(xs[n % w], WaterAt, zs[n / w]));
                byte close = (byte)(255f * Mathf.Clamp01(1f + near[n] / 17f));
                tints.Add(new Color32(close, 0, 0, 255));
                return index[n];
            }
            for (int k = 0; k < d - 1; k++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = k * w + i, b = a + w;
                    if (Mathf.Min(Mathf.Min(near[a], near[b]), Mathf.Min(near[a + 1], near[b + 1])) > 3f) continue;
                    int p = Corner(a), q = Corner(b), r = Corner(b + 1), s = Corner(a + 1);
                    corners.Add(p); corners.Add(q); corners.Add(r); corners.Add(p); corners.Add(r); corners.Add(s);
                }
            var m = new Mesh { name = "water", hideFlags = HideFlags.DontSave };
            if (points.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(points);
            m.SetColors(tints);
            m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Paints the ground. The painter gets a place and gives back: x = trodden earth, y = lawn.</summary>
        public void Colour(Func<float, float, Vector2> painter)
        {
            int w = xs.Length;
            for (int n = 0; n < colors.Length; n++)
            {
                float x = xs[n % w], z = zs[n / w];
                Vector2 p = painter != null && x > Left && x < Right + 6f && z > Front && z < Back ? painter(x, z) : Vector2.zero;
                float wet = Wet ? Mathf.Clamp01(1f - near[n] / 4.5f) : 0f;
                colors[n] = new Color32((byte)(255f * Mathf.Clamp01(p.x)), (byte)(255f * Mathf.Clamp01(p.y)), (byte)(255f * wet), (byte)(255f * Rock(x, z, high[n])));
            }
            Ground.colors32 = colors;
        }

        public void Destroy() { Solid.Kill(Ground); Solid.Kill(Water); }

        // ---------- The form of the land ----------

        private static float N(float x, float z) => Mathf.Clamp01(Mathf.PerlinNoise(x + 57.3f, z + 91.7f));
        private static float Rough(float x, float z) => N(x, z) * 0.55f + N(x * 2.1f + 5f, z * 2.1f + 3f) * 0.3f + N(x * 4.3f + 9f, z * 4.3f + 1f) * 0.15f;
        private static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        private static float Ridge(float x, float z)
        {
            float a = 1f - Mathf.Abs(N(x, z) * 2f - 1f), b = 1f - Mathf.Abs(N(x * 2.3f + 3f, z * 2.3f + 8f) * 2f - 1f), c = N(x * 5.1f, z * 5.1f + 2f);
            return a * a * 0.62f + b * b * a * 0.28f + c * a * 0.1f;
        }

        /// <summary>The middle of the river.</summary>
        public static float River(float z) => 233f + 15f * Mathf.Sin((z - 8f) * 0.014f) - 0.02f * Mathf.Pow(Mathf.Max(0f, z - 100f), 1.5f);

        /// <summary>How far it is to the water. Below 0 you are in it.</summary>
        public float Shore(float x, float z)
        {
            if (!Wet) return 999f;
            float wiggle = 10f * (N(z * 0.023f, 3.7f) - 0.5f) * Smooth(12f, 45f, Mathf.Abs(z - 8f)) + 3f * (N(z * 0.09f, 8.1f) - 0.5f);
            if (Kind == 1) return Mathf.Abs(x - River(z)) - 34f + wiggle * 0.6f;
            return 199f + wiggle - 0.012f * Mathf.Pow(Mathf.Max(0f, z - 120f), 1.5f) - x;
        }

        private float Table(float x, float z) => Smooth(0.55f, 0.63f, N(x * 0.0056f + 1.4f, z * 0.0062f + 4f));

        public float Height(float x, float z)
        {
            float side = Mathf.Max(0f, Mathf.Max(Left - 6f - x, x - (Kind == 1 ? 290f : 212f))), behind = Mathf.Max(0f, z - Back), d = Mathf.Sqrt(side * side + behind * behind);
            float close = Smooth(0f, 95f, d), far = Smooth(110f, 420f, d), h;
            if (Kind == 0) // dunes, and table mountains far away
            {
                h = close * (2f + 15f * Ridge(x * 0.0075f + z * 0.004f, z * 0.0135f)) + far * 16f * Rough(x * 0.004f, z * 0.004f);
                h += Table(x, z) * far * (44f + 14f * N(x * 0.02f, z * 0.02f));
            }
            else if (Kind == 1) h = close * (3f + 17f * Rough(x * 0.011f, z * 0.011f)) + far * (12f + 118f * Ridge(x * 0.0043f + 0.7f, z * 0.0043f));
            else h = close * (2f + 14f * Rough(x * 0.012f, z * 0.012f)) + far * (6f + 150f * Ridge(x * 0.0049f + 2.2f, z * 0.0049f));
            h += Smooth(0f, 50f, Front - 8f - z) * 2f * (N(x * 0.03f, z * 0.03f) - 0.3f);
            float shore = near == null || !Wet ? 999f : Shore(x, z);
            h *= Smooth(5f, 75f, shore);
            if (shore < 9f) h += shore > 0f ? Mathf.Lerp(WaterAt, 0f, Smooth(0f, 9f, shore)) : Mathf.Max(-7f, WaterAt + shore * 0.28f);
            return h;
        }

        private float Rock(float x, float z, float h)
        {
            if (Kind == 0) { float side = Mathf.Max(0f, Mathf.Max(Left - x, x - 212f)), behind = Mathf.Max(0f, z - Back); return h > 20f ? Smooth(0.1f, 0.5f, Table(x, z)) * Smooth(110f, 300f, Mathf.Sqrt(side * side + behind * behind)) : 0f; }
            return Kind == 1 ? Smooth(62f, 92f, h) * 0.85f : 0f;
        }
    }
}
