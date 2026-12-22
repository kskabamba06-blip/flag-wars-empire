using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Wars
{
    /// <summary>Draws the flag troops, missiles, ships and smoke of a live war. Call it from OnGUI, only for the Repaint event.</summary>
    public static class WarDrawing
    {
        public static void Draw(LiveWar war, MapLabels labels, Camera cam, Color red, Color blue, bool numbers = true)
        {
            WarSound.Hear(war, labels, cam);
            bool solid = MapStage.On; // soldiers, tanks, ships and missiles in 3D; here only their flags
            if (solid) MapStage.AddWar(war, red, blue, labels.Year);
            float perDegree = Screen.height / (2f * cam.orthographicSize) / Ui.Scale;
            float size = Mathf.Clamp(perDegree * 0.55f, 9f, 20f);
            if (numbers) DrawNumbers(war, labels, cam, red, blue, perDegree, size); // first, so the armies are always on top

            if (solid) size *= 0.62f;
            foreach (var u in war.Units)
            {
                if (!labels.OnScreen(cam, solid ? MapStage.PlaceOf(u) : u.At, out Vector2 p, solid ? MapStage.FlagHigh : 0f)) continue;
                var flag = FlagLibrary.Get(u.Of.Nation.Flag);
                var r = new Rect(p.x - size * 0.8f, p.y - size / 2f, size * 1.6f, size);
                Color Faded(Color c) { c.a *= u.Seen; return c; }
                if (solid) { r.x = p.x + 1f; UiBatch.Box(new Rect(p.x - 2f, r.y - 2f, 2f, size + 9f), Faded(new Color(0.16f, 0.13f, 0.1f, 0.95f))); }
                UiBatch.Box(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Faded(Edge(u.Of)));
                UiBatch.Box(r, Faded(flag != null ? Color.white : u.Of.Nation.Color), flag);
            }
            UiBatch.SendFlags();
            GUI.color = Color.white;
            if (solid) return;

            foreach (var s in war.Shots) DrawShot(labels, cam, s, perDegree, s.From.Side == 0 ? red : blue, war.Old);
            foreach (var b in war.Blasts)
            {
                if (!labels.OnScreen(cam, b.At, out Vector2 p)) continue;
                float t = b.Age / 1.6f, big = (b.Big ? 34f : 20f) * Mathf.Clamp(perDegree / 14f, 0.7f, 2f);
                float smoke = big * (0.8f + t * 1.4f), fire = big * (1.5f - t);
                if (war.Old) // only dust
                {
                    smoke *= 0.75f;
                    Ui.Icon(new Rect(p.x - smoke, p.y - smoke - t * 8f, smoke * 2f, smoke * 2f), "glow", new Color(0.6f, 0.5f, 0.36f, 0.7f * (1f - t)));
                    continue;
                }
                Ui.Icon(new Rect(p.x - smoke, p.y - smoke - t * 14f, smoke * 2f, smoke * 2f), "glow", new Color(0.12f, 0.11f, 0.1f, 0.75f * (1f - t)));
                if (t < 0.6f) Ui.Icon(new Rect(p.x - fire, p.y - fire, fire * 2f, fire * 2f), "glow", new Color(1f, 0.55f, 0.15f, 1f - t / 0.6f));
                if (t < 0.25f) Ui.Icon(new Rect(p.x - fire / 2f, p.y - fire / 2f, fire, fire), "glow", new Color(1f, 1f, 0.85f, 1f));
            }
        }

        private static Color Edge(Fighter f) => FlagLibrary.IsBlack(f.Nation.Flag) ? new Color(0.86f, 0.86f, 0.84f, 0.95f) : new Color(0.03f, 0.03f, 0.04f, 0.9f);

        // How many troops each country has. The number stands near its biggest group of armies, a little behind the front, on its
        // own land and where it covers no army. It stays there until something comes in the way.
        private static void DrawNumbers(LiveWar war, MapLabels labels, Camera cam, Color red, Color blue, float perDegree, float size)
        {
            var busy = new List<Rect>(); // where armies and other numbers already are
            var seen = new Dictionary<Fighter, List<LiveWar.Unit>>();
            foreach (var u in war.Units)
            {
                if (!labels.OnScreen(cam, u.At, out Vector2 p)) continue;
                busy.Add(new Rect(p.x - size * 0.8f - 2f, p.y - size / 2f - 2f, size * 1.6f + 4f, size + 4f));
                if (MapStage.On && labels.OnScreen(cam, u.At, out Vector2 q, MapStage.FlagHigh)) busy.Add(new Rect(q.x - 3f, q.y - size * 0.31f - 3f, size + 6f, size * 0.62f + 6f)); // its flag
                if (u.Seen < 0.5f) continue;
                if (!seen.TryGetValue(u.Of, out var armies)) seen[u.Of] = armies = new List<LiveWar.Unit>();
                armies.Add(u);
            }

            float near = 130f / perDegree; // in degrees
            foreach (var pair in seen)
            {
                var f = pair.Key;
                string text = f.Active.ToString("N0", CultureInfo.InvariantCulture);
                float wide = text.Length * 10f + 48f;

                LiveWar.Unit best = null;
                int most = -1;
                foreach (var u in pair.Value)
                {
                    int n = u == f.Carrier ? 2 : 0; // it only goes to another group when that one is clearly bigger
                    foreach (var other in pair.Value)
                        if ((other.At - u.At).sqrMagnitude < near * near) n++;
                    if (n <= most) continue;
                    most = n;
                    best = u;
                }
                f.Carrier = best;
                Vector2 middle = Vector2.zero, away = Vector2.zero;
                int count = 0;
                foreach (var u in pair.Value)
                    if ((u.At - best.At).sqrMagnitude < near * near) { middle += u.At; count++; }
                middle /= count;

                bool Fits(Vector2 at, bool whole)
                {
                    if (!war.Holds(f, at) || !labels.OnScreen(cam, at, out Vector2 p)) return false;
                    var end = new Vector2(wide / 2f / perDegree, 0f);
                    if (whole && (!war.Holds(f, at + end) || !war.Holds(f, at - end) || p.y < 95f || p.y > Ui.Height - 120f)) return false;
                    var place = new Rect(p.x - wide / 2f, p.y - 13f, wide, 26f);
                    return !busy.Exists(r => r.Overlaps(place));
                }

                bool stays = f.NumberAt is Vector2 old && Mathf.Abs(f.NumberZoom / perDegree - 1f) < 0.05f
                             && (old - middle).magnitude * perDegree < 220f && Fits(old, f.NumberWhole);
                if (!stays)
                {
                    f.NumberAt = null;
                    if (Time.unscaledTime < f.NumberWait) continue;
                    foreach (var u in war.Units)
                        if (u.Of.Side != f.Side && (u.At - middle).sqrMagnitude < 4f * near * near) away += middle - u.At;
                    Vector2 start = middle + away.normalized * ((size * 2.5f + 30f) / perDegree);
                    for (int i = 0; i < 240 && f.NumberAt == null; i++) // round and round, a little farther each time
                    {
                        float far = 14f * Mathf.Sqrt(i % 120) / perDegree, turn = i % 120 * 2.4f;
                        Vector2 at = start + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
                        if (Fits(at, i < 120)) f.NumberAt = at;
                        f.NumberWhole = i < 120;
                    }
                    f.NumberZoom = perDegree;
                    if (f.NumberAt == null) { f.NumberWait = Time.unscaledTime + 0.4f; continue; }
                }
                labels.OnScreen(cam, f.NumberAt.Value, out Vector2 middleOf);
                var box = new Rect(middleOf.x - wide / 2f, middleOf.y - 13f, wide, 26f);
                busy.Add(box);
                Plate(box, f, text, f.Side == 0 ? red : blue);
            }
        }

        // White on black with the flag and the colour of the side around it, so that it can be read on every ground and over every army.
        private static void Plate(Rect box, Fighter f, string text, Color team)
        {
            Ui.Round(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), team);
            Ui.Round(box, new Color(0.06f, 0.07f, 0.1f, 1f));
            var flag = FlagLibrary.Get(f.Nation.Flag);
            var place = new Rect(box.x + 7f, box.y + 6f, 23f, 14f);
            Ui.Fill(new Rect(place.x - 1f, place.y - 1f, place.width + 2f, place.height + 2f), Edge(f));
            if (flag != null) GUI.DrawTexture(place, flag, ScaleMode.StretchToFill); else Ui.Fill(place, f.Nation.Color);
            Ui.MapText(new Rect(box.x + 32f, box.y, box.width - 36f, box.height), text, 18, 1f, Color.white);
        }

        private static void DrawShot(MapLabels labels, Camera cam, LiveWar.Shot s, float perDegree, Color team, bool old)
        {
            if (!labels.OnScreen(cam, s.Start, out Vector2 a) || !labels.OnScreen(cam, s.End, out Vector2 b)) return;
            Color color = Color.Lerp(team, Color.white, 0.35f);
            if (s.March) // soldiers on their way to land that no border or sea joins to theirs
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, Mathf.Clamp01(s.T * 1.2f - i * 0.1f));
                    Ui.Fill(new Rect(p.x - 10f, p.y - 7f, 20f, 14f), Edge(s.From));
                    var flag = FlagLibrary.Get(s.From.Nation.Flag);
                    if (flag != null) GUI.DrawTexture(new Rect(p.x - 8f, p.y - 5f, 16f, 10f), flag, ScaleMode.StretchToFill);
                    else Ui.Fill(new Rect(p.x - 8f, p.y - 5f, 16f, 10f), s.From.Nation.Color);
                }
                return;
            }
            if (s.Ship)
            {
                Vector2 p = Vector2.Lerp(a, b, s.T);
                for (int i = 1; i < 8; i++)
                {
                    Vector2 q = Vector2.Lerp(a, b, Mathf.Max(0f, s.T - i * 0.02f));
                    Ui.Icon(new Rect(q.x - 4f, q.y - 4f, 8f, 8f), "glow", new Color(1f, 1f, 1f, 0.5f - i * 0.06f));
                }
                Ui.Icon(new Rect(p.x - 15f, p.y - 15f, 30f, 30f), "ship", new Color(0f, 0f, 0f, 0.8f));
                Ui.Icon(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), "ship", color);
                return;
            }
            Vector2 top = (a + b) / 2f + Vector2.down * (b - a).magnitude * 0.45f; // y goes down on the screen, so this is up
            if (old) // a cloud of arrows
            {
                for (int i = 0; i < 9; i++)
                {
                    float t = s.T * 1.25f - i % 3 * 0.06f - i * 0.012f;
                    if (t <= 0f || t >= 1f) continue;
                    var aside = new Vector2((i * 5 % 9 - 4) * 3f, (i * 7 % 9 - 4) * 3f);
                    Vector2 At(float u) => (1f - u) * (1f - u) * a + 2f * (1f - u) * u * top + u * u * b + aside;
                    Vector2 tip = At(t), tail = At(Mathf.Max(0f, t - 0.03f)), line = (tip - tail).normalized * 11f;
                    for (int k = 0; k < 6; k++)
                    {
                        Vector2 p = tip - line * (k / 5f);
                        Ui.Fill(new Rect(p.x - 1.2f, p.y - 1.2f, 2.4f, 2.4f), k == 0 ? new Color(0.95f, 0.95f, 0.98f) : new Color(0.16f, 0.1f, 0.05f, 0.95f));
                    }
                }
                return;
            }
            const int dots = 26;
            for (int i = dots; i >= 0; i--)
            {
                float t = s.T - i * 0.016f;
                if (t < 0f) continue;
                Vector2 p = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * top + t * t * b;
                float fade = 1f - i / (float)dots, size = 1.5f + 2.5f * fade;
                Ui.Icon(new Rect(p.x - size, p.y - size, size * 2f, size * 2f), "glow", new Color(1f, 1f, 1f, 0.75f * fade));
                if (i > 0) continue;
                Ui.Icon(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), "glow", color);
                Ui.Icon(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), "glow", Color.white);
            }
        }
    }
}
