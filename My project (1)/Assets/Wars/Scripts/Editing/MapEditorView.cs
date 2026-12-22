using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    /// <summary>Draws an EditableMap from its grid of cells: land filled with flags or colours, province lines, borders and names.</summary>
    public class MapEditorView : MonoBehaviour
    {
        // One piece of outline, and the regions on its two sides (B is null along the coast).
        internal struct Edge
        {
            public Vector2 From, To;
            public MapRegion A, B;
        }

        private static readonly int GlobeId = Shader.PropertyToID("_WarsGlobe");
        private static readonly int TurnId = Shader.PropertyToID("_WarsGlobeTurn");
        private const int FlagWidth = 256, FlagHeight = 160;

        public const float GlobeRadius = 80f;
        private const float LongestEdge = 4f; // degrees, before land and borders are cut up to follow the globe
        public bool Globe { get; private set; }
        public bool ShowProvinces { get; set; } = true;
        public bool FlagMap { get; set; } = true;
        public bool ShowRivers { get; set; } = true;
        public bool HasRivers { get; private set; }
        public MapNames Names { get; private set; }
        /// <summary>Longitude and latitude in the middle of the globe, in degrees.</summary>
        public Vector2 GlobeCentre = new Vector2(20f, 25f);

        private EditableMap map;
        private Material material;
        private Mesh grid, near; // the whole world for the globe, and a fine net that goes with the camera of the flat map
        private MeshFilter landMesh;
        private int netWide, netHigh;
        private static readonly int NetId = Shader.PropertyToID("_Net");
        private MapRivers rivers;
        private Texture2D owners, regions, looks, places, piece;
        private Texture2DArray flags;
        private RenderTexture flagBrush;
        private readonly Dictionary<string, int> flagPlaces = new Dictionary<string, int>();
        private readonly Dictionary<MapNation, List<Rect>> flagAreas = new Dictionary<MapNation, List<Rect>>();
        private readonly Dictionary<MapRegion, int> flagOf = new Dictionary<MapRegion, int>(); // which of those each province shows
        private const int MostFlags = 6; // a country with land far apart, like an old empire, shows its flag on each big piece
        private int builtShape = -1, builtRegions = -1;

        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 2000f);

        public void Build(EditableMap source)
        {
            map = source;
            owners = CellTexture("Owners", LandGrid.W, LandGrid.H);
            regions = CellTexture("Regions", LandGrid.W, LandGrid.H);
            piece = CellTexture("Piece", LandGrid.Tile, LandGrid.Tile);
            material = new Material(Shader.Find("Wars/MapGrid")) { name = "Land" };
            material.SetTexture("_Owners", owners);
            material.SetTexture("_Regions", regions);

            grid = EarthBackdrop.MakeGrid();
            var go = new GameObject("Land");
            go.transform.SetParent(transform, false);
            landMesh = go.AddComponent<MeshFilter>();
            landMesh.sharedMesh = grid;
            near = MakeNet();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            rivers = new GameObject("Rivers").AddComponent<MapRivers>();
            rivers.transform.SetParent(transform, false);
            HasRivers = rivers.Build();

            Names = new GameObject("Names").AddComponent<MapNames>();
            Names.transform.SetParent(transform, false);
            Names.Build(map);
        }

        private static Texture2D CellTexture(string label, int width, int height) =>
            new Texture2D(width, height, TextureFormat.RG16, false, true) { name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        // Web browsers can't copy from picture to picture on the graphics card, so there the pictures go up from memory.
        private static bool CanCopy => Application.platform != RuntimePlatform.WebGLPlayer;
        private bool flagsWaiting;
        private float ownersSent;
        private Texture2D flagReader;

        private void OnEnable() => ApplyGlobe();
        private void OnDisable() => Shader.SetGlobalFloat(GlobeId, 0f);

        private void LateUpdate()
        {
            ApplyGlobe();
            if (material == null) return;
            SendChangedCells();
            var cam = Camera.main;
            if (cam == null) return;
            float perDegree = Screen.height / (2f * cam.orthographicSize) * (Globe ? GlobeRadius * Mathf.Deg2Rad : 1f);
            material.SetFloat("_Pixel", 1f / (perDegree * LandGrid.Cell));
            material.SetVector("_Wash", FlagMap ? new Vector4(0.8f, 0.52f) : new Vector4(0.58f, 0.4f));
            LayNet(cam);
            rivers.Fit(perDegree, ShowRivers);
            // Province lines only show once there is room for them.
            material.SetFloat("_Provinces", ShowProvinces && map.HasProvinces ? Mathf.Clamp01((perDegree - 14f) / 30f) * 0.4f : 0f);
        }

        // ---------- The land in 3D ----------

        private Mesh MakeNet()
        {
            netWide = Stage3D.Strong ? 320 : 180;
            netHigh = Stage3D.Strong ? 200 : 112;
            var points = new Vector3[(netWide + 1) * (netHigh + 1)];
            var corners = new int[netWide * netHigh * 6];
            for (int y = 0, i = 0, t = 0; y <= netHigh; y++)
                for (int x = 0; x <= netWide; x++, i++)
                {
                    points[i] = new Vector3(x, y, 0f);
                    if (x == netWide || y == netHigh) continue;
                    corners[t++] = i; corners[t++] = i + netWide + 1; corners[t++] = i + netWide + 2;
                    corners[t++] = i; corners[t++] = i + netWide + 2; corners[t++] = i + 1;
                }
            var m = new Mesh { name = "Net", hideFlags = HideFlags.DontSave, vertices = points };
            m.triangles = corners;
            m.bounds = Everywhere;
            return m;
        }

        // The net lies over the part of the map that you see. Its corners stay on the same places of the world, so the mountains don't shake.
        private void LayNet(Camera cam)
        {
            landMesh.sharedMesh = Globe ? grid : near;
            var info = Shader.GetGlobalTexture("_WarsInfo");
            int width = info != null ? info.width : 2048;
            if (Globe) { material.SetVector(NetId, Vector4.zero); Map3D.TellShaders(2f, width); return; }
            Rect seen = Map3D.Seen(cam);
            float x0 = Mathf.Max(-180f, seen.xMin), x1 = Mathf.Min(180f, seen.xMax), y0 = Mathf.Max(-90f, seen.yMin), y1 = Mathf.Min(90f, seen.yMax);
            float step = Mathf.Max((x1 - x0) / (netWide - 2), (y1 - y0) / (netHigh - 2), 0.01f);
            step = 360f / 32768f * Mathf.Pow(2f, Mathf.Ceil(Mathf.Log(step / (360f / 32768f), 2f) * 2f) / 2f);
            x0 = Mathf.Floor((x0 + 180f) / step) * step - 180f;
            y0 = Mathf.Floor((y0 + 90f) / step) * step - 90f;
            material.SetVector(NetId, new Vector4(x0, y0, step, 1f));
            Map3D.TellShaders(step, width);
        }

        private void ApplyGlobe()
        {
            Shader.SetGlobalFloat(GlobeId, Globe ? 1f : 0f);
            Shader.SetGlobalVector(TurnId, new Vector4(GlobeCentre.x * Mathf.Deg2Rad, GlobeCentre.y * Mathf.Deg2Rad, GlobeRadius, 0f));
        }

        public void SetGlobe(bool on)
        {
            Globe = on;
            ApplyGlobe();
        }

        // ---------- Positions ----------

        /// <summary>Where a longitude and latitude is drawn. False when it is on the far side of the globe.</summary>
        public bool Project(Vector2 lonLat, out Vector2 world)
        {
            world = lonLat;
            if (!Globe) return true;
            float lon = (lonLat.x - GlobeCentre.x) * Mathf.Deg2Rad, lat = lonLat.y * Mathf.Deg2Rad, mid = GlobeCentre.y * Mathf.Deg2Rad;
            world = new Vector2(Mathf.Cos(lat) * Mathf.Sin(lon),
                                Mathf.Cos(mid) * Mathf.Sin(lat) - Mathf.Sin(mid) * Mathf.Cos(lat) * Mathf.Cos(lon)) * GlobeRadius;
            return Mathf.Sin(mid) * Mathf.Sin(lat) + Mathf.Cos(mid) * Mathf.Cos(lat) * Mathf.Cos(lon) > 0.05f;
        }

        /// <summary>The longitude and latitude under a drawn position. False when it misses the globe.</summary>
        public bool Unproject(Vector2 world, out Vector2 lonLat)
        {
            lonLat = world;
            if (!Globe) return true;
            Vector2 p = world / GlobeRadius;
            float square = p.sqrMagnitude;
            if (square >= 1f) return false;
            float z = Mathf.Sqrt(1f - square), mid = GlobeCentre.y * Mathf.Deg2Rad;
            float lat = Mathf.Asin(Mathf.Clamp(p.y * Mathf.Cos(mid) + z * Mathf.Sin(mid), -1f, 1f));
            float lon = Mathf.Atan2(p.x, z * Mathf.Cos(mid) - p.y * Mathf.Sin(mid)) * Mathf.Rad2Deg + GlobeCentre.x;
            lonLat = new Vector2(Mathf.Repeat(lon + 180f, 360f) - 180f, lat * Mathf.Rad2Deg);
            return true;
        }

        // ---------- Drawing ----------

        /// <summary>Redraws whatever changed. Selection is a country, or one province of it.</summary>
        public void Refresh(MapNation selected, MapRegion selectedRegion)
        {
            if (builtShape != map.ShapeVersion)
            {
                builtShape = map.ShapeVersion;
                map.SyncGrid();
                if (builtRegions != map.Grid.RegionVersion)
                {
                    builtRegions = map.Grid.RegionVersion;
                    regions.SetPixelData(map.Grid.Region, 0);
                    regions.Apply(false);
                }
                flagAreas.Clear();
                flagOf.Clear();
                foreach (var n in map.Nations) LayFlags(n);
                Names.Place();
            }
            else Names.CheckNames();

            WriteLooks(selected);
            material.SetFloat("_SelectedNation", selected != null ? map.Nations.IndexOf(selected) + 1 : 0);
            material.SetFloat("_SelectedRegion", selectedRegion != null ? map.Regions.IndexOf(selectedRegion) + 1 : 0);
        }

        /// <summary>Other countries are on the map now (a movie began or ended): everything is drawn again, but the cells stay as they are.</summary>
        public void ShowAgain()
        {
            builtShape = map.ShapeVersion;
            flagAreas.Clear();
            flagOf.Clear();
            foreach (var n in map.Nations) LayFlags(n);
            Names.Place();
            Refresh(null, null);
        }

        /// <summary>After a war in the game against bots: only these countries changed, so the rest can stay as it is.</summary>
        public void LandMoved(IEnumerable<MapNation> nations, MapNation selected)
        {
            builtShape = map.ShapeVersion;
            foreach (var n in nations)
            {
                if (n.Regions.Count == 0) Names.Hide(n);
                else
                {
                    LayFlags(n);
                    Names.PlaceSoon(n);
                }
            }
            Refresh(selected, null);
        }

        // One row for each country: where its flag lies, its colour, its flag, how bright it is, and where its other flags lie.
        private void WriteLooks(MapNation selected)
        {
            const int Columns = 2 + MostFlags;
            if (looks == null || looks.height < map.Nations.Count)
            {
                if (looks != null) Destroy(looks);
                looks = new Texture2D(Columns, map.Nations.Count + 32, TextureFormat.RGBAFloat, false, true) { name = "Looks", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                material.SetTexture("_Nations", looks);
            }
            var pixels = new Color[Columns * looks.height];
            for (int i = 0; i < map.Nations.Count; i++)
            {
                var n = map.Nations[i];
                if (!flagAreas.TryGetValue(n, out var areas)) areas = LayFlags(n);
                for (int k = 0; k < areas.Count; k++)
                    pixels[i * Columns + (k == 0 ? 0 : k + 2)] = new Color(areas[k].center.x, areas[k].center.y, Mathf.Max(areas[k].width, 0.01f), Mathf.Max(areas[k].height, 0.01f));
                Color c = n.Color.linear;
                c.a = ShowsFlag(n) ? FlagPlace(n.Flag) + 1 : 0f;
                pixels[i * Columns + 1] = c;
                pixels[i * Columns + 2] = new Color(n == selected ? 0.06f : 0f, 0f, 0f, 0f);
            }
            looks.SetPixels(pixels);
            looks.Apply(false);
            if (flagsWaiting) flags.Apply(true);
            flagsWaiting = false;
            WritePlaces();
        }

        // Each big piece of a country's land gets a flag. Provinces on small islands take the nearest one.
        private List<Rect> LayFlags(MapNation n)
        {
            var groups = Groups(n);
            var big = Biggest(groups, MostFlags, out _);
            foreach (var group in groups)
            {
                int flag = big.IndexOf(group);
                if (flag < 0)
                {
                    float nearest = float.MaxValue;
                    for (int i = 0; i < big.Count; i++)
                    {
                        Vector2 off = group.Box.center - big[i].Box.center;
                        float away = new Vector2(Mathf.Max(Mathf.Abs(off.x) - big[i].Box.width / 2f, 0f), Mathf.Max(Mathf.Abs(off.y) - big[i].Box.height / 2f, 0f)).sqrMagnitude;
                        if (away < nearest) { nearest = away; flag = i; }
                    }
                }
                foreach (var region in group.Regions) flagOf[region] = flag;
            }
            return flagAreas[n] = big.ConvertAll(g => g.Box);
        }

        // One dot for each province: the number of its country, and where that country's flag for it stands in "looks".
        private void WritePlaces()
        {
            const int Across = 128;
            int rows = map.Regions.Count / Across + 1;
            if (places == null || places.height < rows)
            {
                if (places != null) Destroy(places);
                places = new Texture2D(Across, rows + 8, TextureFormat.RGFloat, false, true) { name = "Places", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                material.SetTexture("_Places", places);
            }
            var numbers = new Dictionary<MapNation, int>();
            for (int i = 0; i < map.Nations.Count; i++) numbers[map.Nations[i]] = i + 1;
            var dots = new Vector2[Across * places.height];
            for (int i = 0; i < map.Regions.Count; i++)
            {
                var region = map.Regions[i];
                if (region.Owner != null && numbers.TryGetValue(region.Owner, out int number) && flagOf.TryGetValue(region, out int flag))
                    dots[i] = new Vector2(number, flag == 0 ? 0 : flag + 2);
            }
            places.SetPixelData(dots, 0);
            places.Apply(false);
        }

        public bool ShowsFlag(MapNation n) => n.FillWithFlag || (FlagMap && !n.Painted);

        // All flags share one texture with a layer for each flag. Returns the layer, or -1 when there is no picture.
        private int FlagPlace(string flag)
        {
            var picture = FlagLibrary.Get(flag);
            if (picture == null) return -1;
            if (flagPlaces.TryGetValue(flag, out int place)) return place;

            if (flags == null || flagPlaces.Count >= flags.depth)
            {
                var bigger = new Texture2DArray(FlagWidth, FlagHeight, flags == null ? 280 : flags.depth + 64, TextureFormat.RGBA32, true, false)
                {
                    name = "Flags", wrapMode = TextureWrapMode.Mirror, filterMode = FilterMode.Trilinear, anisoLevel = 2, hideFlags = HideFlags.DontSave,
                };
                if (CanCopy)
                {
                    bigger.Apply(false, true);
                    for (int i = 0; i < flagPlaces.Count; i++)
                        for (int m = 0; m < bigger.mipmapCount; m++) Graphics.CopyTexture(flags, i, m, bigger, i, m);
                }
                else
                    for (int i = 0; i < flagPlaces.Count; i++) bigger.SetPixels32(flags.GetPixels32(i, 0), i, 0);
                if (flags != null) Destroy(flags);
                flags = bigger;
                material.SetTexture("_Flags", flags);
            }
            if (flagBrush == null)
                flagBrush = new RenderTexture(FlagWidth, FlagHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false };
            place = flagPlaces.Count;
            Graphics.Blit(picture, flagBrush);
            flagBrush.GenerateMips();
            if (CanCopy)
                for (int m = 0; m < flags.mipmapCount; m++) Graphics.CopyTexture(flagBrush, 0, m, flags, place, m);
            else
            {
                if (flagReader == null) flagReader = new Texture2D(FlagWidth, FlagHeight, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                var before = RenderTexture.active;
                RenderTexture.active = flagBrush;
                flagReader.ReadPixels(new Rect(0, 0, FlagWidth, FlagHeight), 0, 0);
                RenderTexture.active = before;
                flags.SetPixels32(flagReader.GetPixels32(), place, 0);
                flagsWaiting = true;
            }
            flagPlaces[flag] = place;
            return place;
        }

        private ushort[] squarePixels;
        private int nextSquare;

        // Sends only the squares of the world where land changed hands.
        private void SendChangedCells()
        {
            var land = map.Grid;
            int changed = 0;
            foreach (bool dirty in land.DirtyTiles)
                if (dirty) changed++;
            if (changed == 0) return;
            if (!CanCopy && Time.unscaledTime - ownersSent < 0.2f) return; // the whole map goes up each time
            if (changed > 64 || !CanCopy)
            {
                ownersSent = Time.unscaledTime;
                owners.SetPixelData(land.Owner, 0);
                owners.Apply(false);
                System.Array.Clear(land.DirtyTiles, 0, land.DirtyTiles.Length);
                return;
            }
            const int size = LandGrid.Tile, across = LandGrid.W / LandGrid.Tile;
            var pixels = squarePixels ??= new ushort[size * size];
            // With wars all over the world only a few squares are sent at a time, so the game stays smooth.
            for (int i = 0, sent = 0; i < land.DirtyTiles.Length && sent < 5; i++)
            {
                int t = nextSquare = (nextSquare + 1) % land.DirtyTiles.Length;
                if (!land.DirtyTiles[t]) continue;
                sent++;
                land.DirtyTiles[t] = false;
                int left = t % across * size, bottom = t / across * size;
                for (int y = 0; y < size; y++) System.Array.Copy(land.Owner, (bottom + y) * LandGrid.W + left, pixels, y * size, size);
                piece.SetPixelData(pixels, 0);
                piece.Apply(false);
                Graphics.CopyTexture(piece, 0, 0, 0, 0, size, size, owners, 0, 0, left, bottom);
            }
        }

        /// <summary>Land of one country lying close together.</summary>
        public class LandGroup
        {
            public Rect Box;
            public float Size, Home; // Home: how much of it has been this country's land all along (on today's map)
            public readonly List<MapRegion> Regions = new List<MapRegion>();
        }

        /// <summary>The box around a country's mainland: of all its groups of land lying close together, the one with the most land.</summary>
        public static Rect MainArea(MapNation nation) => Groups(nation)[0].Box;

        /// <summary>Where to look for a country: its home (the land that still has its name today), or its mainland when it holds nothing there.</summary>
        public static Rect HomeArea(MapNation nation)
        {
            var groups = Groups(nation);
            return groups[Homeland(groups)].Box;
        }

        /// <summary>
        /// A country's groups of land lying close together: first the one with the most land, then its home, then its other
        /// big pieces. "Sure" says how many of them are its mainland and its home.
        /// </summary>
        public static List<LandGroup> Areas(MapNation nation, int most, out int sure) => Biggest(Groups(nation), most, out sure);

        private static List<LandGroup> Biggest(List<LandGroup> groups, int most, out int sure)
        {
            int homeland = Homeland(groups);
            sure = homeland > 0 ? 2 : 1;
            var found = new List<LandGroup> { groups[0] };
            if (homeland > 0 && found.Count < most) found.Add(groups[homeland]);
            for (int i = 1; i < groups.Count && found.Count < most; i++)
            {
                // The far east of Russia lies on the left edge of the map: it belongs to the flag on the right edge.
                if (i == homeland || groups[i].Size < 5f || (groups[i].Box.xMin < -179.5f && groups[0].Box.xMax > 179.5f)) continue;
                // An island beside home, like Sardinia, is a part of the flag there.
                if (groups[i].Home > 0f && Mostly(groups[i].Box, groups[homeland].Box)) continue;
                found.Add(groups[i]);
            }
            return found;
        }

        // Does most of this box lie inside the other one?
        private static bool Mostly(Rect box, Rect inside)
        {
            float wide = Mathf.Min(box.xMax, inside.xMax) - Mathf.Max(box.xMin, inside.xMin), high = Mathf.Min(box.yMax, inside.yMax) - Mathf.Max(box.yMin, inside.yMin);
            return wide > 0f && high > 0f && wide * high > 0.6f * box.width * box.height;
        }

        private static int Homeland(List<LandGroup> groups)
        {
            int best = 0;
            for (int i = 1; i < groups.Count; i++)
                if (groups[i].Home > groups[best].Home) best = i;
            return best;
        }

        // Land belongs together when there is at most one degree of sea in between. Home and the colonies over the sea stay
        // apart, so each gets its own flag. Sorted from big to small.
        private static List<LandGroup> Groups(MapNation nation)
        {
            const float OverSea = 1f, Touching = 0.1f;
            var pieces = new List<(Rect box, MapRegion region, bool home)>();
            foreach (var region in nation.Regions)
                foreach (var box in region.PieceBounds) pieces.Add((box, region, region.OriginalOwner != null && region.OriginalOwner.Id == nation.Id));
            pieces.Sort((a, b) => a.box.xMin.CompareTo(b.box.xMin));

            var joined = new int[pieces.Count]; // each piece points to another one of its group
            for (int i = 0; i < joined.Length; i++) joined[i] = i;
            int First(int i)
            {
                while (joined[i] != i) i = joined[i] = joined[joined[i]];
                return i;
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                Rect a = pieces[i].box;
                for (int k = i + 1; k < pieces.Count && pieces[k].box.xMin <= a.xMax + OverSea; k++)
                {
                    Rect b = pieces[k].box;
                    float near = pieces[i].home == pieces[k].home ? OverSea : Touching;
                    if (b.xMin <= a.xMax + near && b.yMin <= a.yMax + near && b.yMax >= a.yMin - near) joined[First(k)] = First(i);
                }
            }

            var groups = new List<LandGroup>();
            var byFirst = new Dictionary<int, LandGroup>();
            var biggest = new Dictionary<MapRegion, (float size, LandGroup group)>(); // a province lies where its biggest piece is
            for (int i = 0; i < pieces.Count; i++)
            {
                var (box, region, home) = pieces[i];
                int first = First(i);
                if (!byFirst.TryGetValue(first, out var group)) groups.Add(byFirst[first] = group = new LandGroup { Box = box });
                group.Box = MapRegion.Union(group.Box, box);
                float size = box.width * box.height;
                group.Size += size;
                if (home) group.Home += size;
                if (!biggest.TryGetValue(region, out var best) || size > best.size) biggest[region] = (size, group);
            }
            foreach (var pair in biggest) pair.Value.group.Regions.Add(pair.Key);
            if (groups.Count == 0) groups.Add(new LandGroup { Box = new Rect(0, 0, 1, 1), Size = 1f });
            groups.Sort((a, b) => b.Size.CompareTo(a.Size));
            return groups;
        }

        // Cuts up long straight borders in the same places as the land beside them.
        private static List<Edge> Bend(List<Edge> lines)
        {
            var list = new List<Edge>(lines.Count);
            foreach (var line in lines) AddBent(list, line);
            return list;
        }

        private static void AddBent(List<Edge> list, Edge e)
        {
            if ((e.To - e.From).sqrMagnitude <= LongestEdge * LongestEdge) { list.Add(e); return; }
            Vector2 middle = (e.From + e.To) / 2f;
            AddBent(list, new Edge { From = e.From, To = middle, A = e.A, B = e.B });
            AddBent(list, new Edge { From = middle, To = e.To, A = e.A, B = e.B });
        }

        internal static void FillLines(Mesh mesh, List<Edge> lines)
        {
            lines = Bend(lines);
            int n = lines.Count;
            var vertices = new Vector3[n * 4];
            var others = new Vector2[n * 4];
            var sides = new Vector2[n * 4];
            var triangles = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int v = i * 4, t = i * 6;
                Vector2 a = lines[i].From, b = lines[i].To;
                vertices[v] = vertices[v + 1] = a;
                vertices[v + 2] = vertices[v + 3] = b;
                others[v] = others[v + 1] = b;
                others[v + 2] = others[v + 3] = a;
                // y flips the side at the far end, because "along" points the other way there.
                sides[v] = new Vector2(1, 1); sides[v + 1] = new Vector2(-1, 1);
                sides[v + 2] = new Vector2(1, -1); sides[v + 3] = new Vector2(-1, -1);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = others;
            mesh.uv2 = sides;
            mesh.triangles = triangles;
            mesh.bounds = Everywhere;
        }

        private void OnDestroy()
        {
            foreach (var o in new Object[] { owners, regions, looks, places, piece, flags, flagReader, material, grid, near })
                if (o != null) Destroy(o);
            if (flagBrush == null) return;
            flagBrush.Release();
            Destroy(flagBrush);
        }
    }
}
