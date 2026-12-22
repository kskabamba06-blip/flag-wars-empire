using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>A screen that shows an editable map: the map editor, or the game against bots.</summary>
    public interface IMapScreen
    {
        EditableMap Map { get; }
        MapEditorView View { get; }
        MapNation Selected { get; }
    }

    /// <summary>Small flags, capitals and province names drawn over the map editor's world. Bigger countries go first, and labels never overlap.</summary>
    public class MapLabels
    {
        public bool ShowNames = true, ShowFlags, BallFlags, ShowCities = true;

        private readonly IMapScreen editor;
        private readonly Dictionary<MapNation, Vector2> spots = new Dictionary<MapNation, Vector2>();
        private readonly Dictionary<MapNation, Rect> mainAreas = new Dictionary<MapNation, Rect>();
        private readonly List<MapNation> bySize = new List<MapNation>();
        private readonly List<Rect> taken = new List<Rect>();
        private readonly List<Vector2> names = new List<Vector2>(); // the slanted boxes of the big country names
        private readonly Dictionary<Texture2D, Texture2D> balls = new Dictionary<Texture2D, Texture2D>();
        private int builtShape = -1, citiesOf = int.MinValue;
        private List<City> cities;
        private readonly Dictionary<string, float> widths = new Dictionary<string, float>(); // of the cities' names
        private int widthsFor = -1;
        private readonly Dictionary<MapNation, int> landSeen = new Dictionary<MapNation, int>();

        public MapLabels(IMapScreen owner) => editor = owner;

        /// <summary>The year that the map shows.</summary>
        public int Year => editor.Map.Year;

        public void Clear()
        {
            foreach (var b in balls.Values)
                if (b != null) Object.Destroy(b);
            balls.Clear();
        }

        /// <summary>Call from OnGUI, only for the Repaint event.</summary>
        public void Draw(Camera cam)
        {
            UiBatch.Begin(); // hundreds of small names, drawn at once
            try { DrawAll(cam); }
            finally { UiBatch.End(); }
        }

        private void DrawAll(Camera cam)
        {
            FindSpots();
            taken.Clear();
            if (ShowNames) editor.View.Names.Covered(names); else names.Clear();
            float pixels = Screen.height / (2f * cam.orthographicSize) / Ui.Scale; // per degree
            if (editor.View.Globe) pixels *= MapEditorView.GlobeRadius * Mathf.Deg2Rad;

            if (editor.Selected != null) DrawNation(cam, editor.Selected, pixels, ShowFlags);
            foreach (var n in bySize)
                if (n != editor.Selected) DrawNation(cam, n, pixels, false);

            if (ShowCities) DrawCities(cam, pixels);
            if (editor.Map.HasProvinces && editor.View.ShowProvinces && ShowNames && pixels > 60f) DrawProvinceNames(cam, pixels);
        }

        // The great cities show first, and smaller ones when you come closer.
        private void DrawCities(Camera cam, float pixels)
        {
            if (citiesOf != editor.Map.Year)
            {
                citiesOf = editor.Map.Year;
                cities = Cities.In(citiesOf);
                EarthBackdrop.CityLights = EarthBackdrop.LightsIn(citiesOf);
            }
            foreach (var c in cities)
            {
                float from = c.Size == 3 ? 13f : c.Size == 2 ? 26f : 44f;
                if (pixels < from || !OnScreen(cam, c.At, out Vector2 p)) continue;
                float clear = Mathf.Clamp01((pixels - from) / (from * 0.3f) + 0.2f), dot = c.Size == 3 ? 9f : c.Size == 2 ? 7.5f : 6f;
                string name = c.NameIn(citiesOf);
                int letters = c.Size == 3 ? 14 : 12;
                Ui.MapName.fontSize = letters;
                if (widthsFor != Lang.Version) { widths.Clear(); widthsFor = Lang.Version; }
                if (!widths.TryGetValue(name, out float wide)) widths[name] = wide = Ui.Size(Ui.MapName, name).x + 6f;
                bool solid = MapStage.On && pixels > from * 1.15f; // from closer by it is a little 3D city
                float big = solid ? (c.Size == 3 ? 46f : c.Size == 2 ? 35f : 26f) * Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(from, from * 2.6f, pixels)) * Mathf.Lerp(1f, 1.9f, Mathf.InverseLerp(50f, 220f, pixels)) : 0f;
                var r = new Rect(p.x - wide / 2f, p.y + Mathf.Max(dot * 0.5f, big * 0.3f), wide, letters + 6f);
                float half = Mathf.Max(dot, big * 0.35f);
                var spot = new Rect(p.x - half, p.y - half, half * 2f, half * 2f);
                if (OnName(spot)) continue; // a country's name is more important: come closer and it makes room
                bool named = ShowNames && pixels > 22f;
                var whole = spot; // from far away only a dot
                if (named)
                {
                    for (int side = 0; ; side++) // below, above, right or left: where there is room
                    {
                        if (side == 1) r = new Rect(p.x - wide / 2f, p.y - half - letters - 8f, wide, letters + 6f);
                        else if (side == 2) r = new Rect(p.x + half + 2f, p.y - letters / 2f - 3f, wide, letters + 6f);
                        else if (side == 3) r = new Rect(p.x - half - wide - 2f, p.y - letters / 2f - 3f, wide, letters + 6f);
                        whole = Rect.MinMaxRect(Mathf.Min(spot.x, r.x), Mathf.Min(spot.y, r.y), Mathf.Max(spot.xMax, r.xMax), Mathf.Max(spot.yMax, r.yMax));
                        if (!IsTaken(whole) && !OnName(r)) break;
                        if (side < 3) continue;
                        named = false;
                        whole = spot;
                        break;
                    }
                    if (!named && c.Size < 3) continue;
                }
                if (IsTaken(whole)) continue;
                taken.Add(whole);
                if (solid) MapStage.AddCity(c, citiesOf, big);
                if (!solid) Ui.Icon(new Rect(p.x - dot * 0.5f - 2f, p.y - dot * 0.5f - 2f, dot + 4f, dot + 4f), "dot", new Color(0.02f, 0.03f, 0.05f, 0.9f * clear));
                if (!solid) Ui.Icon(new Rect(p.x - dot * 0.5f, p.y - dot * 0.5f, dot, dot), "dot", c.Size == 3 ? new Color(1f, 0.86f, 0.42f, clear) : new Color(1f, 1f, 1f, clear));
                if (named) Ui.MapText(r, name, letters, clear);
            }
        }

        private void DrawProvinceNames(Camera cam, float pixels)
        {
            Rect seen = Map3D.On ? Map3D.Seen(cam) : new Rect(-400f, -400f, 800f, 800f);
            int left = Application.isMobilePlatform ? 45 : 110; // every name costs time
            foreach (var region in editor.Map.Regions)
            {
                float width = region.Bounds.width * pixels;
                if (width < 84f || !seen.Contains(region.Center) || region.Owner.Regions.Count < 2 || editor.View.Names.IsQuiet(region.Owner) || !OnScreen(cam, region.Center, out Vector2 p)) continue;
                if (left-- <= 0) break;
                Ui.MapName.fontSize = 12;
                if (widthsFor != Lang.Version) { widths.Clear(); widthsFor = Lang.Version; }
                if (!widths.TryGetValue(region.Name, out float long1)) widths[region.Name] = long1 = Ui.Size(Ui.MapName, region.Name).x;
                var size = new Vector2(long1, 18f);
                var r = new Rect(p.x - size.x / 2f, p.y - size.y / 2f, size.x, size.y);
                if (size.x > width * 1.2f || IsTaken(r) || OnName(r)) continue;
                taken.Add(r);
                Ui.MapText(r, region.Name, 12, 0.75f);
            }
        }

        private void DrawNation(Camera cam, MapNation n, float pixels, bool always)
        {
            if (editor.View.Names.IsQuiet(n)) return; // at war: nothing may cover the armies
            float width = mainAreas.TryGetValue(n, out var area) ? area.width * pixels : 0f;
            if (!always && width < 20f) return;
            if (!spots.TryGetValue(n, out var spot) || !OnScreen(cam, spot, out Vector2 p)) return;

            var flag = ShowFlags || BallFlags ? FlagLibrary.Get(n.Flag) : null;
            float h = 0f;
            if (flag != null)
            {
                h = Mathf.Clamp(width * 0.16f, 14f, 46f) * (BallFlags ? 1.3f : 1f);
                var r = new Rect(p.x - h * 0.75f, p.y - h / 2f, h * 1.5f, h);
                if (!always && IsTaken(r)) return;
                taken.Add(r);
                if (BallFlags) DrawBall(p, h, flag, n, spot);
                else Ui.Flag(p, h, flag);
            }

            if (string.IsNullOrEmpty(n.CapitalRegionId)) return;
            var capital = n.Regions.Find(x => x.Id == n.CapitalRegionId);
            if (capital == null || !OnScreen(cam, capital.Center, out Vector2 dot)) return;
            dot.y += n.Regions.Count == 1 ? h / 2f + 8f : 0f; // below the label when there is only one piece of land
            Ui.Fill(new Rect(dot.x - 6f, dot.y - 6f, 12f, 12f), Color.white);
            Ui.Fill(new Rect(dot.x - 4f, dot.y - 4f, 8f, 8f), new Color(0.85f, 0.1f, 0.1f));
        }

        // Does this box touch one of the slanted names?
        private bool OnName(Rect r)
        {
            for (int i = 0; i + 3 < names.Count; i += 4)
            {
                Vector2 a = names[i], b = names[i + 1], c = names[i + 2], d = names[i + 3];
                if (Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x)) < r.x || Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)) > r.xMax || Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y)) < r.y || Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)) > r.yMax) continue;
                if (!Apart(b - a, a, d, r) && !Apart(d - a, a, b, r)) return true;
            }
            return false;
        }

        // Is there a gap between the name and the box, looking along this edge of the name?
        private static bool Apart(Vector2 edge, Vector2 one, Vector2 other, Rect r)
        {
            var across = new Vector2(-edge.y, edge.x);
            float p = Vector2.Dot(across, one), q = Vector2.Dot(across, other), low = Mathf.Min(p, q), high = Mathf.Max(p, q), least = float.MaxValue, most = float.MinValue;
            for (int k = 0; k < 4; k++)
            {
                float v = Vector2.Dot(across, new Vector2(k % 2 == 0 ? r.x : r.xMax, k < 2 ? r.y : r.yMax));
                least = Mathf.Min(least, v);
                most = Mathf.Max(most, v);
            }
            return most < low || least > high;
        }

        private bool IsTaken(Rect r)
        {
            foreach (var t in taken)
                if (t.Overlaps(r)) return true;
            return false;
        }

        /// <summary>Where a longitude and latitude is on the screen, in the units of Ui. False when it can't be seen.</summary>
        public bool OnScreen(Camera cam, Vector2 lonLat, out Vector2 gui, float above = 0f)
        {
            gui = Vector2.zero;
            if (!editor.View.Project(lonLat, out Vector2 world)) return false;
            if (!Map3D.Pixel(Map3D.At(world, above), out Vector2 s)) return false;
            gui = new Vector2(s.x / Ui.Scale, (Screen.height - s.y) / Ui.Scale);
            return gui.x > -60f && gui.y > 0f && gui.x < Ui.Width + 60f && gui.y < Ui.Height + 40f;
        }

        // The middle of each country's mainland, moved onto its own land if it falls in the sea or a neighbour.
        private void FindSpots()
        {
            if (builtShape == editor.Map.ShapeVersion) return;
            builtShape = editor.Map.ShapeVersion;
            bySize.Clear();
            foreach (var n in editor.Map.Nations)
            {
                bySize.Add(n);
                int land = n.Regions.Count; // in a war most countries still hold the same land as a moment ago
                foreach (var region in n.Regions) land = unchecked(land + region.GetHashCode() * 31);
                if (landSeen.TryGetValue(n, out int before) && before == land && spots.ContainsKey(n)) continue;
                landSeen[n] = land;
                var area = MapEditorView.MainArea(n);
                mainAreas[n] = area;

                Vector2 sum = Vector2.zero;
                float total = 0f;
                foreach (var region in n.Regions)
                {
                    if (!area.Contains(region.Center)) continue;
                    float weight = (float)region.AreaKm2 + 1f;
                    sum += region.Center * weight;
                    total += weight;
                }
                Vector2 middle = total > 0f ? sum / total : area.center;

                MapRegion nearest = null;
                bool inside = false;
                foreach (var region in n.Regions)
                {
                    if (region.Contains(middle)) { inside = true; break; }
                    if (nearest == null || (region.Center - middle).sqrMagnitude < (nearest.Center - middle).sqrMagnitude) nearest = region;
                }
                spots[n] = inside || nearest == null ? middle : nearest.Center;
            }
            bySize.Sort((a, b) => (mainAreas[b].width * mainAreas[b].height).CompareTo(mainAreas[a].width * mainAreas[a].height));
        }

        // ---------- Round flags with eyes ----------

        // Every ball is alive: it bobs and squashes, leans a little, blinks, looks at the mouse,
        // wobbles when the mouse touches it and jumps for joy when its country is picked.
        private void DrawBall(Vector2 centre, float size, Texture2D flag, MapNation n, Vector2 at3)
        {
            if (!balls.TryGetValue(flag, out var ball) || ball == null) balls[flag] = ball = MakeBall(flag);
            if (eyeWhite == null) eyeWhite = MakeEye();
            float t = Time.unscaledTime, ph = Phase(n);
            Vector2 mouse = Event.current != null ? Event.current.mousePosition : centre;
            bool picked = n == editor.Selected, touched = (mouse - centre).sqrMagnitude < size * size * 0.3f;

            float bob = Mathf.Sin(t * 2.2f + ph); // -1 down, 1 up
            float lift = bob * size * 0.05f;
            float squash = -bob * 0.05f; // wider when it lands
            if (picked)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 4.2f + ph));
                lift = hop * size * 0.35f;
                squash = hop < 0.25f ? (0.25f - hop) * 0.6f : -0.06f * hop;
            }
            float lean = Mathf.Sin(t * 1.3f + ph * 1.7f) * 5f;
            if (touched) lean += Mathf.Sin(t * 18f) * 12f;

            if (MapStage.On)
            {
                Vector2 to = mouse - centre;
                to = to.sqrMagnitude > 1f ? to.normalized * Mathf.Min(1f, to.magnitude / (size * 3f)) : Vector2.zero;
                float round = 3.2f + (ph % 1f) * 3f, blink = (t + ph * 3f) % round;
                MapStage.AddBall(flag, at3, size, lift, squash, lean, picked || blink >= 0.16f ? 1f : Mathf.Abs(blink / 0.08f - 1f), to, picked);
                return;
            }
            // a soft shadow stays on the ground
            float sw = size * (0.75f - lift / size * 0.4f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.28f * old.a);
            GUI.DrawTexture(new Rect(centre.x - sw / 2f, centre.y + size * 0.42f, sw, size * 0.16f), eyeWhite);
            GUI.color = old;

            float w = size * (1f + squash), h = size * (1f - squash);
            var body = new Rect(centre.x - w / 2f, centre.y + size / 2f - h - lift, w, h);
            var keep = GUI.matrix;
            GUIUtility.RotateAroundPivot(lean, new Vector2(body.center.x, body.yMax));
            GUI.DrawTexture(body, ball);

            // eyes: look toward the mouse, and blink now and then
            Vector2 look = mouse - body.center;
            look = look.sqrMagnitude > 1f ? look.normalized * Mathf.Min(1f, look.magnitude / (size * 3f)) : Vector2.zero;
            float cycle = 3.2f + (ph % 1f) * 3f, at = (t + ph * 3f) % cycle;
            float open = at < 0.16f ? Mathf.Abs(at / 0.08f - 1f) : 1f;
            if (picked) open = 1f;
            float ew = w * 0.17f, eh = h * 0.22f * Mathf.Max(0.12f, open);
            foreach (float side in new[] { -1f, 1f })
            {
                var e = new Vector2(body.center.x + side * w * 0.15f + look.x * w * 0.06f, body.center.y - h * 0.1f + look.y * h * 0.05f);
                GUI.DrawTexture(new Rect(e.x - ew / 2f, e.y - eh / 2f, ew, eh), eyeLine);
            }
            GUI.matrix = keep;
        }

        private static float Phase(MapNation n)
        {
            unchecked
            {
                int hsh = 17;
                foreach (char c in n.Id ?? n.Name ?? "") hsh = hsh * 31 + c;
                return (hsh & 0xffff) / 65535f * 6.283f;
            }
        }

        private static Texture2D eyeWhite, eyeLine;

        // A white oval with a black rim, and a plain soft disc (for the shadow).
        private static Texture2D MakeEye()
        {
            const int n = 48;
            eyeLine = new Texture2D(n, n) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var disc = new Texture2D(n, n) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * n / 2f);
                    eyeLine.SetPixel(x, y, (d < 0.78f ? Color.white : Color.black) * new Color(1f, 1f, 1f, 0f) + new Color(0f, 0f, 0f, a));
                    disc.SetPixel(x, y, new Color(1f, 1f, 1f, a * Mathf.Clamp01(1.2f - d)));
                }
            eyeLine.Apply(); disc.Apply();
            return disc;
        }

        private static Texture2D MakeBall(Texture2D flag)
        {
            const int n = 96;
            // Copy through a RenderTexture, because imported pictures can't be read directly.
            var copy = RenderTexture.GetTemporary(n, n, 0);
            Graphics.Blit(flag, copy);
            var before = RenderTexture.active;
            RenderTexture.active = copy;
            var t = new Texture2D(n, n) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            t.ReadPixels(new Rect(0, 0, n, n), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);

            var pixels = t.GetPixels();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = pixels[y * n + x];
                    if (d > 0.9f) c = new Color(0.08f, 0.08f, 0.1f);
                    c.a = Mathf.Clamp01((1f - d) * n / 2f);
                    pixels[y * n + x] = c;
                }
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

    }
}
