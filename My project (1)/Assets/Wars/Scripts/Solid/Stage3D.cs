using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wars
{
    /// <summary>What a 3D place looks like at one moment of the day.</summary>
    public struct DayLook
    {
        public Color SkyTop, SkyLow, Above, Below, Haze, Glow, Sun;
        public Vector3 Way, SunWay;
        public float SunPower, Night, Lamps, Bright, HazeThick, HazeFrom, Stars, GlowPower;
    }

    /// <summary>
    /// Everything a 3D place needs apart from its models: the sun or the moon with shadows, the sky, a camera, and the soft shine around lamps.
    /// The town and the tank page each have one.
    /// </summary>
    public class Stage3D
    {
        public readonly Transform Root;
        public readonly Camera Cam;
        public readonly Light Sun;
        public readonly int Layer;
        private readonly Volume volume;
        private readonly Material sky;
        private readonly Mesh skyMesh;
        private bool wasSimple;

        /// <summary>Computers get sharper shadows and shining lamps; phones stay fast.</summary>
        public static bool Strong => !Application.isMobilePlatform;

        private static bool ready;

        /// <summary>0 = everything, 1 = a bit simpler, 2 = the simplest pictures. It goes up by itself when this computer or phone is too slow.</summary>
        public static int Slow { get => Quality.Level == Quality.Auto ? slow : Quality.High - Quality.Level; private set => slow = value; }
        private static int slow;

        /// <summary>The player chose other pictures.</summary>
        public static void Again() { slow = 0; slowSince = -1f; ready = false; }

        private static float slowSince = -1f, sum;
        private static int counted, lastSeen;

        /// <summary>Call it in every picture that has 3D in it.</summary>
        public static void Watch()
        {
            if (!Application.isPlaying || !Application.isFocused || lastSeen == Time.frameCount) return;
            if (Time.frameCount - lastSeen > 5) { sum = 0f; counted = 0; } // something else was on the screen
            lastSeen = Time.frameCount;
            sum += Mathf.Min(0.25f, Time.unscaledDeltaTime);
            counted++;
            if (sum < 3f) return;
            bool late = counted / sum < 27f;
            sum = 0f;
            counted = 0;
            if (!late) { slowSince = -1f; return; }
            if (slowSince < 0f) { slowSince = Time.unscaledTime; return; } // only when it stays slow
            slowSince = -1f;
            if (Quality.Level != Quality.Auto || Slow >= 2) return;
            Slow++;
            ready = false;
        }

        public Stage3D(string name, int layer = 0)
        {
            Layer = layer;
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave, layer = layer };
            Root = go.transform;
            var light = new GameObject("Sun") { hideFlags = HideFlags.DontSave, layer = layer };
            light.transform.SetParent(Root, false);
            Sun = light.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.cullingMask = 1 << layer;
            Sun.shadowBias = 0.6f;
            Sun.shadowNormalBias = 0.5f;
            var eye = new GameObject("Camera") { hideFlags = HideFlags.DontSave, layer = layer };
            eye.transform.SetParent(Root, false);
            Cam = eye.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Color.black;
            Cam.fieldOfView = 36f;
            Cam.depth = 10f;
            Cam.cullingMask = 1 << layer; // only this place, not the map
            Cam.allowMSAA = true;
            Cam.allowHDR = Strong;
            var data = Cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = Strong;
            data.renderShadows = true;
            data.volumeLayerMask = 1 << layer;
            if (Strong)
            {
                var v = new GameObject("Shine") { hideFlags = HideFlags.DontSave, layer = layer };
                v.transform.SetParent(Root, false);
                volume = v.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 50f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.hideFlags = HideFlags.DontSave;
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.value = 0.95f;
                bloom.intensity.value = 0.55f;
                bloom.scatter.value = 0.62f;
                var edge = profile.Add<Vignette>(true);
                edge.intensity.value = 0.2f;
                edge.smoothness.value = 0.5f;
                volume.profile = profile;
            }
            sky = new Material(Solid.Find("Wars/Sky")) { hideFlags = HideFlags.DontSave };
            skyMesh = new Shape().Ball(0f, 0f, 0f, 1f, 1f, 1f, 24).Done("sky");
            var s = new GameObject("Sky") { hideFlags = HideFlags.DontSave, layer = layer };
            s.transform.SetParent(Root, false);
            s.AddComponent<MeshFilter>().sharedMesh = skyMesh;
            var r = s.AddComponent<MeshRenderer>();
            r.sharedMaterial = sky;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
        }

        public bool On
        {
            get => Root.gameObject.activeSelf;
            set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); }
        }

        /// <summary>The settings of the picture that the 3D places need. The map does not use shadows, so it does not matter to it.</summary>
        public static void Prepare(float shadowDistance)
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            if (urp.shadowDistance != shadowDistance) urp.shadowDistance = shadowDistance;
            if (ready) return;
            ready = true;
            urp.msaaSampleCount = Slow > 1 ? 1 : Strong && Slow == 0 ? 4 : 2;
            urp.mainLightShadowmapResolution = Strong && Slow == 0 ? 4096 : Slow > 1 ? 1024 : 2048;
            urp.renderScale = Slow > 1 ? 0.75f : Slow > 0 ? 0.88f : 1f;
            urp.shadowCascadeCount = 1;
            urp.supportsHDR = Strong && Slow < 2;
        }

        public void Destroy()
        {
            Solid.Kill(sky);
            Solid.Kill(skyMesh);
            if (volume != null) Solid.Kill(volume.profile);
            Solid.Kill(Root.gameObject);
        }

        // ---------- The light of the day ----------

        private static Color Hex(string s) { ColorUtility.TryParseHtmlString("#" + s, out var c); return c; }

        private static readonly Color NoonTop = Hex("3E86D6"), NoonLow = Hex("BCDDF2"), DuskTop = Hex("3C5C9E"), DuskLow = Hex("F7B07A"), NightTop = Hex("0A1330"), NightLow = Hex("23345F"),
            NoonSun = Hex("FFF1D8"), DuskSun = Hex("FFB46B"), MoonLight = Hex("9DB8FF");

        /// <summary>
        /// day goes from 0 (the sun comes up) to 1 (it goes down); night goes from 0 to 1 and is 1 when it is really dark.
        /// kind = 0 desert, 1 forest, 2 ice.
        /// </summary>
        public static DayLook Day(float day, float night, int kind)
        {
            day = Mathf.Clamp01(day);
            float noon = Mathf.Clamp01(Mathf.Sin(day * Mathf.PI)), low = Mathf.Pow(1f - noon, 2.6f); // 1 when the sun stands near the ground
            var d = new DayLook();
            float turn = Mathf.Lerp(-108f, -34f, day) * Mathf.Deg2Rad, up = Mathf.Lerp(7f, 47f, Mathf.Pow(noon, 0.8f)) * Mathf.Deg2Rad;
            var sun = new Vector3(Mathf.Sin(turn) * Mathf.Cos(up), Mathf.Sin(up), -Mathf.Cos(turn) * Mathf.Cos(up)).normalized;
            var moon = new Vector3(-0.55f, 0.72f, -0.42f).normalized;
            d.SunWay = Vector3.Lerp(sun, new Vector3(sun.x, -0.3f, sun.z), night).normalized;
            d.Way = night > 0.5f ? moon : sun;
            float turnOver = Mathf.Abs(night - 0.5f) * 2f; // the light fades out for a moment while the moon takes over from the sun
            Color top = Color.Lerp(NoonTop, DuskTop, low), lowSky = Color.Lerp(NoonLow, DuskLow, low);
            if (kind == 0) { lowSky = Color.Lerp(lowSky, Hex("F3DDB6"), 0.45f * (1f - low)); top = Color.Lerp(top, Hex("4F97D8"), 0.4f); }
            if (kind == 2) { lowSky = Color.Lerp(lowSky, Hex("DCEBF7"), 0.5f * (1f - low)); top = Color.Lerp(top, Hex("5B9AD8"), 0.5f * (1f - low)); }
            d.SkyTop = Color.Lerp(top, NightTop, night).linear;
            d.SkyLow = Color.Lerp(lowSky, NightLow, night).linear;
            d.Sun = Color.Lerp(Color.Lerp(NoonSun, DuskSun, low), MoonLight, Mathf.Round(night));
            d.SunPower = night > 0.5f ? 0.3f * turnOver : Mathf.Lerp(1.2f, 1.1f, low) * turnOver;
            d.Above = Color.Lerp(Color.Lerp(Hex("A9CBEE"), Hex("B7A9C9"), low), Hex("3C528C"), night).linear * Mathf.Lerp(Mathf.Lerp(0.62f, 0.55f, low), 0.42f, night);
            Color ground = kind == 0 ? Hex("C99F6B") : kind == 1 ? Hex("8C9A62") : Hex("B9CBDB");
            d.Below = Color.Lerp(ground, Hex("2A3350"), night).linear * Mathf.Lerp(Mathf.Lerp(0.36f, 0.3f, low), 0.25f, night);
            d.Haze = Color.Lerp(lowSky, Hex("2B3C68"), night).linear;
            d.HazeThick = kind == 0 ? 0.0011f : 0.0009f;
            d.HazeFrom = 170f;
            d.Glow = Color.Lerp(Color.Lerp(Hex("FFF0CF"), Hex("FF9A4F"), low), Hex("7F97DA"), night).linear;
            d.GlowPower = Mathf.Lerp(Mathf.Lerp(0.4f, 1.5f, low), 0.25f, night);
            d.Night = night;
            d.Lamps = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(night * 1.5f + low * 0.35f - 0.1f));
            d.Bright = Mathf.Lerp(1f, 1.12f, night);
            d.Stars = night * 0.9f;
            return d;
        }

        public void Use(DayLook d, float time, float snow = 0f)
        {
            Sun.color = d.Sun;
            Sun.intensity = d.SunPower;
            Sun.transform.rotation = Quaternion.LookRotation(-d.Way);
            Sun.shadowStrength = Mathf.Lerp(0.92f, 0.7f, d.Night);
            bool simple = Slow > 1;
            if (simple != wasSimple)
            {
                wasSimple = simple;
                Sun.shadows = simple ? LightShadows.None : LightShadows.Soft; // the biggest part of the work on a phone
                Cam.GetUniversalAdditionalCameraData().renderPostProcessing = Strong && !simple;
                Cam.allowHDR = Strong && !simple;
            }
            Vector4 V(Color c, float a) => new Vector4(c.r, c.g, c.b, a);
            Shader.SetGlobalVector(SkyTopId, V(d.SkyTop, d.Stars));
            Shader.SetGlobalVector(SkyLowId, V(d.SkyLow, 1f));
            Shader.SetGlobalVector(AboveId, V(d.Above, 1f));
            Shader.SetGlobalVector(BelowId, V(d.Below, 1f));
            Shader.SetGlobalVector(HazeId, V(d.Haze, d.HazeThick));
            Shader.SetGlobalVector(GlowId, V(d.Glow, d.GlowPower));
            Shader.SetGlobalVector(WayId, d.SunWay);
            Shader.SetGlobalVector(LookId, new Vector4(d.Bright, d.Night, d.Lamps, time));
            Shader.SetGlobalVector(WetId, new Vector4(d.HazeFrom, snow, 0f, 0f));
        }

        private static readonly int SkyTopId = Shader.PropertyToID("_W3SkyTop"), SkyLowId = Shader.PropertyToID("_W3SkyLow"), AboveId = Shader.PropertyToID("_W3Above"), BelowId = Shader.PropertyToID("_W3Below"),
            HazeId = Shader.PropertyToID("_W3Haze"), GlowId = Shader.PropertyToID("_W3Glow"), WayId = Shader.PropertyToID("_W3Way"), LookId = Shader.PropertyToID("_W3Look"), WetId = Shader.PropertyToID("_W3Wet");
    }

    /// <summary>The materials of the 3D models, and small helpers.</summary>
    public static class Solid
    {
        private static readonly Dictionary<Color32, Material> painted = new Dictionary<Color32, Material>();
        private static Material plain, many;

        public static Shader Find(string name)
        {
            var s = Resources.Load<Shader>("Shaders/" + name.Replace("Wars/", "Wars") + "3");
            if (s == null) s = Shader.Find(name);
            if (s == null) Debug.LogError("[Wars] The shader " + name + " is missing");
            return s;
        }

        private static Shader solid;
        private static Shader SolidShader => solid != null ? solid : solid = Resources.Load<Shader>("Shaders/WarsSolid");

        /// <summary>The material of every model without a colour of its own.</summary>
        public static Material Plain => plain != null ? plain : plain = new Material(SolidShader) { hideFlags = HideFlags.DontSave, name = "Solid" };

        /// <summary>The same material for a model with this paint, like a red car.</summary>
        public static Material Painted(Color c)
        {
            Color32 key = c;
            if (painted.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(SolidShader) { hideFlags = HideFlags.DontSave, name = "Solid painted" };
            m.SetColor(TintId, c);
            return painted[key] = m;
        }

        /// <summary>For many models at once with Graphics.RenderMeshInstanced: each has its own colours and its own step.</summary>
        public static Material Many
        {
            get
            {
                if (many != null) return many;
                var kept = Resources.Load<Material>("Shaders/WarsSolidMany"); // a real file, so that a build keeps this kind of the shader
                many = kept != null ? new Material(kept) : new Material(SolidShader);
                many.hideFlags = HideFlags.DontSave;
                many.enableInstancing = true;
                return many;
            }
        }

        public static readonly int TintId = Shader.PropertyToID("_Tint"), EachTintId = Shader.PropertyToID("_EachTint"), EachTint2Id = Shader.PropertyToID("_EachTint2"), EachLifeId = Shader.PropertyToID("_EachLife");

        /// <summary>A model that stands in a place.</summary>
        public static MeshRenderer Put(Transform parent, Mesh mesh, Material mat, Vector3 at, float turn = 0f, float size = 1f, bool shadow = true)
        {
            var go = new GameObject(mesh.name) { hideFlags = HideFlags.DontSave, layer = parent.gameObject.layer };
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, turn, 0f);
            t.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }

    /// <summary>Draws many figures with few calls: people, trees, soldiers. Fill it every frame, then Draw.</summary>
    public class Crowd
    {
        private class Lot { public Mesh Mesh; public int Count; public Matrix4x4[] At = new Matrix4x4[64]; public Vector4[] Tint = new Vector4[64], Tint2 = new Vector4[64], Life = new Vector4[64]; }

        private const int Most = 250; // for one call
        private readonly Dictionary<Mesh, Lot> lots = new Dictionary<Mesh, Lot>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Matrix4x4[] at = new Matrix4x4[Most];
        private readonly Vector4[] tint = new Vector4[Most], tint2 = new Vector4[Most], life = new Vector4[Most];

        public void Clear() { foreach (var l in lots.Values) l.Count = 0; }

        /// <summary>Where the figures are. The shadows only stay sharp when this is not much bigger than the place.</summary>
        public Bounds Room = new Bounds(new Vector3(0f, 25f, 40f), new Vector3(620f, 90f, 420f));

        public void Add(Mesh mesh, Matrix4x4 place, Color paint, Color skin, float step = 0f, float walk = 0f)
        {
            if (!lots.TryGetValue(mesh, out var l)) lots[mesh] = l = new Lot { Mesh = mesh };
            if (l.Count == l.At.Length)
            {
                System.Array.Resize(ref l.At, l.Count * 2);
                System.Array.Resize(ref l.Tint, l.Count * 2);
                System.Array.Resize(ref l.Tint2, l.Count * 2);
                System.Array.Resize(ref l.Life, l.Count * 2);
            }
            l.At[l.Count] = place;
            l.Tint[l.Count] = paint.linear;
            l.Tint2[l.Count] = skin.linear;
            l.Life[l.Count++] = new Vector4(step, walk, 0f, 0f);
        }

        public void Draw(Camera cam, bool shadows = true)
        {
            var p = new RenderParams(Solid.Many) { camera = cam, layer = cam.gameObject.layer, matProps = block, shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = Room };
            foreach (var l in lots.Values)
                for (int from = 0; from < l.Count; from += Most)
                {
                    int n = Mathf.Min(Most, l.Count - from);
                    System.Array.Copy(l.At, from, at, 0, n);
                    System.Array.Copy(l.Tint, from, tint, 0, n);
                    System.Array.Copy(l.Tint2, from, tint2, 0, n);
                    System.Array.Copy(l.Life, from, life, 0, n);
                    block.SetVectorArray(Solid.EachTintId, tint);
                    block.SetVectorArray(Solid.EachTint2Id, tint2);
                    block.SetVectorArray(Solid.EachLifeId, life);
                    Graphics.RenderMeshInstanced(p, l.Mesh, 0, at, n);
                }
        }
    }
}
