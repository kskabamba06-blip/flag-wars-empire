using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Loads the country borders from Resources/Maps/countries.json (GeoJSON), builds a CountryView
    /// for each country, and works out which countries border each other.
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

        [Header("Neighbours")]
        [Tooltip("Countries whose borders come this close (degrees) share a land border.")]
        [SerializeField] private float landBorderDistance = 0.05f;
        [Tooltip("Countries this close across the sea (degrees) can attack each other over the sea.")]
        [SerializeField] private float seaLaneDistance = 3f;

        public readonly List<Country> Countries = new List<Country>();
        public string Error { get; private set; }
        public Rect WorldBounds { get; private set; } = new Rect(-180f, -60f, 360f, 145f);

        /// <summary>Every country's outlines, in the same order as Countries.</summary>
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
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;

            for (int i = 0; i < shapes.Count; i++)
            {
                var shape = shapes[i];
                var country = Country.FromShape(shape, i);
                minX = Mathf.Min(minX, country.Bounds.xMin); maxX = Mathf.Max(maxX, country.Bounds.xMax);
                minY = Mathf.Min(minY, country.Bounds.yMin); maxY = Mathf.Max(maxY, country.Bounds.yMax);

                var go = new GameObject(shape.Name);
                go.transform.SetParent(root, false);
                go.AddComponent<CountryView>().Build(country, shape, sharedMaterial, fillMaterial, borderWidth, borderColor);

                Rings.Add(shape.AllRings());
                Countries.Add(country);
            }
            WorldBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);

            var links = MapGraph.FindLinks(Rings, landBorderDistance, seaLaneDistance);
            MapGraph.Connect(Countries, links);

            Debug.Log($"[Wars] Built world map: {Countries.Count} countries, {links.Count} borders and sea crossings.");
        }

        /// <summary>The country under a world position, or null for sea.</summary>
        public Country CountryAt(Vector2 worldPos)
        {
            var hit = Physics2D.OverlapPoint(worldPos);
            if (hit == null) return null;
            var view = hit.GetComponent<CountryView>();
            return view != null ? view.Country : null;
        }

        /// <summary>Hides the war map while the map editor is open.</summary>
        public void SetVisible(bool visible)
        {
            if (countryRoot != null) countryRoot.gameObject.SetActive(visible);
        }

        public void SetBorderWidth(float width)
        {
            foreach (var c in Countries) c.View.SetBorderWidth(width);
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
