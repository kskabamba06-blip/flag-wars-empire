using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wars
{
    /// <summary>Pictures of 3D models for the windows, like the houses in the Build window and the tank that turns. A little camera of their own takes them.</summary>
    public class Portrait : MonoBehaviour
    {
        private class Job { public string Model; public Color? Paint; public float Turn, Down = 17f, Zoom = 1f; public RenderTexture Picture; public bool Done; }

        private const int Layer = 27;
        private static Portrait me;
        private static readonly Dictionary<string, Job> made = new Dictionary<string, Job>();
        private static readonly Queue<Job> waiting = new Queue<Job>();
        private static Job live;
        private static int liveAsked = -9;

        private Camera cam;
        private Transform stand;
        private MeshFilter filter;
        private MeshRenderer face;
        private Job now;

        private static Portrait Me
        {
            get
            {
                if (me != null) return me;
                foreach (var j in made.Values) if (j.Picture != null) j.Picture.Release();
                made.Clear();
                waiting.Clear();
                return me = new GameObject("Portraits") { hideFlags = HideFlags.DontSave }.AddComponent<Portrait>();
            }
        }

        /// <summary>A picture of a model with nothing behind it. It is null for a moment, until it is ready.</summary>
        public static Texture Of(string model, Color? paint = null, float turn = 24f)
        {
            if (Me == null) return null;
            string key = model + paint + turn;
            if (!made.TryGetValue(key, out var j) || j.Picture == null || !j.Picture.IsCreated())
            {
                made[key] = j = new Job { Model = model, Paint = paint, Turn = turn, Picture = Make(192, 192) };
                waiting.Enqueue(j);
            }
            return j.Done ? j.Picture : null;
        }

        /// <summary>A model that moves: ask for it in every picture.</summary>
        public static Texture Live(string model, Color paint, float turn, float zoom)
        {
            if (Me == null) return null;
            live ??= new Job();
            if (live.Picture == null || !live.Picture.IsCreated()) live.Picture = Make(1024, 330);
            live.Model = model;
            live.Paint = paint;
            live.Turn = turn;
            live.Zoom = zoom;
            live.Down = 13f;
            liveAsked = Time.frameCount;
            return live.Done ? live.Picture : null;
        }

        private static RenderTexture Make(int wide, int high)
        {
            var t = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Portrait", antiAliasing = 4, hideFlags = HideFlags.DontSave };
            t.Create();
            return t;
        }

        private void Awake()
        {
            gameObject.layer = Layer;
            var c = new GameObject("Camera") { hideFlags = HideFlags.DontSave, layer = Layer };
            c.transform.SetParent(transform, false);
            cam = c.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.fieldOfView = 22f;
            cam.allowHDR = false;
            cam.depth = -50f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            var s = new GameObject("Model") { hideFlags = HideFlags.DontSave, layer = Layer };
            stand = s.transform;
            stand.SetParent(transform, false);
            stand.localPosition = new Vector3(0f, -5000f, 0f); // far away from everything
            filter = s.AddComponent<MeshFilter>();
            face = s.AddComponent<MeshRenderer>();
            face.shadowCastingMode = ShadowCastingMode.Off;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            foreach (var j in made.Values) if (j.Picture != null) { j.Picture.Release(); Destroy(j.Picture); }
            if (live != null && live.Picture != null) { live.Picture.Release(); Destroy(live.Picture); }
            live = null;
            made.Clear();
            waiting.Clear();
        }

        private void LateUpdate()
        {
            if (now != null && now != live) now.Done = true; // the camera took it in the last picture
            if (now == live && live != null) live.Done = true;
            now = waiting.Count > 0 ? waiting.Dequeue() : live != null && Time.frameCount - liveAsked <= 2 ? live : null;
            cam.enabled = now != null;
            if (now == null) return;
            var mesh = Models.Get(now.Model);
            filter.sharedMesh = mesh;
            face.sharedMaterial = now.Paint.HasValue ? Solid.Painted(now.Paint.Value) : Solid.Plain;
            stand.localRotation = Quaternion.Euler(0f, now.Turn, 0f);
            var b = mesh.bounds;
            cam.targetTexture = now.Picture;
            cam.aspect = now.Picture.width / (float)now.Picture.height;
            var way = Quaternion.Euler(now.Down, 0f, 0f);
            Vector3 middle = stand.position + stand.localRotation * new Vector3(b.center.x, 0f, b.center.z) + Vector3.up * b.center.y;
            float r = now == live ? 4.6f : Mathf.Max(b.extents.y * 1.12f, Mathf.Max(b.extents.x, b.extents.z) * 1.08f);
            float far = r / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / now.Zoom + (now == live ? 0f : Mathf.Max(b.extents.x, b.extents.z) * 0.6f);
            if (now == live) middle = stand.position + Vector3.up * 1.5f;
            cam.transform.SetPositionAndRotation(middle - way * Vector3.forward * far, way);
            cam.nearClipPlane = far * 0.2f;
            cam.farClipPlane = far * 4f;
        }

        // The windows are always in daylight, also when it is night in the town.
        private static readonly string[] Names = { "_W3SkyTop", "_W3SkyLow", "_W3Above", "_W3Below", "_W3Haze", "_W3Glow", "_W3Way", "_W3Look", "_W3Wet" };
        private static readonly Vector4[] Day =
        {
            new Vector4(0.11f, 0.33f, 0.7f, 0f), new Vector4(0.6f, 0.77f, 0.9f, 1f), new Vector4(0.36f, 0.42f, 0.5f, 1f), new Vector4(0.22f, 0.2f, 0.17f, 1f), Vector4.zero, new Vector4(1f, 0.87f, 0.63f, 0.3f),
            new Vector4(-0.47f, 0.69f, -0.55f, 0f), new Vector4(1f, 0f, 0f, 3f), new Vector4(1e6f, 0f, 0f, 1f),
        };
        private readonly Vector4[] before = new Vector4[9];

        private void Begin(ScriptableRenderContext context, Camera c)
        {
            if (c != cam) return;
            for (int i = 0; i < Names.Length; i++) { before[i] = Shader.GetGlobalVector(Names[i]); Shader.SetGlobalVector(Names[i], Day[i]); }
        }

        private void End(ScriptableRenderContext context, Camera c) { if (c == cam) for (int i = 0; i < Names.Length; i++) Shader.SetGlobalVector(Names[i], before[i]); }
    }
}
