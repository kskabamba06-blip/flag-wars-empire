using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    public enum WarStrategy { Balanced, FastAttack, StrongDefence, Guerrilla, NavalAttack, AirAttack, Siege, Encircle, Trenches, NightRaids, Cavalry, Drones }

    /// <summary>One country in a live war.</summary>
    public class Fighter
    {
        public MapNation Nation;
        public int Side;                 // 0 = red team, 1 = blue team
        public double Active, Reserve;   // troops
        public int Strength = 50;        // 1 to 100
        public WarStrategy Strategy;
        public bool Supports;            // lends part of its army to its team
        public float Stand;              // the more of its land is lost, the harder it defends the rest
        public float Lead = 1f;          // a great general: the army fights as if it were this many times bigger
        public int Heart = -1;           // the cell of its capital: the closer the enemy comes, the harder it defends
        public float Reach = 999f;       // how far from its capital a great general can lead the army, in degrees
        public Rect Core;                // only the land in this box keeps a very big country standing (empty = all its land)
        public bool NoShips;             // can't land troops on other coasts yet
        public bool Follows;             // the great general on its side leads its army too, and gets the land it takes
        public float Riders = -1f;       // how hard its cavalry hits: strong in old times, weak against guns (-1 = from the year of the map)

        public ushort Number;            // its number in LandGrid.Owner
        public double Lost, StartTroops, Power;
        public int Cells, StartCells, CoreCells, StartCore;
        public bool Out;
        internal float NextMissile, NextLanding;
        internal float Hardy;            // used to the cold: 1 = its home is full of snow every winter
        internal readonly List<int> Places = new List<int>(), Coast = new List<int>(), Edge = new List<int>(); // some of its cells
        internal Fighter LastEnemy;
        internal Rect Home;              // most of its armies fight here, not in a colony far away
        internal LiveWar.Unit Carrier;   // the number of its troops is drawn near this one
        internal Vector2? NumberAt;      // where that number stands now
        internal float NumberZoom, NumberWait;
        internal bool NumberWhole;       // the whole number fits on its own land

        /// <summary>How much of its land it still holds, from 0 to 1 (more than 1 when it took new land).</summary>
        public float Left => StartCore > 0 ? CoreCells / (float)StartCore : Cells / (float)Math.Max(1, StartCells);
        internal bool InCore(int cell) => Core.width > 0f && Core.Contains(LandGrid.LonLat(cell));

        /// <summary>A guess at a real army, from how many people and how much money the country has.</summary>
        public static Fighter For(MapNation n, int side)
        {
            double troops = Math.Min(3e6, Math.Max(500, n.Population * 0.0035 + n.GdpMillions * 0.05));
            return new Fighter
            {
                Nation = n, Side = side, Active = Math.Round(troops), Reserve = Math.Round(troops * 0.6),
                Strength = (int)Math.Round(Math.Min(98, Math.Max(5, 5 + 20 * Math.Log10(1 + n.GdpMillions / 1000)))),
            };
        }
    }

    /// <summary>
    /// A war that plays by itself on the map: the front line moves cell by cell, armies shrink,
    /// missiles fly and ships land troops. It only changes LandGrid.Owner; EditableMap.KeepBorders saves the result.
    /// </summary>
    public class LiveWar
    {
        /// <summary>"Seen" goes from 0 to 1: a troop that can't walk to its next place without crossing the enemy appears there instead.</summary>
        public class Unit { public Fighter Of; public Vector2 At, Goal; public float Rest, Seen; internal bool AtHome; }
        public class Shot { public Fighter From; public Vector2 Start, End; public float T, Time; public bool Ship, March; internal int Target; internal bool Heard; }
        public class Blast { public Vector2 At; public float Age; public bool Big; internal bool Heard; }

        private static readonly (float attack, float defence, float losses, float missiles, float landings)[] Styles =
        {
            (1f, 1f, 1f, 1f, 1f),            // balanced
            (1.35f, 0.8f, 1.2f, 1f, 1f),     // fast attack
            (0.75f, 1.5f, 0.8f, 1f, 0.6f),   // strong defence
            (0.95f, 1.2f, 0.55f, 0.5f, 0.7f), // guerrilla
            (1f, 0.95f, 1f, 0.8f, 3f),       // naval
            (1.05f, 0.95f, 1f, 3f, 0.8f),    // air
            (0.85f, 1f, 1.15f, 1.4f, 0.8f),  // siege: strong only against cities (see Battle)
            (1f, 0.9f, 1f, 1f, 1f),          // encircle: strong where it surrounds the enemy (see Battle)
            (0.5f, 1.9f, 0.65f, 1f, 0.4f),   // trenches
            (1.15f, 0.85f, 0.7f, 0.5f, 1.3f), // night raids
            (1f, 0.85f, 1.1f, 0.6f, 0.8f),   // cavalry: its attack depends on the year (Riders)
            (1.2f, 1.05f, 0.6f, 2.2f, 0.8f), // drones
        };

        private static (float attack, float defence, float losses, float missiles, float landings) Style(Fighter f)
        {
            var s = Styles[Mathf.Clamp((int)f.Strategy, 0, Styles.Length - 1)];
            if (f.Strategy == WarStrategy.Cavalry) s.attack = f.Riders > 0f ? f.Riders : 1f;
            return s;
        }

        /// <summary>How hard riders hit in this year: before guns they rule the battlefield.</summary>
        public float RidersIn(int year) => Old || year < 1500 ? 1.45f : year < 1870 ? 1.25f : year < 1918 ? 1f : 0.8f;

        public readonly List<Fighter> Fighters = new List<Fighter>();
        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Blast> Blasts = new List<Blast>();
        public readonly List<string> News = new List<string>();
        public bool Started { get; private set; }
        /// <summary>The team that won: 0, 1, or -1 while the war goes on.</summary>
        public int Winner { get; private set; } = -1;
        public float Clock { get; private set; }
        internal float HeardUntil; // the clock when WarSound last listened
        /// <summary>A country gives up when it has only this part of its land left.</summary>
        public float SurrenderAt = 0.03f;
        /// <summary>How far guns and missiles reach, in degrees.</summary>
        public float Range = 999f;
        /// <summary>Before guns: you hear swords and arrows.</summary>
        public bool Old;
        /// <summary>A place costs both sides about the same number of soldiers, also when one army is spread over a much bigger country.</summary>
        public bool Even;
        /// <summary>The part of the year, 0 = the start of January. Less than 0 = it is never winter.</summary>
        public float Season = -1f;
        /// <summary>Mountains, snow and big cities make it hard to move forward, and each way of fighting has its own good and bad land.</summary>
        public bool Terrain = true;
        /// <summary>Cities that changed hands since somebody last looked. The oldest come first.</summary>
        public readonly List<(City city, Fighter from, Fighter by)> Taken = new List<(City, Fighter, Fighter)>();

        private class Held { public City City; public int Cell, Owner, Next; public float Since; }
        private readonly List<Held> cities = new List<Held>();
        private readonly Dictionary<int, Held> guarded = new Dictionary<int, Held>(); // the land around each city
        private float nextCities;
        private readonly LandGrid grid;
        private readonly System.Random random;
        private readonly List<int> front = new List<int>();
        private bool[] inFront = spare.Count > 0 ? spare.Pop() : new bool[LandGrid.W * LandGrid.H];
        private static readonly Stack<bool[]> spare = new Stack<bool[]>(); // big, so the next war uses it again
        private readonly Fighter[] byNumber = new Fighter[65536];
        private readonly List<(int cell, float until)> camps = new List<(int, float)>(); // new landings that are not cut off yet
        private float nextTidy;
        private const float Pace = 3.2f; // tries per second to take each cell of the front

        public LiveWar(LandGrid land, int seed = 0)
        {
            grid = land;
            random = seed == 0 ? new System.Random() : new System.Random(seed);
        }

        /// <summary>The war is over and nobody will play it on.</summary>
        public void Close()
        {
            if (inFront == null) return;
            foreach (int cell in front) inFront[cell] = false;
            front.Clear();
            if (spare.Count < 8) spare.Push(inFront);
            inFront = null;
        }

        public Fighter Find(MapNation n) => Fighters.Find(f => f.Nation == n);
        public bool Holds(Fighter f, Vector2 lonLat) => grid.Owner[LandGrid.CellAt(lonLat)] == f.Number;
        public bool Ready => HasSide(0) && HasSide(1);
        private readonly List<Fighter> joining = new List<Fighter>(); // came in after the start, land not counted yet
        private bool HasSide(int side) => Fighters.Exists(f => f.Side == side && !f.Out);

        /// <summary>The red team's part of all the power in the war, from 0 to 1.</summary>
        public float Balance
        {
            get
            {
                double red = 0, all = 0;
                foreach (var f in Fighters)
                {
                    if (f.Out) continue;
                    double land = Started ? 0.35 + 0.65 * Math.Min(1.5, f.Cells / (double)Math.Max(1, f.StartCells)) : 1;
                    double p = (f.Active + f.Reserve * 0.3) * (0.5 + f.Strength / 100.0) * f.Lead * land;
                    all += p;
                    if (f.Side == 0) red += p;
                }
                return all > 0 ? (float)(red / all) : 0.5f;
            }
        }

        // ---------- Starting ----------

        public void Start(EditableMap map)
        {
            foreach (var f in Fighters)
            {
                f.Number = (ushort)(map.Nations.IndexOf(f.Nation) + 1);
                f.StartTroops = Math.Max(1, f.Active + f.Reserve);
                if (f.Riders < 0f) f.Riders = RidersIn(map.Year);
                f.NextMissile = 1f + Roll() * 2f;
                f.NextLanding = 3f + Roll() * 4f;
                byNumber[f.Number] = f;
            }
            byNumber[0] = null;
            CountLand(Fighters);
            foreach (var f in Fighters) { f.StartCells = f.Cells; f.StartCore = f.CoreCells; }
            Started = true;
            CountPower();
            foreach (var f in Fighters) MakeUnits(f);
        }

        /// <summary>The big cities of this year stand on the map, and it is news when one is taken.</summary>
        public void WithCities(int year)
        {
            cities.Clear();
            guarded.Clear();
            foreach (var city in Cities.In(year))
            {
                int cell = LandGrid.CellAt(city.At);
                for (int i = 0; grid.Owner[cell] == 0 && i < 24; i++) // a harbour may lie just in the sea
                    cell = LandGrid.Step(LandGrid.CellAt(city.At), Around[i % 8].x * (1 + i / 8), Around[i % 8].y * (1 + i / 8));
                if (grid.Owner[cell] == 0) continue;
                var held = new Held { City = city, Cell = cell, Owner = grid.Owner[cell] };
                cities.Add(held);
                int wide = 1 + (int)(city.Size * 1.5f);
                for (int y = -wide; y <= wide; y++)
                    for (int x = -wide; x <= wide; x++)
                        if (x * x + y * y <= wide * wide + 1) guarded.TryAdd(LandGrid.Step(cell, x, y), held); // the biggest city comes first
            }
        }

        private void LookAtCities()
        {
            nextCities = Clock + 0.5f;
            foreach (var c in cities)
            {
                int now = grid.Owner[c.Cell];
                if (now == c.Owner) { c.Next = 0; continue; }
                if (now != c.Next) { c.Next = now; c.Since = Clock; }
                if (Clock - c.Since < 4f) continue; // it must hold the city for a while
                var from = byNumber[c.Owner];
                var by = byNumber[now];
                c.Owner = now;
                if (by == null || from == null || from.Out || from.Side == by.Side) continue;
                Taken.Add((c.City, from, by));
            }
        }

        private readonly float[] here = new float[Ways.Lands];

        // How hard it is to take this place: mountains, forests, deep snow and big cities, and whose way of fighting is better on this land.
        private float Hard(int cell, Fighter attacker, Fighter defender)
        {
            Vector2 at = LandGrid.LonLat(cell);
            LandAt(cell, here);
            float hard = 1.3f * here[Ways.Mountains] + 0.2f * here[Ways.Forest] + SnowFor(attacker, at);
            if (guarded.TryGetValue(cell, out var c) && c.Owner != attacker.Number) hard += 0.45f * c.City.Size;
            if (attacker.Strategy != defender.Strategy) hard -= Ways.Fit(attacker.Strategy, here) - Ways.Fit(defender.Strategy, here);
            return hard;
        }

        private void LandAt(int cell, float[] into)
        {
            Ways.At(LandGrid.LonLat(cell), Season, into);
            if (guarded.TryGetValue(cell, out var c)) into[Ways.City] = Mathf.Min(1f, 0.4f + 0.6f * c.City.Size);
            for (int i = 0; i < 8 && into[Ways.Coast] == 0f; i++)
                if (grid.Owner[LandGrid.Step(cell, Around[i].x * 5, Around[i].y * 5)] == 0) into[Ways.Coast] = 0.6f;
            Ways.FillFlat(into);
        }

        /// <summary>What the land is like where this country fights now, or null when it has no front on land.</summary>
        public float[] FrontLand(Fighter f)
        {
            float[] sum = null, one = new float[Ways.Lands];
            int seen = 0;
            for (int i = 0, step = 1 + front.Count / 400; i < front.Count && seen < 120; i += step)
            {
                int cell = front[i];
                bool near = grid.Owner[cell] == f.Number;
                for (int k = 0; k < 4 && !near; k++) near = grid.Owner[LandGrid.Step(cell, Around[k].x, Around[k].y)] == f.Number;
                if (!near || !IsFront(cell)) continue;
                LandAt(cell, one);
                sum ??= new float[Ways.Lands];
                for (int k = 0; k < Ways.Lands; k++) sum[k] += one[k];
                seen++;
            }
            for (int k = 0; sum != null && k < Ways.Lands; k++) sum[k] /= seen;
            return sum;
        }

        private float SnowFor(Fighter f, Vector2 at) => Season < 0f ? 0f : Ground.Snow(at, Season) * (1f - 0.75f * f.Hardy);

        // Finds the land, coast and edges of these countries.
        private void CountLand(List<Fighter> of)
        {
            var count = new bool[65536];
            foreach (var f in of) count[f.Number] = true;
            var owner = grid.Owner;
            const int w = LandGrid.W, h = LandGrid.H;
            for (int tile = 0; tile < grid.DirtyTiles.Length; tile++)
            {
                if (!Array.Exists(grid.OwnersIn(tile), o => count[o])) continue;
                int first = LandGrid.FirstCell(tile), left = first % w, bottom = first / w;
                for (int y = bottom; y < bottom + LandGrid.Tile; y++)
                for (int x = left, cell = y * w + left; x < left + LandGrid.Tile; x++, cell++)
                {
                    int number = owner[cell];
                    if (number == 0 || !count[number]) continue;
                    var f = byNumber[number];
                    f.Cells++;
                    if (f.InCore(cell)) f.CoreCells++;
                    Remember(f.Places, cell, f.Cells);
                    int east = x < w - 1 ? cell + 1 : cell + 1 - w, west = x > 0 ? cell - 1 : cell - 1 + w;
                    int north = y < h - 1 ? cell + w : cell, south = y > 0 ? cell - w : cell;
                    int a = owner[east], b = owner[west], c = owner[north], d = owner[south];
                    if (a == number && b == number && c == number && d == number) continue;
                    if (a == 0 || b == 0 || c == 0 || d == 0) f.Coast.Add(cell);
                    f.Edge.Add(cell);
                    AddFront(cell);
                    AddFront(east);
                    AddFront(west);
                    AddFront(north);
                    AddFront(south);
                }
            }
        }

        /// <summary>Another country joins a war that has already started.</summary>
        public void Join(EditableMap map, Fighter f)
        {
            Fighters.Add(f);
            if (!Started) return;
            f.Number = (ushort)(map.Nations.IndexOf(f.Nation) + 1);
            f.StartTroops = Math.Max(1, f.Active + f.Reserve);
            if (f.Riders < 0f) f.Riders = RidersIn(map.Year);
            f.NextMissile = Clock + 1f + Roll() * 2f;
            f.NextLanding = Clock + 3f + Roll() * 4f;
            byNumber[f.Number] = f;
            f.Cells = f.StartCells = 1;
            joining.Add(f);
        }

        // Countries often join together, and counting land takes a while, so they are counted together.
        private void CountJoined()
        {
            foreach (var f in joining) f.Cells = 0;
            CountLand(joining);
            CountPower();
            foreach (var f in joining)
            {
                f.StartCells = f.Cells;
                f.StartCore = f.CoreCells;
                MakeUnits(f);
            }
            joining.Clear();
        }

        /// <summary>A country makes its own peace and keeps the land it holds.</summary>
        public void Leave(Fighter f)
        {
            Fighters.Remove(f);
            joining.Remove(f);
            byNumber[f.Number] = null;
            Units.RemoveAll(u => u.Of == f);
            Shots.RemoveAll(s => s.From == f);
            foreach (var other in Fighters)
                if (other.LastEnemy == f) other.LastEnemy = null;
        }

        // Keeps a fair sample of at most 4000 cells.
        private void Remember(List<int> places, int cell, int seen)
        {
            if (places.Count < 4000) places.Add(cell);
            else if (random.Next(seen) < 4000) places[random.Next(4000)] = cell;
        }

        private static readonly (int x, int y)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1) };

        private bool TouchesSea(int cell)
        {
            for (int i = 0; i < 4; i++)
                if (grid.Owner[LandGrid.Step(cell, Around[i].x, Around[i].y)] == 0) return true;
            return false;
        }

        private bool IsFront(int cell)
        {
            var f = byNumber[grid.Owner[cell]];
            if (f == null) return false;
            for (int i = 0; i < 4; i++)
            {
                var other = byNumber[grid.Owner[LandGrid.Step(cell, Around[i].x, Around[i].y)]];
                if (other != null && other.Side != f.Side) return true;
            }
            return false;
        }

        private void AddFront(int cell)
        {
            if (inFront[cell] || !IsFront(cell)) return;
            inFront[cell] = true;
            front.Add(cell);
        }

        private int RandomFront()
        {
            while (front.Count > 0)
            {
                int i = random.Next(front.Count), cell = front[i];
                if (IsFront(cell)) return cell;
                inFront[cell] = false; // the fighting has moved on
                front[i] = front[front.Count - 1];
                front.RemoveAt(front.Count - 1);
            }
            return -1;
        }

        // ---------- A war that another computer plays (online) ----------

        /// <summary>Only moves what is drawn, toward the places the other computer sent.</summary>
        public void Show(float seconds)
        {
            Clock += seconds;
            foreach (var u in Units)
            {
                u.Seen = Mathf.Min(1f, u.Seen + seconds * 2f);
                Vector2 way = u.Goal - u.At;
                float step = Mathf.Max(0.5f, way.magnitude * 0.8f) * seconds;
                u.At = way.magnitude <= step ? u.Goal : u.At + way.normalized * step;
            }
            for (int i = Shots.Count - 1; i >= 0; i--)
                if ((Shots[i].T += seconds / Shots[i].Time) >= 1f) Shots.RemoveAt(i);
            for (int i = Blasts.Count - 1; i >= 0; i--)
                if ((Blasts[i].Age += seconds) > 1.6f) Blasts.RemoveAt(i);
        }

        internal void ShowAt(float clock) => Clock = clock;

        // ---------- A battle that the player leads in 3D ----------

        /// <summary>When the next battle can be led. In between the army needs some rest.</summary>
        public float NextBattle { get; private set; } = 4f;
        public const float BattleRest = 22f;
        private static readonly Vector2 Makkah = new Vector2(39.83f, 21.42f), Madinah = new Vector2(39.61f, 24.47f);

        /// <summary>
        /// Looks for a good place for a battle: on the front of this country, near a city if there is one, and as close as it can to
        /// the place the player looks at. Null when there is no front on land. Nobody ever fights a battle at the holy cities.
        /// </summary>
        public BattlePlan PlanBattle(Fighter me, Vector2 looksAt, int year)
        {
            if (!Started || Winner >= 0 || me == null || me.Out) return null;
            Fighter enemy = null;
            int best = -1;
            float most = float.MinValue;
            for (int i = 0, step = 1 + front.Count / 1500; i < front.Count; i += step)
            {
                int cell = front[i];
                if (!IsFront(cell)) continue;
                Fighter mine = byNumber[grid.Owner[cell]], other = null;
                for (int k = 0; k < 4 && other == null; k++)
                {
                    var f = byNumber[grid.Owner[LandGrid.Step(cell, Around[k].x, Around[k].y)]];
                    if (f != null && f.Side != mine.Side) other = f;
                }
                if (mine != me) { if (other != me) continue; other = mine; } // my land next to theirs, or theirs next to mine
                if (other == null) continue;
                Vector2 at = LandGrid.LonLat(cell);
                if ((at - Makkah).magnitude < 1.6f || (at - Madinah).magnitude < 1.6f) continue;
                float score = -(at - looksAt).magnitude + (guarded.TryGetValue(cell, out var c) ? 3f + c.City.Size : 0f);
                if (score <= most) continue;
                most = score;
                best = cell;
                enemy = other;
            }
            if (best < 0) return null;
            var plan = new BattlePlan { Me = me, Enemy = enemy, At = LandGrid.LonLat(best), Year = year, Seed = 1 + best % 9973 };
            LandAt(best, plan.Land);
            float near = 4f;
            foreach (var c in cities)
            {
                float far = (c.City.At - plan.At).magnitude;
                if (far >= near) continue;
                near = far;
                plan.Place = c.City.NameIn(year);
            }
            // Both generals bring about the same number of men, but a much stronger country still has an advantage.
            plan.Odds = Mathf.Clamp(Mathf.Pow((float)(me.Power / Math.Max(1.0, enemy.Power)), 0.22f), 0.72f, 1.4f);
            return plan;
        }

        /// <summary>What a battle did to the war.</summary>
        public struct BattleGain { public double MyLoss, TheirLoss; public int Cells; public bool Won; }

        /// <summary>
        /// The battle is over. It counts about as much as one landing or a few missiles: some soldiers on both sides, and a small round piece of
        /// land for the winner. So a good general can turn a close war, but one battle never decides it. winner: 0 = me, 1 = the enemy.
        /// </summary>
        public BattleGain EndBattle(BattlePlan plan, int winner, float myLost, float theirLost, bool retreated)
        {
            var gain = new BattleGain { Won = winner == 0 };
            NextBattle = Clock + BattleRest;
            Fighter me = plan.Me, enemy = plan.Enemy;
            if (me.Out || enemy.Out || Winner >= 0) return gain;
            float weight = Even ? 0.4f : 1f; // Face the Legends is balanced to the last soldier
            gain.MyLoss = Math.Min(me.Active, me.Active * 0.022 * weight * Mathf.Clamp01(myLost) * (winner == 0 ? 0.7f : 1f));
            gain.TheirLoss = Math.Min(enemy.Active, enemy.Active * 0.022 * weight * Mathf.Clamp01(theirLost) * (winner == 0 ? 1.25f : 0.8f));
            me.Active -= gain.MyLoss;
            me.Lost += gain.MyLoss;
            enemy.Active -= gain.TheirLoss;
            enemy.Lost += gain.TheirLoss;
            Fighter by = winner == 0 ? me : enemy, from = winner == 0 ? enemy : me;
            int radius = retreated ? 2 : winner == 0 ? (Even ? 4 : 6) : Even ? 2 : 3, middle = LandGrid.CellAt(plan.At);
            from.LastEnemy = by;
            camps.Add((middle, Clock + 25f));
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius + random.Next(4)) continue;
                    int cell = LandGrid.Step(middle, x, y);
                    var owner = byNumber[grid.Owner[cell]];
                    Vector2 at = LandGrid.LonLat(cell);
                    if (owner != from || (at - Makkah).magnitude < 0.6f || (at - Madinah).magnitude < 0.6f) continue;
                    Take(cell, by, false);
                    gain.Cells++;
                }
            Blasts.Add(new Blast { At = plan.At, Big = true });
            return gain;
        }

        // ---------- Every moment ----------

        /// <summary>Plays the war on by some seconds (already multiplied by the speed button).</summary>
        public void Play(float seconds)
        {
            if (!Started || inFront == null) return;
            if (joining.Count > 0) CountJoined();
            for (seconds = Mathf.Min(seconds, 2f); seconds > 0f && Winner < 0; seconds -= 0.1f) Step(Mathf.Min(0.1f, seconds));
        }

        private void Step(float dt)
        {
            Clock += dt;
            CountPower();

            float tries = front.Count * Pace * dt;
            int count = (int)tries + (Roll() < tries - (int)tries ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                int cell = RandomFront();
                if (cell < 0) break;
                Fight(cell);
            }

            foreach (var f in Fighters)
            {
                if (f.Out) continue;
                double join = Math.Min(f.Reserve, f.StartTroops * 0.006 * dt);
                f.Reserve -= join;
                f.Active += join;
                if (Clock > f.NextMissile) FireMissile(f);
                if (Clock > f.NextLanding && !f.NoShips) SendShip(f);
            }
            MoveShots(dt);
            MoveUnits(dt);
            if (Clock > nextTidy) CloseHoles();
            if (Clock > nextCities) LookAtCities();
            for (int i = Blasts.Count - 1; i >= 0; i--)
                if ((Blasts[i].Age += dt) > 1.6f) Blasts.RemoveAt(i);

            foreach (var f in Fighters)
                if (!f.Out && (f.Left <= SurrenderAt || f.Active + f.Reserve < f.StartTroops * 0.02)) Surrender(f);
            if (!HasSide(0)) Winner = 1;
            else if (!HasSide(1)) Winner = 0;
        }

        private void CountPower()
        {
            var help = new double[2];
            var mates = new int[2];
            foreach (var f in Fighters)
            {
                if (f.Out) continue;
                if (f.Supports) help[f.Side] += f.Active * 0.4;
                else mates[f.Side]++;
            }
            foreach (var f in Fighters)
            {
                double army = f.Supports && mates[f.Side] > 0 ? f.Active * 0.6 : f.Active + help[f.Side] / Math.Max(1, mates[f.Side]);
                f.Power = Math.Max(1, army * (0.5 + f.Strength / 100.0) * f.Lead);
            }
            generals[0] = generals[1] = null;
            foreach (var f in Fighters)
                if (f.Heart >= 0 && !f.Out) generals[f.Side] = f;
        }

        private readonly Fighter[] generals = new Fighter[2]; // for each side
        private Fighter LeaderOf(Fighter f) => f.Follows && generals[f.Side] != null ? generals[f.Side] : f;

        private void Fight(int cell)
        {
            var defender = byNumber[grid.Owner[cell]];
            Fighter attacker = null;
            int first = random.Next(4), enemies = 0;
            for (int i = 0; i < 8; i++)
            {
                var spot = Around[i < 4 ? (i + first) % 4 : i];
                var other = byNumber[grid.Owner[LandGrid.Step(cell, spot.x, spot.y)]];
                if (other == null || other.Side == defender.Side) continue;
                enemies++;
                if (i < 4 && attacker == null) attacker = other;
            }
            if (attacker == null) return;
            attacker = LeaderOf(attacker);
            double guard = Math.Max(defender.Power, LeaderOf(defender).Power * 0.7);

            var a = Style(attacker);
            var d = Style(defender);
            float stand = Will(defender, cell);
            float better = (float)Math.Log(attacker.Power * a.attack / (guard * d.defence * stand)) * 0.8f;
            if (Terrain) better -= Hard(cell, attacker, defender);
            if (attacker.Strategy == WarStrategy.Encircle) better += 0.14f * (enemies - 4); // the more it surrounds a place, the easier it falls
            if (attacker.Strategy == WarStrategy.Siege) better += guarded.TryGetValue(cell, out var walls) && walls.Owner != attacker.Number ? 0.6f : 0f;
            if (attacker.Heart >= 0) better -= Mathf.Max(0f, FromHeart(attacker, cell) - attacker.Reach) * 0.5f;
            // Each stretch of the front has its own luck for a while, so pockets form.
            float luck = (Noise(cell % LandGrid.W * 0.045f, cell / LandGrid.W * 0.045f + Clock * 0.06f) - 0.5f) * 4.5f;
            float chance = 1f / (1f + Mathf.Exp(-(better + (attacker.Side == 0 ? luck : -luck))));
            chance *= Mathf.Min(1.3f, enemies * enemies / 12f); // one lonely neighbour rarely gets through: keeps the line smooth
            if (Roll() < chance * 0.5f) Take(cell, attacker, true);
        }

        // How much harder a country defends this place than usual.
        private static float Will(Fighter f, int cell)
        {
            float will = 1f + f.Stand * Mathf.Clamp01(1f - f.Left);
            if (f.Heart < 0) return will;
            return will * (1f + 4f * Mathf.Clamp01(1f - FromHeart(f, cell) / 20f)); // 20 degrees around the capital
        }

        private static float FromHeart(Fighter f, int cell)
        {
            float x = Mathf.Abs(cell % LandGrid.W - f.Heart % LandGrid.W), y = cell / LandGrid.W - f.Heart / LandGrid.W;
            x = Mathf.Min(x, LandGrid.W - x);
            return Mathf.Sqrt(x * x + y * y) * LandGrid.Cell;
        }

        private void Take(int cell, Fighter by, bool fought)
        {
            var from = byNumber[grid.Owner[cell]];
            grid.SetOwner(cell, by.Number);
            by.Cells++;
            if (by.InCore(cell)) by.CoreCells++;
            if (Roll() < 0.1f) Remember(by.Places, cell, Math.Max(by.Cells, 4000));
            if (TouchesSea(cell)) by.Coast.Add(cell);
            by.Edge.Add(cell);
            AddFront(cell);
            for (int i = 0; i < 4; i++) AddFront(LandGrid.Step(cell, Around[i].x, Around[i].y));
            if (from == null) return;
            from.Cells--;
            if (from.InCore(cell)) from.CoreCells--;
            if (!fought) return;
            from.LastEnemy = by;
            double lost = from.Active / Math.Max(20, from.Cells) * 0.3;
            if (Even) lost = Math.Min(from.Active * 0.001, Math.Sqrt(lost * by.Active / Math.Max(20, by.Cells) * 0.3));
            Lose(from, lost);
            if (Terrain) lost *= 1f + 0.8f * SnowFor(by, LandGrid.LonLat(cell)); // the cold kills too
            Lose(by, Even ? Math.Min(lost * 0.6, by.Active * 0.001) : Math.Min(lost * 0.6, by.Active / Math.Max(20, by.Cells) * 0.5));
        }

        // Bits of land that are completely cut off inside the other side fall at once,
        // so no scraps of one flag are left in the middle of another.
        private void CloseHoles()
        {
            nextTidy = Clock + 1.2f;
            camps.RemoveAll(c => c.until < Clock);
            const int small = 260;
            var safe = new HashSet<int>();
            var seen = new HashSet<int>();
            var bit = new List<int>();
            foreach (int start in front.ToArray())
            {
                int number = grid.Owner[start];
                var of = byNumber[number];
                if (of == null || safe.Contains(start) || seen.Contains(start)) continue;
                bit.Clear();
                bit.Add(start);
                seen.Add(start);
                bool fine = false;
                for (int i = 0; i < bit.Count && !fine; i++)
                    for (int k = 0; k < 4 && !fine; k++)
                    {
                        int next = LandGrid.Step(bit[i], Around[k].x, Around[k].y), owner = grid.Owner[next];
                        if (owner == 0 || safe.Contains(next)) fine = owner == 0 || owner == number; // by the sea, or joined to the rest
                        else if (owner == number && seen.Add(next)) bit.Add(next);
                        fine |= bit.Count > small;
                    }
                fine |= bit.Count >= of.Cells / 2 || camps.Exists(c => bit.Contains(c.cell));
                if (fine) { safe.UnionWith(bit); continue; }
                Fighter around = null;
                foreach (int cell in bit)
                    for (int k = 0; k < 4 && around == null; k++)
                    {
                        var other = byNumber[grid.Owner[LandGrid.Step(cell, Around[k].x, Around[k].y)]];
                        if (other != null && other.Side != of.Side) around = other;
                    }
                if (around == null) continue;
                foreach (int cell in bit) Take(cell, around, false);
            }
        }

        private static void Lose(Fighter f, double troops)
        {
            troops = Math.Min(f.Active, troops * Style(f).losses / f.Lead);
            f.Active -= troops;
            f.Lost += troops;
        }

        private void Surrender(Fighter f)
        {
            f.Out = true;
            var to = f.LastEnemy != null && !f.LastEnemy.Out ? f.LastEnemy : Strongest(1 - f.Side);
            f.LastEnemy = to;
            if (to != null)
            {
                for (int tile = 0; tile < grid.DirtyTiles.Length; tile++)
                {
                    if (Array.IndexOf(grid.OwnersIn(tile), f.Number) < 0) continue;
                    for (int y = 0, first = LandGrid.FirstCell(tile); y < LandGrid.Tile; y++)
                        for (int cell = first + y * LandGrid.W, end = cell + LandGrid.Tile; cell < end; cell++)
                            if (grid.Owner[cell] == f.Number) Take(cell, to, false);
                }
                News.Add(f.Nation.Name + " surrendered to " + to.Nation.Name + ".");
            }
            Units.RemoveAll(u => u.Of == f);
        }

        private Fighter Strongest(int side)
        {
            Fighter best = null;
            foreach (var f in Fighters)
                if (f.Side == side && !f.Out && (best == null || f.Power > best.Power)) best = f;
            return best;
        }

        /// <summary>Who gets the last bits of each beaten country: a country that is still standing.</summary>
        public Dictionary<MapNation, MapNation> Heirs()
        {
            var heirs = new Dictionary<MapNation, MapNation>();
            foreach (var f in Fighters)
            {
                var to = f;
                for (int i = 0; i < Fighters.Count && to != null && to.Out; i++) to = to.LastEnemy;
                if (f.Out && to != null && !to.Out) heirs[f.Nation] = to.Nation;
            }
            return heirs;
        }

        // ---------- Missiles and ships ----------

        private Fighter RandomEnemy(Fighter f)
        {
            var enemies = Fighters.FindAll(x => x.Side != f.Side && !x.Out);
            return enemies.Count > 0 ? enemies[random.Next(enemies.Count)] : null;
        }

        // One of the cells in the list that the country still owns, or -1.
        private int PlaceOf(Fighter f, List<int> from)
        {
            for (int i = 0; i < 60 && from.Count > 0; i++)
            {
                int k = random.Next(from.Count), cell = from[k];
                if (grid.Owner[cell] == f.Number) return cell;
                from[k] = from[from.Count - 1];
                from.RemoveAt(from.Count - 1);
            }
            return -1;
        }

        private static float Far(int a, int b) => (LandGrid.LonLat(a) - LandGrid.LonLat(b)).magnitude;

        private void FireMissile(Fighter f)
        {
            f.NextMissile = Clock + (1.2f + Roll() * 2.2f) / Style(f).missiles;
            var enemy = RandomEnemy(f);
            if (enemy == null || Shots.Count > 60) return;
            int from = PlaceOf(f, f.Places), to = PlaceOf(enemy, enemy.Places);
            for (int i = 0; i < 12 && from >= 0 && to >= 0 && Far(from, to) > Range; i++)
            {
                from = PlaceOf(f, f.Places);
                to = PlaceOf(enemy, enemy.Places);
            }
            if (from < 0 || to < 0 || Far(from, to) > Range) return;
            Vector2 a = LandGrid.LonLat(from), b = LandGrid.LonLat(to);
            Shots.Add(new Shot { From = f, Start = a, End = b, Time = 1.2f + (b - a).magnitude * 0.05f, Target = to });
        }

        private void SendShip(Fighter f)
        {
            bool fighting = false; // is there a front on land?
            for (int i = 0; i < 12 && !fighting; i++)
            {
                int cell = RandomFront();
                fighting = cell >= 0 && grid.Owner[cell] == f.Number;
            }
            f.NextLanding = Clock + (fighting ? 14f + Roll() * 10f : 2.5f + Roll() * 2f) / Style(f).landings;
            var enemy = RandomEnemy(f);
            if (enemy == null) return;

            int from = -1, to = -1;
            float most = Even && f.Heart < 0 ? 35f : 999f; // in Face the Legends nobody sails from India to Greece, only the legend goes that far
            float best = fighting ? 30f : most; // only short trips while there is fighting on land
            for (int i = 0; i < 40; i++)
            {
                int a = PlaceOf(f, f.Coast), b = PlaceOf(enemy, enemy.Coast);
                if (a < 0 || b < 0) break;
                float far = Far(a, b);
                if (far >= best || f.Heart >= 0 && FromHeart(f, b) > f.Reach || LandBetween(a, b) > 0.25f) continue; // ships stay on the water
                best = far;
                from = a;
                to = b;
            }
            if (from >= 0)
            {
                Shots.Add(new Shot { From = f, Start = LandGrid.LonLat(from), End = LandGrid.LonLat(to), Time = 2f + best * 0.12f, Target = to, Ship = true });
                return;
            }
            if (fighting) return;
            // No sea between them, like Mongolia and Kazakhstan: the army marches over the narrowest gap.
            best = ClosestEdges(f, enemy, out from, out to);
            if (from < 0 || best > most) return;
            Shots.Add(new Shot { From = f, Start = LandGrid.LonLat(from), End = LandGrid.LonLat(to), Time = 2f + best * 0.2f, Target = to, March = true });
        }

        // How much of the straight way between two coasts is land, from 0 to 1.
        private float LandBetween(int a, int b)
        {
            Vector2 p = LandGrid.LonLat(a), q = LandGrid.LonLat(b);
            int steps = Mathf.Clamp((int)((q - p).magnitude * 4f), 2, 60), land = 0;
            for (int i = 1; i < steps; i++)
                if (grid.Owner[LandGrid.CellAt(Vector2.Lerp(p, q, i / (float)steps))] != 0) land++;
            return land / (float)steps;
        }

        private float ClosestEdges(Fighter f, Fighter enemy, out int from, out int to)
        {
            from = to = -1;
            f.Edge.RemoveAll(c => grid.Owner[c] != f.Number);
            enemy.Edge.RemoveAll(c => grid.Owner[c] != enemy.Number);
            float best = float.MaxValue;
            int skipA = Math.Max(1, f.Edge.Count / 900), skipB = Math.Max(1, enemy.Edge.Count / 900);
            for (int i = random.Next(skipA); i < f.Edge.Count; i += skipA)
                for (int k = random.Next(skipB); k < enemy.Edge.Count; k += skipB)
                {
                    int a = f.Edge[i], b = enemy.Edge[k];
                    float x = a % LandGrid.W - b % LandGrid.W, y = a / LandGrid.W - b / LandGrid.W, far = x * x + y * y;
                    if (far >= best) continue;
                    best = far;
                    from = a;
                    to = b;
                }
            return from < 0 ? 0f : Mathf.Sqrt(best) * LandGrid.Cell;
        }

        private void MoveShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i];
                if ((s.T += dt / s.Time) < 1f) continue;
                Shots.RemoveAt(i);
                var now = byNumber[grid.Owner[s.Target]];
                if (s.From.Out || now == null || now.Side == s.From.Side) continue;
                if (s.Ship || s.March) Land(s, now);
                else
                {
                    Lose(now, now.Active * 0.0025 * (0.5 + s.From.Strength / 100.0));
                    Blasts.Add(new Blast { At = s.End, Big = random.Next(4) == 0 });
                }
            }
        }

        private void Land(Shot s, Fighter now)
        {
            Blasts.Add(new Blast { At = s.End, Big = true });
            double odds = s.From.Power / (s.From.Power + now.Power * 0.8 * Will(now, s.Target));
            if (Roll() > 0.25 + odds)
            {
                Lose(s.From, s.From.Active * 0.01);
                return;
            }
            int radius = 3 + (int)(odds * 5); // takes a round piece of land
            camps.Add((s.Target, Clock + 25f));
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius + random.Next(5)) continue;
                    int cell = LandGrid.Step(s.Target, x, y);
                    var owner = byNumber[grid.Owner[cell]];
                    if (owner != null && owner.Side != s.From.Side) Take(cell, s.From, true);
                }
        }

        // ---------- The little flag troops ----------

        private void MakeUnits(Fighter f)
        {
            Rect home = MapEditorView.HomeArea(f.Nation);
            f.Home = new Rect(home.x - 2f, home.y - 2f, home.width + 4f, home.height + 4f);
            f.Hardy = Ground.Snow(home.center, home.center.y < 0f ? 0.57f : 0.07f);
            int n = Mathf.Clamp(Mathf.RoundToInt(8 + (float)f.Active / 12000f), 8, Fighters.Count > 4 ? 18 : 26);
            for (int i = 0; i < n; i++)
            {
                var u = new Unit { Of = f, At = new Vector2(999f, 999f), Goal = new Vector2(999f, 999f), Rest = Roll() * 6f, AtHome = i % 4 != 3 };
                Vector2? goal = FindGoal(u);
                if (goal == null) break;
                u.At = u.Goal = goal.Value;
                Units.Add(u);
            }
        }

        // A place just behind the front, not on top of another troop.
        private Vector2? FindGoal(Unit u)
        {
            float apart = Mathf.Clamp(front.Count * LandGrid.Cell / 60f, 0.25f, 1.2f);
            Vector2? any = null;
            for (int i = 0; i < 14; i++)
            {
                int cell = -1;
                for (int k = 0; k < (u.AtHome ? 50 : 10) && cell < 0; k++)
                {
                    int c = RandomFront();
                    if (c < 0) break;
                    if (grid.Owner[c] != u.Of.Number) continue;
                    if (!u.AtHome || k >= 40 || u.Of.Home.Contains(LandGrid.LonLat(c))) cell = c;
                }
                if (cell < 0) cell = PlaceOf(u.Of, u.Of.Places);
                if (cell < 0) return null;
                int back = random.Next(3, 16);
                float angle = Roll() * Mathf.PI * 2f;
                int behind = LandGrid.Step(cell, Mathf.RoundToInt(Mathf.Cos(angle) * back), Mathf.RoundToInt(Mathf.Sin(angle) * back));
                if (grid.Owner[behind] != u.Of.Number) { any ??= LandGrid.LonLat(cell); continue; }
                Vector2 at = LandGrid.LonLat(behind);
                any ??= at;
                bool free = true;
                foreach (var other in Units)
                    if (other != u && (other.Goal - at).sqrMagnitude < apart * apart) { free = false; break; }
                if (free) return at;
            }
            return any;
        }

        private void MoveUnits(float dt)
        {
            foreach (var u in Units)
            {
                u.Rest -= dt;
                u.Seen = Mathf.Min(1f, u.Seen + dt * 2f);
                bool lostGround = grid.Owner[LandGrid.CellAt(u.At)] != u.Of.Number;
                if (u.Rest < 0f || lostGround || grid.Owner[LandGrid.CellAt(u.Goal)] != u.Of.Number)
                {
                    u.Rest = 3f + Roll() * 5f;
                    u.Goal = FindGoal(u) ?? u.Goal;
                    if (lostGround || !CanWalk(u)) // never walks over another country's land
                    {
                        u.At = u.Goal;
                        u.Seen = 0f;
                    }
                }
                Vector2 way = u.Goal - u.At;
                float step = Mathf.Max(0.5f, way.magnitude * 0.8f) * dt;
                u.At = way.magnitude <= step ? u.Goal : u.At + way.normalized * step;
            }
        }

        private bool CanWalk(Unit u)
        {
            int steps = Mathf.Clamp((int)((u.Goal - u.At).magnitude * 5f), 2, 80);
            for (int i = 1; i < steps; i++)
                if (grid.Owner[LandGrid.CellAt(Vector2.Lerp(u.At, u.Goal, i / (float)steps))] != u.Of.Number) return false;
            return true;
        }

        // ---------- Chance ----------

        private float Roll() => (float)random.NextDouble();

        private static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
            }
        }
    }
}
