using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wars
{
    /// <summary>One piece of land that can change hands in the map editor: a province, or a whole country
    /// when the provinces file is missing.</summary>
    public class MapRegion
    {
        public string Id;
        public string Name;
        public string OriginalName;
        public MapNation Owner;
        public MapNation OriginalOwner;
        public readonly List<Vector2[]> Polygons = new List<Vector2[]>();
        public readonly List<List<Vector2[]>> Holes = new List<List<Vector2[]>>();

        public Rect Bounds;
        public Vector2 Center;
        public double AreaKm2;

        // Fill triangles. PieceOf[i] is the polygon that vertex i belongs to.
        public Vector2[] Vertices;
        public int[] PieceOf;
        public int[] Triangles;
        public Rect[] PieceBounds;

        public bool Contains(Vector2 p)
        {
            if (!Bounds.Contains(p)) return false;
            for (int i = 0; i < Polygons.Count; i++)
                if (PieceBounds[i].Contains(p) && Triangulator.Contains(Polygons[i], Holes[i], p)) return true;
            return false;
        }

        /// <summary>Works out bounds, label position, area and fill triangles from the outlines.</summary>
        public void Prepare()
        {
            var vertices = new List<Vector2>();
            var pieces = new List<int>();
            var triangles = new List<int>();
            var piece = new List<Vector2>();
            PieceBounds = new Rect[Polygons.Count];
            AreaKm2 = 0;
            int largest = 0;
            double largestArea = -1;

            for (int i = 0; i < Polygons.Count; i++)
            {
                PieceBounds[i] = BoundsOf(Polygons[i]);
                Bounds = i == 0 ? PieceBounds[0] : Union(Bounds, PieceBounds[i]);

                double area = Km2(Polygons[i]);
                foreach (var hole in Holes[i]) area -= Km2(hole);
                AreaKm2 += area;
                if (area > largestArea) { largestArea = area; largest = i; }

                int offset = vertices.Count;
                var tris = Triangulator.Triangulate(Polygons[i], Holes[i], piece);
                foreach (var v in piece) { vertices.Add(v); pieces.Add(i); }
                foreach (int t in tris) triangles.Add(offset + t);
            }
            Vertices = vertices.ToArray();
            PieceOf = pieces.ToArray();
            Triangles = triangles.ToArray();
            Center = Triangulator.InteriorPoint(Polygons[largest], Holes[largest]);
        }

        public static Rect BoundsOf(Vector2[] ring)
        {
            Vector2 min = ring[0], max = ring[0];
            foreach (var p in ring) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(
            Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        /// <summary>Real area of an outline given in degrees (the same size anywhere on the globe).</summary>
        private static double Km2(Vector2[] ring)
        {
            const double radius = 6371.0, deg = Math.PI / 180.0;
            double sum = 0;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                sum += (ring[i].x - ring[j].x) * deg * (Math.Sin(ring[i].y * deg) + Math.Sin(ring[j].y * deg));
            return Math.Abs(sum) * radius * radius / 2.0;
        }
    }

    /// <summary>A country in the map editor.</summary>
    public class MapNation
    {
        public string Id;
        public string Name;
        public Color Color;
        /// <summary>See FlagLibrary.Get: a country code, "stripes:..." or "file:...".</summary>
        public string Flag = "";
        public bool FillWithFlag;
        /// <summary>Painted with its own colour: the flag map leaves it alone.</summary>
        public bool Painted;
        /// <summary>Land won or lost in live wars that doesn't follow province borders.</summary>
        public double ExtraKm2;
        public string CapitalRegionId = "";
        public double Population;
        public double GdpMillions;
        public readonly List<MapRegion> Regions = new List<MapRegion>();

        public double AreaKm2
        {
            get
            {
                double sum = ExtraKm2;
                foreach (var r in Regions) sum += r.AreaKm2;
                return Math.Max(0, sum);
            }
        }
    }

    // ---------- What gets saved ----------

    [Serializable]
    public class SavedMap
    {
        public int year; // 0 = today
        public List<SavedNation> nations = new List<SavedNation>();
        public List<SavedRegion> regions = new List<SavedRegion>();
        public List<SavedSplit> splits = new List<SavedSplit>();
        public List<SavedCells> cells = new List<SavedCells>();
    }

    /// <summary>Land taken in live wars: pairs of (first cell, how many cells) in LandGrid.</summary>
    [Serializable]
    public class SavedCells
    {
        public string nation;
        public List<int> runs = new List<int>();
    }

    [Serializable]
    public class SavedNation
    {
        public string id, name, color, flag, capital;
        public bool flagFill, painted;
        public double population, gdp;
    }

    /// <summary>Only regions that changed are saved.</summary>
    [Serializable]
    public class SavedRegion { public string id, name, owner; }

    [Serializable]
    public class SavedSplit { public string region; public Vector2 from, to; }

    /// <summary>
    /// The map editor's world: who owns which land, and every edit you can make to it.
    /// Kept apart from the drawing so it can be tested without pressing Play.
    /// </summary>
    public class EditableMap
    {
        public readonly List<MapRegion> Regions = new List<MapRegion>();
        public readonly List<MapNation> Nations = new List<MapNation>();
        public bool HasProvinces { get; private set; }

        /// <summary>Goes up when land changes hands or is split: the map must be rebuilt.</summary>
        public int ShapeVersion { get; private set; }
        /// <summary>The year the map shows. It decides which cities there are, and their names.</summary>
        public int Year { get; private set; } = Cities.Today;
        /// <summary>Goes up when only names, colours or flags change.</summary>
        public int LookVersion { get; private set; }

        private readonly List<SavedSplit> splits = new List<SavedSplit>();
        private readonly List<string> undo = new List<string>(), redo = new List<string>();

        /// <summary>Conquered land that has a different owner from the rest of its province.</summary>
        public List<SavedCells> Cells
        {
            get { if (cellsLate) SaveCells(settled); return cells; }
            private set { cells = value; cellsLate = false; held = null; }
        }
        private List<SavedCells> cells = new List<SavedCells>();

        // In a game the land is settled often, so only what changed is looked at.
        private class Share { public int Cells; public double Km2; }
        private ushort[] settled; // every cell's owner the last time
        private Dictionary<int, Share> held; // how much of each province (x 65536) each country (+) has
        private bool cellsLate; // "Cells" is only written down when somebody asks for it

        /// <summary>The world in small squares. Call SyncGrid after land changes hands.</summary>
        public readonly LandGrid Grid = new LandGrid();
        public void SyncGrid() { var now = Cells; Grid.Sync(this); held = null; }
        private readonly Func<EditableMap, bool> reload;
        private const int MaxUndo = 40;

        private EditableMap(Func<EditableMap, bool> source)
        {
            reload = source;
            reload(this);
            AssignColors();
        }

        // ---------- Loading the world ----------

        public static EditableMap FromCountries(string json) => new EditableMap(map =>
        {
            foreach (var shape in GeoJsonLoader.Load(json))
            {
                var nation = new MapNation
                {
                    Id = shape.Id, Name = shape.Name, Flag = shape.Iso2,
                    Population = shape.Population, GdpMillions = shape.GdpMillions,
                };
                var region = new MapRegion { Id = shape.Id, Name = shape.Name };
                region.Polygons.AddRange(shape.Polygons);
                region.Holes.AddRange(shape.Holes);
                map.AddLoaded(region, nation);
                map.Nations.Add(nation);
            }
            return true;
        });

        /// <summary>Reads the file made by Tools/make_provinces.py.</summary>
        public static EditableMap FromProvinces(byte[] data) => new EditableMap(map =>
        {
            map.HasProvinces = true;
            using (var r = new BinaryReader(new MemoryStream(data)))
            {
                if (r.ReadInt32() != 0x31525057) throw new InvalidDataException("Not a Wars provinces file.");
                int nationCount = r.ReadInt32();
                for (int i = 0; i < nationCount; i++)
                    map.Nations.Add(new MapNation
                    {
                        Id = r.ReadString(), Name = r.ReadString(), Flag = r.ReadString(),
                        Population = r.ReadDouble(), GdpMillions = r.ReadDouble(),
                    });

                foreach (var n in map.Nations) // these have no two-letter code, so they have no picture
                    if (n.Id == "CYN") n.Flag = "draw:h FFFFFF;bar C8102E .14 .08;bar C8102E .86 .08;moon C8102E .42 .5 .22 FFFFFF;star C8102E .62 .5 .1";
                    else if (n.Id == "SOL") n.Flag = "draw:h 1C7C3C FFFFFF C8102E;star 111111 .5 .5 .15";

                int regionCount = r.ReadInt32();
                for (int i = 0; i < regionCount; i++)
                {
                    var region = new MapRegion { Id = r.ReadString(), Name = r.ReadString() };
                    var owner = map.Nations[r.ReadInt32()];
                    int polygons = r.ReadInt32();
                    for (int p = 0; p < polygons; p++)
                    {
                        int rings = r.ReadInt32();
                        var holes = new List<Vector2[]>();
                        for (int k = 0; k < rings; k++)
                        {
                            var ring = new Vector2[r.ReadInt32()];
                            for (int v = 0; v < ring.Length; v++) ring[v] = new Vector2(r.ReadSingle(), r.ReadSingle());
                            if (k == 0) region.Polygons.Add(ring); else holes.Add(ring);
                        }
                        region.Holes.Add(holes);
                    }
                    map.AddLoaded(region, owner);
                }
            }
            return true;
        });

        private void AddLoaded(MapRegion region, MapNation owner)
        {
            region.OriginalName = region.Name;
            region.Owner = region.OriginalOwner = owner;
            region.Prepare();
            owner.Regions.Add(region);
            Regions.Add(region);
        }

        // Soft colours, the same every time, spread so neighbours rarely match.
        private void AssignColors()
        {
            for (int i = 0; i < Nations.Count; i++) Nations[i].Color = SoftColor(i);
        }

        public static Color SoftColor(int i)
        {
            float hue = (i * 0.618034f) % 1f;
            return Color.HSVToRGB(hue, 0.28f + 0.05f * (i % 4), 0.97f - 0.05f * (i % 3));
        }

        // ---------- Finding things ----------

        /// <summary>The country that owns the exact spot, counting land taken in wars. Null at sea.</summary>
        public MapNation NationAt(Vector2 p)
        {
            int owner = Grid.Owner[LandGrid.CellAt(p)];
            return owner > 0 && owner <= Nations.Count ? Nations[owner - 1] : null;
        }

        public MapRegion RegionAt(Vector2 p)
        {
            int cell = Grid.Region[LandGrid.CellAt(p)];
            if (cell > 0 && cell <= Regions.Count && Regions[cell - 1].Contains(p)) return Regions[cell - 1];
            foreach (var r in Regions)
                if (r.Contains(p)) return r;
            return null;
        }

        public MapNation NationById(string id) => Nations.Find(n => n.Id == id);
        public MapRegion RegionById(string id) => Regions.Find(r => r.Id == id);

        // ---------- Edits (each can be undone) ----------

        public bool CanUndo => undo.Count > 0;

        /// <summary>Call before an edit made of several small changes, such as typing a name.</summary>
        public void RememberForUndo()
        {
            string now = ToJson();
            if (undo.Count > 0 && undo[undo.Count - 1] == now) return;
            undo.Add(now);
            redo.Clear();
            if (undo.Count > MaxUndo) undo.RemoveAt(0);
        }

        public void Undo()
        {
            if (undo.Count == 0) return;
            string last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            redo.Add(ToJson());
            Apply(JsonUtility.FromJson<SavedMap>(last));
        }

        public bool CanRedo => redo.Count > 0;

        public void Redo()
        {
            if (redo.Count == 0) return;
            string next = redo[redo.Count - 1];
            redo.RemoveAt(redo.Count - 1);
            undo.Add(ToJson());
            Apply(JsonUtility.FromJson<SavedMap>(next));
        }

        public void LookChanged() => LookVersion++;

        /// <summary>
        /// Lends the world to a movie: other countries stand in the list, and they may take all the land. What comes back gives
        /// the real countries their land again, exactly as it was, also in the middle of a war.
        /// </summary>
        public Action Lend(List<MapNation> cast)
        {
            if (cellsLate) SaveCells(settled); // while the right countries are still in the list
            var nations = new List<MapNation>(Nations);
            var holders = Regions.ConvertAll(r => r.Owner);
            var land = (ushort[])Grid.Owner.Clone();
            Nations.Clear();
            Nations.AddRange(cast);
            return () =>
            {
                Nations.Clear();
                Nations.AddRange(nations);
                for (int i = 0; i < holders.Count; i++) Regions[i].Owner = holders[i];
                Array.Copy(land, Grid.Owner, land.Length);
                Grid.EverythingChanged();
            };
        }

        public void Give(MapRegion region, MapNation to)
        {
            if (region == null || to == null) return;
            RememberForUndo();
            ForgetCells(region);
            if (region.Owner != to) Transfer(region, to);
            RemoveEmptyNations();
            ShapeVersion++;
        }

        /// <summary>All of "from" joins "into"; people and money are added together.</summary>
        public void Merge(MapNation from, MapNation into)
        {
            if (from == null || into == null || from == into) return;
            RememberForUndo();
            into.Population += from.Population;
            into.GdpMillions += from.GdpMillions;
            foreach (var r in from.Regions.ToArray()) Transfer(r, into);
            foreach (var c in Cells)
                if (c.nation == from.Id) c.nation = into.Id;
            CountExtraLand();
            RemoveEmptyNations();
            ShapeVersion++;
        }

        public MapNation MakeNewNation(MapRegion region)
        {
            if (region == null || region.Owner.Regions.Count < 2) return null;
            RememberForUndo();
            ForgetCells(region);
            int n = 1;
            while (NationById("new" + n) != null) n++;
            var old = region.Owner;
            double share = old.AreaKm2 > 0 ? region.AreaKm2 / old.AreaKm2 : 0;
            var nation = new MapNation
            {
                Id = "new" + n,
                Name = region.Name,
                Color = SoftColor(Nations.Count + n * 3),
                Population = Math.Round(old.Population * share),
                GdpMillions = Math.Round(old.GdpMillions * share),
                CapitalRegionId = region.Id,
            };
            nation.Flag = FlagLibrary.Stripes(false, nation.Color * 0.75f, Color.white, nation.Color * 0.75f);
            old.Population -= nation.Population;
            old.GdpMillions -= nation.GdpMillions;
            Nations.Add(nation);
            Transfer(region, nation);
            ShapeVersion++;
            return nation;
        }

        /// <summary>Cuts a region in two along the straight line through two points.</summary>
        public bool Split(MapRegion region, Vector2 from, Vector2 to)
        {
            if (region == null || !RegionSplitter.Split(region, from, to, out _, out _)) return false;
            RememberForUndo();
            SplitNow(new SavedSplit { region = region.Id, from = from, to = to });
            ShapeVersion++;
            return true;
        }

        private void SplitNow(SavedSplit s)
        {
            var region = RegionById(s.region);
            if (region == null || !RegionSplitter.Split(region, s.from, s.to, out var a, out var b)) return;
            a.Id = region.Id + "/1"; b.Id = region.Id + "/2";
            a.Name = a.OriginalName = region.Name;
            b.Name = b.OriginalName = region.Name + " 2";
            foreach (var half in new[] { a, b })
            {
                half.OriginalOwner = region.OriginalOwner;
                half.Owner = region.Owner;
                half.Prepare();
                region.Owner.Regions.Add(half);
                Regions.Add(half);
            }
            if (region.Owner.CapitalRegionId == region.Id) region.Owner.CapitalRegionId = a.Id;
            region.Owner.Regions.Remove(region);
            Regions.Remove(region);
            splits.Add(s);
        }

        private static void Transfer(MapRegion region, MapNation to)
        {
            if (region.Owner.CapitalRegionId == region.Id) region.Owner.CapitalRegionId = "";
            region.Owner.Regions.Remove(region);
            region.Owner = to;
            to.Regions.Add(region);
        }

        private void RemoveEmptyNations() =>
            Nations.RemoveAll(n => n.Regions.Count == 0 && !Cells.Exists(c => c.nation == n.Id && c.runs.Count > 0));

        // ---------- Land taken in live wars ----------

        /// <summary>Writes each cell's owner: 1 + the place in Nations, or 0 for sea.</summary>
        public void FillOwners(ushort[] owners)
        {
            var ownerOf = OwnerOfRegions();
            for (int i = 0; i < owners.Length; i++) owners[i] = ownerOf[Grid.Region[i]];
            foreach (var c in Cells)
            {
                int n = Nations.FindIndex(x => x.Id == c.nation) + 1;
                if (n == 0) continue;
                for (int i = 0; i + 1 < c.runs.Count; i += 2)
                    for (int cell = c.runs[i], end = cell + c.runs[i + 1]; cell < end; cell++)
                        if (Grid.Region[cell] != 0) owners[cell] = (ushort)n;
            }
        }

        private ushort[] OwnerOfRegions()
        {
            var numbers = new Dictionary<MapNation, ushort>();
            for (int i = 0; i < Nations.Count; i++) numbers[Nations[i]] = (ushort)(i + 1);
            var ownerOf = new ushort[Regions.Count + 1];
            for (int i = 0; i < Regions.Count; i++)
                if (numbers.TryGetValue(Regions[i].Owner, out ushort n)) ownerOf[i + 1] = n;
            return ownerOf;
        }

        /// <summary>
        /// Keeps the borders that a live war left in Grid.Owner.
        /// "heirs" says who gets what is left of a country that was beaten.
        /// </summary>
        public void KeepBorders(Dictionary<MapNation, MapNation> heirs, bool inGame = false)
        {
            if (inGame) { Settle(heirs); return; }
            RememberForUndo();
            var owners = Grid.Owner;
            var old = new ushort[owners.Length];
            FillOwners(old);
            var before = new Dictionary<MapNation, double>();
            foreach (var n in Nations) before[n] = n.AreaKm2;

            // How much of each province does each country hold now, and how much land went from whom to whom?
            var counts = new Dictionary<int, int>();
            var moved = new Dictionary<(MapNation from, MapNation to), double>();
            var region = Grid.Region;
            int last = 0, run = 0; // cells next to each other mostly belong together, so they are counted in one go
            void Count()
            {
                if (run == 0) return;
                counts.TryGetValue(last, out int c);
                counts[last] = c + run;
                run = 0;
            }
            for (int i = 0; i < owners.Length; i++)
            {
                if (owners[i] == 0) continue;
                int key = region[i] * 65536 + owners[i];
                if (key != last) { Count(); last = key; }
                run++;
                if (old[i] == owners[i] || old[i] == 0) continue;
                var pair = (Nations[old[i] - 1], Nations[owners[i] - 1]);
                moved.TryGetValue(pair, out double km2);
                moved[pair] = km2 + LandGrid.CellKm2(i);
            }
            Count();

            // A province belongs to whoever holds most of it; the rest is remembered cell by cell.
            var most = new Dictionary<int, (int owner, int cells)>();
            foreach (var pair in counts)
            {
                int place = pair.Key / 65536, owner = pair.Key % 65536;
                if (!most.TryGetValue(place, out var best) || pair.Value > best.cells) most[place] = (owner, pair.Value);
            }
            for (int i = 0; i < Regions.Count; i++)
            {
                MapNation to = Regions[i].Owner;
                if (most.TryGetValue(i + 1, out var best)) to = Nations[best.owner - 1];
                else if (heirs.TryGetValue(to, out var heir)) to = heir;
                if (to != Regions[i].Owner) Transfer(Regions[i], to);
            }
            SaveCells(owners);
            CountExtraLand();
            MovePeople(before, moved);
            RemoveEmptyNations();
            ShapeVersion++;
        }

        /// <summary>Counts the whole world once, so that settling the land is quick later.</summary>
        public void GetReady()
        {
            if (held != null) return;
            settled ??= new ushort[Grid.Owner.Length];
            FillOwners(settled);
            var made = new Dictionary<int, Share>();
            Share share = null;
            for (int i = 0, last = 0; i < settled.Length; i++)
            {
                if (settled[i] == 0) continue;
                int key = Grid.Region[i] * 65536 + settled[i];
                if (key != last && !made.TryGetValue(key, out share)) made[key] = share = new Share();
                last = key;
                share.Cells++;
                share.Km2 += LandGrid.CellKm2(i);
            }
            held = made;
            for (int t = 0; t < Grid.TouchedTiles.Length; t++) Grid.TouchedTiles[t] = true;
        }

        // The same as KeepBorders, but it only looks at the squares of the map where something happened.
        private void Settle(Dictionary<MapNation, MapNation> heirs)
        {
            GetReady();
            var owners = Grid.Owner;
            var before = new Dictionary<MapNation, double>();
            foreach (var n in Nations) before[n] = n.AreaKm2;
            var moved = new Dictionary<(MapNation from, MapNation to), double>();
            for (int tile = 0; tile < Grid.TouchedTiles.Length; tile++)
            {
                if (!Grid.TouchedTiles[tile]) continue;
                Grid.TouchedTiles[tile] = false;
                for (int y = 0, first = LandGrid.FirstCell(tile); y < LandGrid.Tile; y++)
                    for (int i = first + y * LandGrid.W, end = i + LandGrid.Tile; i < end; i++)
                    {
                        int was = settled[i], now = owners[i];
                        if (was == now || was == 0 || now == 0) continue;
                        settled[i] = (ushort)now;
                        double km2 = LandGrid.CellKm2(i);
                        Change(Grid.Region[i] * 65536 + was, -1, -km2);
                        Change(Grid.Region[i] * 65536 + now, 1, km2);
                        var pair = (Nations[was - 1], Nations[now - 1]);
                        moved.TryGetValue(pair, out double all);
                        moved[pair] = all + km2;
                    }
            }

            var most = new Dictionary<int, (int owner, int cells)>();
            foreach (var pair in held)
            {
                int place = pair.Key / 65536, owner = pair.Key % 65536;
                if (!most.TryGetValue(place, out var best) || pair.Value.Cells > best.cells) most[place] = (owner, pair.Value.Cells);
            }
            for (int i = 0; i < Regions.Count; i++)
            {
                MapNation to = Regions[i].Owner;
                if (most.TryGetValue(i + 1, out var best)) to = Nations[best.owner - 1];
                else if (heirs.TryGetValue(to, out var heir)) to = heir;
                if (to != Regions[i].Owner) Transfer(Regions[i], to);
            }

            foreach (var n in Nations) n.ExtraKm2 = 0;
            foreach (var pair in held)
            {
                int place = pair.Key / 65536;
                MapNation by = Nations[pair.Key % 65536 - 1], of = place > 0 && place <= Regions.Count ? Regions[place - 1].Owner : by;
                if (of == by) continue;
                by.ExtraKm2 += pair.Value.Km2;
                of.ExtraKm2 -= pair.Value.Km2;
            }
            cellsLate = true;
            MovePeople(before, moved);
            ShapeVersion++;
        }

        private void Change(int key, int cellsMore, double km2More)
        {
            if (!held.TryGetValue(key, out var share)) held[key] = share = new Share();
            share.Cells += cellsMore;
            share.Km2 += km2More;
            if (share.Cells <= 0) held.Remove(key);
        }

        // People and money go with the land.
        private void MovePeople(Dictionary<MapNation, double> before, Dictionary<(MapNation from, MapNation to), double> moved)
        {
            var people = new Dictionary<MapNation, double>();
            var money = new Dictionary<MapNation, double>();
            foreach (var n in Nations) { people[n] = n.Population; money[n] = n.GdpMillions; }
            foreach (var m in moved)
            {
                MapNation from = m.Key.from, to = m.Key.to;
                double share = before[from] > 0 ? Math.Min(1, m.Value / before[from]) : 0;
                double p = Math.Min(from.Population, Math.Round(people[from] * share)), g = Math.Min(from.GdpMillions, Math.Round(money[from] * share));
                from.Population -= p; to.Population += p;
                from.GdpMillions -= g; to.GdpMillions += g;
            }
        }

        // Writes down every cell whose owner is not the owner of its province.
        private void SaveCells(ushort[] owners)
        {
            var ownerOf = OwnerOfRegions();
            var byNation = new Dictionary<ushort, SavedCells>();
            for (int i = 0; i < owners.Length; i++)
            {
                ushort o = owners[i];
                if (o == 0 || o == ownerOf[Grid.Region[i]]) continue;
                int start = i;
                while (i + 1 < owners.Length && owners[i + 1] == o && ownerOf[Grid.Region[i + 1]] != o) i++;
                if (!byNation.TryGetValue(o, out var c)) byNation[o] = c = new SavedCells { nation = Nations[o - 1].Id };
                c.runs.Add(start);
                c.runs.Add(i - start + 1);
            }
            cells = new List<SavedCells>(byNation.Values);
            cellsLate = false;
        }

        private void CountExtraLand()
        {
            foreach (var n in Nations) n.ExtraKm2 = 0;
            foreach (var c in Cells)
            {
                var n = NationById(c.nation);
                if (n == null) continue;
                for (int i = 0; i + 1 < c.runs.Count; i += 2)
                    for (int cell = c.runs[i], end = cell + c.runs[i + 1]; cell < end; cell++)
                    {
                        int region = Grid.Region[cell];
                        if (region == 0 || region > Regions.Count) continue;
                        double km2 = LandGrid.CellKm2(cell);
                        n.ExtraKm2 += km2;
                        Regions[region - 1].Owner.ExtraKm2 -= km2;
                    }
            }
        }

        // A province that is handed over goes whole: forget the parts of it that were taken in wars.
        private void ForgetCells(MapRegion region)
        {
            if (Cells.Count == 0) return;
            int number = Regions.IndexOf(region) + 1;
            foreach (var c in Cells)
            {
                var keep = new List<int>();
                for (int i = 0; i + 1 < c.runs.Count; i += 2)
                    for (int cell = c.runs[i], end = cell + c.runs[i + 1]; cell < end; cell++)
                    {
                        if (Grid.Region[cell] == number) continue;
                        if (keep.Count > 0 && keep[keep.Count - 2] + keep[keep.Count - 1] == cell) keep[keep.Count - 1]++;
                        else { keep.Add(cell); keep.Add(1); }
                    }
                c.runs = keep;
            }
            Cells.RemoveAll(c => c.runs.Count == 0);
            held = null;
            CountExtraLand();
        }

        /// <summary>The world as it was in another time. Returns the countries of that time.</summary>
        public void GoTo(Era era)
        {
            RememberForUndo();
            Reload();
            Year = era.Year;
            var people = new Dictionary<MapRegion, double>();
            foreach (var n in Nations)
            {
                double area = Math.Max(1, n.AreaKm2);
                foreach (var r in n.Regions) people[r] = n.Population * r.AreaKm2 / area * era.PeopleShare;
            }
            foreach (var p in era.Powers)
            {
                var nation = NationById(p.Id);
                if (nation == null) Nations.Add(nation = new MapNation { Id = p.Id, Color = SoftColor(Nations.Count + 7) });
                if (p.Name != null) nation.Name = p.Name;
                if (p.Flag != null) nation.Flag = p.Flag;
                foreach (var r in era.LandOf(p, Regions))
                    if (r.Owner != nation) Transfer(r, nation);
            }
            RemoveEmptyNations();
            foreach (var n in Nations)
            {
                var p = era.Find(n.Id);
                double sum = 0;
                foreach (var r in n.Regions) sum += people[r];
                if (era.IsToday) continue; // the map already knows today's people and money
                n.Population = Math.Round(p != null && p.People > 0 ? p.People * 1e6 : sum);
                n.GdpMillions = Math.Round(Math.Max(1, p != null && p.Money > 0 ? p.Money * 1000 : n.Population / 1e6 * era.MoneyPerMillion));
                if (p == null && era.OldNames.TryGetValue(n.Id, out string old)) { n.Name = old; n.Flag = ""; }
                if (p == null && era.Flags.TryGetValue(n.Id, out string flag)) n.Flag = flag;
            }
            ShapeVersion++;
        }

        /// <summary>The real world with one more country, on land that nobody wants. Call Grid.Sync after it.</summary>
        public MapNation AddFreeLand(FreeLand land)
        {
            Year = Cities.Today;
            splits.Clear();
            Nations.Clear();
            Regions.Clear();
            Cells = new List<SavedCells>();
            reload(this);
            AssignColors();
            var nation = new MapNation { Id = FreeLand.NationId, Name = land.Name, Color = new Color(0.98f, 0.82f, 0.35f), Population = 10, GdpMillions = 0.01, CapitalRegionId = FreeLand.RegionId };
            var region = new MapRegion { Id = FreeLand.RegionId, Name = land.Name };
            region.Polygons.Add(land.Outline);
            region.Holes.Add(new List<Vector2[]>());
            Nations.Add(nation);
            AddLoaded(region, nation);
            undo.Clear();
            redo.Clear();
            ShapeVersion++;
            return nation;
        }

        /// <summary>Back to the real world.</summary>
        public void Reset()
        {
            RememberForUndo();
            Reload();
            ShapeVersion++;
        }

        private void Reload()
        {
            Year = Cities.Today;
            Regions.Clear();
            Nations.Clear();
            splits.Clear();
            Cells = new List<SavedCells>();
            reload(this);
            AssignColors();
        }

        // ---------- Saving ----------

        public string ToJson()
        {
            var save = new SavedMap { year = Year };
            foreach (var n in Nations)
                save.nations.Add(new SavedNation
                {
                    id = n.Id, name = n.Name, color = ColorUtility.ToHtmlStringRGB(n.Color), flag = n.Flag,
                    capital = n.CapitalRegionId, flagFill = n.FillWithFlag, painted = n.Painted, population = n.Population, gdp = n.GdpMillions,
                });
            foreach (var r in Regions)
                if (r.Owner != r.OriginalOwner || r.Name != r.OriginalName)
                    save.regions.Add(new SavedRegion { id = r.Id, name = r.Name, owner = r.Owner.Id });
            save.splits.AddRange(splits);
            foreach (var c in Cells) save.cells.Add(new SavedCells { nation = c.nation, runs = new List<int>(c.runs) });
            return JsonUtility.ToJson(save);
        }

        public bool LoadJson(string json)
        {
            SavedMap save;
            try { save = JsonUtility.FromJson<SavedMap>(json); }
            catch (ArgumentException) { return false; }
            if (save == null || save.nations == null || save.nations.Count == 0) return false;
            RememberForUndo();
            Apply(save);
            return true;
        }

        private void Apply(SavedMap save)
        {
            int year = save.year == 0 ? Cities.Today : save.year;
            bool sameSplits = save.splits.Count == splits.Count;
            for (int i = 0; sameSplits && i < splits.Count; i++)
                sameSplits = save.splits[i].region == splits[i].region && save.splits[i].from == splits[i].from && save.splits[i].to == splits[i].to;
            if (!sameSplits)
            {
                Reload(); // brings back land that was cut
                foreach (var s in save.splits) SplitNow(s);
            }
            Year = year;

            var byId = new Dictionary<string, MapNation>();
            foreach (var r in Regions) byId[r.OriginalOwner.Id] = r.OriginalOwner; // nations that had vanished too
            Nations.Clear();
            foreach (var s in save.nations)
            {
                if (!byId.TryGetValue(s.id, out var n)) byId[s.id] = n = new MapNation { Id = s.id };
                n.Name = s.name;
                if (ColorUtility.TryParseHtmlString("#" + s.color, out var c)) n.Color = c;
                n.Flag = s.flag;
                n.CapitalRegionId = s.capital;
                n.FillWithFlag = s.flagFill;
                n.Painted = s.painted;
                n.Population = s.population;
                n.GdpMillions = s.gdp;
                Nations.Add(n);
            }

            var changed = new Dictionary<string, SavedRegion>();
            foreach (var s in save.regions) changed[s.id] = s;
            foreach (var n in byId.Values) n.Regions.Clear();
            foreach (var r in Regions)
            {
                r.Name = r.OriginalName;
                r.Owner = r.OriginalOwner;
                if (changed.TryGetValue(r.Id, out var s))
                {
                    r.Name = s.name;
                    if (byId.TryGetValue(s.owner, out var owner)) r.Owner = owner;
                }
                else if (changed.TryGetValue(r.OriginalOwner.Id, out var whole) && byId.TryGetValue(whole.owner, out var newOwner))
                    r.Owner = newOwner; // a map saved before there were provinces: the whole country moved
                r.Owner.Regions.Add(r);
                if (!Nations.Contains(r.Owner)) Nations.Add(r.Owner);
            }
            Cells = new List<SavedCells>();
            foreach (var c in save.cells ?? new List<SavedCells>())
                Cells.Add(new SavedCells { nation = c.nation, runs = GoodRuns(c.runs) });
            RemoveEmptyNations();
            if (Cells.Count > 0) SyncGrid(); // the land may be cut differently now
            CountExtraLand();
            ShapeVersion++;
        }

        // A saved file can be damaged or edited by hand: keep only cells that exist.
        private static List<int> GoodRuns(List<int> runs)
        {
            var good = new List<int>();
            for (int i = 0; runs != null && i + 1 < runs.Count; i += 2)
            {
                if (runs[i] < 0 || runs[i + 1] <= 0 || (long)runs[i] + runs[i + 1] > LandGrid.W * LandGrid.H) continue;
                good.Add(runs[i]);
                good.Add(runs[i + 1]);
            }
            return good;
        }
    }
}
