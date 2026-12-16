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
        private readonly Dictionary<Texture2D, Texture2D> balls = new Dictionary<Texture2D, Texture2D>();
        private int builtShape = -1, citiesOf = int.MinValue;
        private List<City> cities;
        private readonly Dictionary<string, float> widths = new Dictionary<string, float>(); // of the cities' names
        private int widthsFor = -1;
        private readonly Dictionary<MapNation, int> landSeen = new Dictionary<MapNation, int>();

        public MapLabels(IMapScreen owner) => editor = owner;

        public void Clear()
        {
            foreach (var b in balls.Values)
                if (b != null) Object.Destroy(b);
            balls.Clear();
        }

        /// <summary>Call from OnGUI, only for the Repaint event.</summary>
        public void Draw(Camera cam)
        {
            FindSpots();
            taken.Clear();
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
                var r = new Rect(p.x - wide / 2f, p.y + dot * 0.5f, wide, letters + 6f);
                var whole = new Rect(r.x, p.y - dot, wide, r.yMax - p.y + dot);
                bool named = ShowNames && pixels > 22f;
                if (!named) whole = new Rect(p.x - dot, p.y - dot, dot * 2f, dot * 2f); // from far away only a dot
                if (IsTaken(whole)) continue;
                taken.Add(whole);
                Ui.Icon(new Rect(p.x - dot * 0.5f - 2f, p.y - dot * 0.5f - 2f, dot + 4f, dot + 4f), "dot", new Color(0.02f, 0.03f, 0.05f, 0.9f * clear));
                Ui.Icon(new Rect(p.x - dot * 0.5f, p.y - dot * 0.5f, dot, dot), "dot", c.Size == 3 ? new Color(1f, 0.86f, 0.42f, clear) : new Color(1f, 1f, 1f, clear));
                if (named) Ui.MapText(r, name, letters, clear);
            }
        }

        private void DrawProvinceNames(Camera cam, float pixels)
        {
            foreach (var region in editor.Map.Regions)
            {
                float width = region.Bounds.width * pixels;
                if (width < 70f || region.Owner.Regions.Count < 2 || editor.View.Names.IsQuiet(region.Owner) || !OnScreen(cam, region.Center, out Vector2 p)) continue;
                Ui.MapName.fontSize = 12;
                var size = Ui.Size(Ui.MapName, region.Name);
                var r = new Rect(p.x - size.x / 2f, p.y - size.y / 2f, size.x, size.y);
                if (size.x > width * 1.2f || IsTaken(r)) continue;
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
                if (BallFlags) DrawBall(p, h, flag);
                else Ui.Flag(p, h, flag);
            }

            if (string.IsNullOrEmpty(n.CapitalRegionId)) return;
            var capital = n.Regions.Find(x => x.Id == n.CapitalRegionId);
            if (capital == null || !OnScreen(cam, capital.Center, out Vector2 dot)) return;
            dot.y += n.Regions.Count == 1 ? h / 2f + 8f : 0f; // below the label when there is only one piece of land
            Ui.Fill(new Rect(dot.x - 6f, dot.y - 6f, 12f, 12f), Color.white);
            Ui.Fill(new Rect(dot.x - 4f, dot.y - 4f, 8f, 8f), new Color(0.85f, 0.1f, 0.1f));
        }

        private bool IsTaken(Rect r)
        {
            foreach (var t in taken)
                if (t.Overlaps(r)) return true;
            return false;
        }

        /// <summary>Where a longitude and latitude is on the screen, in the units of Ui. False when it can't be seen.</summary>
        public bool OnScreen(Camera cam, Vector2 lonLat, out Vector2 gui)
        {
            gui = Vector2.zero;
            if (!editor.View.Project(lonLat, out Vector2 world)) return false;
            Vector2 middle = cam.transform.position; // quicker than asking the camera, and there are hundreds of these
            float scale = Screen.height / (2f * cam.orthographicSize);
            var s = new Vector2(Screen.width / 2f + (world.x - middle.x) * scale, Screen.height / 2f + (world.y - middle.y) * scale);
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

        private void DrawBall(Vector2 centre, float size, Texture2D flag)
        {
            if (!balls.TryGetValue(flag, out var ball) || ball == null) balls[flag] = ball = MakeBall(flag);
            GUI.DrawTexture(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), ball);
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
                    float eye = Mathf.Min(Ellipse(dx + 0.3f, dy - 0.2f), Ellipse(dx - 0.3f, dy - 0.2f));
                    if (eye < 1f) c = eye < 0.82f ? Color.white : Color.black;
                    if (d > 0.9f) c = new Color(0.08f, 0.08f, 0.1f);
                    c.a = Mathf.Clamp01((1f - d) * n / 2f);
                    pixels[y * n + x] = c;
                }
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

        private static float Ellipse(float x, float y) => Mathf.Sqrt(x * x / (0.17f * 0.17f) + y * y / (0.22f * 0.22f));
    }
}
