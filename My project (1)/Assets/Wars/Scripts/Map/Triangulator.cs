using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Ear-clipping triangulation for country outlines, with support for holes.</summary>
    public static class Triangulator
    {
        public static float SignedArea(IList<Vector2> pts)
        {
            float area = 0f;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
                area += (pts[j].x * pts[i].y) - (pts[i].x * pts[j].y);
            return area * 0.5f;
        }

        /// <summary>Area-weighted centre of a polygon (falls back to the average point).</summary>
        public static Vector2 Centroid(IList<Vector2> pts)
        {
            float a = SignedArea(pts);
            if (Mathf.Abs(a) < 1e-6f)
            {
                Vector2 sum = Vector2.zero;
                foreach (var p in pts) sum += p;
                return sum / Mathf.Max(1, pts.Count);
            }

            float cx = 0f, cy = 0f;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
            {
                float cross = (pts[j].x * pts[i].y) - (pts[i].x * pts[j].y);
                cx += (pts[j].x + pts[i].x) * cross;
                cy += (pts[j].y + pts[i].y) * cross;
            }
            return new Vector2(cx, cy) / (6f * a);
        }

        /// <summary>Even-odd test: is p inside the polygon?</summary>
        public static bool Contains(IList<Vector2> pts, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
            {
                Vector2 a = pts[i], b = pts[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Inside the outline and not in any of its holes.</summary>
        public static bool Contains(IList<Vector2> outer, IList<Vector2[]> holes, Vector2 p)
        {
            if (!Contains(outer, p)) return false;
            if (holes != null)
                foreach (var h in holes)
                    if (Contains(h, p)) return false;
            return true;
        }

        /// <summary>
        /// A point inside the polygon for labels: the centroid when it lies inside,
        /// otherwise the centre of the biggest triangle (curved countries like Croatia).
        /// </summary>
        public static Vector2 InteriorPoint(Vector2[] outer, IList<Vector2[]> holes = null)
        {
            Vector2 centroid = Centroid(outer);
            if (Contains(outer, holes, centroid)) return centroid;

            var vertices = new List<Vector2>();
            var tris = Triangulate(outer, holes, vertices);
            float bestArea = -1f;
            Vector2 best = centroid;
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                Vector2 a = vertices[tris[i]], b = vertices[tris[i + 1]], c = vertices[tris[i + 2]];
                float area = Mathf.Abs(Cross(a, b, c));
                if (area > bestArea) { bestArea = area; best = (a + b + c) / 3f; }
            }
            return best;
        }

        /// <summary>
        /// Triangulates an outline with holes. Fills `vertices` with the points the triangles use
        /// (holes are joined to the outline by thin cuts, so some points appear twice).
        /// </summary>
        public static List<int> Triangulate(Vector2[] outer, IList<Vector2[]> holes, List<Vector2> vertices)
        {
            vertices.Clear();
            if (holes == null || holes.Count == 0)
            {
                vertices.AddRange(outer);
                return Triangulate(outer);
            }
            vertices.AddRange(MergeHoles(outer, holes));
            return Triangulate(vertices);
        }

        /// <summary>Returns triangle indices into pts (a simple polygon without holes).</summary>
        public static List<int> Triangulate(IList<Vector2> pts)
        {
            var tris = new List<int>();
            int n = pts.Count;
            if (n < 3) return tris;

            // Work in counter-clockwise order.
            var idx = new List<int>(n);
            bool ccw = SignedArea(pts) > 0f;
            for (int i = 0; i < n; i++) idx.Add(ccw ? i : n - 1 - i);

            int cursor = 0;
            int sinceLastEar = 0;
            while (idx.Count > 3)
            {
                int count = idx.Count;
                cursor %= count;
                int a = idx[(cursor + count - 1) % count];
                int b = idx[cursor];
                int c = idx[(cursor + 1) % count];

                // If nothing has been clipped for a full lap the outline is messy: clip anyway.
                bool force = sinceLastEar > count;
                if (force || IsEar(pts, idx, a, b, c))
                {
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    idx.RemoveAt(cursor);
                    sinceLastEar = 0;
                }
                else
                {
                    cursor++;
                    sinceLastEar++;
                }
            }
            tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]);
            return tris;
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b)
        {
            return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        }

        private static bool IsEar(IList<Vector2> pts, List<int> idx, int a, int b, int c)
        {
            Vector2 pa = pts[a], pb = pts[b], pc = pts[c];
            if (Cross(pa, pb, pc) <= 0f) return false; // reflex or flat corner

            foreach (int k in idx)
            {
                if (k == a || k == b || k == c) continue;
                Vector2 p = pts[k];
                if (p == pa || p == pb || p == pc) continue;
                if (Cross(pa, pb, p) > 0f && Cross(pb, pc, p) > 0f && Cross(pc, pa, p) > 0f) return false;
            }
            return true;
        }

        // ---------- Holes ----------

        // Joins each hole to the outline with a two-way cut, giving one outline the ear clipper can handle.
        private static List<Vector2> MergeHoles(Vector2[] outer, IList<Vector2[]> holes)
        {
            var poly = new List<Vector2>(outer);
            if (SignedArea(poly) < 0f) poly.Reverse(); // outline counter-clockwise

            var pending = new List<List<Vector2>>();
            foreach (var h in holes)
            {
                if (h == null || h.Length < 3) continue;
                var hole = new List<Vector2>(h);
                if (SignedArea(hole) > 0f) hole.Reverse(); // holes clockwise
                pending.Add(hole);
            }
            // Rightmost holes first.
            pending.Sort((x, y) => MaxX(y).CompareTo(MaxX(x)));

            while (pending.Count > 0)
            {
                var hole = pending[0];
                pending.RemoveAt(0);

                int m = 0;
                for (int i = 1; i < hole.Count; i++) if (hole[i].x > hole[m].x) m = i;
                Vector2 from = hole[m];

                // Nearest outline point that can be reached without crossing any edge.
                var candidates = new List<int>(poly.Count);
                for (int i = 0; i < poly.Count; i++) candidates.Add(i);
                candidates.Sort((x, y) => (poly[x] - from).sqrMagnitude.CompareTo((poly[y] - from).sqrMagnitude));

                int bridge = candidates[0];
                foreach (int i in candidates)
                {
                    if (IsClear(from, poly[i], poly, hole, pending)) { bridge = i; break; }
                }

                var merged = new List<Vector2>(poly.Count + hole.Count + 2);
                for (int i = 0; i <= bridge; i++) merged.Add(poly[i]);
                for (int j = 0; j <= hole.Count; j++) merged.Add(hole[(m + j) % hole.Count]);
                merged.Add(poly[bridge]);
                for (int i = bridge + 1; i < poly.Count; i++) merged.Add(poly[i]);
                poly = merged;
            }
            return poly;
        }

        private static float MaxX(List<Vector2> pts)
        {
            float max = float.MinValue;
            foreach (var p in pts) max = Mathf.Max(max, p.x);
            return max;
        }

        private static bool IsClear(Vector2 a, Vector2 b, List<Vector2> poly, List<Vector2> hole, List<List<Vector2>> others)
        {
            if (Crosses(a, b, poly)) return false;
            if (Crosses(a, b, hole)) return false;
            foreach (var o in others) if (Crosses(a, b, o)) return false;
            return true;
        }

        private static bool Crosses(Vector2 a, Vector2 b, List<Vector2> ring)
        {
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                Vector2 p = ring[j], q = ring[i];
                if (p == a || q == a || p == b || q == b) continue; // edges touching the cut's ends
                if (SegmentsCross(a, b, p, q)) return true;
            }
            return false;
        }

        /// <summary>True when segments ab and cd properly cross each other.</summary>
        public static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Cross(c, d, a), d2 = Cross(c, d, b), d3 = Cross(a, b, c), d4 = Cross(a, b, d);
            return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
        }
    }
}
