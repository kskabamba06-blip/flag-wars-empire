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
        private float[] keys = new float[0];
        private int[] order, corners;
        private Vector3[] points;
        private Color[] colors;
        private Vector4[] uvs;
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

        /// <summary>A streak of light or smoke from one place to another, like the way of a bullet.</summary>
        public void Line(Vector3 a, Vector3 b, float wide, Color c, float solid = 0f, int kind = 0)
        {
            Vector3 way = (b - a) * 0.5f, middle = (a + b) * 0.5f, side = Vector3.Cross(way, middle - eye);
            if (side.sqrMagnitude < 1e-8f) return;
            all.Add(new Puff { At = middle, Right = side.normalized * wide, Up = way, Color = Mixed(c, solid), Kind = kind, Far = (middle - eye).sqrMagnitude });
        }

        public void Draw(Camera cam)
        {
            if (all.Count == 0) return;
            int many = all.Count;
            if (keys.Length < many)
            {
                int room = Mathf.NextPowerOfTwo(Mathf.Max(256, many));
                keys = new float[room]; order = new int[room];
                points = new Vector3[room * 4]; colors = new Color[room * 4]; uvs = new Vector4[room * 4]; corners = new int[room * 6];
            }
            // The far ones first. Marks on the ground stay in the order in which they came.
            for (int i = 0; i < many; i++) { float far = all[i].Far; keys[i] = far >= 1e9f ? i * 128f - 1e9f : -far; order[i] = i; }
            System.Array.Sort(keys, order, 0, many);
            for (int i = 0, n = 0, t = 0; i < many; i++, n += 4)
            {
                var p = all[order[i]];
                points[n] = p.At - p.Right - p.Up; points[n + 1] = p.At - p.Right + p.Up; points[n + 2] = p.At + p.Right + p.Up; points[n + 3] = p.At + p.Right - p.Up;
                colors[n] = colors[n + 1] = colors[n + 2] = colors[n + 3] = p.Color;
                uvs[n] = new Vector4(0f, 0f, p.Kind, p.Number); uvs[n + 1] = new Vector4(0f, 1f, p.Kind, p.Number); uvs[n + 2] = new Vector4(1f, 1f, p.Kind, p.Number); uvs[n + 3] = new Vector4(1f, 0f, p.Kind, p.Number);
                corners[t++] = n; corners[t++] = n + 1; corners[t++] = n + 2; corners[t++] = n; corners[t++] = n + 2; corners[t++] = n + 3;
            }
            mesh.Clear();
            if (many * 4 > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points, 0, many * 4);
            mesh.SetColors(colors, 0, many * 4);
            mesh.SetUVs(0, uvs, 0, many * 4);
            mesh.SetTriangles(corners, 0, many * 6, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            Graphics.RenderMesh(new RenderParams(mat) { camera = cam, layer = cam.gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = mesh.bounds }, mesh, 0, Matrix4x4.identity);
        }

        public void Destroy() { Solid.Kill(mesh); Solid.Kill(mat); }
    }
}
