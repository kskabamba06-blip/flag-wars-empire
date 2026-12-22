using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>Smoke, flames, dust, snowflakes and pools of light. Fill it every frame, then Draw. All of them are drawn with one call.</summary>
    public class Puffs
    {
        private struct Puff { public Vector3 At, Right, Up; public Color Color; public float Kind, Number, Far; }

        private readonly List<Puff> all = new List<Puff>();
        private readonly Mesh mesh;
        private readonly Material mat;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector4> uvs = new List<Vector4>();
        private readonly List<int> corners = new List<int>();
        private Vector3 eye, right, up;
        /// <summary>True on the world map, where the ground is the x-y plane and up is -z.</summary>
        public bool OnMap;

        public Puffs()
        {
            mesh = new Mesh { name = "puffs", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mat = new Material(Solid.Find("Wars/Puff")) { hideFlags = HideFlags.DontSave, renderQueue = 3100 }; // after the land of the map
        }

        public void Begin(Camera cam)
        {
            all.Clear();
            eye = cam.transform.position;
            right = cam.transform.right;
            up = cam.transform.up;
        }

        // The colour is multiplied by alpha here. solid = 0: only light, 1: it covers what is behind it.
        private static Color Mixed(Color c, float solid) { Color l = c.linear; return new Color(l.r * c.a, l.g * c.a, l.b * c.a, c.a * solid); }

        /// <summary>A round thing that looks at you. kind = 0 soft ball, 1 smoke, 2 ring.</summary>
        public void Add(Vector3 at, float size, Color c, float solid = 1f, int kind = 1, float number = 0f, float turn = 0f)
        {
            float s = Mathf.Sin(turn) * size, k = Mathf.Cos(turn) * size;
            all.Add(new Puff { At = at, Right = right * k + up * s, Up = up * k - right * s, Color = Mixed(c, solid), Kind = kind, Number = number, Far = (at - eye).sqrMagnitude });
        }

        /// <summary>A pool of light or a mark that lies on the ground. turn is in degrees.</summary>
        public void Flat(Vector3 at, float wide, float deep, Color c, float turn = 0f, float solid = 0f, int kind = 0)
        {
            float a = turn * Mathf.Deg2Rad;
            if (OnMap) { all.Add(new Puff { At = at, Right = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * wide, Up = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * deep, Color = Mixed(c, solid), Kind = kind, Far = 1e9f }); return; }
            all.Add(new Puff { At = at, Right = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * wide, Up = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * deep, Color = Mixed(c, solid), Kind = kind, Far = 1e9f });
        }

        public void Draw(Camera cam)
        {
            if (all.Count == 0) return;
            all.Sort((a, b) => b.Far.CompareTo(a.Far));
            points.Clear(); colors.Clear(); uvs.Clear(); corners.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                int n = points.Count;
                points.Add(p.At - p.Right - p.Up); points.Add(p.At - p.Right + p.Up); points.Add(p.At + p.Right + p.Up); points.Add(p.At + p.Right - p.Up);
                for (int k = 0; k < 4; k++) { colors.Add(p.Color); uvs.Add(new Vector4(k > 1 ? 1f : 0f, k == 1 || k == 2 ? 1f : 0f, p.Kind, p.Number)); }
                corners.Add(n); corners.Add(n + 1); corners.Add(n + 2); corners.Add(n); corners.Add(n + 2); corners.Add(n + 3);
            }
            mesh.Clear();
            if (points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(corners, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            Graphics.RenderMesh(new RenderParams(mat) { camera = cam, layer = cam.gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = mesh.bounds }, mesh, 0, Matrix4x4.identity);
        }

        public void Destroy() { Solid.Kill(mesh); Solid.Kill(mat); }
    }
}
