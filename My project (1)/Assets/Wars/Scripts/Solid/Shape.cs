using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>What a surface is made of. The shader WarsSolid paints each of them, so no pictures are needed. The numbers are the same as in WarsSolid.hlsl.</summary>
    public enum Mat
    {
        Plain = 0, Brick = 1, Windows = 2, Tiles = 3, Planks = 4, Blocks = 5, Ribs = 6, Glass = 7, Leaf = 8, Lamp = 9, Fire = 10, Paint = 11, Cloth = 12, Metal = 13,
        Road = 14, Crop = 15, Office = 16, Snow = 17, Skin = 18, Thatch = 19, Pavement = 20, Screen = 21, Red = 22, Hull = 23,
    }

    /// <summary>
    /// Builds a 3D model out of simple forms. Everything is in metres: x to the right, y up, z away from you. The front of a model looks at you (-z).
    /// </summary>
    public class Shape
    {
        private readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<Vector4> looks = new List<Vector4>(), limbs = new List<Vector4>();
        private readonly List<int> corners = new List<int>();
        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        private Matrix4x4 at = Matrix4x4.identity;
        private Color32 color = new Color32(255, 255, 255, 0);
        private float param;
        private Vector4 limb;
        private bool moves;
        private float shadeHigh = 2.6f, shadeLow = 0.62f; // the foot of everything is a little darker, as if other things kept the light away

        public int Count => points.Count;

        // ---------- Colour, material and place ----------

        /// <summary>The colour (as on the screen) and the material of what comes next. The meaning of more depends on the material.</summary>
        public Shape Use(Color c, Mat mat = Mat.Plain, float more = 0f)
        {
            color = new Color32((byte)Mathf.Clamp(c.r * 255f, 0f, 255f), (byte)Mathf.Clamp(c.g * 255f, 0f, 255f), (byte)Mathf.Clamp(c.b * 255f, 0f, 255f), (byte)mat);
            param = more;
            return this;
        }

        public Shape Shade(float low, float high) { shadeLow = low; shadeHigh = high; return this; }

        /// <summary>What comes next swings around a line at this height when the figure walks.</summary>
        public Shape Limb(float pivotY, float pivotZ, float swing, float phase) { limb = new Vector4(pivotY, pivotZ, swing, phase); moves |= swing != 0f; return this; }
        public Shape Still() { limb = Vector4.zero; return this; }

        /// <summary>Smoke comes out here.</summary>
        public Shape Top(float x, float y, float z, float much) { Vector3 p = at.MultiplyPoint3x4(new Vector3(x, y, z)); Tops.Add(new Vector4(p.x, p.y, p.z, much)); return this; }
        public readonly List<Vector4> Tops = new List<Vector4>();

        public Shape Push(float x = 0f, float y = 0f, float z = 0f, float turn = 0f, float size = 1f) => Push(new Vector3(x, y, z), Quaternion.Euler(0f, turn, 0f), Vector3.one * size);
        public Shape Push(Vector3 move, Quaternion turn, Vector3 size)
        {
            stack.Push(at);
            at *= Matrix4x4.TRS(move, turn, size);
            return this;
        }
        public Shape Pop() { at = stack.Pop(); return this; }

        // ---------- The smallest parts ----------

        private int Point(Vector3 p, Vector3 normal, float u, float v)
        {
            Vector3 q = at.MultiplyPoint3x4(p);
            points.Add(q);
            normals.Add(normal);
            colors.Add(color);
            looks.Add(new Vector4(u, v, param, Mathf.Lerp(shadeLow, 1f, Mathf.Clamp01(q.y / shadeHigh))));
            limbs.Add(limb);
            return points.Count - 1;
        }

        private Vector3 Out(Vector3 normal) => at.inverse.transpose.MultiplyVector(normal).normalized;

        private bool Mirrored => at.determinant < 0f;

        private void Corner(int a, int b, int c) { corners.Add(a); corners.Add(Mirrored ? c : b); corners.Add(Mirrored ? b : c); }

        /// <summary>A flat piece with four corners: bottom left, top left, top right, bottom right, seen from its front.</summary>
        public Shape Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float wide = -1f, float high = -1f, float u0 = 0f, float v0 = 0f)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
            n = Out(n);
            if (wide < 0f) wide = Mathf.Max((d - a).magnitude, (c - b).magnitude);
            if (high < 0f) high = Mathf.Max((b - a).magnitude, (c - d).magnitude);
            int i = Point(a, n, u0, v0);
            Point(b, n, u0, v0 + high);
            Point(c, n, u0 + wide, v0 + high);
            Point(d, n, u0 + wide, v0);
            Corner(i, i + 1, i + 2);
            Corner(i, i + 2, i + 3);
            return this;
        }

        public Shape Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Out(Vector3.Cross(b - a, c - a)), side = (c - a).normalized;
            int i = Point(a, n, 0f, 0f);
            Point(b, n, Vector3.Dot(b - a, side), Vector3.Cross(side, b - a).magnitude);
            Point(c, n, (c - a).magnitude, 0f);
            Corner(i, i + 1, i + 2);
            return this;
        }

        // ---------- Boxes and roofs ----------

        /// <summary>A box. x and z are its middle, y is its floor.</summary>
        public Shape Box(float x, float y, float z, float wide, float high, float deep, bool top = true, bool bottom = false)
        {
            float x0 = x - wide / 2f, x1 = x + wide / 2f, y1 = y + high, z0 = z - deep / 2f, z1 = z + deep / 2f;
            Vector3 P(float px, float py, float pz) => new Vector3(px, py, pz);
            Quad(P(x0, y, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y, z0));
            Quad(P(x1, y, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y, z1));
            Quad(P(x0, y, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y, z0));
            Quad(P(x1, y, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y, z1));
            if (top) Quad(P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0));
            if (bottom) Quad(P(x0, y, z1), P(x0, y, z0), P(x1, y, z0), P(x1, y, z1));
            return this;
        }

        /// <summary>A box that gets narrower (or wider) towards its top.</summary>
        public Shape Taper(float x, float y, float z, float wide, float deep, float high, float wideTop, float deepTop, float moveZ = 0f, bool bottom = false)
        {
            Vector3 P(float px, float py, float pz) => new Vector3(x + px, py, z + pz);
            float a = wide / 2f, b = deep / 2f, c = wideTop / 2f, d = deepTop / 2f, y1 = y + high, m = moveZ;
            Quad(P(-a, y, -b), P(-c, y1, m - d), P(c, y1, m - d), P(a, y, -b));
            Quad(P(a, y, b), P(c, y1, m + d), P(-c, y1, m + d), P(-a, y, b));
            Quad(P(-a, y, b), P(-c, y1, m + d), P(-c, y1, m - d), P(-a, y, -b));
            Quad(P(a, y, -b), P(c, y1, m - d), P(c, y1, m + d), P(a, y, b));
            Quad(P(-c, y1, m - d), P(-c, y1, m + d), P(c, y1, m + d), P(c, y1, m - d));
            if (bottom) Quad(P(-a, y, b), P(-a, y, -b), P(a, y, -b), P(a, y, b));
            return this;
        }

        /// <summary>The walls of a big building with windows in rows: use it with Mat.Windows or Mat.Office. One window is about "each" metres wide.</summary>
        public Shape Walls(float x, float y, float z, float wide, float high, float deep, int floors, float each)
        {
            float x0 = x - wide / 2f, x1 = x + wide / 2f, y1 = y + high, z0 = z - deep / 2f, z1 = z + deep / 2f;
            Vector3 P(float px, float py, float pz) => new Vector3(px, py, pz);
            float across = Mathf.Max(1f, Mathf.Round(wide / each)), along = Mathf.Max(1f, Mathf.Round(deep / each));
            Quad(P(x0, y, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y, z0), across, floors);
            Quad(P(x1, y, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y, z1), across, floors, 40f);
            Quad(P(x0, y, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y, z0), along, floors, 80f);
            Quad(P(x1, y, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y, z1), along, floors, 120f);
            return this;
        }

        /// <summary>A roof with a ridge from left to right. The two triangles at its ends get the colour "ends" when it is given.</summary>
        public Shape Gable(float x, float y, float z, float wide, float high, float deep, float over = 0.4f, Color? ends = null, Mat endMat = Mat.Plain)
        {
            float a = wide / 2f + over, b = deep / 2f, slope = high / b, y0 = y - over * slope, yr = y + high, thick = 0.16f;
            Vector3 P(float px, float py, float pz) => new Vector3(x + px, py, z + pz);
            float o = b + over;
            Quad(P(-a, y0, -o), P(-a, yr, 0f), P(a, yr, 0f), P(a, y0, -o));
            Quad(P(a, y0, o), P(a, yr, 0f), P(-a, yr, 0f), P(-a, y0, o));
            // the thickness and the lower side
            Quad(P(-a, y0 - thick, -o), P(-a, y0, -o), P(a, y0, -o), P(a, y0 - thick, -o));
            Quad(P(a, y0 - thick, o), P(a, y0, o), P(-a, y0, o), P(-a, y0 - thick, o));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 low = P(side * a, y0, -o), top = P(side * a, yr, 0f), high2 = P(side * a, y0, o), down = Vector3.down * thick;
                if (side < 0) { Quad(top + down, top, low, low + down); Quad(high2 + down, high2, top, top + down); }
                else { Quad(low + down, low, top, top + down); Quad(top + down, top, high2, high2 + down); }
            }
            Quad(P(a, y0 - thick, -o), P(a, yr - thick, 0f), P(-a, yr - thick, 0f), P(-a, y0 - thick, -o));
            Quad(P(-a, y0 - thick, o), P(-a, yr - thick, 0f), P(a, yr - thick, 0f), P(a, y0 - thick, o));
            var keep = color;
            float keepParam = param;
            if (ends is Color e) Use(e, endMat);
            float w = wide / 2f;
            Tri(P(-w, y, b), P(-w, yr - thick, 0f), P(-w, y, -b));
            Tri(P(w, y, -b), P(w, yr - thick, 0f), P(w, y, b));
            color = keep;
            param = keepParam;
            return this;
        }

        /// <summary>A roof that goes down to all four sides. ridge = how long its top line is, from left to right.</summary>
        public Shape Hip(float x, float y, float z, float wide, float high, float deep, float over = 0.4f, float ridge = -1f)
        {
            float a = wide / 2f + over, b = deep / 2f + over, r = (ridge < 0f ? Mathf.Max(0f, wide - deep) : ridge) / 2f, y1 = y + high, y0 = y - 0.12f;
            Vector3 P(float px, float py, float pz) => new Vector3(x + px, py, z + pz);
            Quad(P(-a, y0, -b), P(-r, y1, 0f), P(r, y1, 0f), P(a, y0, -b));
            Quad(P(a, y0, b), P(r, y1, 0f), P(-r, y1, 0f), P(-a, y0, b));
            Tri(P(-a, y0, b), P(-r, y1, 0f), P(-a, y0, -b));
            Tri(P(a, y0, -b), P(r, y1, 0f), P(a, y0, b));
            Quad(P(-a, y0, b), P(-a, y0, -b), P(a, y0, -b), P(a, y0, b));
            return this;
        }

        /// <summary>A flat piece on the ground.</summary>
        public Shape Flat(float x, float y, float z, float wide, float deep)
        {
            float x0 = x - wide / 2f, x1 = x + wide / 2f, z0 = z - deep / 2f, z1 = z + deep / 2f;
            return Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0));
        }

        /// <summary>A square beam from one point to another.</summary>
        public Shape Beam(Vector3 from, Vector3 to, float thick, float thickEnd = -1f)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.0001f) return this;
            Push(from, Quaternion.FromToRotation(Vector3.up, way / length), Vector3.one);
            if (thickEnd < 0f) Box(0f, 0f, 0f, thick, length, thick, true, true); else Taper(0f, 0f, 0f, thick, thick, length, thickEnd, thickEnd, 0f, true);
            return Pop();
        }

        // ---------- Round things ----------

        /// <summary>A round pillar, a cone or a pipe that stands up. r0 is the radius at its foot and r1 at its top.</summary>
        public Shape Cylinder(float x, float y, float z, float r0, float r1, float high, int sides = 10, bool top = true, bool bottom = false, float around = -1f)
        {
            float slope = (r0 - r1) / Mathf.Max(0.0001f, high);
            float whole = around > 0f ? around : 2f * Mathf.PI * Mathf.Max(r0, r1);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector3 n = Out(new Vector3(c, slope, s));
                Point(new Vector3(x + c * r0, y, z + s * r0), n, whole * i / sides, 0f);
                Point(new Vector3(x + c * r1, y + high, z + s * r1), n, whole * i / sides, high);
                if (i == 0) continue;
                int k = points.Count - 4;
                Corner(k, k + 1, k + 3);
                Corner(k, k + 3, k + 2);
            }
            if (top && r1 > 0.001f) Disc(x, y + high, z, r1, sides);
            if (bottom && r0 > 0.001f) Disc(x, y, z, r0, sides, true);
            return this;
        }

        /// <summary>A flat round piece that looks up (or down).</summary>
        public Shape Disc(float x, float y, float z, float r, int sides = 12, bool down = false)
        {
            Vector3 n = Out(down ? Vector3.down : Vector3.up);
            int middle = Point(new Vector3(x, y, z), n, 0f, 0f);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, c = Mathf.Cos(a) * r, s = Mathf.Sin(a) * r;
                Point(new Vector3(x + c, y, z + s), n, c, s);
                if (i == 0) continue;
                int k = points.Count - 1;
                if (down) Corner(middle, k - 1, k); else Corner(middle, k, k - 1);
            }
            return this;
        }

        /// <summary>A pipe that lies along x (or z when alongZ), like a gun or a wheel.</summary>
        public Shape Pipe(Vector3 from, Vector3 to, float r0, float r1, int sides = 10, bool ends = true)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.0001f) return this;
            Push(from, Quaternion.FromToRotation(Vector3.up, way / length), Vector3.one);
            Cylinder(0f, 0f, 0f, r0, r1, length, sides, ends, ends);
            return Pop();
        }

        /// <summary>A smooth ball. part = 0.5 makes only its upper half.</summary>
        public Shape Ball(float x, float y, float z, float rx, float ry, float rz, int sides = 12, float part = 1f)
        {
            int rows = Mathf.Max(2, Mathf.RoundToInt(sides * 0.5f * part)), first = points.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float up = Mathf.PI * (0.5f - part * j / rows), a = i * Mathf.PI * 2f / sides;
                    var d = new Vector3(Mathf.Cos(up) * Mathf.Cos(a), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(a));
                    Point(new Vector3(x + d.x * rx, y + d.y * ry, z + d.z * rz), Out(new Vector3(d.x / rx, d.y / ry, d.z / rz)), a * Mathf.Max(rx, rz), up * ry);
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + j * (sides + 1) + i, b = a + sides + 1;
                    if (j > 0) Corner(a, a + 1, b + 1);
                    if (j < rows - 1 || part < 1f) Corner(a, b + 1, b);
                }
            return this;
        }

        private static readonly Vector3[] IcoPoints = MakeIco(out IcoFaces, out IcoFew);
        private static int[] IcoFaces, IcoFew;

        private static Vector3[] MakeIco(out int[] faces, out int[] few)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var half = new Dictionary<long, int>();
            int Middle(int a, int b)
            {
                long key = (long)Mathf.Min(a, b) * 1000 + Mathf.Max(a, b);
                if (half.TryGetValue(key, out int i)) return i;
                p.Add(p[a] + p[b]);
                return half[key] = p.Count - 1;
            }
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            var g = new List<int>();
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                g.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            faces = g.ToArray();
            few = f.ToArray();
            return p.ToArray();
        }

        /// <summary>A ball with flat faces and a rough form, for leaves, stones, clouds and heaps. rough goes from 0 to about 0.4.</summary>
        public Shape Blob(float x, float y, float z, float rx, float ry, float rz, float rough = 0.18f, int seed = 0, float cutBelow = -9f) => Lump(IcoFaces, x, y, z, rx, ry, rz, rough, seed, cutBelow);

        /// <summary>The same with only 20 faces, for things that there are hundreds of.</summary>
        public Shape Nut(float x, float y, float z, float rx, float ry, float rz, float rough = 0.18f, int seed = 0) => Lump(IcoFew, x, y, z, rx, ry, rz, rough, seed, -9f);

        private Shape Lump(int[] faces, float x, float y, float z, float rx, float ry, float rz, float rough, int seed, float cutBelow)
        {
            Vector3 P(int i)
            {
                Vector3 d = IcoPoints[i];
                float r = 1f + rough * (Mathf.Repeat(Mathf.Sin(i * 12.9898f + seed * 78.233f) * 43758.547f, 1f) * 2f - 1f);
                return new Vector3(x + d.x * rx * r, y + Mathf.Max(cutBelow, d.y * r) * ry, z + d.z * rz * r);
            }
            var before = color;
            for (int i = 0; i < faces.Length; i += 3)
            {
                float light = 0.93f + 0.14f * Mathf.Repeat(Mathf.Sin((i + seed * 7) * 3.17f) * 951.35f, 1f); // no two faces have quite the same colour
                color = new Color32((byte)Mathf.Min(255f, before.r * light), (byte)Mathf.Min(255f, before.g * light), (byte)Mathf.Min(255f, before.b * light), before.a);
                Vector3 a = P(faces[i]), b = P(faces[i + 1]), c = P(faces[i + 2]);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - new Vector3(x, y, z)) < 0f) (b, c) = (c, b);
                Tri(a, b, c);
            }
            color = before;
            return this;
        }

        /// <summary>A form that is the same all around, like a bell or a vase. Each point is its radius and its height, from the bottom to the top.</summary>
        public Shape Turned(float x, float z, int sides, params float[] line)
        {
            for (int i = 0; i + 3 < line.Length; i += 2) Cylinder(x, line[i + 1], z, line[i], line[i + 2], line[i + 3] - line[i + 1], sides, false);
            return this;
        }

        // ---------- Small things that many models share ----------

        /// <summary>One window with a frame on a wall that looks at you. z is the wall.</summary>
        public Shape Window(float x, float y, float z, float wide, float high, Color frame, bool cross = true)
        {
            Use(frame).Box(x, y - 0.08f, z - 0.04f, wide + 0.24f, high + 0.2f, 0.14f);
            Use(new Color(0.55f, 0.75f, 0.88f), Mat.Glass, 1f + Mathf.Abs(x * 3.7f + y * 1.3f) % 7f);
            Quad(new Vector3(x - wide / 2f, y, z - 0.12f), new Vector3(x - wide / 2f, y + high, z - 0.12f), new Vector3(x + wide / 2f, y + high, z - 0.12f), new Vector3(x + wide / 2f, y, z - 0.12f), 1f, 1f);
            if (cross) { Use(frame).Box(x, y, z - 0.13f, 0.07f, high, 0.05f); Box(x, y + high * 0.5f, z - 0.13f, wide, 0.07f, 0.05f); }
            return this;
        }

        public Shape Door(float x, float y, float z, float wide, float high, Color c)
        {
            Use(Color.Lerp(c, Color.white, 0.55f)).Box(x, y, z - 0.03f, wide + 0.26f, high + 0.13f, 0.16f);
            Use(c, Mat.Planks).Box(x, y, z - 0.08f, wide, high, 0.14f);
            Use(new Color(0.95f, 0.8f, 0.35f)).Box(x + wide * 0.32f, y + high * 0.45f, z - 0.17f, 0.09f, 0.14f, 0.08f);
            return this;
        }

        // ---------- The finished model ----------

        public Mesh Done(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (points.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetColors(colors);
            m.SetUVs(0, looks);
            if (moves) m.SetUVs(1, limbs);
            m.SetTriangles(corners, 0);
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }
    }
}
