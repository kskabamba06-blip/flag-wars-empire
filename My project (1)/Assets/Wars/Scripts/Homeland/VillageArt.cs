using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>The pictures of the village, painted by code so no picture files are needed. x goes from -1 to 1, y from 0 (the ground) to 2.</summary>
    public static class VillageArt
    {
        private const int Size = 128, Samples = 2;
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        /// <summary>Shapes on top of each other. The last one that is hit gives the colour.</summary>
        private class Canvas
        {
            public readonly List<(Func<Vector2, bool> inside, Color color, float shade)> Shapes = new List<(Func<Vector2, bool>, Color, float)>();
            public void Add(Func<Vector2, bool> inside, Color color, float shade = 0.1f) => Shapes.Add((inside, color, shade));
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
            ["tank"] = c => { c.Shadow(0.95f); c.Oval(0f, 0.22f, 0.88f, 0.2f, C("33372C")); for (int i = -2; i < 3; i++) c.Oval(i * 0.32f, 0.22f, 0.12f, 0.12f, C("7B8070")); c.Box(0f, 0.36f, 1.5f, 0.24f, Color.white, 0.2f); c.Dome(-0.1f, 0.58f, 0.5f, 0.34f, new Color(0.9f, 0.9f, 0.9f)); c.Line(0.2f, 0.74f, 0.98f, 0.86f, 0.1f, new Color(0.75f, 0.75f, 0.75f)); },
            ["plane"] = c => { c.Oval(0f, 1f, 0.85f, 0.13f, C("DDE3EA"), 0.2f); c.Tri(-0.15f, 1f, 0.3f, 1f, -0.4f, 0.62f, C("9FB0C0")); c.Tri(-0.8f, 1f, -0.5f, 1f, -0.9f, 1.36f, C("C0392B")); },
            ["pole"] = c => { c.Shadow(0.2f); c.Line(0f, 0.05f, 0f, 1.95f, 0.07f, C("D9D9D9")); c.Oval(0f, 1.95f, 0.07f, 0.07f, C("F1C40F")); },
            // The wonders, in three steps.
            ["wonder0-1"] = c => { c.Shadow(0.7f); c.Box(0f, 0.05f, 1f, 0.5f, C("D8C49A"), 0.2f); },
            ["wonder0-2"] = c => { c.Shadow(0.7f); c.Box(0f, 0.05f, 1f, 0.5f, C("D8C49A"), 0.2f); c.Box(0f, 0.55f, 0.7f, 0.55f, C("E6D3AC"), 0.2f); },
            ["wonder0-3"] = c => { c.Shadow(0.7f); c.Box(0f, 0.05f, 1f, 0.5f, C("D8C49A"), 0.2f); c.Box(0f, 0.55f, 0.7f, 0.55f, C("E6D3AC"), 0.2f); c.Box(0f, 1.1f, 0.42f, 0.5f, C("F0E0BE"), 0.2f); c.Tri(-0.26f, 1.58f, 0.26f, 1.58f, 0f, 1.97f, C("E0A526"), 0.2f); c.Windows(0f, 0.2f, 4, 1, 0.22f, 0f, 0.1f, 0.2f, C("6B5A3A")); c.Windows(0f, 0.7f, 3, 1, 0.2f, 0f, 0.1f, 0.2f, C("6B5A3A")); },
            ["wonder1-1"] = c => { c.Shadow(0.6f); c.Box(0f, 0.05f, 0.9f, 0.4f, Stone, 0.2f); },
            ["wonder1-2"] = c => { c.Shadow(0.6f); c.Box(0f, 0.05f, 0.9f, 0.4f, Stone, 0.2f); c.Tri(-0.36f, 0.45f, 0.36f, 0.45f, 0f, 1.7f, C("6FB7A4"), 0.2f); },
            ["wonder1-3"] = c => { c.Shadow(0.6f); c.Box(0f, 0.05f, 0.9f, 0.4f, Stone, 0.2f); c.Tri(-0.36f, 0.45f, 0.36f, 0.45f, 0f, 1.7f, C("6FB7A4"), 0.2f); c.Line(0.08f, 1.1f, 0.4f, 1.65f, 0.12f, C("6FB7A4")); c.Oval(0f, 1.45f, 0.16f, 0.18f, C("83C9B7")); c.Oval(0.43f, 1.76f, 0.11f, 0.16f, C("F5C542")); },
            ["wonder2-1"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.8f, 0.35f, C("CDB58A"), 0.2f); for (int i = -3; i < 4; i++) c.Oval(i * 0.27f, 0.42f, 0.16f, 0.12f, Leaf); },
            ["wonder2-2"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.8f, 0.35f, C("CDB58A"), 0.2f); c.Box(0f, 0.4f, 1.25f, 0.4f, C("D8C49A"), 0.2f); for (int i = -3; i < 4; i++) c.Oval(i * 0.27f, 0.42f, 0.16f, 0.12f, Leaf); for (int i = -2; i < 3; i++) c.Oval(i * 0.27f, 0.82f, 0.16f, 0.12f, C("6BAF4D")); },
            ["wonder2-3"] = c => { c.Shadow(0.95f); c.Box(0f, 0.05f, 1.8f, 0.35f, C("CDB58A"), 0.2f); c.Box(0f, 0.4f, 1.25f, 0.4f, C("D8C49A"), 0.2f); c.Box(0f, 0.8f, 0.7f, 0.4f, C("E6D3AC"), 0.2f); c.Box(0f, 0.05f, 0.12f, 1.15f, C("5DADE2"), 0f); for (int i = -3; i < 4; i++) c.Oval(i * 0.27f, 0.42f, 0.16f, 0.12f, Leaf); for (int i = -2; i < 3; i++) c.Oval(i * 0.27f, 0.82f, 0.16f, 0.12f, C("6BAF4D")); for (int i = -1; i < 2; i++) c.Oval(i * 0.24f, 1.24f, 0.18f, 0.16f, C("E86FA0")); },
        };

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t) && t != null) return t;
            if (!pictures.TryGetValue(name, out var paint)) return Texture2D.whiteTexture;
            var canvas = new Canvas();
            paint(canvas);
            var shapes = canvas.Shapes;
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
