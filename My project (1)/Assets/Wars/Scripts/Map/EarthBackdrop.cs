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

        /// <summary>Realistic ground and sea, or plain flat colours.</summary>
        public static bool Real = true;

        private Camera cam;
        private Texture2D photo;
        private RenderTexture painted;
        private MeshRenderer sea, coast, space;

        public void Build(List<List<Vector2[]>> countryRings)
        {
            cam = Camera.main;
            photo = Resources.Load<Texture2D>("Earth/earth");
            sea = MakeRenderer("Sea", MakeGrid(), "Wars/Sea", -20);
            coast = MakeRenderer("Shallow water", new Mesh(), "Wars/Coast", -19);
            MapEditorView.FillLines(coast.GetComponent<MeshFilter>().sharedMesh, Coasts(countryRings));
            space = MakeRenderer("Space", MakeSquare(600f), "Wars/Space", -21);
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (sea == null) return;
            if (photo == null && (painted == null || !painted.IsCreated())) Paint();
            Shader.SetGlobalTexture(EarthId, photo != null ? (Texture)photo : painted);
            Shader.SetGlobalFloat(PhotoId, photo != null ? 1f : 0f);
            Shader.SetGlobalFloat(RealId, Real ? 1f : 0f);

            bool globe = Shader.GetGlobalFloat(GlobeId) > 0.5f;
            space.enabled = globe;
            coast.enabled = Real && photo == null; // a photo shows the shallow water itself
            if (cam == null) return;
            cam.backgroundColor = Real ? new Color(0.02f, 0.08f, 0.16f) : MapCamera.SeaColor;
            float perDegree = Screen.height / (2f * cam.orthographicSize) * (globe ? MapEditorView.GlobeRadius * Mathf.Deg2Rad : 1f);
            coast.sharedMaterial.SetFloat(PixelsId, 5f * perDegree); // 2.5 degrees out to sea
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
            foreach (var r in new[] { sea, coast, space })
            {
                if (r == null) continue;
                Destroy(r.GetComponent<MeshFilter>().sharedMesh);
                Destroy(r.sharedMaterial);
            }
            if (painted != null)
            {
                painted.Release();
                Destroy(painted);
            }
        }
    }
}
