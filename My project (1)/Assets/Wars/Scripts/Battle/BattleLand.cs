using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>The field of a battle: its hills, woods, houses and rocks, made from the real land at that place of the map.</summary>
    public class BattleLand
    {
        public struct Prop { public string Model; public Vector3 At; public float Turn, Size; public bool Far; }

        /// <summary>0 = sand, 1 = grass, 2 = snow, like the towns of From Zero.</summary>
        public readonly int Kind;
        public readonly bool Sea;
        public readonly Mesh Ground, Water;
        public readonly List<Prop> Props = new List<Prop>();
        private readonly BattlePlan plan;
        private readonly float hilly, far, seedX, seedZ;
        private readonly float[] xs, zs, high;
        private const float SeaAt = 124f;

        public BattleLand(BattlePlan plan, List<Battle.Thing> things)
        {
            this.plan = plan;
            var land = plan.Land;
            Kind = land[Ways.Snow] > 0.4f ? 2 : land[Ways.Desert] > 0.4f ? 0 : 1;
            hilly = Mathf.Clamp01(land[Ways.Mountains] * 1.3f);
            far = Mathf.Lerp(48f, 200f, hilly);
            Sea = land[Ways.Coast] > 0.5f && hilly < 0.7f;
            seedX = plan.Seed * 13.7f % 400f;
            seedZ = plan.Seed * 7.3f % 300f;
            xs = Lines(-1500f, 80f, -480f, 14f, -132f, 3f, 132f, 14f, 480f, 80f, 1500f);
            zs = Lines(-420f, 40f, -140f, 6f, -96f, 3f, 99f, 9f, 270f, 24f, 700f, 80f, 1800f);
            high = new float[xs.Length * zs.Length];
            Ground = MakeGround();
            if (Sea) Water = MakeWater();
            Plant(things);
        }

        public void Destroy() { Solid.Kill(Ground); Solid.Kill(Water); }

        // Lines close together on the field and further apart in the distance: end, step, end, step, end ...
        private static float[] Lines(params float[] parts)
        {
            var l = new List<float>();
            for (int i = 0; i + 2 < parts.Length; i += 2)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((parts[i + 2] - parts[i]) / parts[i + 1]));
                for (int k = 0; k < n; k++) l.Add(Mathf.Lerp(parts[i], parts[i + 2], k / (float)n));
            }
            l.Add(parts[parts.Length - 1]);
            return l.ToArray();
        }

        // ---------- The form of the land ----------

        private static float N(float x, float z) => Mathf.Clamp01(Mathf.PerlinNoise(x + 57.3f, z + 91.7f));
        private static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        private static float Ridge(float x, float z)
        {
            float a = 1f - Mathf.Abs(N(x, z) * 2f - 1f), b = 1f - Mathf.Abs(N(x * 2.3f + 3f, z * 2.3f + 8f) * 2f - 1f), c = N(x * 5.1f, z * 5.1f + 2f);
            return a * a * 0.62f + b * b * a * 0.28f + c * a * 0.1f;
        }

        private float Form(float x, float z)
        {
            float px = x + seedX, pz = z + seedZ;
            float h = (N(px * 0.017f, pz * 0.017f) - 0.5f) * Mathf.Lerp(5f, 15f, hilly) + (N(px * 0.05f, pz * 0.05f) - 0.5f) * (Kind == 0 ? 2.2f : 1.2f);
            float ox = Mathf.Max(0f, Mathf.Abs(x) - 118f), oz = Mathf.Max(0f, z - 92f), back = Mathf.Max(0f, -z - 100f), d = Mathf.Sqrt(ox * ox + oz * oz + back * back * 0.2f);
            float close = Smooth(0f, 130f, d), away = Smooth(90f, 460f, d);
            h += close * Mathf.Lerp(7f, 34f, hilly) * Ridge(px * 0.009f, pz * 0.009f) + away * far * Ridge(px * 0.0042f + 0.7f, pz * 0.0042f);
            if (!Sea) return h;
            float shore = SeaAt + 9f * (N(z * 0.02f, 3.7f) - 0.5f) - x;
            h *= Smooth(-10f, 60f, shore);
            return shore < 12f ? Mathf.Lerp(-6f, h, Smooth(-26f, 12f, shore)) : h;
        }

        /// <summary>How high the ground is here: the same as in the picture, so that nobody walks in the air.</summary>
        public float Height(float x, float z)
        {
            int i = Find(xs, x), k = Find(zs, z), w = xs.Length;
            float u = Mathf.Clamp01((x - xs[i]) / (xs[i + 1] - xs[i])), v = Mathf.Clamp01((z - zs[k]) / (zs[k + 1] - zs[k]));
            float a = high[k * w + i], b = high[(k + 1) * w + i], c = high[(k + 1) * w + i + 1], d = high[k * w + i + 1];
            return u < v ? a + (b - a) * v + (c - b) * u : a + (d - a) * u + (c - d) * v; // the two triangles of the square
        }

        private static int Find(float[] lines, float x)
        {
            int a = 0, b = lines.Length - 2;
            while (a < b) { int m = (a + b + 1) / 2; if (lines[m] <= x) a = m; else b = m - 1; }
            return a;
        }

        public Vector3 On(Vector2 p, float above = 0f) => new Vector3(p.x, Height(p.x, p.y) + above, p.y);
        public Vector3 Up(Vector2 p) => new Vector3(Height(p.x - 2f, p.y) - Height(p.x + 2f, p.y), 4f, Height(p.x, p.y - 2f) - Height(p.x, p.y + 2f)).normalized;

        private float Road(float x, float z) => Mathf.Abs(x - 34f * Mathf.Sin(z * 0.018f + seedX) - 6f);

        private Mesh MakeGround()
        {
            int w = xs.Length, d = zs.Length;
            for (int k = 0; k < d; k++) for (int i = 0; i < w; i++) high[k * w + i] = Form(xs[i], zs[k]);
            var points = new Vector3[w * d];
            var normals = new Vector3[w * d];
            var colors = new Color32[w * d];
            for (int k = 0; k < d; k++)
                for (int i = 0; i < w; i++)
                {
                    int n = k * w + i, l = Mathf.Max(0, i - 1), r = Mathf.Min(w - 1, i + 1), f = Mathf.Max(0, k - 1), b = Mathf.Min(d - 1, k + 1);
                    points[n] = new Vector3(xs[i], high[n], zs[k]);
                    normals[n] = new Vector3(-(high[k * w + r] - high[k * w + l]) / (xs[r] - xs[l]), 1f, -(high[b * w + i] - high[f * w + i]) / (zs[b] - zs[f])).normalized;
                    float worn = Mathf.Clamp01(1.4f - Road(xs[i], zs[k]) / 4f) * 0.95f;
                    float rock = Mathf.Clamp01(hilly * 1.5f * (N(xs[i] * 0.05f + 3f, zs[k] * 0.05f) - 0.42f) * 2f + Smooth(50f, 110f, high[n]) * hilly);
                    float wet = Sea ? Mathf.Clamp01((SeaAt + 4f - Mathf.Abs(xs[i] - SeaAt)) / 14f - 8f) : 0f;
                    colors[n] = new Color32((byte)(255f * worn), 0, (byte)(255f * wet), (byte)(255f * rock));
                }
            var corners = new List<int>(w * d * 6);
            for (int k = 0; k < d - 1; k++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = k * w + i, b = a + w;
                    corners.Add(a); corners.Add(b); corners.Add(b + 1);
                    corners.Add(a); corners.Add(b + 1); corners.Add(a + 1);
                }
            var m = new Mesh { name = "battlefield", hideFlags = HideFlags.DontSave };
            m.vertices = points;
            m.normals = normals;
            m.colors32 = colors;
            m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            return m;
        }

        private Mesh MakeWater()
        {
            var points = new List<Vector3>();
            var tints = new List<Color32>();
            var corners = new List<int>();
            var across = Lines(112f, 4f, 180f, 40f, 500f, 200f, 1500f);
            for (int k = 0; k < zs.Length; k++)
                foreach (float x in across)
                {
                    points.Add(new Vector3(x, -1.2f, zs[k]));
                    tints.Add(new Color32((byte)(255f * Mathf.Clamp01(1f - (x - SeaAt) / 26f)), 0, 0, 255));
                }
            int w = across.Length;
            for (int k = 0; k < zs.Length - 1; k++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = k * w + i, b = a + w;
                    corners.Add(a); corners.Add(b); corners.Add(b + 1);
                    corners.Add(a); corners.Add(b + 1); corners.Add(a + 1);
                }
            var m = new Mesh { name = "sea", hideFlags = HideFlags.DontSave };
            m.SetVertices(points);
            m.SetColors(tints);
            m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            return m;
        }

        // ---------- Woods, houses and rocks ----------

        private void Plant(List<Battle.Thing> things)
        {
            var random = new System.Random(plan.Seed * 31 + 7);
            float R() => (float)random.NextDouble();
            float Between(float a, float b) => a + (b - a) * R();
            float wood = plan.Land[Ways.Forest], city = plan.Land[Ways.City];
            bool fits(Vector2 p, float r)
            {
                if (Mathf.Abs(Mathf.Abs(p.y) - 50f) < 13f + r * 0.5f && Mathf.Abs(p.x) < 82f) return false; // the armies stand here at the start
                if (Road(p.x, p.y) < r + 2.5f || Sea && p.x + r > SeaAt - 10f) return false;
                foreach (var t in things) if ((t.At - p).magnitude < t.R + r + 5f) return false;
                return true;
            }
            void Put(string model, Vector2 p, float turn, float size, bool faraway = false, float sink = 0f) =>
                Props.Add(new Prop { Model = model, At = On(p, -sink), Turn = turn, Size = size, Far = faraway });
            string Tree(bool faraway)
            {
                int n = random.Next(5);
                if (Kind == 2) return faraway ? "wood/3/" + n : "pine/2/" + n;
                if (Kind == 0) return "palm/1/" + n;
                bool pine = hilly > 0.35f && R() < 0.75f || Mathf.Abs(plan.At.y) > 54f && R() < 0.7f;
                return faraway ? (pine ? "wood/2/" : "wood/1/") + n : pine ? "pine/1/" + n : "tree/1/" + n;
            }

            // A town in the middle of the field, when the battle is near a city.
            if (city > 0.2f)
            {
                string[] looks = plan.Year < 1700 ? (Kind == 0 ? new[] { "mud" } : new[] { "cabin", "mud", "cabin" }) : plan.Year < 1915 ? (Kind == 0 ? new[] { "mud", "brick" } : new[] { "brick", "cabin", "brick" }) : Kind == 0 ? new[] { "mud", "flats", "brick" } : new[] { "brick", "flats", "brick" };
                int want = 4 + Mathf.RoundToInt(city * 7f);
                for (int i = 0, made = 0; i < 90 && made < want; i++)
                {
                    var p = new Vector2(Mathf.Round(Between(-5.4f, 5.4f)) * 17f + Between(-1f, 1f), Mathf.Round(Between(-1.4f, 1.4f)) * 19f);
                    if (!fits(p, 7f)) continue;
                    things.Add(new Battle.Thing { At = p, R = 7f, Solid = true });
                    Put(looks[random.Next(looks.Length)] + "/1/" + random.Next(12), p, random.Next(4) * 90f, 1.15f, false, 0.1f);
                    made++;
                }
                for (int i = 0; i < 26; i++) // more of the town behind the enemy
                {
                    var p = new Vector2(Between(-190f, Sea ? 90f : 190f), Between(104f, 172f));
                    bool free = true;
                    foreach (var other in Props) if ((new Vector2(other.At.x, other.At.z) - p).sqrMagnitude < 210f) free = false;
                    if (!free) continue;
                    string look = plan.Year > 1950 && R() < 0.4f ? (R() < 0.5f ? "tower" : "sky") : looks[random.Next(looks.Length)];
                    Put(look + "/1/" + random.Next(12), p, 0f, 1.25f, false, 0.6f);
                }
            }

            // Woods give cover. Even open land has a few.
            int woods = Kind == 0 ? 2 : 3 + Mathf.RoundToInt(wood * 8f);
            for (int i = 0, made = 0; i < 80 && made < woods; i++)
            {
                float r = Kind == 0 ? Between(5f, 7f) : Between(7f, 9f + wood * 6f);
                var p = new Vector2(Between(-92f, 92f), Between(-30f, 74f) * (R() < 0.2f ? -1f : 1f));
                if (!fits(p, r)) continue;
                things.Add(new Battle.Thing { At = p, R = r });
                int n = Mathf.RoundToInt(r * r * (Kind == 0 ? 0.13f : 0.15f));
                for (int k = 0; k < n; k++)
                {
                    float a = k * 2.4f, away = r * Mathf.Sqrt((k + 0.5f) / n);
                    var at = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * away + new Vector2(R() - 0.5f, R() - 0.5f) * 2f;
                    Put(Tree(false), at, R() * 360f, Between(0.85f, 1.25f), false, 0.15f);
                }
                for (int k = 0; k < 3 && Kind == 1; k++) Put("bush/1/" + random.Next(4), p + new Vector2(R() - 0.5f, R() - 0.5f) * r * 2f, R() * 360f, 1.2f);
                made++;
            }
            int rocks = 2 + Mathf.RoundToInt(hilly * 8f) + (Kind == 0 ? 3 : 0);
            for (int i = 0, made = 0; i < 80 && made < rocks; i++)
            {
                float size = Between(1.4f, 1.8f + hilly * 1.4f);
                var p = new Vector2(Between(-92f, 92f), Between(-72f, 72f));
                if (!fits(p, size * 2f)) continue;
                things.Add(new Battle.Thing { At = p, R = size * 2f, Solid = true });
                Put("rock/" + (Kind == 0 ? 1 : Kind == 2 ? 3 : 2) + "/" + random.Next(6), p, R() * 360f, size, false, 0.2f);
                made++;
            }
            for (int i = 0; i < (Kind == 0 ? 34 : 60); i++) // small things that are in nobody's way
            {
                var p = new Vector2(Between(-125f, Sea ? 110f : 125f), Between(-92f, 96f));
                if (Road(p.x, p.y) < 4f) continue;
                Put(Kind == 0 ? (R() < 0.35f ? "cactus/1/" : "rock/1/") + random.Next(4) : R() < 0.75f && Kind == 1 ? "bush/1/" + random.Next(4) : "rock/" + (Kind + 1) + "/" + random.Next(6), p, R() * 360f, Between(0.35f, 0.75f));
            }

            // Forests on the hills around.
            int many = (Stage3D.Strong ? 520 : 220) * (Kind == 0 ? 1 : 4) / 4;
            for (int i = 0; i < many; i++)
            {
                float a = Between(-25f, 205f) * Mathf.Deg2Rad, away = Between(1f, 3.4f);
                var p = new Vector2(Mathf.Cos(a) * 126f * away, Mathf.Sin(a) * 104f * away);
                if (Mathf.Abs(p.x) < 122f && p.y < 96f && p.y > -100f || Sea && p.x > SeaAt - 14f || city > 0.2f && p.y > 90f && p.y < 180f && Mathf.Abs(p.x) < 200f) continue;
                if (N(p.x * 0.014f + 9f, p.y * 0.014f) < (Kind == 0 ? 0.72f : 0.56f - wood * 0.4f)) continue;
                float h = Height(p.x, p.y);
                if (h > 75f) continue;
                Put(Kind == 0 ? "palm/1/" + random.Next(4) : Tree(true), p, R() * 360f, Between(1f, 1.7f), true, 0.3f);
            }
        }
    }
}
