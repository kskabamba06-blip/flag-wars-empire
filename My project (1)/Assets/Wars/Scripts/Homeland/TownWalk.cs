using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>A way through the town with rounded corners. Points are x and z in metres.</summary>
    public class TownWay
    {
        private readonly Vector2[] points;
        private readonly float[] far;
        public readonly float Length;

        public TownWay(IList<Vector2> p)
        {
            points = new Vector2[p.Count];
            far = new float[p.Count];
            for (int i = 0; i < p.Count; i++)
            {
                points[i] = p[i];
                far[i] = i == 0 ? 0f : far[i - 1] + (p[i] - p[i - 1]).magnitude;
            }
            Length = Mathf.Max(0.01f, far[far.Length - 1]);
        }

        public Vector2 At(float s)
        {
            if (s <= 0f) return points[0];
            if (s >= Length) return points[points.Length - 1];
            int a = 0, b = points.Length - 1;
            while (b - a > 1) { int m = (a + b) / 2; if (far[m] <= s) a = m; else b = m; }
            return Vector2.Lerp(points[a], points[b], (s - far[a]) / Mathf.Max(0.0001f, far[b] - far[a]));
        }

        /// <summary>The same, but corners are round.</summary>
        public Vector2 Soft(float s) => At(s) * 0.4f + (At(s - 1.3f) + At(s + 1.3f)) * 0.3f;
    }

    /// <summary>Finds ways on foot through the town: on pavements and paths, around every building.</summary>
    public class TownWalk
    {
        public const float Cell = 2f, Left = -242f, Front = -62f;
        public const int Wide = 224, Deep = 80; // up to x = 206 and z = 98
        public const byte Path = 2, Grass = 5, Road = 9, Field = 14;

        private readonly byte[] cost = new byte[Wide * Deep]; // 0 = nobody can walk here
        private readonly float[] best = new float[Wide * Deep], heapKey = new float[Wide * Deep * 4];
        private readonly int[] from = new int[Wide * Deep], seen = new int[Wide * Deep], done = new int[Wide * Deep], heap = new int[Wide * Deep * 4];
        private int turn, count;

        private static int X(float x) => Mathf.Clamp(Mathf.FloorToInt((x - Left) / Cell), 0, Wide - 1);
        private static int Z(float z) => Mathf.Clamp(Mathf.FloorToInt((z - Front) / Cell), 0, Deep - 1);
        private static Vector2 Middle(int cell) => new Vector2(Left + (cell % Wide + 0.5f) * Cell, Front + (cell / Wide + 0.5f) * Cell);

        public void Clear() { for (int i = 0; i < cost.Length; i++) cost[i] = Grass; }

        public void Fill(float x0, float x1, float z0, float z1, byte c)
        {
            if (x1 <= Left || z1 <= Front) return;
            for (int z = Z(z0 + 0.6f); z <= Z(z1 - 0.6f); z++) for (int x = X(x0 + 0.6f); x <= X(x1 - 0.6f); x++) cost[z * Wide + x] = c;
        }

        public byte At(float x, float z) => cost[Z(z) * Wide + X(x)];

        /// <summary>Is there nothing but grass around this point?</summary>
        public bool Empty(float x, float z, float r)
        {
            for (int k = Z(z - r); k <= Z(z + r); k++) for (int i = X(x - r); i <= X(x + r); i++) if (cost[k * Wide + i] != Grass) return false;
            return true;
        }

        /// <summary>Many feet make a path: the next people like to walk there too.</summary>
        public void Tread(TownWay way)
        {
            for (float s = 0f; s < way.Length; s += 1f) { var p = way.At(s); int i = Z(p.y) * Wide + X(p.x); if (cost[i] == Grass) cost[i] = 4; else if (cost[i] == 4) cost[i] = 3; }
        }

        /// <summary>From 0 to 1: how many feet walked here. Used to paint the ground.</summary>
        public float Worn(float x, float z)
        {
            float a = (x - Left) / Cell - 0.5f, b = (z - Front) / Cell - 0.5f;
            int i = Mathf.FloorToInt(a), k = Mathf.FloorToInt(b);
            float W(int cx, int cz) { if (cx < 0 || cz < 0 || cx >= Wide || cz >= Deep) return 0f; byte c = cost[cz * Wide + cx]; return c == 3 ? 1f : c == 4 ? 0.6f : 0f; }
            return Mathf.Lerp(Mathf.Lerp(W(i, k), W(i + 1, k), a - i), Mathf.Lerp(W(i, k + 1), W(i + 1, k + 1), a - i), b - k);
        }

        private int Nearest(Vector2 p)
        {
            int x = X(p.x), z = Z(p.y);
            for (int r = 0; r < 14; r++)
            {
                int found = -1;
                float close = 1e9f;
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r || x + dx < 0 || z + dz < 0 || x + dx >= Wide || z + dz >= Deep) continue;
                        int i = (z + dz) * Wide + x + dx;
                        if (cost[i] == 0) continue;
                        float d = (Middle(i) - p).sqrMagnitude;
                        if (d < close) { close = d; found = i; }
                    }
                if (found >= 0) return found;
            }
            return z * Wide + x;
        }

        private int[] part, line;
        private readonly List<int> sizes = new List<int>();

        /// <summary>
        /// The nearest place where the player can stand and also walk away. A place half inside a wall, or a yard that is closed on all sides, does not count.
        /// free tells if the feet fit there.
        /// </summary>
        public Vector2 Stand(Vector2 p, System.Func<Vector2, bool> free)
        {
            part ??= new int[Wide * Deep]; // which piece of open ground every square belongs to
            line ??= new int[Wide * Deep];
            System.Array.Clear(part, 0, part.Length);
            sizes.Clear();
            sizes.Add(0);
            int most = 0;
            for (int s = 0; s < part.Length; s++)
            {
                if (part[s] != 0 || !free(Middle(s))) continue;
                int n = sizes.Count, at = 0, end = 0;
                void Go(int x, int z)
                {
                    if (x < 0 || z < 0 || x >= Wide || z >= Deep) return;
                    int i = z * Wide + x;
                    if (part[i] != 0 || !free(Middle(i))) return;
                    part[i] = n;
                    line[end++] = i;
                }
                Go(s % Wide, s / Wide);
                while (at < end) { int i = line[at++], x = i % Wide, z = i / Wide; Go(x - 1, z); Go(x + 1, z); Go(x, z - 1); Go(x, z + 1); }
                sizes.Add(end);
                most = Mathf.Max(most, end);
            }
            bool Good(int i) => part[i] != 0 && sizes[part[i]] * 4 >= most;
            if (free(p) && Good(Z(p.y) * Wide + X(p.x))) return p;
            int found = -1;
            float close = 1e9f;
            for (int i = 0; i < part.Length; i++)
            {
                if (!Good(i)) continue;
                float d = (Middle(i) - p).sqrMagnitude;
                if (d < close) { close = d; found = i; }
            }
            return found < 0 ? p : Middle(found);
        }

        private void Push(int cell, float key)
        {
            if (count >= heap.Length) return;
            int i = count++;
            while (i > 0) { int up = (i - 1) / 2; if (heapKey[up] <= key) break; heap[i] = heap[up]; heapKey[i] = heapKey[up]; i = up; }
            heap[i] = cell;
            heapKey[i] = key;
        }

        private int PopSmallest()
        {
            int top = heap[0], last = heap[--count];
            float key = heapKey[count];
            int i = 0;
            while (true)
            {
                int k = i * 2 + 1;
                if (k >= count) break;
                if (k + 1 < count && heapKey[k + 1] < heapKey[k]) k++;
                if (heapKey[k] >= key) break;
                heap[i] = heap[k];
                heapKey[i] = heapKey[k];
                i = k;
            }
            heap[i] = last;
            heapKey[i] = key;
            return top;
        }

        private readonly List<Vector2> way = new List<Vector2>();
        private readonly List<int> cells = new List<int>();

        public TownWay Find(Vector2 a, Vector2 b)
        {
            int start = Nearest(a), goal = Nearest(b), gx = goal % Wide, gz = goal / Wide;
            turn++;
            count = 0;
            best[start] = 0f;
            seen[start] = turn;
            from[start] = -1;
            Push(start, 0f);
            bool there = false;
            while (count > 0)
            {
                int i = PopSmallest();
                if (done[i] == turn) continue;
                done[i] = turn;
                if (i == goal) { there = true; break; }
                int x = i % Wide, z = i / Wide;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= Wide || nz >= Deep) continue;
                        int n = nz * Wide + nx;
                        if (cost[n] == 0 || done[n] == turn) continue;
                        if (dx != 0 && dz != 0 && (cost[z * Wide + nx] == 0 || cost[nz * Wide + x] == 0)) continue; // not around a corner that is too sharp
                        float g = best[i] + (cost[i] + cost[n]) * (dx != 0 && dz != 0 ? 0.7071f : 0.5f);
                        if (seen[n] == turn && best[n] <= g) continue;
                        seen[n] = turn;
                        best[n] = g;
                        from[n] = i;
                        int ax = Mathf.Abs(nx - gx), az = Mathf.Abs(nz - gz);
                        Push(n, g + 2f * (Mathf.Max(ax, az) + 0.4142f * Mathf.Min(ax, az)));
                    }
            }
            way.Clear();
            cells.Clear();
            if (there) for (int i = goal; i >= 0; i = from[i]) cells.Add(i);
            cells.Reverse();
            way.Add(a);
            for (int i = 0; i < cells.Count;) // straight lines instead of steps, as long as the ground stays as good
            {
                way.Add(Middle(cells[i]));
                int next = i + 1;
                for (int k = Mathf.Min(cells.Count - 1, i + 40); k > i + 1; k--) if (Straight(cells[i], cells[k])) { next = k; break; }
                i = next;
            }
            way.Add(b);
            return new TownWay(way);
        }

        private bool Straight(int a, int b)
        {
            Vector2 p = Middle(a), q = Middle(b);
            int most = Mathf.Min(cost[a], cost[b]), steps = Mathf.CeilToInt((q - p).magnitude);
            for (int i = 1; i < steps; i++) { Vector2 m = Vector2.Lerp(p, q, i / (float)steps); int c = cost[Z(m.y) * Wide + X(m.x)]; if (c == 0 || c > most) return false; }
            return true;
        }
    }
}
