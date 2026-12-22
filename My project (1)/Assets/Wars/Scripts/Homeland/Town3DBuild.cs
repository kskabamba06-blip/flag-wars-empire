using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wars
{
    // Puts up everything that stands still: the land, streets, houses, places and trees. It runs again when something has changed.
    public partial class Town3D
    {
        private class Thing
        {
            public string Id, Model, Name;
            public MeshRenderer R;
            public Vector3 At;
            public float Turn, Size = 1f, Born = -99f;
            public Color? Paint;
            public int Place = -1;
            public bool Seen, Above;
            public Bounds Box;
            public Vector4[] Tops;
        }

        private readonly Dictionary<string, Thing> things = new Dictionary<string, Thing>();
        private readonly List<Object> own = new List<Object>(); // materials and meshes made here
        private TownLand ground;
        private bool wet;
        private MeshRenderer groundR, waterR, streetsR, flagR;
        private Material groundMat, waterMat, flagMat;
        private string flagShown;
        private int streetsOf = -1;

        // ---------- Where everything stands ----------

        // Four streets from left to right, and the streets that cross them. Buildings look at the street in front of them.
        private static readonly float[] StreetAt = { -52f, -22f, 8f, 38f }, CrossAt = { -229f, -80f, -44f, 44f, 80f, 183f };
        private const float RoadHalf = 3.5f, StreetHalf = 5.5f;
        private const float SquareZ = -7f;

        // The houses, from the middle of the town to its edges: x, z, and how much older than the newest ones they look (0 to 10). Tall houses stand at the back, so they hide nothing.
        private static readonly Vector3[] Plots =
        {
            new Vector3(32f, -7f, 8f), new Vector3(-32f, -7f, 8f), new Vector3(-31.5f, 23f, 6f), new Vector3(28f, 52.5f, 2f), new Vector3(-27f, 52.5f, 2f), new Vector3(56f, -7f, 8f), new Vector3(-56f, -7f, 8f), new Vector3(56f, 23f, 5f),
            new Vector3(-56f, 23f, 5f), new Vector3(41.5f, 52.5f, 1f), new Vector3(68.7f, -7f, 7f), new Vector3(-68.7f, -7f, 7f), new Vector3(68.7f, 23f, 4f), new Vector3(-68.7f, 23f, 4f), new Vector3(55f, 52.5f, 2f), new Vector3(68.7f, 52.5f, 3f),
            new Vector3(-19f, -37f, 10f), new Vector3(19f, -37f, 10f), new Vector3(-32f, -37f, 9f), new Vector3(32f, -37f, 9f), new Vector3(-150f, 53f, 9f), new Vector3(-176f, 53f, 9f), new Vector3(28f, 70.5f, 0f), new Vector3(41.5f, 70.5f, 0f),
            new Vector3(55f, 70.5f, 0f), new Vector3(68.7f, 70.5f, 1f), new Vector3(-56f, -37f, 10f), new Vector3(56f, -37f, 10f), new Vector3(-68.7f, -37f, 9f), new Vector3(68.7f, -37f, 9f),
        };
        // Before there are streets, the huts stand around the fire.
        private static readonly Vector2[] Huts = { new Vector2(-11f, 7f), new Vector2(11f, 7f), new Vector2(0f, 15f), new Vector2(-34f, -8f), new Vector2(36f, -8f), new Vector2(-26f, 9f), new Vector2(26f, 10f), new Vector2(-17f, -27f) };

        private static readonly Vector2[] Spots =
        {
            default, new Vector2(-163f, -7f), new Vector2(-19.5f, -7f), new Vector2(-16.5f, 23f), new Vector2(31f, 23f), new Vector2(16f, 23f), new Vector2(19.5f, -7f), new Vector2(94.5f, 23f),
            new Vector2(136f, 91f), new Vector2(112.5f, -7f), new Vector2(94f, -7f), new Vector2(116.5f, 23f), new Vector2(98f, 71f), new Vector2(196f, 8f), new Vector2(160f, 23f),
        };
        // The fields of the farm: a bigger farm has more of them. The number is what grows there.
        private static readonly Vector3[] Fields = { new Vector3(-129f, -7f, 1f), new Vector3(-160f, 23f, 4f), new Vector3(-197f, -7f, 2f), new Vector3(-131f, 23f, 3f), new Vector3(-129f, -37f, 5f), new Vector3(-158f, -37f, 1f), new Vector3(-187f, -37f, 2f) };
        private static readonly Vector2 MineSpot = new Vector2(-104f, 63f), DrillSpot = new Vector2(-98f, 23f), Paddock = new Vector2(-98f, -7f), Parade = new Vector2(144f, -7f);

        private readonly List<Vector2> doors = new List<Vector2>(), lampsAt = new List<Vector2>(), plantsNow = new List<Vector2>();
        private readonly List<(string id, Vector3 axis, float speed)> spins = new List<(string, Vector3, float)>();
        private List<Vector3> plants;
        private readonly Dictionary<int, Vector2> fronts = new Dictionary<int, Vector2>();
        private int level;
        private bool town, city;

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        private static float Rnd(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);

        // ---------- Building ----------

        private Thing Put(string id, string model, float x, float z, int place = -1, string name = null, float turned = 0f, float size = 1f, Color? paint = null, float y = 0f, bool blocks = true)
        {
            if (!things.TryGetValue(id, out var t)) things[id] = t = new Thing { Id = id };
            t.Seen = true;
            t.Place = place;
            t.Name = name;
            var at = new Vector3(x, y, z);
            if (t.R == null || t.Model != model || t.Paint != paint || t.At != at || t.Turn != turned || t.Size != size)
            {
                bool fresh = t.R == null || t.Model != model;
                if (t.R != null) Solid.Kill(t.R.gameObject);
                t.Model = model;
                t.At = at;
                t.Turn = turned;
                t.Size = size;
                t.Paint = paint;
                t.R = Solid.Put(Stage.Root, Models.Get(model), paint.HasValue ? Solid.Painted(paint.Value) : Solid.Plain, at, turned, size);
                t.Box = t.R.bounds;
                t.Tops = Models.Tops(model);
                t.Born = fresh && !firstBuild ? now : -99f;
            }
            if (blocks) walk.Fill(t.Box.min.x, t.Box.max.x, t.Box.min.z, t.Box.max.z, 0);
            if (place >= 0 && !fronts.ContainsKey(place)) fronts[place] = new Vector2(t.Box.center.x, t.Box.min.z - 1.2f);
            return t;
        }

        private void Spin(string id, string model, Vector3 at, Vector3 axis, float speed, float turned = 0f, float size = 1f)
        {
            Put(id, model, at.x, at.z, -1, null, turned, size, null, at.y, false);
            spins.Add((id, axis, speed));
        }

        private void Stand(string model, float x, float z, float turned = 0f, float size = 1f, float y = 0f, Color? paint = null) =>
            (z > 170f || Mathf.Abs(x) > 300f ? woods : still).Add(Models.Get(model), Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, turned, 0f), Vector3.one * size), paint ?? Color.white, Color.white);

        // A flat piece of ground: a field for tanks, a place for planes.
        private void Plate(string id, float x0, float x1, float z0, float z1, Color c, Mat mat, float param = 0f, float high = 0.05f)
        {
            string key = "plate " + id;
            if (!things.TryGetValue(key, out var t))
            {
                things[key] = t = new Thing { Id = key, Model = key };
                var s = new Shape().Shade(1f, 1f).Use(c, mat, param);
                s.Box((x0 + x1) / 2f, 0f, (z0 + z1) / 2f, x1 - x0, high, z1 - z0);
                var m = s.Done(key);
                own.Add(m);
                t.R = Solid.Put(Stage.Root, m, Solid.Plain, Vector3.zero, 0f, 1f, false);
            }
            t.Seen = true;
            walk.Fill(x0, x1, z0, z1, TownWalk.Path);
        }

        private bool firstBuild;

        private void Build(bool first)
        {
            firstBuild = first;
            standAgain = true;
            level = Plan.Levels[0];
            town = level >= Homeland.TownLevel;
            city = level >= Homeland.CityLevel;
            bool water = kind != 0 || Plan.Levels[(int)Place.Port] > 0;
            if (ground == null || wet != water) MakeLand(water);
            groundMat.SetVector("_Kind", new Vector4(kind == 1 ? 0.95f : kind == 0 ? 0.03f + Plan.Green * 0.075f : 0.08f + Plan.Green * 0.04f, kind, 0f, 0f));

            foreach (var t in things.Values) t.Seen = false;
            fronts.Clear();
            doors.Clear();
            lampsAt.Clear();
            spins.Clear();
            cranes.Clear();
            sites.Clear();
            still.Clear();
            woods.Clear();
            walk.Clear();
            if (wet) for (float z = TownWalk.Front; z < 98f; z += TownWalk.Cell) for (float x = 170f; x < 206f; x += TownWalk.Cell) if (ground.Shore(x + 1f, z + 1f) < 2f) walk.Fill(x, x + TownWalk.Cell, z, z + TownWalk.Cell, 0);

            MakeStreets(town ? city ? 2 : 1 : 0);
            Square();
            Stalls();
            Houses();
            for (int i = 1; i < Homeland.Places; i++) PutPlace(i);
            if (Plan.Mine) { Put("mine", "mine/" + (kind + 1), MineSpot.x, MineSpot.y, VillageView.MinePlace, "Mine"); Stand("minecart", MineSpot.x - 0.6f, MineSpot.y - 12.5f); Stand("heap/3", MineSpot.x + 9f, MineSpot.y - 11.5f, 20f, 1.3f); Stand("heap/2", MineSpot.x - 9f, MineSpot.y - 11f, 70f, 1.2f); }
            if (Plan.Deep) { Put("drill", "drill", DrillSpot.x, DrillSpot.y, VillageView.MinePlace, "Giant drill"); Spin("auger", "auger", new Vector3(DrillSpot.x, 0f, DrillSpot.y), Vector3.up, 140f); }
            if (level >= Homeland.TownLevel) { Put("palace", "palace/" + (city ? 2 : 1), 0f, 57f, -1, "Palace"); fronts[90] = new Vector2(0f, 44f); }
            if (level >= Homeland.StadiumLevel) Put("stadium", "stadium", -58f, 66f, -1, "Stadium");
            Tanks();
            Lamps();
            Green();
            MakeFlag();

            var gone = new List<string>();
            foreach (var t in things.Values) if (!t.Seen) { if (t.R != null) Solid.Kill(t.R.gameObject); gone.Add(t.Id); }
            foreach (string id in gone) things.Remove(id);
            foreach (var m in men) m.Key = -1; // everybody finds a new way
            paintGround = true;
        }

        private void MakeLand(bool water)
        {
            wet = water;
            if (groundR != null) Solid.Kill(groundR.gameObject);
            if (waterR != null) Solid.Kill(waterR.gameObject);
            ground?.Destroy();
            ground = new TownLand(kind, water);
            var l = FreeLand.Find(Plan.Land);
            if (groundMat == null)
            {
                groundMat = new Material(Solid.Find("Wars/Ground")) { hideFlags = HideFlags.DontSave };
                own.Add(groundMat);
                groundMat.SetColor("_Base", kind == 1 ? C("9A8F5E") : kind == 0 ? C("E3BE83") : C("EDF4FA"));
                groundMat.SetColor("_Second", kind == 1 ? C("87744A") : kind == 0 ? C("CF9F62") : C("CFE0EE"));
                groundMat.SetColor("_Grass", kind == 1 ? C("76A83F") : kind == 0 ? C("86AC48") : C("8FB36B"));
                groundMat.SetColor("_Rock", kind == 1 ? C("8B8C86") : kind == 0 ? C("B9764B") : C("7E8C9C"));
            }
            groundR = Solid.Put(Stage.Root, ground.Ground, groundMat, Vector3.zero);
            if (!water) return;
            if (waterMat == null)
            {
                waterMat = new Material(Solid.Find("Wars/Water")) { hideFlags = HideFlags.DontSave };
                own.Add(waterMat);
                waterMat.SetColor("_Deep", kind == 1 ? C("2F6F86") : kind == 0 ? C("12698F") : C("134A73"));
                waterMat.SetColor("_Shallow", kind == 1 ? C("5FA3A0") : kind == 0 ? C("4FC4C0") : C("7FC3D6"));
            }
            waterR = Solid.Put(Stage.Root, ground.Water, waterMat, Vector3.zero, 0f, 1f, false);
        }

        // ---------- Streets ----------

        private static Color Asphalt => C("5C6068");
        private static Color Paving => C("CFC8BC");

        private void MakeStreets(int road)
        {
            if (road > 0)
            {
                float w = CrossAt[0] - StreetHalf, e = CrossAt[CrossAt.Length - 1] + StreetHalf;
                foreach (float z in StreetAt) { walk.Fill(w, e, z - StreetHalf, z + StreetHalf, TownWalk.Path); walk.Fill(w, e, z - RoadHalf, z + RoadHalf, TownWalk.Road); }
                float s = StreetAt[0] - StreetHalf, n = StreetAt[StreetAt.Length - 1] + StreetHalf;
                foreach (float x in CrossAt) { walk.Fill(x - StreetHalf, x + StreetHalf, s, n, TownWalk.Path); walk.Fill(x - RoadHalf, x + RoadHalf, s, n, TownWalk.Road); }
                foreach (float z in StreetAt) // over the street only at the crossings
                    foreach (float x in CrossAt)
                    {
                        walk.Fill(x - StreetHalf - 1f, x - RoadHalf, z - RoadHalf, z + RoadHalf, TownWalk.Path);
                        walk.Fill(x + RoadHalf, x + StreetHalf + 1f, z - RoadHalf, z + RoadHalf, TownWalk.Path);
                        walk.Fill(x - RoadHalf, x + RoadHalf, z - StreetHalf - 1f, z - RoadHalf, TownWalk.Path);
                        walk.Fill(x - RoadHalf, x + RoadHalf, z + RoadHalf, z + StreetHalf + 1f, TownWalk.Path);
                    }
                foreach (float x in new[] { -7f, 5f }) walk.Fill(x, x + 2f, 8f - RoadHalf, 8f + RoadHalf, TownWalk.Path); // from the square to the garden
            }
            if (road == streetsOf) return;
            streetsOf = road;
            if (streetsR != null) { Solid.Kill(streetsR.GetComponent<MeshFilter>().sharedMesh); Solid.Kill(streetsR.gameObject); streetsR = null; }
            if (road == 0) return;

            var shape = new Shape().Shade(1f, 1f);
            const float R = RoadHalf, Y = 0.05f, P = 0.17f;
            Color earth = kind == 0 ? C("B98E57") : kind == 1 ? C("9C7C52") : C("B9C2CB");
            bool Built(float x) => road == 2 || Mathf.Abs(x) < 80f; // outside a small town the roads are only earth
            void Top(float x0, float x1, float z0, float z1, Color c, float param, bool alongX)
            {
                shape.Use(c, Mat.Road, param);
                if (alongX) shape.Quad(new Vector3(x0, Y, z1), new Vector3(x1, Y, z1), new Vector3(x1, Y, z0), new Vector3(x0, Y, z0), z1 - z0, x1 - x0, -(z1 - z0) / 2f, x0);
                else shape.Quad(new Vector3(x0, Y, z0), new Vector3(x0, Y, z1), new Vector3(x1, Y, z1), new Vector3(x1, Y, z0), x1 - x0, z1 - z0, -(x1 - x0) / 2f, z0);
            }
            void Along(float a, float b, float at, bool x)
            {
                float mid = x ? (a + b) / 2f : at;
                bool good = Built(mid);
                Color c = good ? Asphalt : earth;
                void Piece(float p, float q, float param) { if (x) Top(p, q, at - R, at + R, c, param, true); else Top(at - R, at + R, p, q, c, param, false); }
                if (road < 2) { Piece(a, b, good ? 2f : 0f); return; }
                Piece(a, a + 3f, 3f);
                Piece(b - 3f, b, 3f);
                if (x && at == 8f && a < 0f && b > 0f) // two more ways over the street, from the square to the garden
                {
                    Piece(a + 3f, -7.5f, 1f); Piece(-7.5f, -4.5f, 3f); Piece(-4.5f, 4.5f, 1f); Piece(4.5f, 7.5f, 3f); Piece(7.5f, b - 3f, 1f);
                }
                else Piece(a + 3f, b - 3f, 1f);
            }
            void Pave(float x0, float x1, float z0, float z1) { shape.Use(Paving, Mat.Pavement).Box((x0 + x1) / 2f, 0f, (z0 + z1) / 2f, x1 - x0, P, z1 - z0); }
            int nx = CrossAt.Length, nz = StreetAt.Length;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = CrossAt[i], z = StreetAt[j];
                    bool good = Built(x);
                    Top(x - R, x + R, z - R, z + R, good ? Asphalt : earth, good ? 2f : 0f, false);
                    if (i < nx - 1) Along(x + R, CrossAt[i + 1] - R, z, true);
                    if (j < nz - 1) Along(z + R, StreetAt[j + 1] - R, x, false);
                    if (i == nx - 1) continue;
                    float x0 = x + R, x1 = CrossAt[i + 1] - R;
                    if (!Built((x0 + x1) / 2f)) continue;
                    if (j == 0) Pave(x0, x1, z - R - 2f, z - R);
                    if (j == nz - 1) { Pave(x0, x1, z + R, z + R + 2f); continue; }
                    float z0 = z + R, z1 = StreetAt[j + 1] - R;
                    Pave(x0, x1, z0, z0 + 2f);
                    Pave(x0, x1, z1 - 2f, z1);
                    Pave(x0, x0 + 2f, z0 + 2f, z1 - 2f);
                    Pave(x1 - 2f, x1, z0 + 2f, z1 - 2f);
                }
            if (road == 2) { Pave(CrossAt[nx - 1] + R, CrossAt[nx - 1] + R + 2f, StreetAt[0] - R - 2f, StreetAt[nz - 1] + R + 2f); Pave(CrossAt[0] - R - 2f, CrossAt[0] - R, StreetAt[0] - R - 2f, StreetAt[nz - 1] + R + 2f); }
            streetsR = Solid.Put(Stage.Root, shape.Done("streets"), Solid.Plain, Vector3.zero, 0f, 1f, false);
        }

        // ---------- The town ----------

        private void Square()
        {
            if (town)
            {
                Plate("square", -12.6f, 12.4f, -16.5f, 2.5f, C("DCD3C2"), Mat.Pavement, 0f, 0.16f);
                foreach (float x in new[] { -10f, 10f }) { Stand("bush/1/2", x, -14.6f, 0f, 1.1f, 0.1f); Stand("bush/1/4", x, 0.6f, 50f, 1.1f, 0.1f); }
                foreach (float x in new[] { -7.4f, 7.4f }) { Stand("bench", x, -10f, x < 0f ? -90f : 90f, 1.3f, 0.16f); Stand("bench", x, -4f, x < 0f ? -90f : 90f, 1.3f, 0.16f); }
                // the garden between the square and the palace
                Plate("way", -2.4f, 2.4f, 13.5f, 32.5f, C("DCD3C2"), Mat.Pavement, 0f, 0.1f);
                string tree = kind == 0 ? "palm/1/" : kind == 1 ? "tree/1/" : "pine/2/";
                if (kind == 1 || Plan.Green > 0 || city) for (int i = 0; i < 4; i++) foreach (float x in new[] { -5.4f, 5.4f }) { Stand(tree + (i + (x > 0f ? 3 : 0)) % 6, x, 16f + i * 4.8f, i * 70f, 0.78f); walk.Fill(x - 1f, x + 1f, 15f + i * 4.8f, 17f + i * 4.8f, 0); }
                foreach (float x in new[] { -3.3f, 3.3f }) for (int i = 0; i < 3; i++) Stand("bench", x, 18.4f + i * 4.8f, x < 0f ? -90f : 90f, 1.2f);
            }
            else
            {
                walk.Fill(-7f, 7f, -16f, -2f, TownWalk.Path);
                walk.Fill(KidsVillage.x - 6f, KidsVillage.x + 6f, KidsVillage.y - 5f, KidsVillage.y + 5f, TownWalk.Path);
            }
            Put("pole", "pole", 0f, -4.6f, -1, null, 0f, 1f, null, town ? 0.16f : 0f);
            if (city) { Put("fountain", "fountain", 0f, -11.4f, -1, null, 0f, 1f, null, 0.16f); Put("statue", "statue", 0f, 23f, -1, null, 0f, 1.1f, null, 0.1f); }
            else
            {
                Put("fire", "fire", 0f, -11.4f, -1, null, 0f, 1.25f, null, town ? 0.16f : 0f);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f + 0.4f; Stand("bench", Mathf.Cos(a) * 4.2f, -11.4f + Mathf.Sin(a) * 3.8f, -a * Mathf.Rad2Deg + 90f, 1.1f, town ? 0.16f : 0f); }
            }
        }

        private void Houses()
        {
            var land = FreeLand.Find(Plan.Land);
            int count = Mathf.Clamp(2 + level * 2, 3, town ? Plots.Length : Huts.Length);
            for (int i = 0; i <= count; i++)
            {
                bool site = i == count;
                if (site && (Plan.Building != 0 || i >= (town ? Plots.Length : Huts.Length))) break;
                float x, z, turned = 0f;
                string look;
                if (town)
                {
                    x = Plots[i].x;
                    z = Plots[i].y;
                    look = VillageView.HouseLook(land, Mathf.Max(1, level - Mathf.RoundToInt(Plots[i].z * level / 16f)));
                }
                else
                {
                    x = Huts[i].x;
                    z = Huts[i].y;
                    look = VillageView.HouseLook(land, Mathf.Max(1, level - i / 6));
                    turned = Mathf.Clamp(Mathf.Atan2(x, z + 11.4f) * Mathf.Rad2Deg, -42f, 42f);
                }
                var t = site ? Put("houses site", "work", x, z, 0, null, 0f, town ? 0.95f : 0.8f) : Put("house" + i, look + "/1/" + i * 5 % 12, x, z, 0, null, turned);
                if (site) Site(x, z, town ? 0.95f : 0.8f);
                else doors.Add(new Vector2(t.Box.center.x, t.Box.min.z - 1f));
            }
        }

        private static int LookOf(int l) => Homeland.LookOf(l);

        private void PutPlace(int i)
        {
            int l = Plan.Levels[i], look = LookOf(l);
            bool site = Plan.Building == i, farm = i == (int)Place.Farm;
            Vector2 at = Spots[i];
            string id = "place" + i, name = Homeland.PlaceNames[i], of = "/" + look;
            if (site && l > 0 && !farm) { Plan.Building = -1; PutPlace(i); Plan.Building = i; Scaffold(i == (int)Place.Airfield ? "hangar0" : id); return; }
            if (site && !farm)
            {
                bool big = i == (int)Place.TankFactory;
                if (i == (int)Place.Airfield) at = new Vector2(116f, 70f);
                if (i == (int)Place.Port) at.x -= 1f;
                Put(id, "work", at.x, at.y, i, name, 0f, big ? 1.2f : 1f);
                Site(at.x, at.y, big ? 1.2f : 1f);
                return;
            }
            if (l == 0 && !farm && i != (int)Place.Well) return;
            switch ((Place)i)
            {
                case Place.Farm: Farm(l, look, site); break;
                case Place.Well: Put(id, "well" + of, at.x, at.y, i, name); break;
                case Place.Workshop: Put(id, "workshop" + of, at.x, at.y, i, name); break;
                case Place.Lab: Put(id, "lab" + of, at.x, at.y, i, name); break;
                case Place.Clinic:
                    Put(id, "clinic" + of, at.x, at.y, i, name);
                    if (Plan.Truck) Stand("ambulance", at.x + 3.4f, at.y - 7.6f, 90f, 1f, 0.12f);
                    break;
                case Place.Market: Put(id, "market" + of, at.x, at.y, i, name); break;
                case Place.Barracks:
                    Put(id, "barracks" + of, at.x, at.y, i, name);
                    Plate("parade", Parade.x - 21f, Parade.x + 21f, Parade.y - 8.5f, Parade.y + 8.5f, kind == 0 ? C("C9A56F") : kind == 1 ? C("A8946E") : C("C3CDD6"), Mat.Crop);
                    break;
                case Place.Wall:
                    const float zw = 91f;
                    for (int k = 0; k < 8; k++) { float x = 94f + k * 12f; if (k == 3) Put(id, "gate" + of, x, zw, i, name); else Put("wall" + k, "wall" + of, x, zw, i, null); }
                    Put("tower a", "watchtower" + of, 86.5f, zw, i);
                    Put("tower b", "watchtower" + of, 185.5f, zw, i);
                    break;
                case Place.Armoury: Put(id, "armoury" + of, at.x, at.y, i, name); break;
                case Place.Range: Put(id, "range" + of, at.x, at.y, i, name); break;
                case Place.TankFactory: Put(id, "factory" + of, at.x, at.y, i, name); Stand("crates/2", at.x + 7f, at.y - 9.6f, 10f, 1.2f); break;
                case Place.Airfield:
                    Put("runway", "runway", 133f, 52.6f, i, null, 0f, 1f, null, 0f, false);
                    Plate("apron", 90f, 180f, 61f, 80f, C("8B9096"), Mat.Pavement);
                    Put(id, "control", at.x, at.y, i, name);
                    Spin("radar", "radar", new Vector3(178f, 0f, 73f), Vector3.up, 40f, 0f, 1.3f);
                    for (int k = 0; k < 1 + (l >= 5 ? 1 : 0) + (l >= 10 ? 1 : 0); k++) Put("hangar" + k, "hangar" + of, 118f + k * 16.5f, 72f, i);
                    if (Plan.Plane) for (int k = 0; k < Mathf.Min(4, 1 + l / 3); k++) if (k != 1) Stand("jet", 121f + k * 11.5f, 63.4f - (k % 2) * 1f, 25f, 1.05f, 1.1f, C("8FA0AE"));
                    break;
                case Place.Port:
                    Put(id, "port" + of, at.x, at.y, i, name);
                    Put("lighthouse", "lighthouse", 199f, 47f, i, null, 0f, 1f, null, Mathf.Max(-0.4f, ground.Height(199f, 47f)));
                    break;
                case Place.MissileBase: Put(id, "missiles" + of, at.x, at.y, i, name); break;
            }
        }

        private void Farm(int l, int look, bool site)
        {
            const int F = (int)Place.Farm;
            string name = Homeland.PlaceNames[F];
            Vector2 at = Spots[F];
            Put("place1", "farm/" + look, at.x, at.y, F, name);
            Put("windmill", "windmill", -178.5f, -4.5f, F);
            Spin("sails", "sails/1", new Vector3(-178.5f, 8f, -7.4f), Vector3.forward, 26f);
            if (l >= 14)
                for (int k = 0; k < 3; k++)
                {
                    float x = -212f + k * 27f, z = 104f + k % 2 * 12f, y = ground.Height(x, z) - 0.3f;
                    Put("mast" + k, "mast", x, z, F, null, 0f, 1.5f, null, y, false);
                    Spin("wind" + k, "sails/2", new Vector3(x, y + 31.5f, z - 1.4f), Vector3.forward, 55f + k * 9f, 0f, 1.5f);
                }
            int fields = Mathf.Min(Fields.Length, l / 2);
            for (int k = 0; k < fields; k++) { Put("field" + k, "field/" + (int)Fields[k].z, Fields[k].x, Fields[k].y, F, null, 0f, 1f, null, 0f, false); walk.Fill(Fields[k].x - 12f, Fields[k].x + 12f, Fields[k].y - 8f, Fields[k].y + 8f, TownWalk.Field); }
            if (site)
            {
                float fx = fields < Fields.Length ? Fields[fields].x : -205f, fz = fields < Fields.Length ? Fields[fields].y : 53f;
                Put("farm site", "work", fx, fz, F, null, 0f, 0.9f);
                Site(fx, fz, 0.9f);
            }
            if (Plan.Greenhouse)
            {
                if (l < 7) Put("greenhouse", "greenhouse", -148f, -7f, F, null, 90f);
                else Put("greenhouse", "glasshouses", -190f, 23f, F);
            }
            if (l >= 1) Put("paddock", "paddock", Paddock.x, Paddock.y, F, null, 0f, 1f, null, 0f, false);
            walk.Fill(Paddock.x - 11f, Paddock.x + 11f, Paddock.y - 8f, Paddock.y + 8f, l >= 1 ? (byte)0 : TownWalk.Grass);
            for (int k = 0; k < Mathf.Min(6, 1 + l / 2); k++) Stand("haybale", -171f + k % 3 * 2.3f, -14.2f + k / 3 * 1.8f, 8f * k, 1f);
        }

        private void Tanks()
        {
            int tanks = Plan.Tank ? 3 + Mathf.Min(3, Plan.Levels[(int)Place.TankFactory] / 2) : 0;
            if (tanks == 0) return;
            Plate("tanks", 95f, 178f, -45.5f, -28.5f, C("9A9DA0"), Mat.Pavement);
            for (int i = 0; i < tanks; i++)
            {
                var t = Put("tank" + i, "tank/" + Plan.Gun + "/" + Plan.Armour, 103f + i * 13.6f, -36.5f, 7, i == 0 ? Plan.TankName : null, 0f, 1.5f + Plan.TankSize * 0.07f, VillageView.TankColors[Plan.TankColour], 0.05f);
                t.Above = true;
            }
        }

        private void Lamps()
        {
            if (!town || !Plan.Lamp) return;
            for (int j = 0; j < StreetAt.Length; j++)
            {
                float z = StreetAt[j];
                for (int k = 0; k < 24; k++)
                {
                    float x = -221f + k * 17.4f;
                    bool back = k % 2 == 1, near = false;
                    foreach (float c in CrossAt) near |= Mathf.Abs(c - x) < 6.5f;
                    if (near || !city && Mathf.Abs(x) > 80f) continue;
                    float at = back ? z - 4.3f : z + 4.3f;
                    Stand("lamp", x, at, back ? 180f : 0f, 1f, 0.15f);
                    lampsAt.Add(new Vector2(x, back ? at + 1.9f : at - 1.9f));
                }
            }
        }

        // Trees, rocks and the forest on the hills.
        private void Green()
        {
            int land = kind;
            if (plants == null)
            {
                plants = new List<Vector3>();
                var random = new System.Random(5 + land);
                for (int tries = 0; tries < 9000 && plants.Count < 330; tries++)
                {
                    float x = Mathf.Lerp(-240f, 196f, (float)random.NextDouble()), z = Mathf.Lerp(-60f, 96f, (float)random.NextDouble());
                    bool free = true;
                    foreach (var p in plants) if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < 27f) { free = false; break; }
                    if (free) plants.Add(new Vector3(x, z, (float)random.NextDouble()));
                }
            }
            plantsNow.Clear();
            string tree = land == 0 ? "palm/1/" : land == 1 ? "tree/1/" : "pine/2/", rock = land == 0 ? "rock/1/" : land == 1 ? "rock/2/" : "ice/1/";
            int trees = ((land == 1 ? 34 : land == 2 ? 4 : 5) + Plan.Green * 4) * 3, rocks = 30;
            for (int i = 0; i < plants.Count; i++)
            {
                var p = plants[i];
                if (!walk.Empty(p.x, p.y, 1.9f) || wet && ground.Shore(p.x, p.y) < 5f) continue;
                if (trees > 0)
                {
                    trees--;
                    Stand(tree + i % 6, p.x, p.y, p.z * 360f, 0.8f + 0.5f * Mathf.Repeat(p.z * 7f, 1f));
                    walk.Fill(p.x - 0.7f, p.x + 0.7f, p.y - 0.7f, p.y + 0.7f, 0);
                    plantsNow.Add(p);
                }
                else if (rocks > 0) { rocks--; Stand(i % 4 == 3 && land < 2 ? land == 0 ? "cactus" : "bush/1/" + i % 5 : rock + i % 5, p.x, p.y, p.z * 360f, 0.6f + 0.8f * Mathf.Repeat(p.z * 5f, 1f)); }
            }
            if (plantsNow.Count == 0) plantsNow.Add(new Vector2(-60f, 60f));
            Forest(land);
        }

        private void Forest(int land)
        {
            int wanted = Stage3D.Strong ? land == 1 ? 1500 : land == 2 ? 260 : 150 : land == 1 ? 420 : 90;
            var random = new System.Random(41 + land);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int tries = 0; tries < wanted * 6 && wanted > 0; tries++)
            {
                float t = (float)random.NextDouble(), x = Next(-560f, 520f), z = Mathf.Lerp(-60f, 520f, t * t * 0.7f + t * 0.3f);
                if (x > TownLand.Left - 4f && x < TownLand.Right + 4f && z < TownLand.Back + 3f) continue;
                float shore = wet ? ground.Shore(x, z) : 99f, wood = Mathf.PerlinNoise(x * 0.017f + 9f, z * 0.017f + 4f);
                if (shore < 7f || land != 1 && wood < 0.5f || land == 1 && wood < 0.36f) continue;
                float y = ground.Height(x, z);
                if (y > (land == 1 ? 78f : land == 2 ? 46f : 30f)) continue;
                wanted--;
                int seed = tries % 5;
                bool nearby = z < 150f && Mathf.Abs(x) < 300f;
                float size = Next(0.85f, 1.6f);
                if (land == 0)
                {
                    if (wet && shore < 40f) Stand("palm/1/" + seed, x, z, tries * 40f, size, y - 0.2f);
                    else Stand(tries % 3 == 0 ? "cactus" : "rock/1/" + seed, x, z, tries * 40f, size * 1.3f, y - 0.3f);
                }
                else if (land == 1) Stand(nearby && tries % 2 == 0 ? "tree/1/" + seed : tries % 4 == 0 || y > 40f ? "wood/2/" + seed : "wood/1/" + seed, x, z, tries * 40f, size * 1.15f, y - 0.2f);
                else Stand(tries % 4 == 0 ? "rock/3/" + seed : "wood/3/" + seed, x, z, tries * 40f, size * 1.2f, y - 0.3f);
            }
        }

        private void MakeFlag()
        {
            if (flagR != null) return;
            const int wide = 14, high = 5;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var corners = new List<int>();
            for (int k = 0; k <= high; k++) for (int i = 0; i <= wide; i++) { points.Add(new Vector3(1.6f * i / wide, k / (float)high, 0f)); uv.Add(new Vector2(i / (float)wide, k / (float)high)); }
            for (int k = 0; k < high; k++) for (int i = 0; i < wide; i++) { int a = k * (wide + 1) + i, b = a + wide + 1; corners.Add(a); corners.Add(b); corners.Add(b + 1); corners.Add(a); corners.Add(b + 1); corners.Add(a + 1); }
            var m = new Mesh { name = "flag", hideFlags = HideFlags.DontSave };
            m.SetVertices(points);
            m.SetUVs(0, uv);
            m.SetTriangles(corners, 0);
            m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(0.8f, 0.5f, 0f), Vector3.one * 3f);
            flagMat = new Material(Solid.Find("Wars/Cloth")) { hideFlags = HideFlags.DontSave };
            own.Add(m);
            own.Add(flagMat);
            flagR = Solid.Put(Stage.Root, m, flagMat, new Vector3(0.1f, 10.4f, -4.6f), 0f, 3.6f);
        }
    }
}
