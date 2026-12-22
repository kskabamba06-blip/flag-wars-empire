using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Everything that stands on the world map in 3D: cities, country balls, armies, ships, missiles, smoke, and the sun with its shadows.
    /// The screens of the map say in OnGUI what they show (AddCity, AddBall, AddWar), and it is drawn with the next picture.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public partial class MapStage : MonoBehaviour
    {
        private struct Town { public City City; public int Year; public float Wide; }
        private struct Ball { public Texture Flag; public Vector2 At; public float High, Lift, Squash, Lean, Open; public Vector2 Look; public bool Picked; }
        private struct House { public string Model; public Vector2 At; public float Wide; }
        private struct Fight { public LiveWar War; public Color Red, Blue; public int Year; }

        private static MapStage me;
        private static int asked = -9;
        private static readonly List<Town> towns = new List<Town>();
        private static readonly List<Ball> balls = new List<Ball>();
        private static readonly List<House> houses = new List<House>();
        private static readonly List<Fight> fights = new List<Fight>();

        /// <summary>Is the map in 3D now? The globe is not.</summary>
        public static bool On => Map3D.On;

        private static bool Ready()
        {
            if (!On) return false;
            if (me == null) me = new GameObject("Map 3D") { hideFlags = HideFlags.DontSave }.AddComponent<MapStage>();
            if (asked != Time.frameCount) { asked = Time.frameCount; Forget(); }
            return true;
        }

        /// <summary>Is a war shown on the map? Then there are fewer clouds.</summary>
        public static bool AtWar => fights.Count > 0;

        private static void Forget() { towns.Clear(); balls.Clear(); houses.Clear(); fights.Clear(); }

        /// <summary>wide = its size on the screen, in the units of Ui.</summary>
        public static void AddCity(City c, int year, float wide) { if (Ready()) towns.Add(new Town { City = c, Year = year, Wide = wide }); }

        public static void AddBall(Texture flag, Vector2 at, float high, float lift, float squash, float lean, float open, Vector2 look, bool picked)
        {
            if (Ready()) balls.Add(new Ball { Flag = flag, At = at, High = high, Lift = lift, Squash = squash, Lean = lean, Open = open, Look = look, Picked = picked });
        }

        /// <summary>A single model, like a bank or a hospital that the player put up.</summary>
        public static void AddHouse(string model, Vector2 at, float wide) { if (Ready()) houses.Add(new House { Model = model, At = at, Wide = wide }); }

        public static void AddWar(LiveWar war, Color red, Color blue, int year) { if (Ready()) fights.Add(new Fight { War = war, Red = red, Blue = blue, Year = year }); }

        // ---------- The light ----------

        private Light sun;
        private Crowd crowd;
        private Puffs puffs;
        private Mesh ball;
        private Material ballMat;
        private MaterialPropertyBlock block;
        private Camera cam;
        private float dark, one, now; // one = one unit of Ui in degrees
        private static readonly Vector3 SunWay = new Vector3(-0.5f, 0.42f, -0.76f).normalized;

        private void Awake() => Begin();

        private void Begin()
        {
            if (sun != null) return;
            var go = new GameObject("Sun of the map") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.cullingMask = ~(1 << Town3D.Layer | 1 << BattleView.Layer);
            sun.shadowBias = 0.4f;
            sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.LookRotation(-SunWay);
            crowd = new Crowd();
            puffs = new Puffs { OnMap = true };
            ball = new Shape().Ball(0f, 0f, 0f, 1f, 1f, 1f, 22).Done("country ball");
            ballMat = new Material(Solid.Find("Wars/Ball")) { hideFlags = HideFlags.DontSave };
            block = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            puffs?.Destroy();
            Solid.Kill(ball);
            Solid.Kill(ballMat);
        }

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        private void Light()
        {
            dark = Mathf.MoveTowards(dark, EarthBackdrop.Night && EarthBackdrop.Real ? 1f : 0f, Application.isPlaying ? Time.unscaledDeltaTime * 1.5f : 1f);
            sun.color = Color.Lerp(C("FFE8C2"), C("9DB8FF"), dark);
            sun.intensity = Mathf.Lerp(1.34f, 0.28f, dark);
            bool shadows = Map3D.Size < 30f && Stage3D.Slow < 2;
            sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            sun.shadowStrength = Mathf.Lerp(0.85f, 0.5f, dark) * Mathf.InverseLerp(30f, 24f, Map3D.Size);
            Stage3D.Prepare(shadows ? Map3D.Distance * 2f : 60f);
            Vector4 V(Color c, float power, float a) { c = c.linear; return new Vector4(c.r * power, c.g * power, c.b * power, a); }
            Shader.SetGlobalVector("_W3SkyTop", V(Color.Lerp(C("5E9BDB"), C("0A1330"), dark), 1f, 0f));
            Shader.SetGlobalVector("_W3SkyLow", V(Color.Lerp(C("CFE4F4"), C("23345F"), dark), 1f, 1f));
            Shader.SetGlobalVector("_W3Above", V(Color.Lerp(C("BCD3EC"), C("3C528C"), dark), Mathf.Lerp(0.66f, 0.4f, dark), 1f));
            Shader.SetGlobalVector("_W3Below", V(Color.Lerp(C("A59A80"), C("2A3350"), dark), Mathf.Lerp(0.42f, 0.25f, dark), 1f));
            Shader.SetGlobalVector("_W3Haze", Vector4.zero);
            Shader.SetGlobalVector("_W3Glow", V(C("FFF0CF"), 1f, Mathf.Lerp(0.3f, 0.1f, dark)));
            Shader.SetGlobalVector("_W3Way", SunWay);
            Shader.SetGlobalVector("_W3Look", new Vector4(1f, dark, Mathf.SmoothStep(0f, 1f, dark), now));
            Shader.SetGlobalVector("_W3Wet", new Vector4(1e6f, 0f, 1f, 0f));
        }

        // ---------- Every picture ----------

        private void LateUpdate()
        {
            cam = Camera.main;
            bool town = cam == null || cam.cullingMask == 0; // the 3D town covers the map
            sun.enabled = On && !town;
            if (!sun.enabled) return;
            Stage3D.Watch();
            Draw(cam, Time.unscaledTime, Time.frameCount - asked <= 2);
        }

        /// <summary>For the tests, which have no LateUpdate.</summary>
        public static void DrawNow(Camera cam, float time) { if (me == null) return; me.Begin(); me.sun.enabled = true; me.cam = cam; me.Draw(cam, time, true); }

        private Rect seen;

        private void Draw(Camera view, float time, bool fresh)
        {
            now = time;
            Light();
            if (!fresh) return;
            one = 2f * Map3D.Size / Screen.height * Ui.Scale;
            seen = Map3D.Seen(view);
            float edge = 60f * one;
            seen.xMin -= edge; seen.xMax += edge; seen.yMin -= edge; seen.yMax += edge;
            float room = Mathf.Max(seen.width, seen.height);
            crowd.Clear();
            crowd.Room = new Bounds(new Vector3(seen.center.x, seen.center.y, -Map3D.Lift * 0.5f), new Vector3(seen.width, seen.height, Map3D.Lift * 1.2f + Map3D.Size * 0.4f));
            puffs.Begin(view);
            Forest(view);
            foreach (var t in towns) if (seen.Contains(t.City.At)) DrawCity(t);
            foreach (var h in houses) if (seen.Contains(h.At)) Stand(h.Model, h.At, h.Wide * one / Mathf.Max(1f, Models.Get(h.Model).bounds.size.x), 0f, Color.white);
            foreach (var b in balls) if (seen.Contains(b.At)) DrawBall(b);
            foreach (var f in fights) DrawWar(f);
            Leftovers();
            crowd.Draw(view, sun.shadows != LightShadows.None);
            puffs.Draw(view);
        }

        private void Stand(string model, Vector2 at, float size, float turn, Color paint, float step = 0f, float walk = 0f, float above = 0f, Color? skin = null)
        {
            crowd.Add(Models.Get(model), Matrix4x4.TRS(Map3D.At(at, above), Map3D.Stand * Quaternion.Euler(0f, turn, 0f), Vector3.one * size), paint, skin ?? C("E0B08A"), step, walk);
        }

        // The turn that makes the front of a model look this way on the map.
        private static float Turn(Vector2 way) => Mathf.Atan2(-way.x, -way.y) * Mathf.Rad2Deg;

        // ---------- Forests ----------

        private const int GreenWide = 1024, GreenHigh = 512;
        private static byte[] green; // how much forest there is, read once from the picture of the Earth

        private static void ReadGreen()
        {
            green = new byte[GreenWide * GreenHigh];
            var earth = Shader.GetGlobalTexture("_WarsEarth");
            if (earth == null) return;
            var small = RenderTexture.GetTemporary(GreenWide, GreenHigh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            Graphics.Blit(earth, small);
            RenderTexture.active = small;
            var t = new Texture2D(GreenWide, GreenHigh, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, GreenWide, GreenHigh), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            var p = t.GetPixels32();
            for (int i = 0; i < p.Length; i++)
            {
                float r = p[i].r / 255f, g = p[i].g / 255f, b = p[i].b / 255f;
                green[i] = (byte)(255f * Mathf.Clamp01((g - Mathf.Max(r * 0.93f, b * 1.12f)) * 9f + 0.12f) * Mathf.Clamp01((0.46f - g) * 7f) * (b > r * 1.25f ? 0f : 1f));
            }
            Solid.Kill(t);
        }

        private static float Wood(Vector2 at) => green[Mathf.Clamp((int)((at.y / 180f + 0.5f) * GreenHigh), 0, GreenHigh - 1) * GreenWide + ((int)((at.x / 360f + 0.5f) * GreenWide) % GreenWide + GreenWide) % GreenWide] / 255f;

        private readonly HashSet<Vector2Int> armies = new HashSet<Vector2Int>();

        // Little trees where the Earth is really green, when you come close. They only change when you move far enough, because there are thousands.
        private Crowd woods;
        private Rect woodsIn;
        private float woodsSize = -1f, woodsAt = -9f;

        private void Forest(Camera view)
        {
            float near = Mathf.InverseLerp(11f, 7.5f, Map3D.Size);
            if (near <= 0f || !EarthBackdrop.Real || Stage3D.Slow > 1) return;
            if (green == null) ReadGreen();
            woods ??= new Crowd();
            bool inside = woodsIn.Contains(seen.min) && woodsIn.Contains(seen.max), same = Mathf.Abs(Map3D.Size / woodsSize - 1f) < 0.04f;
            if (!inside || !same || fights.Count > 0 && now - woodsAt > 2f) PlantTrees(near);
            woods.Room = crowd.Room;
            woods.Draw(view, sun.shadows != LightShadows.None && Stage3D.Slow == 0);
        }

        private void PlantTrees(float near)
        {
            woodsSize = Map3D.Size;
            woodsAt = now;
            float extra = Map3D.Size * 0.5f;
            woodsIn = Rect.MinMaxRect(seen.xMin - extra, seen.yMin - extra, seen.xMax + extra, seen.yMax + extra);
            woods.Clear();
            float step = 0.0625f * Mathf.Pow(2f, Mathf.Round(Mathf.Log(Map3D.Size / (Stage3D.Strong && Stage3D.Slow == 0 ? 18f : 10f) / 0.0625f, 2f)));
            int x0 = Mathf.FloorToInt(woodsIn.xMin / step), x1 = Mathf.CeilToInt(woodsIn.xMax / step), y0 = Mathf.FloorToInt(woodsIn.yMin / step), y1 = Mathf.CeilToInt(woodsIn.yMax / step), left = Stage3D.Strong ? 2600 : 600;
            float size = one * 2.5f * near * Mathf.Lerp(1.5f, 1f, Mathf.InverseLerp(2f, 8f, Map3D.Size));
            armies.Clear();
            foreach (var f in fights) foreach (var u in f.War.Units) for (int k = 0; k < 9; k++) armies.Add(new Vector2Int(Mathf.FloorToInt(u.At.x / step) + k % 3 - 1, Mathf.FloorToInt(u.At.y / step) + k / 3 - 1)); // no trees on top of soldiers
            for (int y = y0; y <= y1 && left > 0; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float a = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f, 1f), b = Mathf.Repeat(a * 91.7f, 1f), c = Mathf.Repeat(a * 517.3f, 1f);
                    var at = new Vector2((x + a) * step, (y + b) * step);
                    float wood = Wood(at);
                    if (wood < 0.05f || c > wood * 1.7f * Mathf.Clamp01(Mathf.PerlinNoise(at.x * 1.3f + 200f, at.y * 1.3f + 100f) * 3f - 1.25f) || armies.Contains(new Vector2Int(x, y))) continue; // in groups
                    bool free = true;
                    foreach (var town in towns) if ((town.City.At - at).sqrMagnitude < town.Wide * town.Wide * one * one * 0.5f) { free = false; break; }
                    if (!free) continue;
                    left--;
                    float cold = Mathf.Abs(at.y);
                    string tree = cold > 56f || cold > 44f && c * 10f % 1f < 0.4f ? "wood/2/" : "wood/1/";
                    woods.Add(Models.Get(tree + (int)(b * 4.9f)), Matrix4x4.TRS(Map3D.At(at), Map3D.Stand * Quaternion.Euler(0f, a * 360f, 0f), Vector3.one * (size * (0.75f + 0.5f * b))), Color.white, Color.white);
                }
        }

        // ---------- Cities ----------

        private static readonly Dictionary<string, (string model, int from, float size)> Famous = new Dictionary<string, (string, int, float)>
        {
            { "Paris", ("irontower", 1889, 1f) }, { "London", ("clocktower", 1859, 0.85f) }, { "Rome", ("colosseum", 80, 0.95f) }, { "New York", ("torchlady", 1886, 0.75f) },
            { "Berlin", ("gate3", 1791, 0.8f) }, { "Cairo", ("pyramids", -2500, 1.1f) }, { "Memphis", ("pyramids", -2500, 1.1f) }, { "Dubai", ("glassneedle", 2010, 1f) },
            { "Sydney", ("shells", 1973, 0.85f) }, { "Tokyo", ("redtower", 1958, 0.95f) }, { "Beijing", ("longwall", 1400, 1.1f) }, { "Amsterdam", ("oldmill", 1500, 0.7f) },
        };

        private readonly string[] cityModels = new string[5 * 24]; // names made only once

        private void DrawCity(Town t)
        {
            var c = t.City;
            int look = t.Year < 900 ? 1 : t.Year < 1860 ? 2 : t.Year < 1955 ? 3 : 4, kind = 0;
            foreach (char ch in c.Name) kind = (kind * 31 + ch) % 6;
            string model = cityModels[look * 24 + kind * 4 + c.Size] ??= "city/" + look + "/" + (kind * 10 + c.Size);
            float size = t.Wide * one / (c.Size == 3 ? 13f : c.Size == 2 ? 10f : 7f);
            Stand(model, c.At, size, 0f, Color.white);
            if (dark > 0.05f) puffs.Add(Map3D.At(c.At, size * 1.2f), t.Wide * one * 0.75f, new Color(1f, 0.76f, 0.42f, 0.34f * dark), 0f, 0);
            foreach (var top in Models.Tops(model))
                for (int k = 0; k < 4; k++)
                {
                    float up = Mathf.Repeat(now * 0.14f + k * 0.25f + kind * 0.17f, 1f);
                    puffs.Add(Map3D.At(c.At + new Vector2(top.x + up * up * 2.5f, top.z) * size, (top.y + up * 4f) * size), (0.4f + up * 1.1f) * size, new Color(0.8f, 0.8f, 0.8f, 0.5f * (1f - up)), 1f, 1, k);
                }
            if (!Famous.TryGetValue(c.Name, out var f) || t.Year < f.from || c.Size < 3 && c.Name != "Memphis") return;
            Stand(f.model, c.At + new Vector2(-t.Wide * 0.62f, -t.Wide * 0.16f) * one, t.Wide * one / 11f * f.size, 0f, Color.white);
        }

        // ---------- Country balls ----------

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex"), EyesId = Shader.PropertyToID("_Eyes");

        private void DrawBall(Ball b)
        {
            float r = b.High * one * 0.5f;
            Vector3 at = Map3D.At(b.At, r * (1f - b.Squash) + b.Lift * one);
            var turned = cam.transform.rotation * Quaternion.Euler(0f, 0f, -b.Lean);
            block.SetTexture(MainTexId, b.Flag);
            block.SetVector(EyesId, new Vector4(b.Look.x, -b.Look.y, b.Open, b.Picked ? 1f : 0f));
            Graphics.RenderMesh(new RenderParams(ballMat) { camera = cam, matProps = block, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(at, Vector3.one * r * 3f) }, ball, 0,
                Matrix4x4.TRS(at, turned, new Vector3(r * (1f + b.Squash), r * (1f - b.Squash), r)));
            if (sun.shadows == LightShadows.None) puffs.Flat(Map3D.At(b.At + new Vector2(r * 0.25f, -r * 0.2f), r * 0.03f), r * 1.1f, r * 0.6f, new Color(0f, 0f, 0f, 0.4f), 0f, 1f);
        }
    }
}
