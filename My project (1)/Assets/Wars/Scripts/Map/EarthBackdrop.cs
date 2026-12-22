using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>
    /// The realistic Earth behind every map: the sea, the ground picture that the land shaders use, and space around the globe.
    /// Uses the satellite photo at Resources/Earth/earth if there is one. Otherwise it paints an Earth when the game starts.
    /// </summary>
    public class EarthBackdrop : MonoBehaviour
    {
        private static readonly int EarthId = Shader.PropertyToID("_WarsEarth");
        private static readonly int PhotoId = Shader.PropertyToID("_WarsPhoto");
        private static readonly int RealId = Shader.PropertyToID("_WarsReal");
        private static readonly int GlobeId = Shader.PropertyToID("_WarsGlobe");
        private static readonly int PixelsId = Shader.PropertyToID("_Pixels");

        private static readonly int InfoId = Shader.PropertyToID("_WarsInfo");
        private static readonly int LakesId = Shader.PropertyToID("_WarsLakes");
        private static readonly int BlurryId = Shader.PropertyToID("_WarsBlurry");
        private static readonly int SnowId = Shader.PropertyToID("_WarsSnow");
        private static readonly int NightId = Shader.PropertyToID("_WarsNight");
        private static readonly int LightsId = Shader.PropertyToID("_WarsLights");
        private static readonly int SkyId = Shader.PropertyToID("_WarsSky");

        /// <summary>Realistic ground and sea, or plain flat colours.</summary>
        public static bool Real = true;
        /// <summary>The time of the year: 0 = the start of January, 0.5 = the start of July, or less than 0 for a world without seasons.</summary>
        public static float Season = -1f;
        /// <summary>A dark world with city lights.</summary>
        public static bool Night;
        /// <summary>How many city lights there are. Long ago there were none.</summary>
        public static float CityLights = 1f;
        private static float night, lastSeason = -1f;

        private Camera cam;
        private Texture2D photo, info, lakes, plain;
        private RenderTexture painted;
        private MeshRenderer sea, coast, space, clouds, shade, haze;
        private Texture2D soft;
        /// <summary>Clouds over the flat map.</summary>
        public static bool Clouds { get => clouded ??= PlayerPrefs.GetInt("Clouds", 1) == 1; set { if (value == Clouds) return; clouded = value; PlayerPrefs.SetInt("Clouds", value ? 1 : 0); PlayerPrefs.Save(); } }
        private static bool? clouded;

        public void Build(List<List<Vector2[]>> countryRings)
        {
            cam = Camera.main;
            // Browsers on a computer get sharper pictures than phones, which have less memory. The Windows game has the sharpest ones.
            bool sharp = Application.platform == RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform
                && SystemInfo.maxTextureSize >= 8192 && SystemInfo.SupportsTextureFormat(TextureFormat.DXT1);
            photo = Load(sharp, "Earth/sharp", "Earth/earth");
            info = Load(sharp, "Earth/infosharp", "Earth/info");
            lakes = Resources.Load<Texture2D>("Earth/lakes");
            if (info == null)
            {
                plain = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.DontSave };
                plain.SetPixel(0, 0, new Color(0f, 0.5f, 0f, 1f)); // low, flat and dark
                plain.Apply();
            }
            sea = MakeRenderer("Sea", MakeGrid(), "Wars/Sea", -20);
            coast = MakeRenderer("Shallow water", new Mesh(), "Wars/Coast", -19);
            MapEditorView.FillLines(coast.GetComponent<MeshFilter>().sharedMesh, Coasts(countryRings));
            space = MakeRenderer("Space", MakeSquare(600f), "Wars/Space", -21);
            soft = MakeSoft();
            Shader.SetGlobalTexture("_WarsSoft", soft);
            shade = MakeRenderer("Shadows of the clouds", sea.GetComponent<MeshFilter>().sharedMesh, "Wars/Cloud", 3);
            shade.sharedMaterial.SetFloat("_Part", 0f);
            shade.sharedMaterial.SetFloat("_Test", (float)CompareFunction.Always);
            clouds = MakeRenderer("Clouds", MakeSquare(1f), "Wars/Cloud", 4);
            clouds.sharedMaterial.SetFloat("_Part", 1f);
            haze = MakeRenderer("Haze", MakeSquare(1f), "Wars/Cloud", 4);
            haze.sharedMaterial.SetFloat("_Part", 2f);
            haze.sharedMaterial.SetFloat("_Test", (float)CompareFunction.Always);
            haze.sharedMaterial.renderQueue = 3001;
            LateUpdate();
        }

        private static Texture2D Load(bool sharp, string better, string normal)
        {
            var picture = sharp ? Resources.Load<Texture2D>(better) : null;
            return picture != null ? picture : Resources.Load<Texture2D>(normal);
        }

        private void LateUpdate()
        {
            if (sea == null) return;
            if (photo == null && (painted == null || !painted.IsCreated())) Paint();
            Shader.SetGlobalTexture(EarthId, photo != null ? (Texture)photo : painted);
            Shader.SetGlobalFloat(PhotoId, photo != null ? 1f : 0f);
            Shader.SetGlobalFloat(RealId, Real ? 1f : 0f);
            Shader.SetGlobalTexture(InfoId, info != null ? info : plain);
            Shader.SetGlobalTexture(LakesId, lakes != null ? lakes : Texture2D.blackTexture);
            Shader.SetGlobalFloat(BlurryId, Mathf.Log((photo != null ? photo.width : 4096) / 170f, 2f));
            lastSeason = Season < 0f ? -1f : lastSeason < 0f ? Season
                : Mathf.Repeat(lastSeason + (Mathf.Repeat(Season - lastSeason + 0.5f, 1f) - 0.5f) * Mathf.Min(1f, Time.unscaledDeltaTime * 2f), 1f); // the snow comes slowly
            Shader.SetGlobalFloat(SnowId, lastSeason < 0f ? 0f : 1f + Winter(lastSeason));
            night = Mathf.MoveTowards(night, Night && Real ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            Shader.SetGlobalFloat(NightId, Mathf.SmoothStep(0f, 1f, night));
            Shader.SetGlobalFloat(LightsId, CityLights);

            bool globe = Shader.GetGlobalFloat(GlobeId) > 0.5f;
            space.enabled = globe;
            coast.enabled = Real && photo == null; // a photo shows the shallow water itself
            bool sky = Real && !globe && Map3D.On && cam != null && cam.cullingMask != 0;
            clouds.enabled = shade.enabled = sky && Clouds && Stage3D.Slow < 2 && Map3D.Size > 3.2f && Map3D.Size < 75f;
            haze.enabled = sky;
            if (sky)
            {
                float high = Map3D.Lift * 0.85f + Map3D.Size * 0.05f;
                Shader.SetGlobalVector(SkyId, new Vector4(high, Mathf.InverseLerp(3.2f, 13f, Map3D.Size) * Mathf.InverseLerp(75f, 50f, Map3D.Size) * (MapStage.AtWar ? 0.55f : 1f), Map3D.Yaw * Mathf.Deg2Rad, info != null ? Mathf.Max(0f, Mathf.Log(info.width / 256f, 2f)) : 0f));
                Rect seen = Map3D.Seen(cam);
                clouds.transform.SetPositionAndRotation(new Vector3(seen.center.x, seen.center.y, -high), Quaternion.identity);
                clouds.transform.localScale = new Vector3(seen.width * 0.6f, seen.height * 0.6f, 1f);
            }
            if (cam == null) return;
            cam.backgroundColor = Real ? new Color(0.02f, 0.08f, 0.16f) : MapCamera.SeaColor;
            float perDegree = Screen.height / (2f * cam.orthographicSize) * (globe ? MapEditorView.GlobeRadius * Mathf.Deg2Rad : 1f);
            coast.sharedMaterial.SetFloat(PixelsId, 5f * perDegree); // 2.5 degrees out to sea
        }

        /// <summary>How much winter it is in the north: 1 at the end of January, 0 at the end of July.</summary>
        public static float Winter(float season) => 0.5f + 0.5f * Mathf.Cos((season - 0.07f) * Mathf.PI * 2f);

        /// <summary>How many city lights shone at night in this year.</summary>
        public static float LightsIn(int year) => year < 1880 ? 0f : year < 1945 ? Mathf.Lerp(0.05f, 0.4f, (year - 1880) / 65f) : Mathf.Lerp(0.4f, 1f, (year - 1945) / 65f);

        // Soft hills that repeat without a seam: red = height, green and blue = slope, alpha = finer hills. The smaller copies of the picture take away all grain from far away.
        private static Texture2D MakeSoft()
        {
            const int n = 256;
            float Dot(int x, int y, int cells, int seed) { unchecked { uint h = (uint)((x % cells + cells) % cells) * 374761393u + (uint)((y % cells + cells) % cells) * 668265263u + (uint)seed * 2246822519u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; } }
            float Hills(float u, float v, int cells, int seed)
            {
                float x = u * cells, y = v * cells;
                int i = Mathf.FloorToInt(x), k = Mathf.FloorToInt(y);
                float a = x - i, b = y - k;
                a = a * a * a * (a * (a * 6f - 15f) + 10f);
                b = b * b * b * (b * (b * 6f - 15f) + 10f);
                return Mathf.Lerp(Mathf.Lerp(Dot(i, k, cells, seed), Dot(i + 1, k, cells, seed), a), Mathf.Lerp(Dot(i, k + 1, cells, seed), Dot(i + 1, k + 1, cells, seed), a), b);
            }
            var big = new float[n * n];
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    big[y * n + x] = Hills(u, v, 6, 1) * 0.5f + Hills(u, v, 12, 2) * 0.27f + Hills(u, v, 24, 3) * 0.15f + Hills(u, v, 48, 4) * 0.08f;
                    pixels[y * n + x].a = Hills(u, v, 24, 5) * 0.5f + Hills(u, v, 48, 6) * 0.3f + Hills(u, v, 80, 7) * 0.2f;
                }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float h = big[y * n + x];
                    pixels[y * n + x].r = h;
                    pixels[y * n + x].g = 0.5f + (big[y * n + (x + 1) % n] - big[y * n + (x + n - 1) % n]) * 4f;
                    pixels[y * n + x].b = 0.5f + (big[(y + 1) % n * n + x] - big[(y + n - 1) % n * n + x]) * 4f;
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Soft hills", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels(pixels);
            t.Apply(true, true);
            return t;
        }

        private void Paint()
        {
            if (painted == null)
                painted = new RenderTexture(4096, 2048, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "Painted Earth", useMipMap = true, autoGenerateMips = true, anisoLevel = 4,
                    filterMode = FilterMode.Trilinear, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp,
                };
            var brush = new Material(Shader.Find("Hidden/Wars/EarthPaint"));
            Graphics.Blit(null, painted, brush);
            Destroy(brush);
        }

        // Neighbours share exactly the same border points, so an edge seen only once is a coast.
        private static List<MapEditorView.Edge> Coasts(List<List<Vector2[]>> countryRings)
        {
            var seen = new Dictionary<(Vector2, Vector2), int>();
            foreach (var rings in countryRings)
                foreach (var ring in rings)
                    for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                    {
                        Vector2 a = ring[j], b = ring[i];
                        if (Mathf.Abs(a.x) > 179.9f && Mathf.Abs(b.x) > 179.9f) continue;
                        var key = a.x < b.x || (a.x == b.x && a.y < b.y) ? (a, b) : (b, a);
                        seen.TryGetValue(key, out int times);
                        seen[key] = times + 1;
                    }
            var list = new List<MapEditorView.Edge>();
            foreach (var pair in seen)
                if (pair.Value == 1) list.Add(new MapEditorView.Edge { From = pair.Key.Item1, To = pair.Key.Item2 });
            return list;
        }

        // Longitudes and latitudes covering the whole world.
        internal static Mesh MakeGrid()
        {
            const int columns = 180, rows = 90;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    vertices.Add(new Vector3(-180f + 360f * x / columns, -90f + 180f * y / rows, 0f));
                    if (x == columns || y == rows) continue;
                    int i = y * (columns + 1) + x;
                    triangles.AddRange(new[] { i, i + 1, i + columns + 1, i + 1, i + columns + 2, i + columns + 1 });
                }
            return Finish(vertices, triangles);
        }

        private static Mesh MakeSquare(float half) => Finish(
            new List<Vector3> { new Vector3(-half, -half), new Vector3(half, -half), new Vector3(-half, half), new Vector3(half, half) },
            new List<int> { 0, 1, 2, 1, 3, 2 });

        private static Mesh Finish(List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            return mesh;
        }

        private MeshRenderer MakeRenderer(string label, Mesh mesh, string shader, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(Shader.Find(shader)) { name = label };
            r.sortingOrder = order;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private void OnDestroy()
        {
            foreach (var r in new[] { sea, coast, space, clouds, shade, haze })
            {
                if (r == null) continue;
                if (r != shade) Destroy(r.GetComponent<MeshFilter>().sharedMesh); // it has the mesh of the sea
                Destroy(r.sharedMaterial);
            }
            if (plain != null) Destroy(plain);
            if (soft != null) Destroy(soft);
            if (painted != null)
            {
                painted.Release();
                Destroy(painted);
            }
        }
    }
}
