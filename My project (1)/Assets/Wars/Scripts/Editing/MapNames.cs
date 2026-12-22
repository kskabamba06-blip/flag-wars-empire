using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>
    /// Big country names lying on the map, turned and sized to fill each country. They are drawn in longitude and
    /// latitude like the land, so they zoom with the map and bend with the globe.
    /// </summary>
    public class MapNames : MonoBehaviour
    {
        private const int FontSize = 110;
        private const float Capital = FontSize * 0.75f; // about how tall a capital letter is
        private static readonly float[] Angles = { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 75f, -75f };

        // Size is the height of a capital letter, in degrees.
        private struct Spot { public Vector2 Middle; public float Angle, Size; public string Name; }
        private readonly Dictionary<string, float> wides = new Dictionary<string, float>(); // how wide the letters are

        private EditableMap map;
        private Font font, latin;
        private FontStyle thick = FontStyle.Bold;
        private int language;
        private Mesh mesh;
        private Material material;
        private RenderTexture letters;
        private MeshRenderer drawing;
        private readonly Dictionary<MapNation, List<Spot>> spots = new Dictionary<MapNation, List<Spot>>();
        private readonly List<MapNation> waiting = new List<MapNation>();
        private const int MostNames = 5; // for a country with land far apart
        private bool dirty;
        private MapNation looking; // whose name is looked at now, a little in every frame
        private IEnumerator<int> look;
        private List<Spot> lookFound;
        private bool written = true;
        private float writeAt;
        private readonly HashSet<MapNation> quiet = new HashSet<MapNation>();

        public bool Visible { set { if (drawing != null) drawing.enabled = value; } }

        public void Build(EditableMap source)
        {
            map = source;
            latin = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Roboto", "Helvetica", "Noto Sans" }, FontSize);
            UseLanguage();
            Font.textureRebuilt += OnFontRebuilt;
            mesh = new Mesh { name = "Country names", indexFormat = IndexFormat.UInt32 };
            material = new Material(Shader.Find("Wars/MapText")) { name = "Country names" };
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            drawing = gameObject.AddComponent<MeshRenderer>();
            drawing.sharedMaterial = material;
            drawing.sortingOrder = 5;
        }

        // Arabic names need another font.
        private void UseLanguage()
        {
            language = Lang.Version;
            font = Lang.RightToLeft ? Lang.ArabicFont(true) : latin;
            thick = Lang.RightToLeft ? FontStyle.Normal : FontStyle.Bold;
        }

        private static string Shown(MapNation n) => Lang.Shape(Lang.T(n.Name));

        private void OnFontRebuilt(Font f)
        {
            if (f == font) dirty = true;
        }

        /// <summary>Finds new places for these countries' names, or for all of them.</summary>
        public void Place(IEnumerable<MapNation> nations = null)
        {
            if (nations == null)
            {
                spots.Clear();
                waiting.Clear();
                look = null;
                looking = null;
            }
            foreach (var n in nations ?? map.Nations)
            {
                var found = new List<Spot>();
                foreach (int _ in FindSpots(n, map.Nations.IndexOf(n) + 1, found)) { }
                spots[n] = found;
                if (n == looking) { look = null; looking = null; }
            }
            dirty = true;
        }

        /// <summary>Finds a new place for this name in one of the next moments: one country at a time, so the game doesn't stop.</summary>
        public void PlaceSoon(MapNation n)
        {
            if (!waiting.Contains(n)) waiting.Add(n);
        }

        /// <summary>These countries' names are not drawn, so that nothing covers their armies in a war.</summary>
        public void Quiet(IEnumerable<MapNation> nations)
        {
            var now = new HashSet<MapNation>(nations);
            if (quiet.SetEquals(now)) return;
            quiet.Clear();
            quiet.UnionWith(now);
            dirty = true;
        }

        public bool IsQuiet(MapNation n) => quiet.Contains(n);

        /// <summary>For a country that has lost all its land.</summary>
        public void Hide(MapNation n)
        {
            waiting.Remove(n);
            if (n == looking) { look = null; looking = null; }
            if (spots.TryGetValue(n, out var s) && s[0].Size <= 0f) return;
            spots[n] = new List<Spot> { new Spot { Name = Shown(n) } };
            dirty = true;
        }

        /// <summary>Call when a name may have been typed.</summary>
        public void CheckNames()
        {
            var changed = new List<MapNation>();
            foreach (var n in map.Nations)
                if (!spots.TryGetValue(n, out var p) || p[0].Name != Shown(n)) changed.Add(n);
            if (changed.Count > 0) Place(changed);
        }

        private void LateUpdate()
        {
            if (material == null) return;
            if (language != Lang.Version)
            {
                UseLanguage();
                Place();
            }
            var cam = Camera.main;
            bool globe = Shader.GetGlobalFloat("_WarsGlobe") > 0.5f;
            if (cam != null)
                material.SetFloat("_PixelsPerDegree", Screen.height / (2f * cam.orthographicSize) * (globe ? MapEditorView.GlobeRadius * Mathf.Deg2Rad : 1f));
            LookOn();
            if (letters != null && !letters.IsCreated()) dirty = true;
            if (dirty) Write();
        }

        // Looks for a new place for one name at a time, and never longer than a moment, so that the war goes on smoothly.
        private void LookOn()
        {
            if (!written && Time.unscaledTime > writeAt) { written = true; dirty = true; }
            if (look == null)
            {
                if (waiting.Count == 0) return;
                looking = waiting[0];
                waiting.RemoveAt(0);
                int number = map.Nations.IndexOf(looking) + 1;
                if (number == 0) { looking = null; return; }
                lookFound = new List<Spot>();
                look = FindSpots(looking, number, lookFound).GetEnumerator();
            }
            float until = Time.realtimeSinceStartup + 0.002f;
            bool more = true;
            while (more && Time.realtimeSinceStartup < until) more = look.MoveNext();
            if (more) return;
            spots[looking] = lookFound;
            look = null;
            looking = null;
            if (written) writeAt = Time.unscaledTime + 0.5f; // some names together
            written = false;
        }

        // ---------- Where a name fits ----------

        // Stops for a moment after every small step.
        private IEnumerable<int> FindSpots(MapNation n, int number, List<Spot> found)
        {
            if (number <= 0 || string.IsNullOrWhiteSpace(n.Name) || n.Regions.Count == 0) { found.Add(new Spot { Name = Shown(n) }); yield break; }
            var areas = MapEditorView.Areas(n, MostNames, out int sure);
            for (int i = 0; i < areas.Count; i++)
            {
                // The mainland and home always get a name, other land only when it is big.
                if (i >= sure && areas[i].Box.width * areas[i].Box.height < 45f) continue;
                foreach (int step in FindSpot(n, number, areas[i], i < sure, found)) yield return step;
            }
        }

        // Tries many spots and angles in this part of the country, and keeps the one where the name can be biggest.
        private IEnumerable<int> FindSpot(MapNation n, int number, MapEditorView.LandGroup land, bool must, List<Spot> found)
        {
            Rect area = land.Box;
            var inside = new HashSet<MapRegion>(land.Regions);
            var best = new Spot { Name = Shown(n) };
            float shape = WidthOf(best.Name) / Capital; // how many times wider than tall
            float most = Mathf.Max(area.width, area.height);

            var middles = new List<Vector2> { area.center };
            const int across = 11;
            for (int y = 0; y < across; y++)
                for (int x = 0; x < across; x++)
                    middles.Add(new Vector2(Mathf.Lerp(area.xMin, area.xMax, (x + 0.5f) / across), Mathf.Lerp(area.yMin, area.yMax, (y + 0.5f) / across)));
            foreach (var r in land.Regions)
                if (middles.Count < 180) middles.Add(r.Center);

            foreach (var middle in middles)
            {
                int cell = LandGrid.CellAt(middle), region = map.Grid.Region[cell];
                if (map.Grid.Owner[cell] != number || region == 0 || !inside.Contains(map.Regions[region - 1])) continue;
                foreach (float angle in Angles)
                    for (float size = Mathf.Max(best.Size * 1.04f, most * 0.02f); size < most && Fits(middle, angle, size, shape, number); size *= 1.12f)
                    {
                        best.Size = size;
                        best.Middle = middle;
                        best.Angle = angle;
                    }
                yield return 0;
            }
            if (best.Size <= 0f)
            {
                if (!must) yield break;
                MapRegion biggest = null;
                foreach (var r in land.Regions)
                    if (biggest == null || r.AreaKm2 > biggest.AreaKm2) biggest = r;
                best.Middle = biggest != null ? biggest.Center : area.center;
                best.Size = Mathf.Max(0.12f, most / shape * 0.8f); // tiny countries: a tiny name, seen when you zoom in
            }
            best.Size *= 0.92f;
            found.Add(best);
        }

        private bool Fits(Vector2 middle, float angle, float size, float shape, int number)
        {
            float c = Mathf.Cos(angle * Mathf.Deg2Rad), s = Mathf.Sin(angle * Mathf.Deg2Rad);
            int outside = 0;
            const int columns = 8, rows = 2;
            for (int y = -rows; y <= rows; y++)
                for (int x = -columns; x <= columns; x++)
                {
                    float u = x / (float)columns * size * shape * 0.52f, v = y / (float)rows * size * 0.6f;
                    var p = middle + new Vector2(u * c - v * s, u * s + v * c);
                    if (map.Grid.Owner[LandGrid.CellAt(p)] != number && ++outside > 5) return false;
                }
            return true;
        }

        private float WidthOf(string text)
        {
            font.RequestCharactersInTexture(text, FontSize, thick);
            float width = 1f;
            foreach (char ch in text)
                if (font.GetCharacterInfo(ch, out var info, FontSize, thick)) width += info.advance;
            return width;
        }

        // ---------- What the names cover ----------

        /// <summary>The slanted boxes of all names that can be read now, in the units of Ui: other labels keep away from them. Four corners after each other.</summary>
        public void Covered(List<Vector2> boxes)
        {
            boxes.Clear();
            if (drawing == null || !drawing.enabled || !Map3D.On) return;
            float pixels = Screen.height / (2f * Map3D.Size);
            foreach (var pair in spots)
            {
                if (quiet.Contains(pair.Key)) continue;
                foreach (var p in pair.Value)
                {
                    float tall = p.Size * pixels; // the same as in WarsMapText.shader
                    if (tall < 7f || 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.11f, tall / Screen.height)) < 0.18f || !wides.TryGetValue(p.Name, out float wide)) continue;
                    float w = wide / Capital * p.Size * 0.5f + p.Size * 0.1f, h = p.Size * 0.62f, c = Mathf.Cos(p.Angle * Mathf.Deg2Rad), s = Mathf.Sin(p.Angle * Mathf.Deg2Rad);
                    int from = boxes.Count;
                    bool good = true;
                    for (int k = 0; k < 4 && good; k++)
                    {
                        float x = k == 0 || k == 3 ? -w : w, y = k < 2 ? -h : h;
                        good = Map3D.Pixel(new Vector3(p.Middle.x + x * c - y * s, p.Middle.y + x * s + y * c, -Map3D.HeightAt(p.Middle) * Map3D.Lift), out Vector2 at);
                        boxes.Add(new Vector2(at.x / Ui.Scale, (Screen.height - at.y) / Ui.Scale));
                    }
                    if (!good) boxes.RemoveRange(from, boxes.Count - from);
                }
            }
        }

        // ---------- Drawing the letters ----------

        private void Write()
        {
            var all = new StringBuilder();
            foreach (var p in spots) all.Append(p.Value[0].Name);
            font.RequestCharactersInTexture(all.ToString(), FontSize, thick);
            dirty = false;

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var looks = new List<Vector2>(); // x = letter height in degrees, y = 0 for the black edge or 1 for white
            var triangles = new List<int>();
            var alive = new HashSet<MapNation>(map.Nations);
            wides.Clear();
            foreach (var pair in spots)
            {
                if (!alive.Contains(pair.Key) || quiet.Contains(pair.Key)) continue;
                foreach (var spot in pair.Value)
                {
                    if (spot.Size <= 0f) continue;
                    float wide = WidthOf(spot.Name);
                    wides[spot.Name] = wide;
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * Mathf.PI * 2f;
                        WriteName(spot, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.1f, 0f, wide, vertices, uvs, looks, triangles);
                    }
                    WriteName(spot, Vector2.zero, 1f, wide, vertices, uvs, looks, triangles);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, looks);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            CopyLetters();
        }

        private void WriteName(Spot p, Vector2 shift, float white, float wide, List<Vector3> vertices, List<Vector2> uvs, List<Vector2> looks, List<int> triangles)
        {
            float unit = p.Size / Capital;
            float c = Mathf.Cos(p.Angle * Mathf.Deg2Rad), s = Mathf.Sin(p.Angle * Mathf.Deg2Rad);
            float x = -wide / 2f, y = -Capital / 2f;
            foreach (char ch in p.Name)
            {
                if (!font.GetCharacterInfo(ch, out var info, FontSize, thick)) continue;
                int v = vertices.Count;
                for (int k = 0; k < 4; k++)
                {
                    var q = new Vector2(x + (k == 0 || k == 3 ? info.minX : info.maxX), y + (k < 2 ? info.minY : info.maxY)) * unit + shift * p.Size;
                    vertices.Add(new Vector3(p.Middle.x + q.x * c - q.y * s, p.Middle.y + q.x * s + q.y * c));
                    looks.Add(new Vector2(p.Size, white));
                }
                uvs.Add(info.uvBottomLeft); uvs.Add(info.uvBottomRight); uvs.Add(info.uvTopRight); uvs.Add(info.uvTopLeft);
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3);
                x += info.advance;
            }
        }

        // A copy of the letters with smaller versions too, so small names don't flicker.
        private void CopyLetters()
        {
            var source = font.material.mainTexture;
            if (source == null) return;
            if (letters == null || letters.width != source.width || letters.height != source.height)
            {
                ForgetLetters();
                letters = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32)
                {
                    name = "Letters", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, mipMapBias = -0.4f,
                };
            }
            Graphics.Blit(source, letters);
            material.SetTexture("_MainTex", letters);
        }

        private void ForgetLetters()
        {
            if (letters == null) return;
            letters.Release();
            Destroy(letters);
        }

        private void OnDestroy()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            ForgetLetters();
            foreach (var o in new Object[] { mesh, material, latin })
                if (o != null) Destroy(o);
        }
    }
}
