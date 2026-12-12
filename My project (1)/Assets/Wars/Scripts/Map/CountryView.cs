using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Draws one country: a filled mesh (colour = owner), border lines, and a collider for mouse clicks.
    /// Made by WorldMapBuilder at runtime.
    /// </summary>
    public class CountryView : MonoBehaviour
    {
        public Country Country { get; private set; }

        private Mesh mesh;
        private Color32[] colors;
        private Color currentFill = Color.clear;
        private readonly List<LineRenderer> borders = new List<LineRenderer>();

        private static bool? linearColorSpace;

        /// <summary>
        /// Vertex colours are not converted for the project's colour space, so convert them here
        /// (otherwise everything looks washed out in Linear space, which URP uses).
        /// </summary>
        public static Color ToRenderColor(Color color)
        {
            if (linearColorSpace == null) linearColorSpace = QualitySettings.activeColorSpace == ColorSpace.Linear;
            return linearColorSpace.Value ? color.linear : color;
        }

        public void Build(Country country, CountryShape shape, Material material, Material fillMaterial, float borderWidth, Color borderColor)
        {
            Country = country;
            country.View = this;
            name = country.Name;

            // Fill mesh: all pieces of this country in one mesh (holes left open).
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var pieceVertices = new List<Vector2>();
            for (int i = 0; i < shape.Polygons.Count; i++)
            {
                var pieceTriangles = Triangulator.Triangulate(shape.Polygons[i], shape.Holes[i], pieceVertices);
                int offset = vertices.Count;
                foreach (var p in pieceVertices) vertices.Add(p);
                foreach (int t in pieceTriangles) triangles.Add(offset + t);
            }

            // Every outline: outer rings and holes. The collider treats inner rings as holes,
            // so clicking Lesotho picks Lesotho, not South Africa around it.
            var polygons = shape.AllRings();

            mesh = new Mesh { name = country.Name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            colors = new Color32[vertices.Count];
            mesh.colors32 = colors;
            mesh.RecalculateBounds();

            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = fillMaterial;
            meshRenderer.sortingOrder = 0;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            // Collider used to find the country under the mouse.
            var collider = gameObject.AddComponent<PolygonCollider2D>();
            collider.pathCount = polygons.Count;
            for (int i = 0; i < polygons.Count; i++) collider.SetPath(i, polygons[i]);

            // Border outlines.
            Color lineColor = ToRenderColor(borderColor);
            foreach (var poly in polygons)
            {
                var go = new GameObject("Border");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = poly.Length;
                for (int i = 0; i < poly.Length; i++) line.SetPosition(i, poly[i]);
                line.sharedMaterial = material;
                line.startColor = line.endColor = lineColor;
                line.startWidth = line.endWidth = borderWidth;
                line.numCornerVertices = 0;
                line.sortingOrder = 1;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                borders.Add(line);
            }
        }

        public void SetFill(Color color)
        {
            if (color == currentFill || mesh == null) return;
            currentFill = color;
            Color32 c = ToRenderColor(color);
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
            mesh.colors32 = colors;
        }

        public void SetBorderWidth(float width)
        {
            foreach (var line in borders) line.startWidth = line.endWidth = width;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
