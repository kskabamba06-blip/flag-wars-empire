using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>The pictures of the village, painted by code so no picture files are needed. x goes from -1 to 1, y from 0 (the ground) to 2.</summary>
    public static class VillageArt
    {
        private const int Samples = 2;
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        /// <summary>Shapes on top of each other. The last one that is hit gives the colour.</summary>
        private class Canvas
        {
            public readonly List<(Func<Vector2, bool> inside, Color color, float shade)> Shapes = new List<(Func<Vector2, bool>, Color, float)>();
            /// <summary>Everything that is painted from now on gets this size, and moves this far to the side.</summary>
            public float Scale = 1f, Shift;
            public void Add(Func<Vector2, bool> inside, Color color, float shade = 0.1f)
            {
                float scale = Scale, shift = Shift;
                Shapes.Add((scale == 1f && shift == 0f ? inside : p => inside(new Vector2((p.x - shift) / scale, p.y / scale)), color, shade));
            }
            public void Box(float x, float y, float w, float h, Color c, float shade = 0.1f) => Add(p => Mathf.Abs(p.x - x) < w / 2f && p.y > y && p.y < y + h, c, shade);
            public void Oval(float x, float y, float rx, float ry, Color c, float shade = 0.15f) => Add(p => (p.x - x) * (p.x - x) / (rx * rx) + (p.y - y) * (p.y - y) / (ry * ry) < 1f, c, shade);
            public void Dome(float x, float y, float rx, float ry, Color c) => Add(p => p.y > y && (p.x - x) * (p.x - x) / (rx * rx) + (p.y - y) * (p.y - y) / (ry * ry) < 1f, c, 0.2f);
            public void Line(float ax, float ay, float bx, float by, float wide, Color c)
            {
                Vector2 a = new Vector2(ax, ay), d = new Vector2(bx, by) - a;
                Add(p => (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude < wide / 2f, c);
            }
            public void Tri(float ax, float ay, float bx, float by, float cx, float cy, Color c, float shade = 0.1f) => Add(p =>
            {
                float d1 = (p.x - bx) * (ay - by) - (ax - bx) * (p.y - by), d2 = (p.x - cx) * (by - cy) - (bx - cx) * (p.y - cy), d3 = (p.x - ax) * (cy - ay) - (cx - ax) * (p.y - ay);
                return !((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f));
            }, c, shade);
            public void Windows(float x, float y, int across, int up, float stepX, float stepY, float w, float h, Color c)
            {
                for (int i = 0; i < across; i++)
                    for (int k = 0; k < up; k++) Box(x + (i - (across - 1) / 2f) * stepX, y + k * stepY, w, h, c, 0f);
            }
            /// <summary>Rows of windows in one go.</summary>
            public void Panes(float x, float y, float w, float h, int across, int up, Color c, float part = 0.62f) => Add(p =>
            {
                float a = (p.x - x + w / 2f) / w * across, b = (p.y - y) / h * up;
                return a > 0f && a < across && b > 0f && b < up && Mathf.Abs(a - Mathf.Floor(a) - 0.5f) < part / 2f && Mathf.Abs(b - Mathf.Floor(b) - 0.5f) < part / 2f;
            }, c, 0.05f);
            /// <summary>A shape with four corners.</summary>
            public void Four(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color c, float shade = 0.12f) { Tri(ax, ay, bx, by, cx, cy, c, shade); Tri(ax, ay, cx, cy, dx, dy, c, shade); }
            public void Shadow(float wide) => Add(p => p.x * p.x / (wide * wide) + (p.y - 0.06f) * (p.y - 0.06f) / 0.0036f < 1f, new Color(0f, 0f, 0f, 0.25f), 0f);
        }

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        private static readonly Color Glass = C("8FD0F0"), Wood = C("8A5A33"), DarkWood = C("5F3D22"), Door = C("4A2F1B"), Mud = C("C99A63"), Brick = C("B5573D"), Roof = C("8E3B2C"), Stone = C("A9A9AE"), Wall = C("EDE3CF"), Steel = C("6E7B8A"), Leaf = C("4E9A3E");

        private static readonly Dictionary<string, Action<Canvas>> pictures = new Dictionary<string, Action<Canvas>>
        {
            ["tent"] = c => { c.Shadow(0.85f); c.Tri(-0.8f, 0.05f, 0.8f, 0.05f, 0f, 1.15f, C("E3C48D"), 0.25f); c.Tri(-0.28f, 0.05f, 0.28f, 0.05f, 0f, 0.95f, Door); c.Line(0f, 1.1f, 0f, 1.3f, 0.05f, DarkWood); },
            ["igloo"] = c =>
            {
                c.Shadow(0.85f); c.Dome(0f, 0.05f, 0.78f, 0.85f, C("E9F4FC")); c.Dome(0.28f, 0.05f, 0.36f, 0.48f, C("CFE3F2")); c.Dome(0.3f, 0.05f, 0.22f, 0.33f, C("2E4357"));
                foreach (float y in new[] { 0.3f, 0.55f }) c.Box(-0.15f, y, 0.9f, 0.025f, C("BFD6E8"), 0f);
            },
            ["mud"] = c => { c.Shadow(0.85f); c.Box(0f, 0.05f, 1.35f, 0.8f, Mud, 0.2f); c.Box(0f, 0.82f, 1.45f, 0.1f, C("B07F4A")); c.Box(-0.05f, 0.05f, 0.28f, 0.48f, Door); c.Box(-0.45f, 0.42f, 0.2f, 0.2f, C("6B4A2A")); c.Box(0.42f, 0.42f, 0.2f, 0.2f, C("6B4A2A")); for (int i = -2; i < 3; i++) c.Line(i * 0.27f, 0.76f, i * 0.27f, 0.83f, 0.06f, DarkWood); },
            ["cabin"] = c =>
            {
                c.Shadow(0.85f); c.Box(0f, 0.05f, 1.25f, 0.68f, Wood, 0.15f);
                for (int i = 1; i < 5; i++) c.Box(0f, 0.05f + i * 0.135f, 1.25f, 0.02f, DarkWood, 0f);
                c.Tri(-0.82f, 0.7f, 0.82f, 0.7f, 0f, 1.35f, C("6E7F3E"), 0.2f); c.Box(-0.15f, 0.05f, 0.28f, 0.46f, Door); c.Box(0.35f, 0.32f, 0.24f, 0.2f, C("FFE9A8"), 0f);
            },
            ["brick"] = c => { c.Shadow(0.9f); c.Box(0.45f, 1.05f, 0.16f, 0.45f, C("8B4A36")); c.Box(0f, 0.05f, 1.3f, 0.85f, Brick, 0.15f); c.Tri(-0.85f, 0.88f, 0.85f, 0.88f, 0f, 1.5f, Roof, 0.2f); c.Box(0f, 0.05f, 0.28f, 0.5f, Door); c.Windows(0f, 0.42f, 2, 1, 0.84f, 0f, 0.26f, 0.26f, Glass); },
            ["flats"] = c => { c.Shadow(0.85f); c.Box(0f, 0.05f, 1.15f, 1.45f, Wall, 0.15f); c.Box(0f, 1.48f, 1.25f, 0.09f, C("B8A98C")); c.Box(0f, 0.05f, 0.26f, 0.32f, Door); c.Windows(0f, 0.48f, 3, 3, 0.34f, 0.34f, 0.2f, 0.2f, Glass); },
            ["tower"] = c => { c.Shadow(0.6f); c.Box(0f, 0.05f, 0.82f, 1.82f, C("7FA3C7"), 0.3f); c.Windows(0f, 0.32f, 4, 9, 0.18f, 0.165f, 0.13f, 0.1f, C("D9F0FF")); c.Box(0f, 0.05f, 0.3f, 0.2f, C("33475C")); c.Line(0f, 1.85f, 0f, 1.98f, 0.04f, Steel); },
            ["farm"] = c =>
            {
                c.Add(p => p.y > 0.02f && p.y < 0.85f && Mathf.Abs(p.x) < 0.98f - p.y * 0.28f, C("7A5230"), 0f);
                for (int i = 0; i < 5; i++) { int k = i; c.Add(p => { float y = 0.1f + k * 0.16f; return Mathf.Abs(p.x) < 0.92f - y * 0.28f && p.y > y && p.y < y + 0.06f + 0.07f * Mathf.Abs(Mathf.Sin(p.x * 26f)); }, Color.Lerp(C("8CC152"), C("E2B93B"), k % 2 * 0.6f), 0.1f); }
            },
            ["greenhouse"] = c => { c.Shadow(0.95f); c.Dome(0f, 0.04f, 0.92f, 0.72f, new Color(0.72f, 0.92f, 0.95f, 0.9f)); for (int i = -2; i < 3; i++) c.Oval(i * 0.3f, 0.2f, 0.12f, 0.14f, Leaf); for (int i = -1; i < 2; i++) c.Line(i * 0.45f, 0.05f, i * 0.4f, 0.64f - Mathf.Abs(i) * 0.1f, 0.03f, Color.white); },
            ["well"] = c => { c.Shadow(0.6f); c.Box(0f, 0.05f, 0.85f, 0.42f, Stone, 0.2f); c.Oval(0f, 0.47f, 0.43f, 0.1f, C("2C6FA8")); c.Line(-0.4f, 0.4f, -0.4f, 1.1f, 0.08f, DarkWood); c.Line(0.4f, 0.4f, 0.4f, 1.1f, 0.08f, DarkWood); c.Tri(-0.62f, 1.05f, 0.62f, 1.05f, 0f, 1.45f, Roof); c.Line(0f, 1.05f, 0f, 0.72f, 0.03f, C("DDD0B0")); c.Box(0f, 0.58f, 0.18f, 0.16f, Wood); },
            ["workshop"] = c => { c.Shadow(0.95f); c.Box(0.55f, 0.6f, 0.24f, 0.95f, C("8B4A36")); c.Box(0f, 0.05f, 1.6f, 0.75f, C("B98A5A"), 0.15f); for (int i = 0; i < 3; i++) c.Tri(-0.8f + i * 0.533f, 0.78f, -0.27f + i * 0.533f, 0.78f, -0.8f + i * 0.533f, 1.15f, C("7B5636")); c.Box(-0.35f, 0.05f, 0.42f, 0.5f, Door); c.Windows(0.35f, 0.3f, 2, 1, 0.36f, 0f, 0.24f, 0.24f, Glass); },
            ["lab"] = c => { c.Shadow(0.85f); c.Box(0f, 0.05f, 1.4f, 0.72f, C("DDE6F0"), 0.1f); c.Dome(-0.2f, 0.75f, 0.45f, 0.45f, C("8AA4C8")); c.Line(-0.1f, 0.95f, 0.3f, 1.35f, 0.12f, C("43566E")); c.Box(0.1f, 0.05f, 0.26f, 0.42f, C("43566E")); c.Windows(-0.05f, 0.34f, 2, 1, 0.9f, 0f, 0.28f, 0.2f, Glass); },
            ["clinic"] = c => { c.Shadow(0.85f); c.Box(0f, 0.05f, 1.4f, 0.85f, Color.white, 0.12f); c.Box(0f, 0.88f, 1.5f, 0.1f, C("D9534F")); c.Box(0f, 0.05f, 0.3f, 0.36f, C("6B8FAF")); c.Box(0f, 0.5f, 0.11f, 0.32f, C("D9534F"), 0f); c.Box(0f, 0.605f, 0.32f, 0.11f, C("D9534F"), 0f); c.Windows(0f, 0.4f, 2, 1, 0.96f, 0f, 0.26f, 0.24f, Glass); },
            ["market"] = c =>
            {
                c.Shadow(0.9f); c.Box(0f, 0.05f, 1.45f, 0.4f, Wood, 0.15f); c.Line(-0.68f, 0.4f, -0.68f, 1f, 0.07f, DarkWood); c.Line(0.68f, 0.4f, 0.68f, 1f, 0.07f, DarkWood);
                for (int i = 0; i < 8; i++) { int k = i; c.Add(p => p.x > -0.84f + k * 0.21f && p.x < -0.63f + k * 0.21f && p.y > 0.9f - 0.06f * Mathf.Sin((p.x + 0.84f - k * 0.21f) / 0.21f * Mathf.PI) && p.y < 1.28f, k % 2 == 0 ? C("D64541") : Color.white, 0.1f); }
                for (int i = 0; i < 6; i++) c.Oval(-0.55f + i * 0.22f, 0.5f, 0.1f, 0.1f, i % 3 == 0 ? C("F39C12") : i % 3 == 1 ? C("C0392B") : Leaf);
            },
            ["barracks"] = c => { c.Shadow(0.9f); c.Box(0f, 0.05f, 1.5f, 0.72f, C("7D8471"), 0.15f); for (int i = 0; i < 4; i++) c.Box(-0.6f + i * 0.4f, 0.76f, 0.22f, 0.16f, C("6B715F")); c.Box(0f, 0.05f, 0.34f, 0.46f, C("3A3F35")); c.Windows(0f, 0.36f, 2, 1, 0.95f, 0f, 0.26f, 0.12f, C("2E332A")); c.Line(0.6f, 0.9f, 0.6f, 1.6f, 0.05f, Steel); },
            // The army buildings
            ["watchtower"] = c => { c.Shadow(0.5f); c.Box(0f, 0.05f, 0.62f, 1.45f, C("B9B2A3"), 0.25f); c.Box(0f, 1.45f, 0.8f, 0.14f, C("A8A090")); for (int i = -1; i < 2; i++) c.Box(i * 0.3f, 1.58f, 0.17f, 0.16f, C("A8A090")); c.Box(0f, 0.85f, 0.16f, 0.26f, C("2F2A24"), 0f); c.Box(0f, 0.05f, 0.24f, 0.36f, Door); },
            ["wall"] = c => { c.Add(p => Mathf.Abs(p.x) < 1f && p.y > 0.05f && p.y < 0.5f, C("B9B2A3"), 0.15f); for (int i = 0; i < 6; i++) c.Box(-0.84f + i * 0.336f, 0.48f, 0.17f, 0.14f, C("A8A090")); c.Box(0f, 0.05f, 2f, 0.04f, C("8F8878"), 0f); },
            ["armoury"] = c => { c.Shadow(0.85f); c.Box(0f, 0.05f, 1.35f, 0.8f, C("9A958A"), 0.18f); c.Box(0f, 0.83f, 1.45f, 0.12f, C("5B5850")); c.Box(0f, 0.05f, 0.34f, 0.48f, C("3A3732")); c.Line(-0.42f, 0.38f, -0.16f, 0.7f, 0.06f, C("E8E8EC")); c.Line(-0.16f, 0.38f, -0.42f, 0.7f, 0.06f, C("E8E8EC")); c.Oval(0.42f, 0.55f, 0.15f, 0.17f, C("C0392B")); },
            ["range"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.8f, 0.22f, C("C8B48A"), 0.1f); for (int i = -1; i < 2; i++) { float x = i * 0.62f; c.Line(x, 0.25f, x, 0.62f, 0.05f, DarkWood); c.Oval(x, 0.82f, 0.24f, 0.24f, Color.white, 0.05f); c.Oval(x, 0.82f, 0.17f, 0.17f, C("D64541"), 0.05f); c.Oval(x, 0.82f, 0.1f, 0.1f, Color.white, 0f); c.Oval(x, 0.82f, 0.045f, 0.045f, C("D64541"), 0f); } },
            ["factory"] = c => { c.Shadow(0.95f); c.Box(0.62f, 0.6f, 0.18f, 1.2f, C("6E6A64")); c.Box(0f, 0.05f, 1.75f, 0.75f, C("8C96A0"), 0.15f); for (int i = 0; i < 4; i++) c.Tri(-0.87f + i * 0.435f, 0.78f, -0.435f + i * 0.435f, 0.78f, -0.87f + i * 0.435f, 1.1f, C("5E6B78")); c.Box(-0.25f, 0.05f, 0.7f, 0.5f, C("3B434B")); c.Windows(0.5f, 0.42f, 2, 1, 0.26f, 0f, 0.18f, 0.18f, Glass); },
            ["airfield"] = c => { c.Add(p => p.y > 0.04f && p.y < 0.34f && Mathf.Abs(p.x + (p.y - 0.2f) * 0.6f) < 0.98f, C("4F5459"), 0.05f); for (int i = 0; i < 5; i++) c.Box(-0.7f + i * 0.35f, 0.18f, 0.18f, 0.04f, Color.white, 0f); c.Dome(0.55f, 0.32f, 0.38f, 0.42f, C("9DA8B2")); c.Box(0.55f, 0.32f, 0.3f, 0.22f, C("3B434B")); c.Box(-0.62f, 0.32f, 0.16f, 0.8f, C("D9D4C7"), 0.15f); c.Box(-0.62f, 1.1f, 0.32f, 0.2f, C("7FB8D8"), 0f); c.Box(-0.62f, 1.28f, 0.38f, 0.06f, C("5B5850")); },
            ["port"] = c => { c.Add(p => p.y > 0.03f && p.y < 0.42f && Mathf.Abs(p.x) < 0.99f - (0.42f - p.y) * 0.1f, C("3E86C4"), 0.1f); c.Box(-0.55f, 0.36f, 0.75f, 0.12f, Wood, 0.1f); for (int i = 0; i < 3; i++) c.Line(-0.85f + i * 0.3f, 0.2f, -0.85f + i * 0.3f, 0.4f, 0.05f, DarkWood); c.Tri(0.05f, 0.42f, 0.95f, 0.42f, 0.15f, 0.22f, C("5E6B78")); c.Box(0.5f, 0.42f, 0.9f, 0.12f, C("5E6B78")); c.Box(0.45f, 0.54f, 0.36f, 0.3f, C("C9CED4"), 0.15f); c.Box(0.48f, 0.84f, 0.1f, 0.22f, C("6E7B8A")); c.Windows(0.45f, 0.64f, 3, 1, 0.1f, 0f, 0.06f, 0.07f, C("2E4357")); },
            ["missiles"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.75f, 0.2f, C("A5A39C"), 0.1f); c.Dome(0.55f, 0.24f, 0.34f, 0.3f, C("8A8A80")); foreach (float x in new[] { -0.5f, -0.12f }) { c.Box(x, 0.24f, 0.2f, 1.05f, C("EEF0F2"), 0.2f); c.Tri(x - 0.1f, 1.28f, x + 0.1f, 1.28f, x, 1.62f, C("C0392B")); c.Tri(x - 0.2f, 0.24f, x - 0.1f, 0.24f, x - 0.1f, 0.5f, C("6E7B8A")); c.Tri(x + 0.2f, 0.24f, x + 0.1f, 0.24f, x + 0.1f, 0.5f, C("6E7B8A")); } },
            // The town and the city
            ["palace"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.75f, 0.12f, C("D8D2C4")); c.Box(0f, 0.17f, 1.6f, 0.75f, C("F4F0E6"), 0.12f); for (int i = 0; i < 6; i++) c.Box(-0.62f + i * 0.248f, 0.17f, 0.09f, 0.72f, C("E2DCCD"), 0.2f); c.Tri(-0.85f, 0.92f, 0.85f, 0.92f, 0f, 1.2f, C("E9E3D5"), 0.15f); c.Dome(0f, 1.12f, 0.32f, 0.36f, C("7FA3C7")); c.Line(0f, 1.46f, 0f, 1.66f, 0.03f, Steel); c.Box(0f, 0.17f, 0.22f, 0.4f, Door); },
            ["stadium"] = c => { c.Oval(0f, 0.42f, 0.98f, 0.38f, C("B9BEC4"), 0.15f); c.Oval(0f, 0.5f, 0.86f, 0.28f, C("8E959C"), 0.1f); c.Oval(0f, 0.5f, 0.64f, 0.18f, C("5DAA49"), 0.05f); c.Box(0f, 0.36f, 0.012f, 0.28f, Color.white, 0f); foreach (float x in new[] { -0.92f, 0.92f }) { c.Line(x, 0.4f, x, 1.2f, 0.04f, Steel); c.Box(x, 1.18f, 0.2f, 0.1f, C("FFF6C8"), 0f); } },
            ["car"] = c => { c.Oval(-0.45f, 0.14f, 0.14f, 0.14f, C("2B2B2B")); c.Oval(0.45f, 0.14f, 0.14f, 0.14f, C("2B2B2B")); c.Box(0f, 0.16f, 1.4f, 0.3f, Color.white, 0.2f); c.Box(-0.05f, 0.45f, 0.8f, 0.26f, Color.white, 0.2f); c.Box(-0.05f, 0.5f, 0.66f, 0.16f, Glass, 0f); },
            ["palm"] = c => { c.Shadow(0.35f); c.Line(0f, 0.05f, 0.1f, 1.2f, 0.11f, C("8B6B42")); for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 6f; c.Line(0.1f, 1.2f, 0.1f + 0.62f * Mathf.Cos(a), 1.25f + 0.4f * Mathf.Sin(a) - 0.15f * Mathf.Abs(Mathf.Cos(a)), 0.13f, i % 2 == 0 ? Leaf : C("3C7D30")); } },
            ["tree"] = c => { c.Shadow(0.45f); c.Box(0f, 0.04f, 0.15f, 0.5f, DarkWood); c.Oval(0f, 0.95f, 0.5f, 0.55f, C("4E8F3A"), 0.25f); c.Oval(-0.16f, 1.12f, 0.26f, 0.26f, C("6BAF4D"), 0.1f); },
            ["pine"] = c => { c.Shadow(0.4f); c.Box(0f, 0.04f, 0.13f, 0.3f, DarkWood); for (int i = 0; i < 3; i++) c.Tri(-0.45f + i * 0.09f, 0.28f + i * 0.36f, 0.45f - i * 0.09f, 0.28f + i * 0.36f, 0f, 0.85f + i * 0.36f, i % 2 == 0 ? C("3D7442") : C("4C8A50"), 0.15f); c.Tri(-0.15f, 1.35f, 0.15f, 1.35f, 0f, 1.6f, Color.white); },
            ["rock"] = c => { c.Shadow(0.5f); c.Tri(-0.5f, 0.05f, 0.35f, 0.05f, -0.1f, 0.6f, C("A39078"), 0.2f); c.Tri(-0.1f, 0.05f, 0.55f, 0.05f, 0.25f, 0.42f, C("8D7C67"), 0.2f); },
            ["ice"] = c => { c.Shadow(0.5f); c.Tri(-0.5f, 0.05f, 0.35f, 0.05f, -0.1f, 0.75f, C("CFE6F5"), 0.2f); c.Tri(-0.1f, 0.05f, 0.55f, 0.05f, 0.25f, 0.5f, C("B4D4EA"), 0.2f); },
            ["work"] = c => { c.Shadow(0.8f); c.Box(0f, 0.05f, 1.3f, 0.35f, C("CDB58A"), 0.1f); foreach (float x in new[] { -0.62f, 0f, 0.62f }) c.Line(x, 0.05f, x, 1.2f, 0.06f, Wood); foreach (float y in new[] { 0.5f, 0.85f, 1.18f }) c.Line(-0.66f, y, 0.66f, y, 0.05f, Wood); c.Line(-0.62f, 0.5f, 0f, 1.18f, 0.04f, DarkWood); c.Line(0.62f, 0.5f, 0f, 1.18f, 0.04f, DarkWood); },
            ["body"] = c => { c.Line(-0.16f, 0.06f, -0.12f, 0.6f, 0.2f, new Color(0.35f, 0.35f, 0.38f)); c.Line(0.16f, 0.06f, 0.12f, 0.6f, 0.2f, new Color(0.35f, 0.35f, 0.38f)); c.Oval(0f, 0.95f, 0.36f, 0.52f, Color.white, 0.25f); },
            ["head"] = c => { c.Oval(0f, 1.58f, 0.27f, 0.3f, Color.white, 0.15f); },
            ["hair"] = c => { c.Add(p => p.y > 1.62f && p.x * p.x / 0.0841f + (p.y - 1.6f) * (p.y - 1.6f) / 0.1024f < 1f, Color.white, 0.1f); },
            ["scarf"] = c => { c.Add(p => p.x * p.x / 0.12f + (p.y - 1.56f) * (p.y - 1.56f) / 0.16f < 1f && !(p.x * p.x / 0.036f + (p.y - 1.56f) * (p.y - 1.56f) / 0.055f < 1f), Color.white, 0.1f); },
            ["fire"] = c => { c.Line(-0.4f, 0.06f, 0.4f, 0.16f, 0.12f, DarkWood); c.Line(0.4f, 0.06f, -0.4f, 0.16f, 0.12f, DarkWood); c.Tri(-0.3f, 0.15f, 0.3f, 0.15f, 0.05f, 1f, C("F39C12"), 0f); c.Tri(-0.16f, 0.15f, 0.2f, 0.15f, 0f, 0.65f, C("FFE066"), 0f); },
            ["cloud"] = c => { var w = new Color(1f, 1f, 1f, 0.85f); c.Oval(-0.4f, 0.9f, 0.42f, 0.24f, w, 0.05f); c.Oval(0f, 1.05f, 0.45f, 0.32f, w, 0.05f); c.Oval(0.45f, 0.9f, 0.4f, 0.22f, w, 0.05f); },
            ["bus"] = c => { c.Oval(-0.55f, 0.14f, 0.14f, 0.14f, C("2B2B2B")); c.Oval(0.55f, 0.14f, 0.14f, 0.14f, C("2B2B2B")); c.Box(0f, 0.16f, 1.8f, 0.72f, Color.white, 0.15f); c.Panes(0f, 0.48f, 1.7f, 0.28f, 6, 1, C("BFE6F7"), 0.82f); c.Oval(-0.55f, 0.14f, 0.07f, 0.07f, C("9A9A9A")); c.Oval(0.55f, 0.14f, 0.07f, 0.07f, C("9A9A9A")); c.Box(0f, 0.36f, 1.8f, 0.05f, C("CFCFCF"), 0f); },
            ["truck"] = c => { c.Box(-0.25f, 0.2f, 1.2f, 0.72f, C("E9E9E4"), 0.12f); c.Box(-0.25f, 0.2f, 1.2f, 0.08f, C("7A7A78")); c.Box(0.62f, 0.18f, 0.46f, 0.52f, Color.white, 0.15f); c.Box(0.7f, 0.42f, 0.26f, 0.2f, C("BFE6F7"), 0f); foreach (float x in new[] { -0.6f, -0.3f, 0.6f }) { c.Oval(x, 0.14f, 0.14f, 0.14f, C("2B2B2B")); c.Oval(x, 0.14f, 0.07f, 0.07f, C("9A9A9A")); } },
            // The second and the third look of the buildings
            ["sky"] = c => { c.Shadow(0.62f); c.Box(-0.02f, 0.05f, 0.86f, 0.95f, C("3E6E9E"), 0.3f); c.Box(-0.02f, 1f, 0.66f, 0.6f, C("4A7FB3"), 0.3f); c.Box(-0.02f, 1.6f, 0.4f, 0.22f, C("5A92C8"), 0.3f); c.Panes(-0.02f, 0.27f, 0.8f, 0.7f, 6, 6, C("CDEEFF"), 0.7f); c.Panes(-0.02f, 1.02f, 0.6f, 0.56f, 5, 5, C("CDEEFF"), 0.7f); c.Panes(-0.02f, 1.62f, 0.36f, 0.18f, 3, 2, C("FFF1B8"), 0.7f); c.Box(-0.02f, 0.05f, 0.36f, 0.17f, C("F0D58A")); c.Line(-0.02f, 1.82f, -0.02f, 1.98f, 0.04f, C("E8E8EC")); },
            ["farm2"] = c => { Rows(c, 0.62f, 3); c.Box(-0.35f, 0.5f, 0.8f, 0.45f, C("B23A2E"), 0.15f); c.Four(-0.8f, 0.93f, 0.1f, 0.93f, -0.05f, 1.2f, -0.65f, 1.2f, C("6E2A22")); c.Box(-0.35f, 0.5f, 0.3f, 0.32f, C("F3ECE0")); c.Line(-0.49f, 0.51f, -0.21f, 0.81f, 0.03f, C("B23A2E")); c.Line(-0.21f, 0.51f, -0.49f, 0.81f, 0.03f, C("B23A2E")); c.Box(0.32f, 0.5f, 0.28f, 0.72f, C("C9CED4"), 0.3f); c.Dome(0.32f, 1.2f, 0.14f, 0.14f, C("9DA8B2")); c.Box(0.62f, 0.5f, 0.24f, 0.55f, C("C9CED4"), 0.3f); c.Dome(0.62f, 1.03f, 0.12f, 0.12f, C("9DA8B2")); },
            ["farm3"] = c =>
            {
                Rows(c, 0.45f, 2); c.Box(0f, 0.4f, 1.75f, 0.42f, C("BFE8EE"), 0.1f);
                for (int i = 0; i < 4; i++) { float x = -0.655f + i * 0.4375f; c.Tri(x - 0.21f, 0.82f, x + 0.21f, 0.82f, x, 1.05f, C("D8F4F7")); c.Oval(x, 0.52f, 0.17f, 0.11f, Leaf); c.Oval(x + 0.05f, 0.56f, 0.04f, 0.04f, C("E2503B")); c.Line(x - 0.21f, 0.4f, x - 0.21f, 0.84f, 0.025f, Color.white); }
                c.Box(-0.5f, 1f, 0.3f, 0.7f, C("DDE3EA"), 0.3f); c.Dome(-0.5f, 1.68f, 0.15f, 0.14f, C("9DA8B2")); c.Box(-0.12f, 1f, 0.3f, 0.55f, C("DDE3EA"), 0.3f); c.Dome(-0.12f, 1.53f, 0.15f, 0.14f, C("9DA8B2"));
                c.Line(0.55f, 0.98f, 0.55f, 1.55f, 0.05f, Color.white);
                for (int i = 0; i < 3; i++) { float a = 0.5f + i * 2.094f; c.Line(0.55f, 1.55f, 0.55f + 0.34f * Mathf.Cos(a), 1.55f + 0.34f * Mathf.Sin(a), 0.05f, Color.white); }
            },
            ["well2"] = c => { c.Shadow(0.6f); foreach (float x in new[] { -0.36f, 0.36f }) c.Line(x, 0.05f, x * 0.75f, 0.95f, 0.07f, Steel); c.Line(-0.34f, 0.2f, 0.3f, 0.85f, 0.04f, Steel); c.Line(0.34f, 0.2f, -0.3f, 0.85f, 0.04f, Steel); c.Box(0f, 0.9f, 0.95f, 0.6f, C("5B9BC9"), 0.3f); c.Box(0f, 1.18f, 0.95f, 0.07f, Color.white); c.Tri(-0.55f, 1.5f, 0.55f, 1.5f, 0f, 1.78f, C("41708F")); },
            ["well3"] = c => { c.Shadow(0.95f); c.Box(-0.42f, 0.05f, 0.8f, 0.75f, C("5B9BC9"), 0.3f); c.Dome(-0.42f, 0.78f, 0.4f, 0.24f, C("8CC3E6")); c.Box(0.45f, 0.05f, 0.8f, 0.55f, C("E9F1F7"), 0.15f); c.Panes(0.45f, 0.28f, 0.7f, 0.2f, 3, 1, Glass); c.Box(0.45f, 0.6f, 0.86f, 0.07f, C("41708F")); c.Line(0.25f, 0.65f, 0.25f, 1.2f, 0.1f, Steel); c.Line(0.6f, 0.65f, 0.6f, 1f, 0.1f, Steel); c.Line(-0.02f, 0.3f, 0.06f, 0.3f, 0.12f, Steel); c.Oval(-0.42f, 0.4f, 0.13f, 0.13f, Color.white); c.Tri(-0.5f, 0.46f, -0.34f, 0.46f, -0.42f, 0.68f, Color.white, 0f); },
            ["workshop2"] = c => { c.Shadow(0.95f); c.Box(0.6f, 0.6f, 0.2f, 1.05f, C("8B4A36")); c.Box(0f, 0.05f, 1.75f, 0.92f, C("A5674A"), 0.15f); c.Box(0f, 0.95f, 1.85f, 0.09f, C("6E4634")); c.Box(-0.42f, 0.05f, 0.6f, 0.5f, C("5A6673")); for (int i = 1; i < 4; i++) c.Box(-0.42f, 0.05f + i * 0.12f, 0.6f, 0.02f, C("47525D"), 0f); c.Panes(0.38f, 0.15f, 0.8f, 0.36f, 3, 1, Glass, 0.75f); c.Panes(0f, 0.62f, 1.6f, 0.26f, 6, 1, Glass, 0.7f); },
            ["workshop3"] = c =>
            {
                c.Shadow(0.98f); foreach (float x in new[] { -0.7f, -0.42f }) { float top = x < -0.5f ? 1.75f : 1.55f; c.Box(x, 0.6f, 0.17f, top - 0.6f, C("D5D9DD")); c.Box(x, top - 0.25f, 0.17f, 0.1f, C("D64541")); }
                c.Box(0f, 0.05f, 1.85f, 0.85f, C("DFE5EA"), 0.15f); c.Box(0f, 0.86f, 1.92f, 0.1f, C("E08A2E")); c.Box(0.42f, 0.05f, 0.75f, 0.52f, C("3B434B")); for (int i = 1; i < 4; i++) c.Box(0.42f, 0.05f + i * 0.13f, 0.75f, 0.02f, C("56616B"), 0f);
                c.Panes(-0.42f, 0.2f, 0.8f, 0.5f, 4, 2, Glass, 0.75f); c.Line(0.75f, 0.95f, 0.75f, 1.5f, 0.06f, C("E0B52E")); c.Line(0.85f, 1.45f, 0.1f, 1.45f, 0.06f, C("E0B52E")); c.Line(0.2f, 1.45f, 0.2f, 1.15f, 0.025f, C("3B434B"));
            },
            ["lab2"] = c => { c.Shadow(0.92f); c.Box(0f, 0.05f, 1.6f, 1f, C("E6EDF5"), 0.12f); c.Box(0f, 1.03f, 1.68f, 0.08f, C("5C7FA8")); c.Panes(0f, 0.62f, 1.5f, 0.3f, 5, 1, Glass, 0.75f); c.Panes(-0.45f, 0.18f, 0.55f, 0.3f, 2, 1, Glass, 0.7f); c.Panes(0.45f, 0.18f, 0.55f, 0.3f, 2, 1, Glass, 0.7f); c.Box(0f, 0.05f, 0.26f, 0.42f, C("43566E")); c.Dome(-0.4f, 1.1f, 0.34f, 0.36f, C("8AA4C8")); c.Line(-0.36f, 1.25f, -0.02f, 1.55f, 0.1f, C("43566E")); c.Line(0.5f, 1.1f, 0.5f, 1.35f, 0.05f, Steel); c.Oval(0.5f, 1.42f, 0.22f, 0.15f, Color.white); },
            ["lab3"] = c => { c.Shadow(0.95f); c.Box(-0.35f, 0.05f, 0.72f, 1.55f, C("3F78B5"), 0.3f); c.Panes(-0.35f, 0.3f, 0.66f, 1.25f, 4, 8, C("CDEEFF"), 0.72f); c.Box(0.4f, 0.05f, 1f, 0.7f, C("EDF3F9"), 0.12f); c.Panes(0.45f, 0.18f, 0.85f, 0.42f, 4, 2, Glass, 0.75f); c.Dome(0.45f, 0.73f, 0.42f, 0.44f, C("B9D7F2")); c.Box(0.45f, 0.74f, 0.05f, 0.42f, C("6C95BE"), 0f); c.Box(-0.35f, 0.05f, 0.3f, 0.2f, C("22384F")); c.Line(-0.35f, 1.6f, -0.35f, 1.9f, 0.04f, Steel); c.Line(-0.12f, 1.6f, -0.12f, 1.7f, 0.04f, Steel); c.Oval(-0.12f, 1.72f, 0.14f, 0.1f, Color.white); },
            ["clinic2"] = c => { c.Shadow(0.92f); c.Box(0f, 0.05f, 1.65f, 1.15f, Color.white, 0.12f); c.Box(0f, 1.18f, 1.72f, 0.09f, C("D9534F")); c.Panes(-0.52f, 0.2f, 0.5f, 0.9f, 2, 3, Glass, 0.62f); c.Panes(0.52f, 0.2f, 0.5f, 0.9f, 2, 3, Glass, 0.62f); c.Box(0f, 0.05f, 0.36f, 0.34f, C("6B8FAF")); c.Box(0f, 0.38f, 0.5f, 0.06f, C("D9534F")); Cross(c, 0f, 0.8f, 0.2f); },
            ["clinic3"] = c => { c.Shadow(0.97f); c.Box(-0.5f, 0.05f, 0.85f, 0.95f, C("F4F7FA"), 0.12f); c.Box(0.6f, 0.05f, 0.7f, 0.75f, C("F4F7FA"), 0.12f); c.Panes(-0.6f, 0.15f, 0.62f, 0.75f, 3, 4, Glass, 0.65f); c.Panes(0.65f, 0.15f, 0.55f, 0.56f, 3, 3, Glass, 0.65f); c.Box(0.05f, 0.05f, 0.7f, 1.6f, Color.white, 0.18f); c.Panes(0.05f, 0.45f, 0.62f, 0.65f, 4, 4, Glass, 0.65f); c.Box(0.05f, 0.05f, 0.34f, 0.3f, C("6B8FAF")); c.Box(0.05f, 0.34f, 0.56f, 0.06f, C("D9534F")); Cross(c, 0.05f, 1.37f, 0.2f); c.Box(-0.6f, 1f, 0.55f, 0.05f, C("5E6B78")); },
            ["market2"] = c =>
            {
                c.Shadow(0.95f); c.Box(0f, 0.05f, 1.75f, 0.95f, C("EFE0C2"), 0.12f); c.Box(0f, 0.98f, 1.82f, 0.09f, C("A9713D"));
                for (int s = 0; s < 3; s++)
                {
                    float x = -0.57f + s * 0.57f; c.Box(x, 0.05f, 0.46f, 0.42f, C("4A3524")); c.Box(x, 0.05f, 0.46f, 0.14f, Wood);
                    for (int i = 0; i < 4; i++) c.Oval(x - 0.16f + i * 0.107f, 0.21f, 0.055f, 0.055f, (i + s) % 3 == 0 ? C("F39C12") : (i + s) % 3 == 1 ? C("D64541") : Leaf);
                    for (int i = 0; i < 4; i++) c.Box(x - 0.195f + i * 0.13f, 0.46f, 0.13f, 0.15f, i % 2 == 1 ? Color.white : s == 0 ? C("D64541") : s == 1 ? C("2E86C1") : C("3E9A5B"));
                }
                c.Panes(0f, 0.68f, 1.6f, 0.24f, 6, 1, Glass, 0.65f);
            },
            ["market3"] = c =>
            {
                c.Shadow(0.98f); c.Dome(0f, 0.95f, 0.62f, 0.5f, C("9FD8EE")); for (int i = -1; i < 2; i++) c.Line(i * 0.3f, 0.97f, i * 0.22f, 1.42f - Mathf.Abs(i) * 0.05f, 0.03f, Color.white);
                c.Box(0f, 0.05f, 1.9f, 0.95f, C("F2F4F6"), 0.12f); c.Box(0f, 0.92f, 1.95f, 0.1f, C("C0392B")); c.Box(0f, 0.05f, 0.56f, 0.6f, C("6FB7D6"), 0.1f); c.Box(0f, 0.05f, 0.02f, 0.6f, Color.white, 0f);
                c.Panes(-0.62f, 0.1f, 0.62f, 0.42f, 2, 1, C("FFE9A8"), 0.85f); c.Panes(0.62f, 0.1f, 0.62f, 0.42f, 2, 1, C("BFE6F7"), 0.85f); c.Panes(0f, 0.68f, 1.8f, 0.18f, 9, 1, Glass, 0.7f);
                c.Box(-0.78f, 1f, 0.05f, 0.55f, Steel); c.Box(-0.78f, 1.35f, 0.3f, 0.3f, C("F39C12")); c.Oval(-0.78f, 1.5f, 0.1f, 0.1f, Color.white);
            },
            ["barracks2"] = c => { c.Shadow(0.95f); c.Box(-0.3f, 0.05f, 1.2f, 1.05f, C("7C8A68"), 0.15f); c.Box(-0.3f, 1.08f, 1.28f, 0.09f, C("5B664B")); c.Box(0.58f, 0.05f, 0.62f, 0.7f, C("8A9775"), 0.15f); c.Box(0.58f, 0.73f, 0.68f, 0.07f, C("5B664B")); c.Panes(-0.3f, 0.55f, 1.1f, 0.42f, 5, 2, C("DCEFC9"), 0.6f); c.Box(-0.3f, 0.05f, 0.34f, 0.4f, C("39402F")); c.Box(0.58f, 0.05f, 0.42f, 0.42f, C("4A5240")); for (int i = 1; i < 3; i++) c.Box(0.58f, 0.05f + i * 0.14f, 0.42f, 0.02f, C("39402F"), 0f); c.Line(0.75f, 0.8f, 0.75f, 1.65f, 0.05f, Steel); c.Four(0.32f, 1.38f, 0.75f, 1.36f, 0.75f, 1.62f, 0.32f, 1.6f, C("C0392B")); },
            ["barracks3"] = c =>
            {
                c.Shadow(0.98f); c.Box(-0.05f, 0.9f, 0.95f, 0.55f, C("73826A"), 0.15f); c.Box(-0.05f, 1.43f, 1.02f, 0.08f, C("454F3B")); c.Panes(-0.05f, 1f, 0.85f, 0.36f, 5, 1, C("CDEEFF"), 0.75f);
                c.Box(0f, 0.05f, 1.85f, 0.85f, C("66745A"), 0.15f); c.Box(0f, 0.86f, 1.92f, 0.08f, C("454F3B")); c.Panes(-0.6f, 0.5f, 0.55f, 0.26f, 3, 1, C("CDEEFF"), 0.7f); c.Panes(0.6f, 0.5f, 0.55f, 0.26f, 3, 1, C("CDEEFF"), 0.7f); c.Box(0f, 0.05f, 0.5f, 0.55f, C("2E352A"));
                foreach (float x in new[] { -0.62f, 0.62f }) { c.Box(x, 0.05f, 0.44f, 0.34f, C("39402F")); c.Box(x, 0.16f, 0.44f, 0.02f, C("525C49"), 0f); c.Box(x, 0.27f, 0.44f, 0.02f, C("525C49"), 0f); }
                c.Line(-0.75f, 0.92f, -0.75f, 1.55f, 0.05f, Steel); c.Oval(-0.75f, 1.6f, 0.2f, 0.13f, C("DDE3EA")); c.Line(0.25f, 1.5f, 0.25f, 1.9f, 0.035f, Steel); c.Four(0.25f, 1.66f, 0.62f, 1.68f, 0.62f, 1.9f, 0.25f, 1.9f, C("C0392B")); Star(c, 0f, 0.73f, 0.1f, C("F1C40F"));
            },
            ["watchtower2"] = c => { c.Shadow(0.55f); c.Box(0f, 0.05f, 0.72f, 1.35f, C("A9AEB4"), 0.25f); c.Panes(0f, 0.5f, 0.4f, 0.75f, 2, 3, C("3B434B"), 0.35f); c.Box(0f, 1.38f, 0.95f, 0.1f, C("7E858C")); c.Box(0f, 1.48f, 0.74f, 0.24f, C("BFE6F7")); c.Box(0f, 1.72f, 0.95f, 0.08f, C("5B626A")); c.Box(0f, 0.05f, 0.26f, 0.34f, C("3B434B")); c.Line(0f, 1.8f, 0f, 1.97f, 0.04f, Steel); },
            ["watchtower3"] = c => { c.Shadow(0.62f); c.Four(-0.5f, 0.05f, 0.5f, 0.05f, 0.3f, 1.25f, -0.3f, 1.25f, C("8D959D"), 0.25f); c.Panes(0f, 0.5f, 0.3f, 0.65f, 2, 4, C("FFE9A8"), 0.4f); c.Box(0f, 1.23f, 0.95f, 0.1f, C("5B626A")); c.Box(0f, 1.33f, 0.8f, 0.24f, C("9FD8EE")); c.Box(0f, 1.57f, 0.95f, 0.08f, C("5B626A")); c.Line(0.1f, 1.62f, 0.1f, 1.74f, 0.06f, Steel); c.Oval(0.1f, 1.8f, 0.28f, 0.15f, Color.white); c.Line(-0.34f, 1.65f, -0.34f, 1.95f, 0.04f, C("D64541")); c.Box(0f, 0.05f, 0.3f, 0.32f, C("3B434B")); },
            ["armoury2"] = c => { c.Shadow(0.92f); c.Box(0f, 0.05f, 1.6f, 0.95f, C("8E8A82"), 0.18f); c.Box(0f, 0.98f, 1.7f, 0.1f, C("4F4C46")); foreach (float x in new[] { -0.68f, 0.68f }) { c.Box(x, 0.05f, 0.32f, 1.2f, C("A29D93"), 0.2f); c.Box(x, 1.22f, 0.4f, 0.1f, C("4F4C46")); c.Box(x, 0.7f, 0.1f, 0.25f, C("2F2D29"), 0f); } c.Box(0f, 0.05f, 0.5f, 0.5f, C("3A3732")); c.Box(0f, 0.05f, 0.02f, 0.5f, C("6B675F"), 0f); c.Line(-0.2f, 0.66f, 0.2f, 0.9f, 0.06f, C("E8E8EC")); c.Line(0.2f, 0.66f, -0.2f, 0.9f, 0.06f, C("E8E8EC")); },
            ["armoury3"] = c =>
            {
                c.Shadow(0.98f); c.Four(-0.98f, 0.05f, 0.98f, 0.05f, 0.8f, 0.95f, -0.8f, 0.95f, C("7D858C"), 0.2f); c.Box(0f, 0.93f, 1.7f, 0.1f, C("4B5157")); c.Box(0f, 1.02f, 0.95f, 0.38f, C("8E979F"), 0.15f); c.Box(0f, 1.38f, 1.03f, 0.08f, C("4B5157")); c.Panes(0f, 1.1f, 0.85f, 0.2f, 5, 1, C("9FD8EE"), 0.75f);
                c.Box(0f, 0.05f, 0.7f, 0.62f, C("3A4047")); c.Box(0f, 0.05f, 0.02f, 0.62f, C("707982"), 0f); for (int i = 0; i < 6; i++) c.Box(-0.29f + i * 0.116f, 0.67f, 0.116f, 0.07f, i % 2 == 0 ? C("F1C40F") : C("2B2B2B"), 0f);
                foreach (float x in new[] { -0.62f, 0.62f }) { c.Box(x, 0.3f, 0.26f, 0.32f, C("5B646C")); Star(c, x, 0.46f, 0.11f, C("F1C40F")); }
            },
            ["range2"] = c => { c.Shadow(0.98f); c.Box(0f, 0.05f, 1.9f, 0.2f, C("BFC4C8"), 0.1f); c.Box(0f, 0.25f, 1.8f, 0.85f, C("7C8A68"), 0.1f); for (int i = -1; i < 2; i++) { float x = i * 0.58f; c.Oval(x, 0.65f, 0.25f, 0.25f, Color.white, 0.05f); c.Oval(x, 0.65f, 0.18f, 0.18f, C("D64541"), 0.05f); c.Oval(x, 0.65f, 0.11f, 0.11f, Color.white, 0f); c.Oval(x, 0.65f, 0.05f, 0.05f, C("D64541"), 0f); } c.Four(-0.98f, 1.08f, 0.98f, 1.08f, 0.85f, 1.28f, -0.85f, 1.28f, C("4F5A42")); foreach (float x in new[] { -0.9f, -0.29f, 0.29f, 0.9f }) c.Box(x, 0.1f, 0.05f, 1f, DarkWood); },
            ["range3"] = c =>
            {
                c.Shadow(0.98f); c.Box(0f, 0.05f, 1.9f, 1f, C("39434D"), 0.12f); c.Box(0f, 1.03f, 1.96f, 0.12f, C("5E6B78"));
                for (int i = -1; i < 2; i++) { float x = i * 0.6f; c.Box(x, 0.18f, 0.5f, 0.75f, C("1F6F8B"), 0.05f); c.Oval(x, 0.74f, 0.09f, 0.1f, C("BFF3FF"), 0f); c.Four(x - 0.16f, 0.25f, x + 0.16f, 0.25f, x + 0.13f, 0.63f, x - 0.13f, 0.63f, C("BFF3FF"), 0f); c.Oval(x, 0.46f, 0.07f, 0.07f, C("D64541"), 0f); c.Oval(x, 0.46f, 0.03f, 0.03f, Color.white, 0f); c.Line(x, 1.15f, x, 1.38f, 0.04f, Steel); c.Box(x, 1.36f, 0.24f, 0.1f, C("FFF6C8"), 0f); }
            },
            ["factory2"] = c => { c.Shadow(0.98f); foreach (float x in new[] { 0.45f, 0.75f }) { c.Box(x, 0.7f, 0.17f, 0.95f, C("8B4A36")); c.Box(x, 1.45f, 0.17f, 0.08f, Color.white); } c.Box(0f, 0.05f, 1.9f, 0.9f, C("7F8B97"), 0.15f); for (int i = 0; i < 5; i++) c.Tri(-0.95f + i * 0.38f, 0.93f, -0.57f + i * 0.38f, 0.93f, -0.95f + i * 0.38f, 1.2f, C("4E5B68")); c.Box(-0.4f, 0.05f, 0.85f, 0.6f, C("333B43")); for (int i = 1; i < 4; i++) c.Box(-0.4f, 0.05f + i * 0.15f, 0.85f, 0.02f, C("4E5B68"), 0f); c.Panes(0.5f, 0.2f, 0.75f, 0.5f, 3, 2, C("FFE9A8"), 0.72f); },
            ["factory3"] = c =>
            {
                c.Shadow(0.99f); c.Box(0.72f, 1.1f, 0.14f, 0.65f, C("C9CED4")); c.Box(0.72f, 1.62f, 0.14f, 0.08f, C("D64541")); c.Box(0f, 0.05f, 1.95f, 1f, C("E3E8EC"), 0.12f); c.Four(-0.98f, 1.03f, 0.98f, 1.03f, 0.8f, 1.25f, -0.8f, 1.25f, C("3E6E9E"), 0.2f); c.Panes(0f, 1.05f, 1.55f, 0.18f, 8, 1, C("CDEEFF"), 0.75f);
                c.Box(-0.42f, 0.05f, 0.95f, 0.72f, C("2E363E")); c.Box(-0.42f, 0.77f, 1.02f, 0.08f, C("F1C40F")); c.Oval(-0.42f, 0.17f, 0.34f, 0.1f, C("55604A")); c.Box(-0.42f, 0.22f, 0.6f, 0.1f, C("6E7C5F")); c.Dome(-0.46f, 0.31f, 0.2f, 0.14f, C("7E8C6E")); c.Line(-0.4f, 0.38f, -0.02f, 0.38f, 0.05f, C("7E8C6E")); c.Panes(0.52f, 0.15f, 0.8f, 0.6f, 4, 3, Glass, 0.75f);
            },
            ["airfield2"] = c => { Runway(c); c.Dome(0.52f, 0.32f, 0.42f, 0.5f, C("8FA3B5")); c.Box(0.52f, 0.32f, 0.5f, 0.26f, C("3B434B")); c.Oval(0.52f, 0.42f, 0.2f, 0.05f, C("DDE3EA")); c.Dome(-0.05f, 0.32f, 0.3f, 0.36f, C("9DB0C1")); c.Box(-0.05f, 0.32f, 0.34f, 0.2f, C("3B434B")); c.Box(-0.64f, 0.32f, 0.22f, 0.95f, C("E4E0D5"), 0.15f); c.Four(-0.76f, 1.25f, -0.52f, 1.25f, -0.42f, 1.5f, -0.86f, 1.5f, C("7FB8D8")); c.Box(-0.64f, 1.5f, 0.5f, 0.07f, C("5B5850")); c.Line(-0.64f, 1.57f, -0.64f, 1.8f, 0.03f, Steel); },
            ["airfield3"] = c =>
            {
                Runway(c); c.Box(0.4f, 0.32f, 1.1f, 0.42f, C("BFE6F7"), 0.15f); c.Panes(0.4f, 0.34f, 1.06f, 0.36f, 8, 2, C("6FA9C9"), 0.8f); c.Four(-0.2f, 0.72f, 0.98f, 0.72f, 0.85f, 0.95f, -0.02f, 0.88f, C("F2F4F6"), 0.15f);
                c.Oval(0.35f, 0.26f, 0.42f, 0.07f, Color.white, 0.1f); c.Tri(0f, 0.28f, 0.12f, 0.28f, -0.06f, 0.48f, C("C0392B")); c.Tri(0.25f, 0.25f, 0.45f, 0.25f, 0.18f, 0.1f, C("C9CED4"));
                c.Four(-0.76f, 0.32f, -0.48f, 0.32f, -0.55f, 1.3f, -0.69f, 1.3f, C("EDEFF2"), 0.2f); c.Four(-0.74f, 1.28f, -0.5f, 1.28f, -0.36f, 1.55f, -0.88f, 1.55f, C("5FA8D0")); c.Dome(-0.62f, 1.54f, 0.27f, 0.13f, C("EDEFF2")); c.Line(-0.62f, 1.66f, -0.62f, 1.92f, 0.03f, C("D64541"));
            },
            ["port2"] = c =>
            {
                Sea(c); c.Box(-0.55f, 0.36f, 0.8f, 0.12f, C("A9AEB4"), 0.1f); c.Line(-0.75f, 0.46f, -0.75f, 1.2f, 0.07f, C("E0B52E")); c.Line(-0.9f, 1.15f, -0.2f, 1.15f, 0.06f, C("E0B52E")); c.Line(-0.3f, 1.15f, -0.3f, 0.75f, 0.025f, C("3B434B")); c.Box(-0.3f, 0.62f, 0.2f, 0.14f, C("D64541")); c.Box(-0.52f, 0.48f, 0.22f, 0.15f, C("2E86C1"));
                c.Four(0f, 0.46f, 0.98f, 0.46f, 0.86f, 0.18f, 0.12f, 0.18f, C("5E6B78")); c.Box(0.48f, 0.46f, 0.5f, 0.2f, C("C9CED4"), 0.15f); c.Box(0.42f, 0.66f, 0.3f, 0.2f, C("DDE3EA"), 0.15f); c.Panes(0.42f, 0.7f, 0.26f, 0.12f, 3, 1, C("2E4357"), 0.7f); c.Line(0.42f, 0.86f, 0.42f, 1.15f, 0.04f, Steel); c.Line(0.78f, 0.56f, 0.97f, 0.62f, 0.05f, C("43505C")); c.Box(0.8f, 0.46f, 0.14f, 0.12f, C("43505C"));
            },
            ["port3"] = c =>
            {
                Sea(c); c.Box(-0.62f, 0.38f, 0.7f, 0.14f, C("A9AEB4"), 0.1f); c.Box(-0.68f, 0.52f, 0.5f, 0.5f, C("DFE5EA"), 0.15f); c.Panes(-0.68f, 0.62f, 0.44f, 0.3f, 3, 2, Glass, 0.7f); c.Box(-0.68f, 1.02f, 0.56f, 0.06f, C("3E6E9E"));
                c.Four(-0.32f, 0.5f, 0.99f, 0.5f, 0.82f, 0.16f, -0.2f, 0.16f, C("4F5C69")); c.Box(0.33f, 0.5f, 1.3f, 0.07f, C("7A8794")); c.Box(0.55f, 0.57f, 0.32f, 0.4f, C("C9CED4"), 0.15f); c.Panes(0.55f, 0.78f, 0.28f, 0.13f, 4, 1, C("2E4357"), 0.75f); c.Line(0.55f, 0.97f, 0.55f, 1.3f, 0.05f, Steel); c.Box(0.55f, 1.15f, 0.26f, 0.04f, Steel);
                foreach (float x in new[] { -0.12f, 0.18f }) { c.Oval(x, 0.63f, 0.13f, 0.035f, C("E8ECF0")); c.Tri(x - 0.12f, 0.63f, x - 0.04f, 0.63f, x - 0.13f, 0.74f, C("C0392B")); }
            },
            ["missiles2"] = c => { c.Shadow(0.98f); c.Box(0f, 0.05f, 1.85f, 0.18f, C("A5A39C"), 0.1f); c.Box(0.6f, 0.2f, 0.6f, 0.45f, C("7D8471"), 0.15f); c.Box(0.6f, 0.63f, 0.66f, 0.07f, C("4F5647")); c.Panes(0.6f, 0.35f, 0.5f, 0.18f, 3, 1, C("CDEEFF"), 0.7f); c.Line(0.6f, 0.7f, 0.6f, 0.95f, 0.05f, Steel); c.Oval(0.6f, 1.02f, 0.2f, 0.14f, Color.white); foreach (float x in new[] { -0.7f, -0.32f, 0.06f }) Rocket(c, x, 0.22f, 1.15f, 0.2f); },
            ["missiles3"] = c =>
            {
                c.Shadow(0.99f); c.Box(0f, 0.05f, 1.95f, 0.18f, C("8F9499"), 0.1f);
                foreach (float x in new[] { -0.74f, -0.2f }) { c.Line(x + 0.2f, 0.22f, x + 0.2f, 1.5f, 0.05f, C("D64541")); for (int i = 0; i < 4; i++) c.Line(x + 0.05f, 0.45f + i * 0.28f, x + 0.2f, 0.45f + i * 0.28f, 0.035f, C("D64541")); Rocket(c, x, 0.22f, 1.45f, 0.22f); }
                c.Box(0.57f, 0.2f, 0.72f, 0.5f, C("5E6B78"), 0.15f); c.Box(0.57f, 0.68f, 0.78f, 0.08f, C("3B434B")); c.Panes(0.57f, 0.36f, 0.64f, 0.2f, 5, 1, C("9FD8EE"), 0.75f); c.Dome(0.42f, 0.75f, 0.24f, 0.28f, Color.white); c.Line(0.78f, 0.75f, 0.78f, 1.2f, 0.04f, Steel); c.Oval(0.78f, 1.22f, 0.05f, 0.05f, C("D64541"), 0f);
            },
            ["mine"] = c => { c.Shadow(0.95f); c.Tri(-0.95f, 0.05f, 0.75f, 0.05f, -0.15f, 1.35f, C("8D7C67"), 0.25f); c.Tri(-0.1f, 0.05f, 0.95f, 0.05f, 0.45f, 0.95f, C("7A6A57"), 0.25f); c.Box(-0.1f, 0.05f, 0.6f, 0.58f, C("241C16")); foreach (float x in new[] { -0.4f, 0.2f }) c.Box(x, 0.05f, 0.09f, 0.62f, Wood); c.Box(-0.1f, 0.62f, 0.78f, 0.1f, Wood); c.Box(0.12f, 0.05f, 1.5f, 0.025f, C("55585C"), 0f); c.Four(0.3f, 0.16f, 0.72f, 0.16f, 0.8f, 0.42f, 0.22f, 0.42f, C("5E6B78")); c.Oval(0.38f, 0.42f, 0.13f, 0.1f, C("2B2B2B")); c.Oval(0.58f, 0.43f, 0.15f, 0.12f, C("E0B52E")); c.Oval(0.38f, 0.12f, 0.07f, 0.07f, C("2B2B2B")); c.Oval(0.64f, 0.12f, 0.07f, 0.07f, C("2B2B2B")); },
            ["drill"] = c =>
            {
                c.Shadow(0.95f); c.Box(0f, 0.05f, 1.6f, 0.16f, C("8F9499"), 0.1f); c.Oval(-0.05f, 0.21f, 0.3f, 0.06f, C("241C16"));
                foreach (float x in new[] { -1f, 1f }) c.Line(-0.05f + x * 0.42f, 0.2f, -0.05f + x * 0.12f, 1.8f, 0.07f, C("E0B52E"));
                for (int i = 0; i < 4; i++) { float a = 0.38f - i * 0.07f, b = a - 0.07f, y = 0.35f + i * 0.36f; c.Line(-0.05f - a, y, -0.05f + b, y + 0.36f, 0.035f, C("C99A22")); c.Line(-0.05f + a, y, -0.05f - b, y + 0.36f, 0.035f, C("C99A22")); }
                c.Box(-0.05f, 0.3f, 0.09f, 1.45f, C("C9CED4")); for (int i = 0; i < 7; i++) c.Line(-0.1f, 0.35f + i * 0.2f, 0f, 0.43f + i * 0.2f, 0.03f, C("6E7B8A")); c.Tri(-0.17f, 0.36f, 0.07f, 0.36f, -0.05f, 0.14f, C("6E7B8A"));
                c.Box(-0.05f, 1.75f, 0.4f, 0.12f, C("D64541")); c.Box(0.62f, 0.2f, 0.42f, 0.42f, C("DFE5EA"), 0.15f); c.Panes(0.62f, 0.38f, 0.36f, 0.18f, 2, 1, Glass, 0.8f); c.Box(-0.68f, 0.2f, 0.3f, 0.3f, C("5E6B78"));
            },
            ["plane"] = c => { c.Oval(0f, 1f, 0.85f, 0.13f, C("DDE3EA"), 0.2f); c.Tri(-0.15f, 1f, 0.3f, 1f, -0.4f, 0.62f, C("9FB0C0")); c.Tri(-0.8f, 1f, -0.5f, 1f, -0.9f, 1.36f, C("C0392B")); },
            ["pole"] = c => { c.Shadow(0.2f); c.Line(0f, 0.05f, 0f, 1.95f, 0.07f, C("D9D9D9")); c.Oval(0f, 1.95f, 0.07f, 0.07f, C("F1C40F")); },
        };

        // The tank is white, so it can get the player's colour. gun and armour go from 1 to 3.
        private static void Tank(Canvas c, int gun, int armour)
        {
            Color light = Color.white, mid = new Color(0.88f, 0.88f, 0.88f), dark = new Color(0.68f, 0.68f, 0.68f), line = new Color(0.5f, 0.5f, 0.5f), track = C("3A3C38"), wheel = new Color(0.78f, 0.78f, 0.78f);
            c.Shadow(0.92f);
            c.Scale = 0.84f; // room for a long gun
            c.Shift = -0.13f;
            // the tracks: a long shape with round ends, wheels, and links on the ground
            c.Line(-0.72f, 0.25f, 0.62f, 0.25f, 0.4f, track);
            for (int i = 0; i < 16; i++) c.Box(-0.8f + i * 0.1f, 0.05f, 0.05f, 0.035f, C("5A5D56"), 0f);
            for (int i = 0; i < 6; i++) { float x = -0.6f + i * 0.22f; c.Oval(x, 0.2f, 0.105f, 0.105f, wheel); c.Oval(x, 0.2f, 0.06f, 0.06f, line); c.Oval(x, 0.2f, 0.025f, 0.025f, light, 0f); }
            // the hull, with a slope in front
            c.Four(-0.94f, 0.36f, 0.86f, 0.36f, 0.6f, 0.62f, -0.88f, 0.62f, mid, 0.2f);
            c.Four(0.86f, 0.36f, 0.6f, 0.62f, 0.5f, 0.62f, 0.72f, 0.36f, light);
            c.Box(-0.17f, 0.595f, 1.44f, 0.03f, line, 0f);
            c.Box(-0.76f, 0.46f, 0.12f, 0.08f, line);
            c.Box(0.68f, 0.45f, 0.06f, 0.06f, C("FFF3B0"), 0f);
            // more armour: plates over the tracks
            if (armour >= 2) for (int i = 0; i < 5; i++) c.Box(-0.7f + i * 0.28f, 0.27f, 0.265f, 0.17f, i % 2 == 0 ? mid : dark, 0.1f);
            // the gun: thick and level, with a sleeve in the middle and a brake at the end
            float thick = 0.075f + gun * 0.022f, end = 0.8f + gun * 0.14f, y = 0.8f;
            c.Box((0.1f + end) / 2f, y - thick / 2f, end - 0.1f, thick, dark, 0.1f);
            c.Box((0.1f + end) / 2f, y + thick * 0.12f, end - 0.1f, thick * 0.3f, mid, 0f); // light from above
            c.Box(0.5f + gun * 0.07f, y - thick * 0.72f, 0.17f, thick * 1.44f, mid, 0.15f);
            c.Box(end, y - thick * 0.8f, 0.12f, thick * 1.6f, mid, 0.15f);
            c.Box(end - 0.01f, y - thick * 0.8f, 0.025f, thick * 1.6f, line, 0f);
            // the turret
            c.Four(-0.82f, 0.7f, -0.6f, 0.68f, -0.52f, 0.94f, -0.78f, 0.92f, dark); // the box at the back
            c.Four(-0.62f, 0.64f, 0.24f, 0.64f, 0.12f, 1f, -0.5f, 1f, light, 0.2f);
            c.Tri(0.24f, 0.64f, 0.34f, 0.8f, 0.12f, 1f, mid);
            c.Box(-0.18f, 0.625f, 0.72f, 0.03f, line, 0f);
            c.Box(-0.2f, 0.8f, 0.5f, 0.022f, dark, 0f);
            if (armour >= 3)
            {
                c.Four(-0.2f, 0.68f, 0.28f, 0.68f, 0.2f, 0.95f, -0.16f, 0.95f, mid, 0.2f);
                for (int i = 0; i < 3; i++) c.Box(-0.08f + i * 0.13f, 0.7f, 0.018f, 0.23f, line, 0f);
            }
            c.Box(-0.32f, 0.99f, 0.26f, 0.08f, mid); // the hatch
            c.Dome(-0.32f, 1.06f, 0.12f, 0.06f, dark);
            c.Line(-0.2f, 1.1f, 0.06f, 1.1f, 0.03f, line);
            c.Line(-0.6f, 0.95f, -0.68f, 1.42f, 0.018f, line);
        }

        // Pieces that more than one building uses
        private static void Rows(Canvas c, float high, int rows)
        {
            c.Add(p => p.y > 0.02f && p.y < high && Mathf.Abs(p.x) < 0.98f - p.y * 0.28f, C("7A5230"), 0f);
            for (int i = 0; i < rows; i++) { int k = i; c.Add(p => { float y = 0.08f + k * 0.15f; return Mathf.Abs(p.x) < 0.92f - y * 0.28f && p.y > y && p.y < y + 0.06f + 0.06f * Mathf.Abs(Mathf.Sin(p.x * 26f)); }, k % 2 == 0 ? C("8CC152") : C("BFBB45"), 0.1f); }
        }

        private static void Cross(Canvas c, float x, float y, float size)
        {
            c.Box(x, y - size, size * 0.62f, size * 2f, C("D9534F"), 0f);
            c.Box(x, y - size * 0.31f, size * 2f, size * 0.62f, C("D9534F"), 0f);
        }

        private static void Star(Canvas c, float x, float y, float size, Color color)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI * 0.4f;
                c.Tri(x + size * Mathf.Cos(a), y + size * Mathf.Sin(a), x + size * 0.45f * Mathf.Cos(a + 1.257f), y + size * 0.45f * Mathf.Sin(a + 1.257f), x + size * 0.45f * Mathf.Cos(a - 1.257f), y + size * 0.45f * Mathf.Sin(a - 1.257f), color, 0f);
            }
            c.Oval(x, y, size * 0.46f, size * 0.46f, color, 0f);
        }

        private static void Runway(Canvas c)
        {
            c.Add(p => p.y > 0.04f && p.y < 0.36f && Mathf.Abs(p.x + (p.y - 0.2f) * 0.6f) < 0.99f, C("4F5459"), 0.05f);
            for (int i = 0; i < 6; i++) c.Box(-0.75f + i * 0.3f, 0.18f, 0.16f, 0.04f, Color.white, 0f);
            for (int i = 0; i < 7; i++) c.Oval(-0.8f + i * 0.27f, 0.08f, 0.02f, 0.02f, C("FFE066"), 0f);
        }

        private static void Sea(Canvas c)
        {
            c.Add(p => p.y > 0.03f && p.y < 0.44f && Mathf.Abs(p.x) < 0.99f - (0.44f - p.y) * 0.1f, C("3E86C4"), 0.1f);
            for (int i = 0; i < 5; i++) c.Box(-0.7f + i * 0.36f, 0.08f + i % 2 * 0.06f, 0.16f, 0.015f, C("9CCBEA"), 0f);
        }

        private static void Rocket(Canvas c, float x, float y, float high, float wide)
        {
            float half = wide / 2f, top = y + high * 0.78f;
            c.Box(x, y, wide, high * 0.78f, C("EEF0F2"), 0.2f);
            c.Tri(x - half, top, x + half, top, x, y + high, C("C0392B"));
            c.Box(x, y + high * 0.55f, wide, 0.05f, C("2B2B2B"), 0f);
            c.Box(x, y + high * 0.3f, wide, 0.05f, C("C0392B"), 0f);
            c.Tri(x - half * 1.8f, y, x - half, y, x - half, y + 0.25f, C("6E7B8A"));
            c.Tri(x + half * 1.8f, y, x + half, y, x + half, y + 0.25f, C("6E7B8A"));
        }

        static VillageArt()
        {
            for (int gun = 1; gun < 4; gun++)
                for (int armour = 1; armour < 4; armour++) { int g = gun, a = armour; pictures["tank" + g + a] = c => Tank(c, g, a); }
        }

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t) && t != null) return t;
            if (!pictures.TryGetValue(name, out var paint)) return Texture2D.whiteTexture;
            var canvas = new Canvas();
            paint(canvas);
            var shapes = canvas.Shapes;
            int Size = name.StartsWith("tank") ? 256 : 128;
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color sum = Color.clear; // colours count as much as they cover, so the edges stay clean
                    for (int s = 0; s < Samples * Samples; s++)
                    {
                        var p = new Vector2((x + (s % Samples + 0.5f) / Samples) / Size * 2f - 1f, (y + (s / Samples + 0.5f) / Samples) / Size * 2f);
                        for (int i = shapes.Count - 1; i >= 0; i--)
                        {
                            if (!shapes[i].inside(p)) continue;
                            Color c = shapes[i].color;
                            float light = 1f + shapes[i].shade * (p.y * 0.4f - p.x * 0.6f - 0.2f); // light from the top left
                            sum += new Color(c.r * light * c.a, c.g * light * c.a, c.b * light * c.a, c.a);
                            break;
                        }
                    }
                    if (sum.a > 0f) pixels[y * Size + x] = new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / (Samples * Samples));
                }
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(pixels);
            t.Apply();
            return cache[name] = t;
        }

        /// <summary>The picture of a building at this level: it changes into a better one at level 7 and at level 14.</summary>
        public static string Look(string name, int level)
        {
            int look = Homeland.LookOf(level);
            return look > 1 && pictures.ContainsKey(name + look) ? name + look : name;
        }

        /// <summary>The streets, from the horizon (top) to the bottom: sand in a town, asphalt with pavements and white lines in a city.</summary>
        public static Texture2D Streets(bool city, float[] along, float[] cross, Func<float, float, float> crossX, Func<float, float> near, Vector2 square)
        {
            const int w = 1280, h = 504;
            var pixels = new Color32[w * h];
            Color road = city ? C("4A4D52") : C("C9AE7E"), side = city ? C("B9B7B0") : C("B0946A"), edge = city ? C("8E8C86") : C("A3875E"), white = C("F2F2EC"), stone = city ? C("CFC6B4") : C("BFA67C");
            for (int py = 0; py < h; py++)
            {
                float y = 1f - (py + 0.5f) / h, size = near(y);
                bool between = y > along[0] && y < along[along.Length - 1];
                float walk = (city ? 7f : 3f) * size;
                float dy = 9999f, half = 0f, middle = 0f; // how far from the nearest street, in dots
                foreach (float a in along)
                {
                    float d = Mathf.Abs(y - a) * h, wide = 0.03f * near(a) * h;
                    if (d - wide < dy) { dy = d - wide; half = wide; middle = (y - a) * h; }
                }
                bool crossing = y > along[0] - 0.05f && y < along[along.Length - 1] + 0.05f;
                for (int px = 0; px < w; px++)
                {
                    float x = (px + 0.5f) / w, dx = 9999f, off = 0f, wideX = 19f * size;
                    foreach (float c in cross)
                    {
                        float o = (x - crossX(c, y)) * w;
                        if (Mathf.Abs(o) - wideX < dx) { dx = Mathf.Abs(o) - wideX; off = o; }
                    }
                    float inX = between ? dx : 9999f, d = Mathf.Min(dy, inX);
                    float paved = (1f - Mathf.Max(Mathf.Abs(x - square.x) / 0.115f, Mathf.Abs(y - square.y) / 0.05f)) * 20f;
                    Color c1 = Color.clear;
                    if (paved > 0f)
                    {
                        bool gap = Mathf.Repeat(x * 64f + Mathf.Floor(y * 80f) % 2f * 0.5f, 1f) < 0.07f || Mathf.Repeat(y * 80f, 1f) < 0.12f;
                        c1 = gap ? stone * 0.88f : stone;
                        c1.a = Mathf.Clamp01(paved);
                    }
                    if (d < walk + 1f)
                    {
                        float cover = Mathf.Clamp01(walk + 0.5f - d), old = c1.a;
                        var pavement = d > walk - 1.5f || d < 1.5f ? edge : side;
                        c1 = old > 0f ? Color.Lerp(c1, pavement, cover) : pavement;
                        c1.a = Mathf.Max(old, cover);
                    }
                    if (d < 0.5f)
                    {
                        Color c2 = road * (0.97f + 0.06f * Mathf.PerlinNoise(x * 90f, y * 60f));
                        if (city)
                        {
                            if (dy < 0f && (!crossing || dx > 20f * size)) { if (Mathf.Abs(middle) < 1.1f && Mathf.Repeat(x * 26f, 1f) < 0.55f) c2 = white; }
                            else if (dy < -2f && dx > 5f * size && dx < 15f * size) { if (Mathf.Repeat((middle + half) / (half * 2f) * 5f, 1f) > 0.45f) c2 = white; } // zebra crossing
                            else if (dy > 16f && inX < 0f && Mathf.Abs(off) < 1.3f * size && Mathf.Repeat(Mathf.Sqrt(y) * 22f, 1f) < 0.55f) c2 = white;
                        }
                        else if (dy < 0f ? Mathf.Abs(Mathf.Abs(middle) - half * 0.45f) < 1.6f : Mathf.Abs(Mathf.Abs(off) - wideX * 0.45f) < 1.6f) c2 *= 0.9f; // the tracks of carts
                        c1 = Color.Lerp(c1, c2, Mathf.Clamp01(0.5f - d));
                        c1.a = 1f;
                    }
                    pixels[py * w + px] = c1;
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// <summary>The sky, the hills and the ground of a land. Green goes from 0 to 1.</summary>
        public static Texture2D Ground(FreeLand land, float green, float horizon)
        {
            const int w = 640, h = 360;
            var pixels = new Color[w * h];
            Color low = land.Cold ? C("DCEBF5") : C("F3E3C3"), high = land.Cold ? C("8DB9DC") : C("6FB1E4"), leaf = C("6FA845"), leaf2 = C("4E8A38");
            int line = (int)(h * (1f - horizon));
            for (int x = 0; x < w; x++)
            {
                float far = line + 26f + 20f * Mathf.PerlinNoise(x * 0.011f, land.Middle.x) + 8f * Mathf.PerlinNoise(x * 0.05f, 4f);
                float near = line + 4f + 22f * Mathf.PerlinNoise(x * 0.017f + 9f, land.Middle.y);
                for (int y = 0; y < h; y++)
                {
                    Color c;
                    if (y > far) c = Color.Lerp(low, high, (y - line) / (float)(h - line));
                    else if (y > near) c = Color.Lerp(Color.Lerp(land.Ground2, leaf2, green), low, 0.5f);
                    else if (y > line) c = Color.Lerp(Color.Lerp(land.Ground2, leaf2, green), low, 0.18f);
                    else
                    {
                        float deep = (line - y) / (float)line, size = 1f / (0.25f + deep); // far away the spots are smaller
                        float n = Mathf.PerlinNoise(x * 0.03f * size + 20f, y * 0.09f * size) * 0.65f + Mathf.PerlinNoise(x * 0.16f * size, y * 0.4f * size + 7f) * 0.35f;
                        c = Color.Lerp(Color.Lerp(land.Ground, leaf, green), Color.Lerp(land.Ground2, leaf2, green), Mathf.Clamp01(n * 1.5f - 0.3f));
                        c = Color.Lerp(Color.Lerp(c, low, 0.2f), c, Mathf.Clamp01(deep * 3f));
                    }
                    c.a = 1f;
                    pixels[y * w + x] = c;
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }
    }
}
