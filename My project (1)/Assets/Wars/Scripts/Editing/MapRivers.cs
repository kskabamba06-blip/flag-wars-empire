using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>Blue rivers over the map editor's land. Big rivers always show, smaller ones appear as you zoom in.</summary>
    public class MapRivers : MonoBehaviour
    {
        private class Group
        {
            public int LastRank;            // the smallest rivers in it
            public float From, Full;        // pixels per degree where it starts to show, and where it shows fully
            public float Thin, Thick;       // pixels wide
            public Mesh Mesh;
            public Material Material;
            public MeshRenderer Drawing;
        }

        private static readonly Color Water = new Color(0.07f, 0.24f, 0.48f);
        private readonly Group[] groups =
        {
            new Group { LastRank = 3, From = 0f, Full = 8f, Thin = 1f, Thick = 3.6f },
            new Group { LastRank = 6, From = 12f, Full = 26f, Thin = 0.9f, Thick = 2.4f },
            new Group { LastRank = 99, From = 30f, Full = 60f, Thin = 0.7f, Thick = 1.7f },
        };

        /// <summary>False when the rivers file is missing.</summary>
        public bool Build()
        {
            var file = Resources.Load<TextAsset>("Maps/rivers");
            var shader = Shader.Find("Wars/MapLine");
            if (file == null || shader == null) return false;

            var lines = new List<MapEditorView.Edge>[groups.Length];
            for (int i = 0; i < lines.Length; i++) lines[i] = new List<MapEditorView.Edge>();
            using (var read = new BinaryReader(new MemoryStream(file.bytes)))
            {
                int count = read.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    int rank = read.ReadByte(), points = read.ReadUInt16(), group = 0;
                    while (rank > groups[group].LastRank) group++;
                    Vector2 last = Vector2.zero;
                    for (int p = 0; p < points; p++)
                    {
                        var spot = new Vector2(read.ReadInt16() / 32767f * 180f, read.ReadInt16() / 32767f * 90f);
                        if (p > 0) lines[group].Add(new MapEditorView.Edge { From = last, To = spot });
                        last = spot;
                    }
                }
            }
            Resources.UnloadAsset(file);

            for (int i = 0; i < groups.Length; i++)
            {
                var g = groups[i];
                g.Mesh = new Mesh { name = "Rivers " + (i + 1) };
                MapEditorView.FillLines(g.Mesh, lines[i]);
                g.Material = new Material(shader) { name = g.Mesh.name };
                var go = new GameObject(g.Mesh.name);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = g.Mesh;
                g.Drawing = go.AddComponent<MeshRenderer>();
                g.Drawing.sharedMaterial = g.Material;
                g.Drawing.shadowCastingMode = ShadowCastingMode.Off;
                g.Drawing.receiveShadows = false;
                g.Drawing.sortingOrder = 1; // over the land, under the names
            }
            return true;
        }

        /// <summary>Makes the rivers fit the zoom. perDegree = screen pixels per degree of the map.</summary>
        public void Fit(float perDegree, bool show)
        {
            foreach (var g in groups)
            {
                if (g.Drawing == null) continue;
                float strength = g.From <= 0f ? Mathf.Clamp(perDegree / g.Full, 0.5f, 1f) : Mathf.Clamp01((perDegree - g.From) / (g.Full - g.From));
                g.Drawing.enabled = show && strength > 0.01f;
                var c = Water;
                c.a = 0.9f * strength;
                g.Material.SetColor("_Color", c);
                g.Material.SetFloat("_Pixels", Mathf.Lerp(g.Thin, g.Thick, Mathf.InverseLerp(4f, 120f, perDegree)));
            }
        }

        private void OnDestroy()
        {
            foreach (var g in groups)
            {
                if (g.Mesh != null) Destroy(g.Mesh);
                if (g.Material != null) Destroy(g.Material);
            }
        }
    }
}
