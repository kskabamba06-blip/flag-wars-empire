using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Loads the country borders from Resources/Maps/countries.json (GeoJSON), and builds a CountryView
    /// for each country: the coloured world behind the start screen.
    /// One world unit = one degree (x = longitude, y = latitude).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class WorldMapBuilder : MonoBehaviour
    {
        [Tooltip("GeoJSON file inside a Resources folder, without the extension.")]
        [SerializeField] private string resourcePath = "Maps/countries";
        [Tooltip("Optional: drag a GeoJSON TextAsset here instead of using Resources.")]
        [SerializeField] private TextAsset mapFileOverride;

        [Header("Looks")]
        [Tooltip("Leave empty to use the Wars/MapUnlit shader.")]
        [SerializeField] private Material mapMaterial;
        [SerializeField] private Color borderColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        [SerializeField] private float borderWidth = 0.1f;

        private readonly List<CountryView> countries = new List<CountryView>();
        public string Error { get; private set; }
        public Rect WorldBounds { get; private set; } = new Rect(-180f, -60f, 360f, 145f);

        /// <summary>Every country's outlines.</summary>
        public readonly List<List<Vector2[]>> Rings = new List<List<Vector2[]>>();

        private Material sharedMaterial;
        private Transform countryRoot;

        private void Awake()
        {
            Build();
        }

        public void Build()
        {
            TextAsset file = mapFileOverride != null ? mapFileOverride : Resources.Load<TextAsset>(resourcePath);
            if (file == null)
            {
                Error = "Map file not found. Put the countries GeoJSON at Assets/Resources/" + resourcePath + ".json";
                Debug.LogError("[Wars] " + Error);
                return;
            }

            List<CountryShape> shapes;
            try
            {
                shapes = GeoJsonLoader.Load(file.text);
            }
            catch (System.Exception e)
            {
                Error = "Could not read the map file: " + e.Message;
                Debug.LogException(e);
                return;
            }

            if (shapes.Count == 0)
            {
                Error = "The map file has no countries in it.";
                Debug.LogError("[Wars] " + Error);
                return;
            }

            sharedMaterial = mapMaterial != null ? mapMaterial : CreateDefaultMaterial();
            var root = countryRoot = new GameObject("Countries").transform;
            root.SetParent(transform, false);

            var landShader = Shader.Find("Wars/MapWar");
            var fillMaterial = landShader != null ? new Material(landShader) { name = "WarsLandMaterial" } : sharedMaterial;
            float hue = Random.value;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;

            for (int i = 0; i < shapes.Count; i++)
            {
                var shape = shapes[i];
                foreach (var ring in shape.Polygons)
                    foreach (var p in ring)
                    {
                        minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                        minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                    }

                var go = new GameObject(shape.Name);
                go.transform.SetParent(root, false);
                var view = go.AddComponent<CountryView>();
                view.Build(shape, sharedMaterial, fillMaterial, borderWidth, borderColor);
                hue = (hue + 0.618034f) % 1f; // neighbours in the list get very different colours
                view.SetFill(Color.HSVToRGB(hue, Random.Range(0.28f, 0.48f), Random.Range(0.82f, 0.97f)));

                Rings.Add(shape.AllRings());
                countries.Add(view);
            }
            WorldBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);

            Debug.Log($"[Wars] Built world map: {countries.Count} countries.");
        }

        /// <summary>Hides this map while you play or edit.</summary>
        public void SetVisible(bool visible)
        {
            if (countryRoot != null) countryRoot.gameObject.SetActive(visible);
        }

        public void SetBorderWidth(float width)
        {
            foreach (var c in countries) c.SetBorderWidth(width);
        }

        private static Material CreateDefaultMaterial()
        {
            // Wars/MapUnlit (Assets/Resources/Shaders) just draws vertex colours; the others are fallbacks.
            Shader shader = Shader.Find("Wars/MapUnlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            return new Material(shader) { name = "WarsMapMaterial" };
        }
    }
}
