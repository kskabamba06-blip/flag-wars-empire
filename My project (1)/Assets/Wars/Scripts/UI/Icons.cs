using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>White icons for the buttons, drawn by code so no picture files are needed.</summary>
    public static class Icons
    {
        private const int Size = 64, Samples = 3;
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        // Each shape answers: is this point (x and y from -1 to 1, y up) part of the icon?
        private static readonly Dictionary<string, Func<Vector2, bool>> shapes = new Dictionary<string, Func<Vector2, bool>>
        {
            ["names"] = p => Line(p, -0.65f, -0.75f, 0f, 0.8f, 0.13f) || Line(p, 0.65f, -0.75f, 0f, 0.8f, 0.13f) || Line(p, -0.4f, -0.2f, 0.4f, -0.2f, 0.11f),
            ["flag"] = p => Line(p, -0.65f, -0.9f, -0.65f, 0.85f, 0.1f) || (p.x > -0.6f && p.x < 0.8f && Mathf.Abs(p.y - 0.35f - 0.1f * Mathf.Sin(p.x * 4.5f)) < 0.42f),
            ["ball"] = p => Ring(p, 0.75f, 0.12f) || Oval(p, -0.28f, 0.15f, 0.15f, 0.22f) || Oval(p, 0.28f, 0.15f, 0.15f, 0.22f),
            ["fill"] = p => Box(p, 0.85f, 0.6f) && !(Box(p, 0.71f, 0.46f) && Mathf.Abs(p.y) > 0.16f),
            ["globe"] = p => Ring(p, 0.8f, 0.1f) || (p.magnitude < 0.8f && (Mathf.Abs(p.y) < 0.06f || Mathf.Abs(p.x) < 0.06f || Mathf.Abs(Mathf.Sqrt(p.x * p.x / 0.16f + p.y * p.y / 0.64f) - 1f) < 0.14f)),
            ["photo"] = p => (Box(p, 0.88f, 0.7f) && !Box(p, 0.74f, 0.56f)) || Oval(p, 0.36f, 0.24f, 0.17f, 0.17f)
                             || (p.y > -0.6f && Mathf.Abs(p.x) < 0.78f && (p.y < 0.2f - Mathf.Abs(p.x + 0.25f) * 1.3f || p.y < -0.15f - Mathf.Abs(p.x - 0.35f) * 0.9f)),
            ["rivers"] = p => Mathf.Abs(p.x) < 0.85f && (Mathf.Abs(p.y - 0.15f * Mathf.Sin(p.x * 6f) - 0.45f) < 0.11f || Mathf.Abs(p.y - 0.15f * Mathf.Sin(p.x * 6f)) < 0.11f || Mathf.Abs(p.y - 0.15f * Mathf.Sin(p.x * 6f) + 0.45f) < 0.11f),
            ["provinces"] = p => (Box(p, 0.8f, 0.8f) && !Box(p, 0.66f, 0.66f)) || (Box(p, 0.7f, 0.7f) && (Line(p, -0.8f, 0.2f, 0.1f, 0f, 0.07f) || Line(p, 0.1f, 0f, 0.3f, 0.8f, 0.07f) || Line(p, 0.1f, 0f, 0f, -0.8f, 0.07f) || Line(p, 0.1f, 0f, 0.8f, -0.25f, 0.07f))),
            ["undo"] = p => (Ring(p + new Vector2(0f, 0.12f), 0.58f, 0.12f) && !(p.x < 0.05f && p.y > -0.1f)) || Triangle(p, -0.5f, 0.45f, 0.1f, 0.9f, 0.1f, 0f),
            ["ranks"] = p => (Mathf.Abs(p.x + 0.55f) < 0.2f && p.y > -0.75f && p.y < -0.05f) || (Mathf.Abs(p.x) < 0.2f && p.y > -0.75f && p.y < 0.75f) || (Mathf.Abs(p.x - 0.55f) < 0.2f && p.y > -0.75f && p.y < 0.3f),
            ["folder"] = p => (Mathf.Abs(p.x) < 0.85f && p.y > -0.65f && p.y < 0.35f) || (p.x > -0.85f && p.x < -0.05f && p.y >= 0.2f && p.y < 0.62f),
            ["movie"] = p => (Box(p, 0.88f, 0.7f) && !Box(p, 0.74f, 0.4f) && !(Mathf.Abs(Mathf.Abs(p.y) - 0.55f) < 0.07f && Mathf.Repeat(p.x + 0.88f, 0.35f) < 0.17f)) || Triangle(p, -0.2f, 0.28f, -0.2f, -0.28f, 0.3f, 0f),
            ["menu"] = p => Mathf.Abs(p.x) < 0.75f && (Mathf.Abs(p.y) < 0.1f || Mathf.Abs(p.y - 0.5f) < 0.1f || Mathf.Abs(p.y + 0.5f) < 0.1f),
            ["close"] = p => Line(p, -0.55f, -0.55f, 0.55f, 0.55f, 0.13f) || Line(p, -0.55f, 0.55f, 0.55f, -0.55f, 0.13f),
            ["check"] = p => Line(p, -0.65f, 0f, -0.15f, -0.5f, 0.14f) || Line(p, -0.15f, -0.5f, 0.7f, 0.5f, 0.14f),
            ["plus"] = p => Line(p, -0.65f, 0f, 0.65f, 0f, 0.14f) || Line(p, 0f, -0.65f, 0f, 0.65f, 0.14f),
            ["join"] = p => Ring(p + new Vector2(0.32f, 0f), 0.46f, 0.1f) || Ring(p - new Vector2(0.32f, 0f), 0.46f, 0.1f),
            ["cut"] = p => Line(p, -0.35f, -0.35f, 0.45f, 0.85f, 0.1f) || Line(p, 0.35f, -0.35f, -0.45f, 0.85f, 0.1f) || Ring(p - new Vector2(-0.45f, -0.55f), 0.24f, 0.09f) || Ring(p - new Vector2(0.45f, -0.55f), 0.24f, 0.09f),
            ["find"] = p => Ring(p - new Vector2(-0.15f, 0.15f), 0.52f, 0.12f) || Line(p, 0.27f, -0.27f, 0.75f, -0.75f, 0.14f),
            ["star"] = Star,
            ["right"] = p => Line(p, -0.25f, 0.6f, 0.35f, 0f, 0.14f) || Line(p, 0.35f, 0f, -0.25f, -0.6f, 0.14f),
            ["left"] = p => Line(p, 0.25f, 0.6f, -0.35f, 0f, 0.14f) || Line(p, -0.35f, 0f, 0.25f, -0.6f, 0.14f),
            ["home"] = p => Triangle(p, 0f, 0.9f, -0.95f, 0.05f, 0.95f, 0.05f) || (Mathf.Abs(p.x) < 0.65f && p.y < 0.1f && p.y > -0.8f && !(Mathf.Abs(p.x) < 0.2f && p.y < -0.2f)),
            ["food"] = p => Line(p, 0f, -0.9f, 0f, 0.3f, 0.06f) || Oval(p, 0f, 0.7f, 0.14f, 0.24f) || Grain(p, 0.35f) || Grain(p, 0f) || Grain(p, -0.35f),
            ["water"] = p => Oval(p, 0f, -0.25f, 0.56f, 0.56f) || Triangle(p, 0f, 0.95f, -0.5f, 0f, 0.5f, 0f),
            ["wood"] = p => (Mathf.Abs(p.x + 0.15f) < 0.6f && Mathf.Abs(p.y) < 0.34f) || (Oval(p, 0.5f, 0f, 0.24f, 0.36f) && !(Oval(p, 0.5f, 0f, 0.15f, 0.24f) && !Oval(p, 0.5f, 0f, 0.07f, 0.12f))) || Line(p, -0.3f, 0.3f, -0.1f, 0.7f, 0.1f),
            ["stone"] = p => Mathf.Abs(p.x) * 0.8f + Mathf.Abs(p.y + 0.1f) < 0.8f && p.y > -0.6f && p.y < 0.5f && !Line(p, -0.1f, 0.5f, 0.1f, 0f, 0.04f) && !Line(p, 0.1f, 0f, 0.5f, -0.2f, 0.04f),
            ["sand"] = p => (p.y > -0.7f && p.y < 0.55f - Mathf.Abs(p.x) * 1.35f) || (p.y > -0.7f && p.y < 0.05f - Mathf.Abs(p.x - 0.5f) * 1.5f),
            ["bars"] = p => Bar(p, -0.42f, -0.45f) || Bar(p, 0.42f, -0.45f) || Bar(p, 0f, 0.15f),
            ["pick"] = p => Line(p, -0.6f, -0.75f, 0.3f, 0.35f, 0.1f) || (Ring(p + new Vector2(0.35f, 0.45f), 1.1f, 0.1f) && p.x > -0.4f && p.y > -0.3f && p.x + p.y > 0.2f),
            ["flask"] = p => (Mathf.Abs(p.x) < 0.17f && p.y > 0f && p.y < 0.8f) || (Mathf.Abs(p.x) < 0.28f && Mathf.Abs(p.y - 0.8f) < 0.08f) || (p.y <= 0.2f && p.y > -0.8f && Mathf.Abs(p.x) < 0.17f + (0.2f - p.y) * 0.55f && !(p.y > -0.3f && p.y < 0.05f && Mathf.Abs(p.x) < (0.2f - p.y) * 0.55f)),
            ["law"] = p => Line(p, 0f, -0.75f, 0f, 0.75f, 0.06f) || Line(p, -0.7f, 0.5f, 0.7f, 0.5f, 0.06f) || Line(p, -0.4f, -0.8f, 0.4f, -0.8f, 0.07f) || Pan(p, -0.62f) || Pan(p, 0.62f),
            ["dove"] = p => Oval(p, 0f, -0.1f, 0.5f, 0.22f) || Oval(p, 0.48f, 0.12f, 0.18f, 0.16f) || Triangle(p, -0.1f, -0.05f, 0.25f, 0f, -0.35f, 0.75f) || Triangle(p, -0.4f, -0.1f, -0.95f, 0.15f, -0.9f, -0.35f) || Triangle(p, 0.6f, 0.16f, 0.6f, 0.02f, 0.82f, 0.08f),
            ["paper"] = p => Box(p, 0.7f, 0.85f) && !(p.y > 0.35f && p.y < 0.6f && Mathf.Abs(p.x) < 0.5f) && !(p.x < -0.05f && p.x > -0.5f && p.y < 0.15f && p.y > -0.6f) && !(p.x > 0.08f && p.x < 0.5f && p.y < 0.15f && p.y > -0.6f && Mathf.Repeat(p.y, 0.25f) < 0.12f),
            ["fire"] = p => Oval(p, 0f, -0.35f, 0.5f, 0.5f) || Triangle(p, 0.1f, 0.95f, -0.48f, -0.25f, 0.45f, -0.2f) || Triangle(p, -0.45f, 0.45f, -0.5f, -0.35f, 0f, -0.3f),
            ["swords"] = p => Line(p, -0.5f, -0.5f, 0.75f, 0.8f, 0.1f) || Line(p, 0.5f, -0.5f, -0.75f, 0.8f, 0.1f) || Line(p, -0.75f, -0.3f, -0.3f, -0.75f, 0.09f) || Line(p, 0.75f, -0.3f, 0.3f, -0.75f, 0.09f) || Line(p, -0.5f, -0.5f, -0.75f, -0.8f, 0.11f) || Line(p, 0.5f, -0.5f, 0.75f, -0.8f, 0.11f),
            ["next"] = p => Triangle(p, -0.65f, 0.65f, -0.65f, -0.65f, 0.35f, 0f) || (Mathf.Abs(p.x - 0.55f) < 0.13f && Mathf.Abs(p.y) < 0.65f),
            ["bolt"] = p => Triangle(p, 0.25f, 0.95f, -0.6f, -0.12f, 0.12f, -0.02f) || Triangle(p, -0.25f, -0.95f, 0.6f, 0.12f, -0.12f, 0.02f),
            ["play"] = p => Triangle(p, -0.55f, 0.8f, -0.55f, -0.8f, 0.8f, 0f),
            ["pause"] = p => Mathf.Abs(Mathf.Abs(p.x) - 0.38f) < 0.2f && Mathf.Abs(p.y) < 0.75f,
            ["stop"] = p => Box(p, 0.68f, 0.68f),
            ["speed"] = p => (Ring(p + new Vector2(0f, 0.25f), 0.8f, 0.1f) && p.y > -0.45f) || Line(p, 0f, -0.25f, 0.38f, 0.22f, 0.1f) || Oval(p, 0f, -0.25f, 0.17f, 0.17f),
            ["gear"] = p => p.magnitude > 0.27f && p.magnitude < 0.6f + 0.27f * Mathf.Clamp01(3f * Mathf.Cos(Mathf.Atan2(p.y, p.x) * 8f) + 0.5f),
            ["help"] = p => Ring(p, 0.82f, 0.09f) || (Ring(p - new Vector2(0f, 0.22f), 0.26f, 0.09f) && !(p.x < 0f && p.y < 0.2f)) || Line(p, 0f, -0.05f, 0f, -0.2f, 0.09f) || Oval(p, 0f, -0.46f, 0.11f, 0.11f),
            ["pencil"] = p => Line(p, -0.4f, -0.4f, 0.55f, 0.55f, 0.2f) || Triangle(p, -0.85f, -0.85f, -0.62f, -0.3f, -0.3f, -0.62f),
            ["hand"] = p => Line(p, -0.1f, -0.2f, -0.1f, 0.75f, 0.14f) || Line(p, 0.15f, -0.2f, 0.15f, 0.2f, 0.13f) || Line(p, 0.38f, -0.2f, 0.38f, 0.12f, 0.12f) || Line(p, 0.58f, -0.25f, 0.58f, 0f, 0.11f)
                            || Line(p, -0.62f, -0.05f, -0.25f, -0.5f, 0.13f) || Oval(p, 0.17f, -0.5f, 0.5f, 0.4f),
            ["expand"] = p => Corner(p, 1f, 1f) || Corner(p, -1f, 1f) || Corner(p, 1f, -1f) || Corner(p, -1f, -1f),
            ["paint"] = p => (Mathf.Abs(p.x + 0.12f) + Mathf.Abs(p.y + 0.05f) < 0.72f && !(Mathf.Abs(p.x + 0.12f) + Mathf.Abs(p.y + 0.05f) < 0.5f && p.y > -0.05f)) || Line(p, -0.45f, 0.85f, -0.1f, 0.5f, 0.09f) || Oval(p, 0.74f, -0.5f, 0.15f, 0.24f),
            ["redo"] = p => Shape("undo", new Vector2(-p.x, p.y)),
            ["disk"] = p => Box(p, 0.8f, 0.8f) && !(p.x > 0.5f && p.y > 1.3f - p.x) && !(Mathf.Abs(p.x + 0.05f) < 0.42f && p.y > 0.22f && p.y < 0.66f) && !(new Vector2(p.x, p.y + 0.35f).magnitude < 0.24f),
            ["bank"] = p => Triangle(p, 0f, 0.9f, -0.9f, 0.3f, 0.9f, 0.3f) || (Mathf.Abs(p.x) < 0.85f && p.y < -0.62f && p.y > -0.85f)
                            || (p.y < 0.2f && p.y > -0.55f && (Mathf.Abs(Mathf.Abs(p.x) - 0.6f) < 0.12f || Mathf.Abs(p.x) < 0.12f)),
            ["base"] = p => (Mathf.Abs(p.x) < 0.8f && p.y < 0.3f && p.y > -0.75f && !(Mathf.Abs(p.x) < 0.2f && p.y < -0.2f))
                            || (p.y >= 0.3f && p.y < 0.7f && Mathf.Abs(p.x) < 0.8f && Mathf.Repeat(p.x + 0.8f, 0.64f) < 0.32f),
            ["hospital"] = p => (Mathf.Abs(p.x) < 0.27f && Mathf.Abs(p.y) < 0.8f) || (Mathf.Abs(p.y) < 0.27f && Mathf.Abs(p.x) < 0.8f),
            ["coin"] = p => Ring(p, 0.78f, 0.1f) || (Mathf.Abs(p.x) < 0.09f && Mathf.Abs(p.y) < 0.6f)
                            || (Ring(p - new Vector2(0f, 0.2f), 0.2f, 0.08f) && !(p.x > 0f && p.y < 0.2f)) || (Ring(p + new Vector2(0f, 0.2f), 0.2f, 0.08f) && !(p.x < 0f && p.y > -0.2f)),
            ["people"] = p => Oval(p, 0f, 0.42f, 0.32f, 0.36f) || (Oval(p, 0f, -0.8f, 0.68f, 0.75f) && p.y > -0.8f),
            ["clock"] = p => Ring(p, 0.78f, 0.1f) || Line(p, 0f, 0f, 0f, 0.5f, 0.08f) || Line(p, 0f, 0f, 0.35f, -0.15f, 0.08f),
            ["sound"] = p => Box(p + new Vector2(0.6f, 0f), 0.22f, 0.26f) || (p.x > -0.6f && p.x < 0.02f && Mathf.Abs(p.y) < 0.45f + p.x * 0.75f + 0.22f)
                             || (p.x > 0.1f && Mathf.Abs(p.y) < p.x + 0.1f && (Ring(p, 0.42f, 0.08f) || Ring(p, 0.76f, 0.08f))),
            ["music"] = p => Oval(p, -0.5f, -0.6f, 0.28f, 0.21f) || Oval(p, 0.42f, -0.42f, 0.28f, 0.21f) || Line(p, -0.29f, -0.6f, -0.29f, 0.55f, 0.08f) || Line(p, 0.63f, -0.42f, 0.63f, 0.73f, 0.08f)
                             || (p.x > -0.36f && p.x < 0.71f && Mathf.Abs(p.y - 0.6f - p.x * 0.196f) < 0.17f),
            ["off"] = p => Line(p, -0.75f, -0.75f, 0.75f, 0.75f, 0.11f),
            ["diamond"] = p => Mathf.Abs(p.x) / 0.6f + Mathf.Abs(p.y) < 0.95f,
            ["ship"] = p => (p.y < -0.1f && p.y > -0.6f && Mathf.Abs(p.x) < 1.05f + p.y * 0.55f - 0.1f) || (Mathf.Abs(p.x + 0.1f) < 0.35f && p.y >= -0.1f && p.y < 0.25f) || Line(p, 0f, 0.2f, 0f, 0.75f, 0.08f),
            ["moon"] = p => p.magnitude < 0.82f && (p - new Vector2(0.38f, 0.2f)).magnitude > 0.68f,
            ["city"] = p => (p.x > -0.85f && p.x < -0.3f && p.y > -0.8f && p.y < 0.15f) || (p.x > -0.2f && p.x < 0.3f && p.y > -0.8f && p.y < 0.85f && !(Mathf.Abs(p.x - 0.05f) < 0.08f && Mathf.Repeat(p.y, 0.4f) < 0.2f)) || (p.x > 0.4f && p.x < 0.85f && p.y > -0.8f && p.y < 0.4f),
            ["snow"] = p => Line(p, 0f, -0.85f, 0f, 0.85f, 0.08f) || Line(p, -0.74f, -0.42f, 0.74f, 0.42f, 0.08f) || Line(p, -0.74f, 0.42f, 0.74f, -0.42f, 0.08f) || Ring(p, 0.42f, 0.06f),
            ["north"] = p => Triangle(p, 0f, 0.9f, -0.32f, 0.02f, 0.32f, 0.02f),
            ["south"] = p => Triangle(p, 0f, -0.9f, -0.32f, -0.02f, 0.32f, -0.02f),
            ["cloud"] = p => Oval(p, -0.4f, -0.15f, 0.42f, 0.36f) || Oval(p, 0.1f, 0.15f, 0.46f, 0.46f) || Oval(p, 0.5f, -0.18f, 0.38f, 0.33f) || (Mathf.Abs(p.x) < 0.5f && p.y < 0f && p.y > -0.5f),
            ["shield"] = p => Mathf.Abs(p.x) < 0.68f && p.y < 0.75f && p.y > -0.85f + Mathf.Pow(Mathf.Abs(p.x) / 0.68f, 2.2f) * 1.05f && !(Mathf.Abs(p.x) < 0.07f && p.y > -0.5f && p.y < 0.5f) && !(Mathf.Abs(p.y - 0.14f) < 0.07f && Mathf.Abs(p.x) < 0.42f),
            ["spear"] = p => Line(p, -0.7f, -0.8f, 0.4f, 0.45f, 0.09f) || Triangle(p, 0.75f, 0.85f, 0.2f, 0.5f, 0.5f, 0.24f),
            ["bow"] = p => (Ring(p + new Vector2(0.35f, 0f), 0.85f, 0.09f) && p.x > -0.15f) || Line(p, -0.12f, 0.8f, -0.12f, -0.8f, 0.05f) || Line(p, -0.75f, 0f, 0.7f, 0f, 0.06f) || Triangle(p, 0.95f, 0f, 0.6f, 0.2f, 0.6f, -0.2f),
            ["horse"] = p => Line(p, -0.35f, -0.75f, -0.28f, -0.05f, 0.3f) || Line(p, -0.2f, -0.1f, 0.05f, 0.45f, 0.3f) || Line(p, 0.1f, 0.42f, 0.62f, 0.08f, 0.2f) || Triangle(p, -0.12f, 0.6f, 0.02f, 0.98f, 0.24f, 0.62f),
            ["gun"] = p => (Ring(p + new Vector2(0.25f, 0.35f), 0.38f, 0.1f)) || Line(p, -0.6f, -0.05f, 0.72f, 0.52f, 0.19f) || Line(p, -0.3f, -0.3f, -0.9f, -0.72f, 0.09f) || Oval(p, -0.25f, -0.35f, 0.1f, 0.1f),
            ["tank"] = p => (Mathf.Abs(p.y + 0.42f) < 0.24f && Mathf.Abs(p.x) < 0.9f - Mathf.Abs(p.y + 0.42f) * 0.7f && !(Mathf.Abs(p.y + 0.42f) < 0.09f && Mathf.Repeat(p.x + 0.8f, 0.32f) < 0.17f && Mathf.Abs(p.x) < 0.72f)) || (Mathf.Abs(p.x + 0.1f) < 0.42f && p.y > -0.12f && p.y < 0.35f) || Line(p, 0.3f, 0.14f, 0.92f, 0.24f, 0.07f),
            ["bomb"] = p => Oval(p, 0f, -0.25f, 0.34f, 0.6f) || Triangle(p, 0f, 0.2f, -0.42f, 0.82f, 0.42f, 0.82f) && !(Mathf.Abs(p.x) < 0.07f && p.y > 0.45f),
            ["dot"] = p => p.magnitude < 0.95f,
            ["glow"] = p => p.magnitude < 1f,
            ["turn"] = p => Mathf.Abs(p.x) < 0.8f && Mathf.Abs(p.y) < 0.8f && Mathf.Repeat(p.x - p.y, 0.8f) < 0.35f,
            ["reset"] = p => (Ring(p, 0.62f, 0.12f) && !(p.x > 0.1f && p.y > 0.1f)) || Triangle(p, 0.02f, 0.98f, 0.02f, 0.28f, 0.55f, 0.63f),
            ["save"] = p => (Mathf.Abs(p.x) < 0.12f && p.y > -0.2f && p.y < 0.85f) || Triangle(p, -0.45f, 0.05f, 0.45f, 0.05f, 0f, -0.45f) || (Mathf.Abs(p.x) < 0.8f && p.y > -0.85f && p.y < -0.62f),
        };

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t) && t != null) return t;
            if (!shapes.TryGetValue(name, out var shape)) return Texture2D.whiteTexture;

            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int hits = 0; // several samples per pixel make smooth edges
                    for (int s = 0; s < Samples * Samples; s++)
                    {
                        var p = new Vector2(x + (s % Samples + 0.5f) / Samples, y + (s / Samples + 0.5f) / Samples) / Size * 2f - Vector2.one;
                        if (shape(p)) hits++;
                    }
                    float alpha = hits / (float)(Samples * Samples);
                    if (name == "glow") // a soft round light, for explosions and missile trails
                    {
                        float far = (new Vector2(x + 0.5f, y + 0.5f) / Size * 2f - Vector2.one).magnitude;
                        alpha = Mathf.Pow(Mathf.Clamp01(1f - far), 1.5f);
                    }
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, alpha);
                }
            t.SetPixels(pixels);
            t.Apply();
            cache[name] = t;
            return t;
        }

        private static bool Shape(string name, Vector2 p) => shapes[name](p);

        // An arrow from the middle to a corner.
        private static bool Corner(Vector2 p, float x, float y)
        {
            p = new Vector2(p.x * x, p.y * y);
            return Line(p, 0.25f, 0.25f, 0.65f, 0.65f, 0.09f) || Line(p, 0.35f, 0.75f, 0.75f, 0.75f, 0.1f) || Line(p, 0.75f, 0.35f, 0.75f, 0.75f, 0.1f);
        }

        private static bool Line(Vector2 p, float ax, float ay, float bx, float by, float half)
        {
            Vector2 a = new Vector2(ax, ay), d = new Vector2(bx, by) - a;
            float along = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (p - a - d * along).magnitude < half;
        }

        private static bool Grain(Vector2 p, float y) => Line(p, 0.08f, y - 0.1f, 0.4f, y + 0.18f, 0.1f) || Line(p, -0.08f, y - 0.1f, -0.4f, y + 0.18f, 0.1f);
        private static bool Bar(Vector2 p, float x, float y) => p.y > y - 0.25f && p.y < y + 0.25f && Mathf.Abs(p.x - x) < 0.36f - (p.y - y) * 0.35f;
        private static bool Pan(Vector2 p, float x) => Line(p, x, 0.5f, x - 0.26f, -0.1f, 0.04f) || Line(p, x, 0.5f, x + 0.26f, -0.1f, 0.04f) || (Oval(p, x, -0.1f, 0.32f, 0.26f) && p.y < -0.08f);

        private static bool Ring(Vector2 p, float radius, float half) => Mathf.Abs(p.magnitude - radius) < half;
        private static bool Box(Vector2 p, float halfWidth, float halfHeight) => Mathf.Abs(p.x) < halfWidth && Mathf.Abs(p.y) < halfHeight;
        private static bool Oval(Vector2 p, float x, float y, float rx, float ry) => (p.x - x) * (p.x - x) / (rx * rx) + (p.y - y) * (p.y - y) / (ry * ry) < 1f;

        private static bool Triangle(Vector2 p, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (p.x - bx) * (ay - by) - (ax - bx) * (p.y - by);
            float d2 = (p.x - cx) * (by - cy) - (bx - cx) * (p.y - cy);
            float d3 = (p.x - ax) * (cy - ay) - (cx - ax) * (p.y - ay);
            bool negative = d1 < 0f || d2 < 0f || d3 < 0f, positive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(negative && positive);
        }

        private static bool Star(Vector2 p)
        {
            const float part = Mathf.PI / 5f;
            float angle = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.x, p.y) + part, 2f * part) - part);
            var q = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * p.magnitude;
            // Inside the line from the tip (0, 0.95) to the inner corner.
            Vector2 tip = new Vector2(0f, 0.95f), inner = new Vector2(Mathf.Sin(part), Mathf.Cos(part)) * 0.42f;
            Vector2 edge = inner - tip, to = q - tip;
            return edge.x * to.y - edge.y * to.x < 0f;
        }
    }
}
