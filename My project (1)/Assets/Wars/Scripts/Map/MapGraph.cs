using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>A border between two countries: shared land, or a sea lane between their closest points.</summary>
    public struct MapLink
    {
        public int A;
        public int B;
        public bool Land;
        public float Distance;
        public Vector2 PointA;
        public Vector2 PointB;
    }

    /// <summary>
    /// Works out which countries border each other from their outlines (no scene objects needed).
    /// 1) Outlines closer than landDistance share a land border.
    /// 2) Outlines closer than seaDistance get a sea lane, unless the lane would cross another country's land.
    /// 3) Any country or group of countries still cut off gets a lane to its nearest country,
    ///    so every country can be reached from every other.
    /// </summary>
    public static class MapGraph
    {
        /// <param name="ringsByCountry">Every outline of each country, holes included.</param>
        public static List<MapLink> FindLinks(IList<List<Vector2[]>> ringsByCountry, float landDistance, float seaDistance)
        {
            int count = ringsByCountry.Count;
            var points = new Vector2[count][];
            var rings = new Vector2[count][][];
            var bounds = new Rect[count];
            for (int i = 0; i < count; i++)
            {
                rings[i] = ringsByCountry[i].ToArray();
                var list = new List<Vector2>();
                foreach (var ring in rings[i]) list.AddRange(ring);
                points[i] = list.ToArray();

                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in points[i])
                {
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
                bounds[i] = Rect.MinMaxRect(minX, minY, maxX, maxY);
            }

            var links = FindNearbyPairs(points, landDistance, seaDistance);

            var landNeighbours = new HashSet<int>[count];
            for (int i = 0; i < count; i++) landNeighbours[i] = new HashSet<int>();
            foreach (var l in links)
            {
                if (!l.Land) continue;
                landNeighbours[l.A].Add(l.B);
                landNeighbours[l.B].Add(l.A);
            }

            // A sea lane must really go over the sea, not over or around a third country.
            links.RemoveAll(l => !l.Land && (CrossesOtherLand(l, rings, bounds)
                                             || PassesOverOtherCountry(l, rings, bounds)
                                             || HugsSharedNeighbour(l, landNeighbours, points)));
            ConnectEverything(points, links);
            return links;
        }

        /// <summary>Fills each country's Neighbors / SeaNeighbors from the links.</summary>
        public static void Connect(IList<Country> countries, IEnumerable<MapLink> links)
        {
            foreach (var link in links)
            {
                var a = countries[link.A];
                var b = countries[link.B];
                if (a.Neighbors.Contains(b)) continue;
                a.Neighbors.Add(b);
                b.Neighbors.Add(a);
                if (link.Land) continue;
                a.SeaNeighbors.Add(b);
                b.SeaNeighbors.Add(a);
            }
        }

        private struct VertexRef
        {
            public int Country;
            public Vector2 Point;
        }

        private static List<MapLink> FindNearbyPairs(Vector2[][] points, float landDistance, float seaDistance)
        {
            float cell = Mathf.Max(seaDistance, 0.1f);
            var grid = new Dictionary<long, List<VertexRef>>();
            for (int c = 0; c < points.Length; c++)
            {
                foreach (var p in points[c])
                {
                    long key = CellKey(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell));
                    if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<VertexRef>();
                    list.Add(new VertexRef { Country = c, Point = p });
                }
            }

            var closest = new Dictionary<long, MapLink>();
            float seaSqr = seaDistance * seaDistance;
            foreach (var kv in grid)
            {
                int cx = (int)(kv.Key >> 32);
                int cy = (int)(kv.Key & 0xffffffff);
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!grid.TryGetValue(CellKey(cx + dx, cy + dy), out var other)) continue;
                    foreach (var v in kv.Value)
                    foreach (var o in other)
                    {
                        if (o.Country <= v.Country) continue;
                        float d = (v.Point - o.Point).sqrMagnitude;
                        if (d > seaSqr) continue;
                        long pair = PairKey(v.Country, o.Country);
                        if (!closest.TryGetValue(pair, out var best) || d < best.Distance)
                            closest[pair] = new MapLink { A = v.Country, B = o.Country, Distance = d, PointA = v.Point, PointB = o.Point };
                    }
                }
            }

            var links = new List<MapLink>(closest.Count);
            foreach (var link in closest.Values)
            {
                var l = link;
                l.Distance = Mathf.Sqrt(l.Distance);
                l.Land = l.Distance <= landDistance;
                links.Add(l);
            }
            links.Sort((x, y) => x.A != y.A ? x.A.CompareTo(y.A) : x.B.CompareTo(y.B)); // same order every run
            return links;
        }

        // A "sea lane" that runs over a third country is really a land route through it: drop it.
        private static bool CrossesOtherLand(MapLink link, Vector2[][][] rings, Rect[] bounds)
        {
            Vector2 a = link.PointA, b = link.PointB;
            var span = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.001f, Mathf.Min(a.y, b.y) - 0.001f,
                                       Mathf.Max(a.x, b.x) + 0.001f, Mathf.Max(a.y, b.y) + 0.001f);
            for (int c = 0; c < rings.Length; c++)
            {
                if (c == link.A || c == link.B || !bounds[c].Overlaps(span)) continue;
                foreach (var ring in rings[c])
                    for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                        if (Triangulator.SegmentsCross(a, b, ring[j], ring[i])) return true;
            }
            return false;
        }

        // Samples along the lane: any point on a third country's land means it's not a sea crossing.
        private static bool PassesOverOtherCountry(MapLink link, Vector2[][][] rings, Rect[] bounds)
        {
            int samples = Mathf.Clamp(Mathf.CeilToInt(link.Distance / 0.05f), 4, 120);
            for (int s = 1; s < samples; s++)
            {
                Vector2 p = Vector2.Lerp(link.PointA, link.PointB, s / (float)samples);
                for (int c = 0; c < rings.Length; c++)
                {
                    if (c == link.A || c == link.B || !bounds[c].Contains(p)) continue;
                    int inside = 0;
                    foreach (var ring in rings[c]) if (Triangulator.Contains(ring, p)) inside++;
                    if (inside % 2 == 1) return true; // even-odd: inner rings are holes
                }
            }
            return false;
        }

        // Two countries that both border a third one, with the lane running right past it
        // (France - Netherlands along Belgium's coast), are not really sea neighbours.
        private static bool HugsSharedNeighbour(MapLink link, HashSet<int>[] landNeighbours, Vector2[][] points)
        {
            float limit = Mathf.Max(0.3f, 0.6f * link.Distance);
            foreach (int c in landNeighbours[link.A])
            {
                if (!landNeighbours[link.B].Contains(c)) continue;
                foreach (var q in points[c])
                    if (DistanceToSegment(q, link.PointA, link.PointB) < limit) return true;
            }
            return false;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            float t = lengthSqr > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        private static void ConnectEverything(Vector2[][] points, List<MapLink> links)
        {
            int n = points.Length;
            var adjacency = new List<int>[n];
            for (int i = 0; i < n; i++) adjacency[i] = new List<int>();
            foreach (var l in links) { adjacency[l.A].Add(l.B); adjacency[l.B].Add(l.A); }

            while (true)
            {
                // Label groups of connected countries.
                var group = new int[n];
                for (int i = 0; i < n; i++) group[i] = -1;
                var sizes = new List<int>();
                for (int start = 0; start < n; start++)
                {
                    if (group[start] >= 0) continue;
                    int id = sizes.Count;
                    int size = 0;
                    var stack = new Stack<int>();
                    stack.Push(start);
                    group[start] = id;
                    while (stack.Count > 0)
                    {
                        int c = stack.Pop();
                        size++;
                        foreach (int m in adjacency[c])
                        {
                            if (group[m] >= 0) continue;
                            group[m] = id;
                            stack.Push(m);
                        }
                    }
                    sizes.Add(size);
                }
                if (sizes.Count <= 1) return;

                // Join the smallest group to the nearest country outside it.
                int smallest = 0;
                for (int g = 1; g < sizes.Count; g++) if (sizes[g] < sizes[smallest]) smallest = g;

                var best = new MapLink { Distance = float.MaxValue };
                for (int a = 0; a < n; a++)
                {
                    if (group[a] != smallest) continue;
                    for (int b = 0; b < n; b++)
                    {
                        if (group[b] == smallest) continue;
                        foreach (var p in points[a])
                        foreach (var q in points[b])
                        {
                            float d = (p - q).sqrMagnitude;
                            if (d < best.Distance)
                                best = new MapLink { A = a, B = b, Distance = d, PointA = p, PointB = q };
                        }
                    }
                }

                if (best.Distance == float.MaxValue) return; // nothing to join (single country)
                best.Distance = Mathf.Sqrt(best.Distance);
                best.Land = false;
                if (best.A > best.B)
                {
                    (best.A, best.B) = (best.B, best.A);
                    (best.PointA, best.PointB) = (best.PointB, best.PointA);
                }
                links.Add(best);
                adjacency[best.A].Add(best.B);
                adjacency[best.B].Add(best.A);
            }
        }

        private static long CellKey(int x, int y) => ((long)x << 32) | (uint)y;
        private static long PairKey(int a, int b) => ((long)a << 32) | (uint)b;
    }
}
