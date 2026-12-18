using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The whole world as small squares (cells): which piece of land each one is, and which country owns it.
    /// The map is drawn from this, and live wars take land one cell at a time.
    /// </summary>
    public class LandGrid
    {
        public const int W = 4096, H = 2048, Tile = 256;
        public const float Cell = 360f / W; // degrees

        /// <summary>For each cell: 0 = sea, otherwise 1 + the place in EditableMap.Regions.</summary>
        public readonly ushort[] Region = new ushort[W * H];
        /// <summary>For each cell: 0 = sea, otherwise 1 + the place in EditableMap.Nations.</summary>
        public readonly ushort[] Owner = new ushort[W * H];

        /// <summary>256-cell squares that changed and must be sent to the graphics card.</summary>
        public readonly bool[] DirtyTiles = new bool[(W / Tile) * (H / Tile)];
        /// <summary>The same squares, for the story of the game (see Chronicle).</summary>
        public readonly bool[] NewTiles = new bool[(W / Tile) * (H / Tile)];
        /// <summary>The same squares, for the next time the land is settled (see EditableMap.KeepBorders).</summary>
        public readonly bool[] TouchedTiles = new bool[(W / Tile) * (H / Tile)];
        /// <summary>The same squares and the ones west and south of them, for finding out who lives next to whom.</summary>
        public readonly bool[] NeighbourTiles = new bool[(W / Tile) * (H / Tile)];
        private readonly bool[] staleTiles = new bool[(W / Tile) * (H / Tile)];
        private readonly ushort[][] tileOwners = new ushort[(W / Tile) * (H / Tile)][];
        /// <summary>Goes up when the pieces of land are drawn again.</summary>
        public int RegionVersion { get; private set; }

        private readonly List<MapRegion> builtFor = new List<MapRegion>();

        public static int CellAt(Vector2 lonLat)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((lonLat.x + 180f) / Cell), 0, W - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((lonLat.y + 90f) / Cell), 0, H - 1);
            return y * W + x;
        }

        public static Vector2 LonLat(int cell) => new Vector2((cell % W + 0.5f) * Cell - 180f, (cell / W + 0.5f) * Cell - 90f);

        /// <summary>The cell a few steps away. The world is round: east of the right edge is the left edge.</summary>
        public static int Step(int cell, int dx, int dy)
        {
            int x = (cell % W + dx + W) % W, y = Mathf.Clamp(cell / W + dy, 0, H - 1);
            return y * W + x;
        }

        /// <summary>Real size of one cell. Cells near the poles are smaller.</summary>
        public static double CellKm2(int cell)
        {
            const double degreeKm = 111.195;
            double lat = ((cell / W + 0.5) * Cell - 90.0) * Math.PI / 180.0;
            return Cell * degreeKm * Cell * degreeKm * Math.Cos(lat);
        }

        /// <summary>When set, every cell that changes hands is written here (online: the host sends them to the other players).</summary>
        public List<int> Record;

        public void SetOwner(int cell, ushort nation)
        {
            Owner[cell] = nation;
            Record?.Add(cell);
            int tile = cell / W / Tile * (W / Tile) + cell % W / Tile;
            DirtyTiles[tile] = NewTiles[tile] = TouchedTiles[tile] = staleTiles[tile] = NeighbourTiles[tile] = true;
            const int across = W / Tile;
            NeighbourTiles[tile % across > 0 ? tile - 1 : tile + across - 1] = true;
            if (tile >= across) NeighbourTiles[tile - across] = true;
        }

        /// <summary>Fills in every cell again from the map's countries, provinces and conquered land.</summary>
        public void Sync(EditableMap map)
        {
            if (!SameRegions(map)) DrawRegions(map);
            map.FillOwners(Owner);
            EverythingChanged();
        }

        public void EverythingChanged()
        {
            for (int i = 0; i < DirtyTiles.Length; i++) DirtyTiles[i] = NewTiles[i] = TouchedTiles[i] = staleTiles[i] = NeighbourTiles[i] = true;
        }

        private static bool[] seen;

        /// <summary>The countries that hold land in one 256-cell square, so that nobody has to look at the whole world.</summary>
        public ushort[] OwnersIn(int tile)
        {
            if (tileOwners[tile] != null && !staleTiles[tile]) return tileOwners[tile];
            staleTiles[tile] = false;
            seen ??= new bool[65536];
            var found = new List<ushort>();
            int first = FirstCell(tile), last = 0;
            for (int y = 0; y < Tile; y++)
                for (int cell = first + y * W, end = cell + Tile; cell < end; cell++)
                {
                    int o = Owner[cell];
                    if (o == last || seen[o]) continue;
                    last = o;
                    seen[o] = true;
                    if (o != 0) found.Add((ushort)o);
                }
            foreach (ushort o in found) seen[o] = false;
            seen[0] = false;
            return tileOwners[tile] = found.ToArray();
        }

        public static int FirstCell(int tile) => tile / (W / Tile) * Tile * W + tile % (W / Tile) * Tile;

        private bool SameRegions(EditableMap map)
        {
            if (builtFor.Count != map.Regions.Count) return false;
            for (int i = 0; i < builtFor.Count; i++)
                if (builtFor[i] != map.Regions[i]) return false;
            return true;
        }

        private void DrawRegions(EditableMap map)
        {
            builtFor.Clear();
            builtFor.AddRange(map.Regions);
            Array.Clear(Region, 0, Region.Length);
            var rows = new List<List<float>>();
            var small = new List<int>();
            for (int i = 0; i < map.Regions.Count; i++)
            {
                var region = map.Regions[i];
                bool any = false;
                for (int p = 0; p < region.Polygons.Count; p++)
                {
                    bool drew = DrawPolygon(region.Polygons[p], region.Holes[p], (ushort)(i + 1), rows);
                    int middle = CellAt(region.PieceBounds[p].center);
                    if (!drew && Region[middle] == 0) // an island smaller than a cell
                    {
                        Region[middle] = (ushort)(i + 1);
                        drew = true;
                    }
                    any |= drew;
                }
                if (!any) small.Add(i);
            }
            foreach (int i in small) Region[CellAt(map.Regions[i].Center)] = (ushort)(i + 1); // Vatican City and friends
            RegionVersion++;
        }

        // Fills every cell whose middle is inside the outline.
        private bool DrawPolygon(Vector2[] outer, List<Vector2[]> holes, ushort value, List<List<float>> rows)
        {
            Rect box = MapRegion.BoundsOf(outer);
            int first = Mathf.Clamp(Mathf.FloorToInt((box.yMin + 90f) / Cell), 0, H - 1);
            int last = Mathf.Clamp(Mathf.FloorToInt((box.yMax + 90f) / Cell), 0, H - 1);
            while (rows.Count < last - first + 1) rows.Add(new List<float>());
            for (int i = 0; i <= last - first; i++) rows[i].Clear();
            AddCrossings(outer, first, last, rows);
            foreach (var hole in holes) AddCrossings(hole, first, last, rows);

            bool drew = false;
            for (int y = first; y <= last; y++)
            {
                var xs = rows[y - first];
                xs.Sort();
                for (int i = 0; i + 1 < xs.Count; i += 2)
                {
                    int from = Mathf.Max(0, Mathf.CeilToInt(xs[i] - 0.5f)), to = Mathf.Min(W - 1, Mathf.CeilToInt(xs[i + 1] - 0.5f) - 1);
                    for (int x = from; x <= to; x++)
                    {
                        Region[y * W + x] = value;
                        drew = true;
                    }
                }
            }
            return drew;
        }

        // Where the outline crosses the middle of each row of cells.
        private static void AddCrossings(Vector2[] ring, int first, int last, List<List<float>> rows)
        {
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                Vector2 a = (ring[j] + new Vector2(180f, 90f)) / Cell, b = (ring[i] + new Vector2(180f, 90f)) / Cell;
                if (a.y == b.y) continue;
                if (a.y > b.y) (a, b) = (b, a);
                int from = Mathf.Max(first, Mathf.CeilToInt(a.y - 0.5f)), to = Mathf.Min(last, Mathf.CeilToInt(b.y - 0.5f) - 1);
                for (int y = from; y <= to; y++) rows[y - first].Add(a.x + (y + 0.5f - a.y) / (b.y - a.y) * (b.x - a.x));
            }
        }
    }
}
