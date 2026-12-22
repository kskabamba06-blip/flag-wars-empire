using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // Every day in the town: the market, children who play, builders with a crane, and the parade of the army.
    public partial class Town3D
    {
        private readonly List<(Vector3 at, float size, float drop)> cranes = new List<(Vector3, float, float)>(); // the top of each mast
        private readonly List<(Vector2 at, float wide)> sites = new List<(Vector2, float)>();
        private readonly List<(Vector2 at, float turn, Color cloth)> stalls = new List<(Vector2, float, Color)>();
        private static readonly Vector2 KidsTown = new Vector2(0f, -1.4f), KidsVillage = new Vector2(15f, -26f);
        private static readonly Color[] Bright = { C("E4573D"), C("F2B33D"), C("4FA3E0"), C("63B363"), C("B56BC4"), C("F08FB0") };

        // ---------- Building sites ----------

        /// <summary>A crane at a place where something is built.</summary>
        private void Crane(float x, float z, float size, float drop) => cranes.Add((new Vector3(x, 15.3f * size, z), size, drop));

        private void Site(float x, float z, float size)
        {
            Crane(x + 5.6f * size, z + 4.8f * size, size, 6f);
            sites.Add((new Vector2(x, z - 5.4f * size), 8f * size));
        }

        // The old building stays while it gets bigger: scaffolding in front of it and a crane behind it.
        private void Scaffold(string of)
        {
            if (!things.TryGetValue(of, out var t) || t.R == null) return;
            var b = t.Box;
            float w = Mathf.Min(b.size.x, 24f), h = Mathf.Clamp(b.size.y * 0.85f, 3f, 14f), d = Mathf.Min(b.size.z, 20f), front = b.min.z - 0.5f, left = b.center.x - w / 2f - 0.4f;
            string key = "scaffold " + of + Mathf.RoundToInt(w * 4f) + "/" + Mathf.RoundToInt(h * 4f) + "/" + Mathf.RoundToInt(d * 4f);
            if (!things.TryGetValue(key, out var s))
            {
                things[key] = s = new Thing { Id = key, Model = key };
                var m = new Shape();
                Color wood = C("9C7146"), board = C("C89A66"), net = C("4E9C6B");
                int across = Mathf.Max(2, Mathf.RoundToInt(w / 2.6f)), up = Mathf.Max(1, Mathf.FloorToInt(h / 2.1f)), deep = Mathf.Max(1, Mathf.RoundToInt(d * 0.7f / 2.6f));
                for (int i = 0; i <= across; i++) foreach (float z in new[] { 0f, -1.2f }) m.Use(wood).Box(left + w * i / across, 0f, front + z, 0.14f, h + 0.8f, 0.14f);
                for (int i = 1; i <= deep; i++) foreach (float x in new[] { 0f, -1.2f }) m.Use(wood).Box(left + x, 0f, front + i * 2.6f, 0.14f, h + 0.8f, 0.14f);
                for (int k = 1; k <= up; k++)
                {
                    float y = k * 2.1f;
                    m.Use(board, Mat.Planks).Box(left + w / 2f, y, front - 0.6f, w + 0.5f, 0.12f, 1.25f, true, true).Box(left - 0.6f, y, front + deep * 1.3f, 1.25f, 0.12f, deep * 2.6f, true, true);
                    m.Use(wood).Beam(new Vector3(left, y + 0.9f, front - 1.22f), new Vector3(left + w, y + 0.9f, front - 1.22f), 0.08f);
                    for (int i = k % 2; i < across; i += 2) m.Beam(new Vector3(left + w * i / across, y - 2f, front - 1.24f), new Vector3(left + w * (i + 1) / across, y, front - 1.24f), 0.08f);
                }
                m.Use(net).Box(left + w * 0.5f / across, h - 1.4f, front - 1.28f, w / across, 1.9f, 0.04f, true, true).Box(left + w * (across - 0.5f) / across, h - 1.4f, front - 1.28f, w / across, 1.9f, 0.04f, true, true);
                var mesh = m.Done(key);
                own.Add(mesh);
                s.R = Solid.Put(Stage.Root, mesh, Solid.Plain, Vector3.zero);
            }
            s.Seen = true;
            float size = Mathf.Max(0.85f, (b.max.y + 5f) / 15f), x1 = b.center.x + w / 2f + 1.3f, z1 = b.max.z + 0.6f;
            Stand("cranemast", x1, z1, 0f, size);
            Crane(x1, z1, size, Mathf.Clamp(15.3f * size - b.max.y - 2.5f, 1.5f, 9f));
            sites.Add((new Vector2(b.center.x, front - 2.4f), w * 0.8f));
            walk.Fill(left - 1.4f, left + w + 0.4f, front - 1.4f, front + 0.4f, 0);
        }

        private void Builders(float time)
        {
            for (int i = 0; i < cranes.Count; i++)
            {
                var c = cranes[i];
                float go = Mathf.Sin(time * 0.21f + i * 2f), a = 24f + 62f * Mathf.SmoothStep(-1f, 1f, go) + 20f * go, drop = c.drop * (0.62f + 0.38f * Mathf.Sin(time * 0.33f + i));
                if (dark > 0.6f) { a = 30f; drop = c.drop * 0.4f; }
                var turned = Quaternion.Euler(0f, a - 60f, 0f);
                crowd.Add(Models.Get("cranearm"), Matrix4x4.TRS(c.at, turned, Vector3.one * c.size), Color.white, Color.white);
                Vector3 hook = c.at + turned * new Vector3((-7.2f - 1.8f * Mathf.Sin(time * 0.17f + i)) * c.size, 0f, 0f), load = hook + Vector3.down * drop;
                crowd.Add(Models.Get("craneload"), Matrix4x4.TRS(load, turned * Quaternion.Euler(0f, 90f, 2f * Mathf.Sin(time * 1.1f)), Vector3.one * c.size), Color.white, Color.white);
                puffs.Line(hook, load + Vector3.up * 0.6f * c.size, 0.07f, new Color(0.13f, 0.14f, 0.16f, 1f), 1f);
            }
            if (dark > 0.6f) return;
            for (int i = 0; i < sites.Count; i++)
                for (int k = 0; k < 4; k++)
                {
                    float a = time * 4.5f + k * 1.7f, x = sites[i].at.x + (k - 1.5f) / 3f * sites[i].wide;
                    bool carries = k == 3;
                    if (carries) x = sites[i].at.x + Mathf.Sin(time * 0.35f) * sites[i].wide * 0.6f;
                    Vector2 at = new Vector2(x, sites[i].at.y - (carries ? 1.4f : 0f)), way = carries ? new Vector2(Mathf.Cos(time * 0.35f), 0f) : new Vector2(0.25f * Mathf.Sin(a), 1f);
                    Figure("builder", at, way, FigureSize, Clothes[4], Skins[k % 4], a, carries ? 0.8f : 0.25f, carries ? 0f : Mathf.Abs(Mathf.Sin(a)) * 0.08f);
                    if (carries) crowd.Add(Models.Get("craneload"), Matrix4x4.TRS(new Vector3(at.x, 3.4f, at.y), Quaternion.identity, Vector3.one * 0.5f), Color.white, Color.white);
                    else if (Mathf.Repeat(a, Mathf.PI) < 0.5f) puffs.Add(new Vector3(at.x, 0.9f, at.y + 0.9f), 0.35f, Lit(C("D9C7A6"), 0.4f), 1f, 1, k);
                }
        }

        // ---------- The market ----------

        private void Stalls()
        {
            stalls.Clear();
            int many = Plan.Levels[(int)Place.Market];
            if (many <= 0) return;
            if (town)
            {
                Vector2[] at = { new Vector2(-10.6f, -9.6f), new Vector2(10.6f, -9.6f), new Vector2(-10.6f, -4.8f), new Vector2(10.6f, -4.8f) };
                for (int i = 0; i < Mathf.Min(4, 1 + many / 2); i++) stalls.Add((at[i], at[i].x < 0f ? -90f : 90f, Bright[i]));
            }
            else for (int i = 0; i < Mathf.Min(2, many); i++) stalls.Add((new Vector2(-9.5f + i * 19f, -16f), i == 0 ? -120f : 120f, Bright[i]));
            for (int i = 0; i < stalls.Count; i++)
            {
                var s = stalls[i];
                Stand("stall/1/" + i, s.at.x, s.at.y, s.turn, 1.25f, town ? 0.16f : 0f, s.cloth);
                walk.Fill(s.at.x - 1.8f, s.at.x + 1.8f, s.at.y - 2f, s.at.y + 2f, 0);
            }
        }

        private void Market(float time)
        {
            if (dark > 0.55f || sky == Sky.Sand && skyNow > 0.6f) return; // everybody is at home
            for (int i = 0; i < stalls.Count; i++)
            {
                var s = stalls[i];
                float a = s.turn * Mathf.Deg2Rad;
                Vector2 front = new Vector2(-Mathf.Sin(a), -Mathf.Cos(a)), side = new Vector2(front.y, -front.x);
                Figure(kind == 0 ? "nomad" : i % 2 == 0 ? "woman/1/" + i : "farmer", s.at - front * 0.9f + side * (Mathf.Sin(time * 0.5f + i) * 0.7f), front, FigureSize, Bright[(i + 2) % 6], Skins[i % 4], time * 3f, 0.15f);
                for (int k = 0; k < 2; k++) // they look, buy and go on
                {
                    float t = Mathf.Repeat(time / 17f + i * 0.31f + k * 0.5f, 1f), far1 = t < 0.2f ? 1f - t / 0.2f : t > 0.8f ? (t - 0.8f) / 0.2f : 0f;
                    Vector2 at = s.at + front * (2.5f + far1 * 3f) + side * (k == 0 ? -0.9f : 0.9f), way = t > 0.8f ? front : -front;
                    if (far1 > 0.98f) continue;
                    Figure(BodyOf(7, (i + k) % 2 == 0, i * 3 + k), at, way, FigureSize, Bright[(i * 2 + k) % 6], Skins[(i + k) % 4], time * 7f, far1 > 0f ? 1f : 0f);
                    if (Walking) close.Add((new Vector3(at.x, 0f, at.y), 20 + i * 2 + k));
                }
            }
        }

        // ---------- Children ----------

        private void Children(float time)
        {
            if (Plan.People < 14 || dark > 0.4f || skyNow > 0.5f && sky != Sky.Clouds && sky != Sky.Snow) return;
            Vector2 middle = town ? KidsTown : KidsVillage;
            float rx = town ? 5.6f : 4.6f, rz = town ? 1.9f : 3.4f;
            Vector2 On(float a) => middle + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * rz) * (1f + 0.12f * Mathf.Sin(a * 3f + time * 0.2f));
            int many = Mathf.Clamp(3 + level / 3, 3, 7);
            for (int i = 0; i < many; i++) // one runs away, the others run after
            {
                float a = time * 0.62f - i * 0.42f - (i == 0 ? 0f : 0.35f) + 0.1f * Mathf.Sin(time * 1.3f + i * 2f);
                Vector2 at = On(a), way = On(a + 0.1f) - at;
                Figure(kind == 2 && level < 12 ? "eskimo" : i % 2 == 0 ? "man/1/" + i % 5 : "woman/1/" + i % 5, at, way, FigureSize * (0.58f + 0.04f * (i % 3)), Bright[i % 6], Skins[i * 3 % 4], time * 12f + i * 2f, 1f, Mathf.Abs(Mathf.Sin(time * 6f + i)) * 0.12f);
                if (Walking) close.Add((new Vector3(at.x, -1f, at.y), 900 + i));
            }
            // two with a ball
            Vector2 p = middle + (town ? new Vector2(-2.6f, 0.2f) : new Vector2(-2f, 0.4f)), q = middle + (town ? new Vector2(2.6f, 0.2f) : new Vector2(2f, -0.4f));
            float f = Mathf.PingPong(time * 0.75f, 1f), up = 4f * f * (1f - f);
            Figure("man/1/3", p, q - p, FigureSize * 0.62f, Bright[4], Skins[1], time * 5f, f < 0.12f ? 0.9f : 0f);
            Figure("woman/1/2", q, p - q, FigureSize * 0.6f, Bright[5], Skins[0], time * 5f, f > 0.88f ? 0.9f : 0f);
            Vector2 b = Vector2.Lerp(p, q, 0.1f + f * 0.8f);
            crowd.Add(Models.Get("toyball"), Matrix4x4.TRS(new Vector3(b.x, FloorAt(b) + 0.35f + up * 1.7f, b.y), Quaternion.Euler(time * 300f, 0f, 0f), Vector3.one * 1.2f), C("E4573D"), Color.white);
        }

        // ---------- The parade ----------

        /// <summary>The big parade comes again and again, and never at night.</summary>
        private bool BigParade => Mathf.Repeat(now, 150f) < 75f && dark < 0.4f;

        private void Parades(float time)
        {
            if (march == null || Plan.Levels[(int)Place.Barracks] <= 0) return;
            float half = 0f;
            for (int i = 0; i < 3; i++) // flags in front
            {
                float s = time * 2f + 3.2f;
                Vector2 at = Around(march, s), way = Around(march, s + 0.6f) - Around(march, s - 0.6f);
                at += new Vector2(way.y, -way.x).normalized * ((i - 1) * 1.7f);
                Figure("soldier", at, way, FigureSize, Clothes[6], Skins[i], time * 7f, 1f, 0.03f);
                var turned = Facing(way);
                Vector3 foot = new Vector3(at.x, 0.7f, at.y) + turned * new Vector3(0.45f, 0f, -0.35f);
                crowd.Add(Models.Get("banner"), Matrix4x4.TRS(foot, turned, Vector3.one), Color.white, Color.white);
                if (flagMat != null && flagShown != null) Graphics.RenderMesh(new RenderParams(flagMat) { camera = Stage.Cam, layer = Layer, worldBounds = new Bounds(foot, Vector3.one * 12f) }, flagR.GetComponent<MeshFilter>().sharedMesh, 0, Matrix4x4.TRS(foot + Vector3.up * 3.35f, turned * Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.3f));
                half = s;
            }
            if (Plan.Tank)
                for (int i = 0; i < 2; i++)
                {
                    float s = half - 25f - i * 9f;
                    Vector2 at = Around(march, s), way = Around(march, s + 1.5f) - Around(march, s - 1.5f);
                    crowd.Add(Models.Get("tank/" + Plan.Gun + "/" + Plan.Armour), Matrix4x4.TRS(new Vector3(at.x, 0.06f, at.y), Facing(way), Vector3.one * 1.15f), VillageView.TankColors[Plan.TankColour], Color.white);
                    puffs.Add(new Vector3(at.x, 0.6f, at.y) - new Vector3(way.x, 0f, way.y).normalized * 3.4f, 1.1f, Lit(C("CDB894"), 0.25f), 1f, 1, i);
                }
            if (!BigParade) return;
            for (int i = 0; i < 16; i++) // people come to see it
            {
                var at = new Vector2(Parade.x - 17f + i * 2.2f + Rnd(i, 4), Parade.y - 10.3f - (i % 2) * 1.1f);
                if (walk.At(at.x, at.y) == 0) continue;
                Figure(BodyOf(7, i % 2 == 1, i), at, new Vector2(Mathf.Sin(time * 0.3f + i) * 0.4f, 1f), FigureSize * (i % 5 == 4 ? 0.62f : 1f), Bright[i % 6], Skins[i % 4], time * 6f, 0f, Mathf.Max(0f, Mathf.Sin(time * 5f + i * 1.9f)) * 0.22f);
                if (Walking) close.Add((new Vector3(at.x, 0f, at.y), 40 + i));
            }
            if (!Plan.Plane || Plan.Levels[(int)Place.Airfield] <= 0) return;
            float fly = Mathf.Repeat(now, 150f) % 37f; // jets with coloured smoke
            if (fly > 9f) return;
            float x = Parade.x - 330f + fly * 75f;
            Color[] smoke = { C("E4473D"), C("F6F6F6"), C("3F8F5A") };
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(x - Mathf.Abs(i - 1) * 9f, 34f, Parade.y + 26f + (i - 1) * 9f);
                crowd.Add(Models.Get("jet"), Matrix4x4.TRS(at, Facing(new Vector2(1f, 0f)), Vector3.one * 1.3f), C("AEBBC6"), Color.white);
                for (int k = 1; k < 30; k++) puffs.Add(at + new Vector3(-5f - k * 3.6f, -k * 0.05f, 0f), 1.1f + k * 0.13f, Lit(smoke[i], 0.75f * (1f - k / 30f)), 1f, 1, k + i);
            }
        }
    }
}
