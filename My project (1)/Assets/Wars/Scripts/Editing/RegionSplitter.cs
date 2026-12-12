using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Cuts a region's outlines in two along a straight line. Holes and separate islands are handled.</summary>
    public static class RegionSplitter
    {
        private struct Crossing
        {
            public int Ring, Edge;      // the cut is on the edge from point Edge to point Edge + 1
            public float Along;         // position along the cutting line
            public Vector2 Point;
        }

        public static bool Split(MapRegion region, Vector2 from, Vector2 to, out MapRegion left, out MapRegion right)
        {
            left = new MapRegion();
            right = new MapRegion();
            Vector2 dir = to - from;
            if (dir.sqrMagnitude < 1e-8f) return false;
            dir.Normalize();

            for (int i = 0; i < region.Polygons.Count; i++)
            {
                SplitPolygon(region.Polygons[i], region.Holes[i], from, dir, 1f, left);
                SplitPolygon(region.Polygons[i], region.Holes[i], from, dir, -1f, right);
            }
            return left.Polygons.Count > 0 && right.Polygons.Count > 0;
        }

        // Adds the part of one polygon on the wanted side of the line to the result.
        private static void SplitPolygon(Vector2[] outer, List<Vector2[]> holes, Vector2 origin, Vector2 dir, float side, MapRegion result)
        {
            // Outer ring anticlockwise and holes clockwise, so the land is always on the left when walking a ring.
            var rings = new List<Vector2[]> { Oriented(outer, true) };
            foreach (var h in holes) rings.Add(Oriented(h, false));

            var crossings = new List<Crossing>();
            for (int r = 0; r < rings.Count; r++)
            {
                var ring = rings[r];
                for (int e = 0; e < ring.Length; e++)
                {
                    Vector2 a = ring[e], b = ring[(e + 1) % ring.Length];
                    float da = Side(a, origin, dir), db = Side(b, origin, dir);
                    if (da > 0f == db > 0f) continue;
                    Vector2 p = Vector2.Lerp(a, b, da / (da - db));
                    crossings.Add(new Crossing { Ring = r, Edge = e, Point = p, Along = Vector2.Dot(p - origin, dir) });
                }
            }
            crossings.Sort((x, y) => x.Along.CompareTo(y.Along));

            // Along the line, land lies between crossings 0-1, 2-3, ... so walking jumps between partners.
            var at = new Dictionary<long, int>();
            for (int i = 0; i < crossings.Count; i++) at[Key(crossings[i].Ring, crossings[i].Edge)] = i;

            var outers = new List<Vector2[]>();
            var inners = new List<Vector2[]>();
            var ringCut = new bool[rings.Count];
            foreach (var c in crossings) ringCut[c.Ring] = true;

            var used = new bool[crossings.Count];
            for (int i = 0; i < crossings.Count; i++)
            {
                if (used[i] || !Enters(crossings[i], rings, origin, dir, side)) continue;
                var loop = new List<Vector2>();
                int current = i;
                for (int guard = 0; guard <= crossings.Count && !used[current]; guard++)
                {
                    used[current] = true;
                    loop.Add(crossings[current].Point);
                    var ring = rings[crossings[current].Ring];
                    int edge = (crossings[current].Edge + 1) % ring.Length;
                    int exit;
                    while (true)
                    {
                        loop.Add(ring[edge]);
                        if (at.TryGetValue(Key(crossings[current].Ring, edge), out exit)) break;
                        edge = (edge + 1) % ring.Length;
                    }
                    used[exit] = true;
                    loop.Add(crossings[exit].Point);
                    current = exit ^ 1;
                    if (current >= crossings.Count) break;
                }
                AddLoop(loop, outers, inners);
            }

            for (int r = 0; r < rings.Count; r++)
            {
                if (ringCut[r] || Side(rings[r][0], origin, dir) > 0f != side > 0f) continue;
                (r == 0 ? outers : inners).Add(rings[r]);
            }

            foreach (var o in outers)
            {
                var own = new List<Vector2[]>();
                foreach (var h in inners)
                    if (Triangulator.Contains(o, h[0])) own.Add(h);
                result.Polygons.Add(o);
                result.Holes.Add(own);
            }
        }

        private static void AddLoop(List<Vector2> loop, List<Vector2[]> outers, List<Vector2[]> inners)
        {
            for (int i = loop.Count - 1; i > 0; i--)
                if ((loop[i] - loop[i - 1]).sqrMagnitude < 1e-12f) loop.RemoveAt(i);
            if (loop.Count > 1 && (loop[0] - loop[loop.Count - 1]).sqrMagnitude < 1e-12f) loop.RemoveAt(loop.Count - 1);
            if (loop.Count < 3) return;
            float area = Triangulator.SignedArea(loop);
            if (Mathf.Abs(area) < 1e-6f) return;
            (area > 0f ? outers : inners).Add(loop.ToArray());
        }

        private static bool Enters(Crossing c, List<Vector2[]> rings, Vector2 origin, Vector2 dir, float side)
        {
            var ring = rings[c.Ring];
            return Side(ring[(c.Edge + 1) % ring.Length], origin, dir) > 0f == side > 0f;
        }

        private static float Side(Vector2 p, Vector2 origin, Vector2 dir) => dir.x * (p.y - origin.y) - dir.y * (p.x - origin.x);
        private static long Key(int ring, int edge) => ((long)ring << 32) | (uint)edge;

        private static Vector2[] Oriented(Vector2[] ring, bool anticlockwise)
        {
            if (Triangulator.SignedArea(ring) > 0f == anticlockwise) return ring;
            var copy = (Vector2[])ring.Clone();
            System.Array.Reverse(copy);
            return copy;
        }
    }
}
