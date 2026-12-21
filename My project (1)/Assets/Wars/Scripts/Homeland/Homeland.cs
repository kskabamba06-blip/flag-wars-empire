using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    public enum Stuff { Food, Water, Wood, Stone, Sand, Iron, Coal, Oil, Gold }
    public enum Job { Farmer, Water, Gatherer, Miner, Builder, Scientist, Soldier }
    public enum Place { Houses, Farm, Well, Workshop, Lab, Clinic, Market, Barracks, Wall, Armoury, Range, TankFactory, Airfield, Port, MissileBase }
    public enum Law { School, OpenBorders, Faith, Share, Duty }

    /// <summary>
    /// "From Zero": the player's own country, from ten people in an empty land to a world power. It has no drawing in it.
    /// The rest of the world, the wars and the alliances are in Campaign. Ten leaders have a name, and each leads a tenth of the people.
    /// </summary>
    public partial class Homeland
    {
        public const int Parts = 10, TilesWide = 8, TilesHigh = 5, MostLevel = 16, Places = 15, FirstArmy = 7;
        private static readonly double[] Rooms = { 12, 20, 40, 80, 160, 320, 700, 1500, 3500, 8000, 20000, 50000, 120000, 300000, 800000, 2e6, 6e6 };
        public static readonly string[] JobNames = { "Farmers", "Water carriers", "Gatherers", "Miners", "Builders", "Scientists", "Soldiers" };
        public static readonly string[] JobTips = { "They make food.", "They bring water.", "They find wood, stone and sand.", "They dig out iron, coal, oil and gold. First you must find some!", "They put up buildings.", "They collect ideas. You need ideas to invent.", "They protect your country." };
        public static readonly string[] PlaceNames = { "Houses", "Farm", "Well", "Workshop", "Laboratory", "Clinic", "Market", "Barracks", "Wall and towers", "Armoury", "Shooting range", "Tank factory", "Airfield", "Navy port", "Missile base" };
        public static readonly string[] PlaceTips = { "Room for more people.", "More food from every farmer.", "More water from every carrier.", "Gatherers, miners and builders work faster.", "More ideas from every scientist.", "Healthy and happy people.", "More money, and better prices.", "Stronger soldiers.",
            "Soldiers hold out longer.", "Better weapons: stronger soldiers.", "New soldiers are trained faster.", "Better and cheaper tanks.", "Planes help: you lose fewer soldiers.", "More money from trade over the sea.", "Enemies are afraid to attack you." };
        // The army buildings need an invention first.
        private static readonly string[] PlaceNeeds = { "Bricks", "Sword", "Guns", "Tank", "Aircraft", "Ship", "Missile" };
        private static readonly string[] PlaceLocked = { "Invent bricks first.", "Invent the sword first.", "Invent guns first.", "Invent the tank first.", "Invent the aircraft first.", "Invent the ship first.", "Invent the missile first." };
        public static readonly string[] StuffNames = { "Food", "Water", "Wood", "Stone", "Sand", "Iron", "Coal", "Oil", "Gold" };
        public static readonly double[] Worth = { 8, 4, 12, 9, 5, 40, 30, 80, 1500 }; // dollars
        public static readonly string[] LawNames = { "Free school", "Open borders", "Every faith is respected", "Food for the poor", "Everyone serves in the army" };
        public static readonly string[] LawTips = { "More ideas, but it costs money.", "More people come, and more spies too.", "The people you rule stay calm.", "It costs food, and people love it.", "Two times as many soldiers, but nobody likes it." };

        [Serializable] public class Person { public string Name; public int Job = -1, Talent; public string Hero = ""; }

        /// <summary>The people of a country that the player conquered.</summary>
        [Serializable] public class Folk { public string Id, Name; public double People; public float Calm = 45f; public bool Holy; public int Warned = -99; public List<Vector2> Places = new List<Vector2>(); }
        [Serializable] public class Later { public string Id; public int Month; public string Who = ""; }
        [Serializable] public class Paper { public int Month; public string Title, Text; }

        /// <summary>The fitnah: people rise up, and it goes from city to city.</summary>
        [Serializable]
        public class Strife
        {
            public bool On, Found, Woman;
            public string Leader = "", Folk = "";
            public int Since, NextTalk, NextFair, NextSearch, NextFight, Quiet;
            public List<Vector2> Cities = new List<Vector2>();
            public List<bool> Lost = new List<bool>();
            public int LostCount => Lost.FindAll(x => x).Count;
            public float Part => !On || Cities.Count == 0 ? 0f : LostCount / (float)Cities.Count;
        }

        [Serializable] public class TankPlan { public string Name = "Lion"; public int Size = 1, Gun = 1, Armour = 1, Colour; public bool Made; }

        /// <summary>Everything that is saved.</summary>
        [Serializable]
        public class State
        {
            public string Land;
            public double People = 10, Ideas, Soldiers;
            public double[] Have = { 80, 80, 12, 12, 8, 0, 0, 0, 0 };
            public int[] Jobs = { 4, 2, 2, 0, 1, 1, 0 };
            public int[] Levels = new int[Places];
            public int Building = -1, Green;
            public int Wonder = -1, WonderStep; // only in old games: there are no wonders any more
            public double WorkLeft, WorkAll;
            public List<string> Known = new List<string>(), Tried = new List<string>(), Friendly = new List<string>(), Used = new List<string>();
            public string Hint = "";
            public bool[] Laws = { false, false, true, false, false };
            public int[] Ground = new int[TilesWide * TilesHigh]; // what lies there
            public bool[] Dug = new bool[TilesWide * TilesHigh];
            public bool[] Mines = new bool[9];
            public int[] Deep = new int[0]; // the second layer, far below
            public bool[] DeepDug = new bool[0];
            public bool DeepOpen;
            public int LastDeep = -9, BigMines;
            public int LastDig = -9, NextAsk, NextChoice = 4, Traps, Tunnels, NextNight, NextSpy, NextPlan, WorkAwayUntil = -1, BaseUntil = -1;
            public string WorkAwayFor = "", BaseOf = "";
            public double WorkAway;
            public List<Person> Leaders = new List<Person>();
            public List<Folk> Folks = new List<Folk>();
            public List<Later> Laters = new List<Later>();
            public List<Paper> Papers = new List<Paper>();
            public Strife Fitnah = new Strife();
            public TankPlan Tank = new TankPlan();
            public bool Pilgrims, WonUn, WonRich, WonEmpire;
            public int Firsts; // things nobody else has
        }

        public readonly State S;
        public readonly FreeLand Land;
        private readonly Campaign game;
        private readonly System.Random random;
        private Realm Me => game.Player;

        /// <summary>The newest front page, until somebody has read it.</summary>
        public Paper Fresh;

        private static readonly string[] Names =
        {
            "Omar", "Lina", "Sami", "Maya", "Yusuf", "Sara", "Leo", "Noor", "Adam", "Hana", "Ivan", "Amina", "Karim", "Elena", "Tariq", "Mina", "Daniel", "Salma", "Marco", "Zahra",
            "Kofi", "Aisha", "Emil", "Layla", "Jun", "Rosa", "Hassan", "Anna", "Bilal", "Nadia", "Mateo", "Fatima", "Oscar", "Dina", "Idris", "Julia", "Faris", "Mei", "Ravi", "Iman",
        };
        /// <summary>In the list of names, men and women take turns.</summary>
        public static bool IsWoman(string name) => Array.IndexOf(Names, name) % 2 == 1;

        public Homeland(Campaign campaign, FreeLand land, int seed = 0)
        {
            game = campaign;
            Land = land;
            random = seed == 0 ? new System.Random() : new System.Random(seed);
            S = new State { Land = land.Id };
            double more = new[] { 1.6, 1, 0.7, 0.5 }[(int)game.Difficulty];
            for (int i = 0; i < S.Have.Length; i++) S.Have[i] = Math.Round(S.Have[i] * more * (land.Cold && i < 3 ? 1.6 : 1));
            S.Levels[(int)Place.Houses] = S.Levels[(int)Place.Well] = 1;
            S.Known.AddRange(Inventions.Nature);
            for (int i = 0; i < Parts; i++) S.Leaders.Add(NewPerson());
            GiveJobs();
            HideRiches();
            HideDeepRiches();
        }

        public Homeland(Campaign campaign, State saved)
        {
            game = campaign;
            S = saved;
            Land = FreeLand.Find(saved.Land) ?? FreeLand.All[0];
            random = new System.Random();
            if (S.Levels.Length < Places) // saved before there were army buildings; the wonder had number 8 then
            {
                if (S.Building == 8) S.Building = OldWonder;
                Array.Resize(ref S.Levels, Places);
            }
            if (S.Building == OldWonder || S.WonderStep > 0) // the wonder is gone: its wood and stone come back
            {
                double back = Math.Max(400, S.People * 1.6) * S.WonderStep;
                if (S.Building == OldWonder) { back += S.WorkAll / 0.4; S.Building = -1; S.WorkLeft = S.WorkAll = 0; }
                S.Have[2] += back;
                S.Have[3] += back;
            }
            S.Wonder = -1;
            S.WonderStep = 0;
            if (S.Deep == null || S.Deep.Length < S.Ground.Length) HideDeepRiches();
        }

        // ---------- People ----------

        private Person NewPerson()
        {
            string name = Names[random.Next(Names.Length)];
            for (int tries = 0; tries < 200 && S.Leaders.Exists(p => p.Name == name); tries++) name = Names[random.Next(Names.Length)];
            return new Person { Name = name, Talent = random.Next(7) };
        }

        public int FreeParts { get { int n = Parts; foreach (int j in S.Jobs) n -= j; return n; } }

        public bool ChangeJob(Job job, int by)
        {
            int i = (int)job;
            if (FreeParts < by || S.Jobs[i] + by < 0) return false;
            S.Jobs[i] += by;
            GiveJobs();
            return true;
        }

        // The ten leaders take the jobs. Whoever is good at a job gets it first.
        private void GiveJobs()
        {
            var left = (int[])S.Jobs.Clone();
            foreach (var p in S.Leaders) p.Job = -1;
            foreach (var p in S.Leaders) if (left[p.Talent] > 0) { p.Job = p.Talent; left[p.Job]--; }
            foreach (var p in S.Leaders)
                for (int j = 0; j < 7 && p.Job < 0; j++)
                    if (left[j] > 0) { p.Job = j; left[j]--; }
        }

        public double Workers(Job job) => S.People * S.Jobs[(int)job] / Parts;
        public double Room => Math.Min(Land.Room, Rooms[Mathf.Min(S.Levels[0], Rooms.Length - 1)] * (Knows("Flying city") ? 1.5 : 1));

        /// <summary>Own people and the people of conquered lands.</summary>
        public double AllPeople => S.People + FolkPeople;
        private double FolkPeople { get { double n = 0; foreach (var f in S.Folks) n += f.People; return n; } }
        public bool Knows(string thing) => S.Known.Contains(thing);
        public int Invented => S.Known.FindAll(k => Inventions.Find(k)?.A != null).Count;

        // People who are good at their job, and heroes, make everybody in it faster.
        private double Skill(Job job)
        {
            double more = 1;
            foreach (var p in S.Leaders)
                if (p.Talent == (int)job) more += p.Hero != "" ? 0.3 : p.Job == p.Talent ? 0.08 : 0;
            return more;
        }

        private void NewHero(Job job)
        {
            string[] what = { "a master farmer", "a water finder", "a great traveller", "a gold digger", "a famous builder", "a genius", "an old general" };
            var p = S.Leaders.Find(x => x.Hero == "") ?? S.Leaders[0];
            p.Name = NewPerson().Name;
            p.Talent = (int)job;
            p.Hero = what[(int)job];
            GiveJobs();
            Print("A hero arrives", p.Name + " joined you: " + p.Hero + "!");
        }

        // ---------- Work ----------

        private double LevelHelp(Place place, double each) => 1 + each * S.Levels[(int)place];
        private double Happy => Me == null ? 1 : Me.Mood < 25f ? 0.6 : Me.Mood < 45f ? 0.85 : Me.Mood > 75f ? 1.1 : 1;
        private double Faster => (Knows("Tools") ? 1.2 : 1) * (Knows("Lamp") ? 1.12 : 1) * (Knows("Solar panel") ? 1.15 : 1) * (Knows("Robot") ? 1.5 : 1) * (Knows("Star power") ? 1.4 : 1) * Happy * (1 - 0.7 * S.Fitnah.Part);

        /// <summary>What all workers of a job make in a month.</summary>
        public double Output(Job job)
        {
            double n = Workers(job) * Skill(job) * Faster;
            switch (job)
            {
                case Job.Farmer:
                    double land = Mathf.Lerp(Land.Farm, 1.4f, S.Green / 10f);
                    if (Knows("Greenhouse")) land = Math.Max(land, 1.2) * 1.3;
                    return n * 3.6 * land * LevelHelp(Place.Farm, 0.18) * (Knows("Bread") ? 1.2 : 1) * (Knows("Canal") ? 1.35 : 1);
                case Job.Water: return n * 7 * Land.Water * LevelHelp(Place.Well, 0.15) * (Knows("Water machine") ? 2.5 : 1) * (S.Used.Contains("lake") ? 1.5 : 1);
                case Job.Gatherer: return n * 3.4 * LevelHelp(Place.Workshop, 0.15) * (Knows("Truck") ? 1.3 : 1);
                case Job.Miner: return n * 1.3 * (1 + 0.15 * S.BigMines) * Land.Mine * LevelHelp(Place.Workshop, 0.12) * (Knows("Steam engine") ? 1.5 : 1);
                case Job.Builder: return n * LevelHelp(Place.Workshop, 0.12) * (Knows("Steam engine") ? 1.3 : 1) * (Knows("Truck") ? 1.2 : 1);
                case Job.Scientist: return n * LevelHelp(Place.Lab, 0.3) * (Knows("Paper") ? 1.25 : 1) * (Knows("Books") ? 1.4 : 1) * (Knows("Computer") ? 2 : 1) * (Knows("Phone") ? 1.2 : 1) * (S.Laws[(int)Law.School] ? 1.35 : 1);
                default: return n;
            }
        }

        public double Uses(Stuff s)
        {
            if (s == Stuff.Food) return S.People * (S.Laws[(int)Law.Share] ? 1.15 : 1);
            if (s == Stuff.Water) return S.People;
            if (s == Stuff.Wood && Land.Cold && !Knows("Electricity")) return S.People * 0.12; // fires against the cold
            return 0;
        }

        public double Makes(Stuff s)
        {
            double summer = Land.Cold ? 1 : game.Season > 0.4f && game.Season < 0.75f ? 0.85 : 1.06;
            switch (s)
            {
                case Stuff.Food: return Output(Job.Farmer) * summer;
                case Stuff.Water: return Output(Job.Water) * summer;
                case Stuff.Wood: return Output(Job.Gatherer) * Land.Wood * 0.88;
                case Stuff.Stone: return Output(Job.Gatherer) * Land.Stone * 0.72;
                case Stuff.Sand: return Output(Job.Gatherer) * Land.Sand * 0.4;
            }
            if (!S.Mines[(int)s]) return 0;
            double all = 0;
            for (int i = 5; i < 9; i++) if (S.Mines[i]) all += MineShare(i);
            return Output(Job.Miner) * MineShare((int)s) / all * (s == Stuff.Gold ? 0.06 : 1);
        }

        private static double MineShare(int s) => s == (int)Stuff.Iron ? 1.3 : s == (int)Stuff.Gold ? 0.6 : 1;

        /// <summary>Where the people's mood is going, with the reasons.</summary>
        public float MoodGoal(List<string> why = null)
        {
            float goal = 54f;
            void Add(float change, string reason)
            {
                goal += change;
                if (Mathf.Abs(change) >= 1f) why?.Add((change > 0 ? "+" : "") + Mathf.RoundToInt(change) + "  " + reason);
            }
            if (S.Have[0] <= 0) Add(-35f, "people are hungry");
            if (S.Have[1] <= 0) Add(-35f, "people are thirsty");
            if (Land.Cold && S.Have[2] <= 0 && !Knows("Electricity")) Add(-20f, "people are freezing");
            if (S.People > Room * 1.05) Add(-10f, "not enough houses");
            if (S.People >= 60) Add(Me.Tax == Tax.Low ? 9f : Me.Tax == Tax.High ? -18f : 0f, Me.Tax == Tax.Low ? "low taxes" : "high taxes");
            Add(Mathf.Min(14f, S.Levels[(int)Place.Clinic] * 2.5f), "clinics");
            if (Knows("Glass")) Add(3f, "glass windows");
            if (Knows("Lamp")) Add(4f, "light at night");
            if (Knows("Medicine")) Add(4f, "medicine");
            if (Knows("Phone")) Add(3f, "phones");
            if (Knows("Super medicine")) Add(6f, "super medicine");
            Add(Mathf.Min(9f, Better * 0.5f), "your beautiful buildings");
            Add(S.Green, "a green land");
            if (S.Laws[(int)Law.Share]) Add(7f, "food for the poor");
            if (S.Laws[(int)Law.School]) Add(4f, "free school");
            if (S.Laws[(int)Law.Duty]) Add(-11f, "everyone must serve in the army");
            if (S.BaseUntil > game.Month) Add(-5f, "foreign soldiers in the country");
            if (game.AtWar(Me)) Add(-Mathf.Min(22f, 4f + Me.WarMonths * 0.6f), "tired of war");
            if (S.Fitnah.On) Add(-10f, "the fitnah");
            if (Me.Money < 0) Add(-14f, "the country is in debt");
            if (game.Difficulty == Difficulty.Hard) Add(-5f, "a hard life");
            if (game.Difficulty == Difficulty.Impossible) Add(-10f, "a very hard life");
            if (game.Difficulty == Difficulty.Easy) Add(6f, "an easy life");
            return Mathf.Clamp(goal, 0f, 100f);
        }

        // ---------- Money (in millions, like everywhere in Campaign) ----------

        public int Recognised => S.Friendly.Count;

        /// <summary>Dollars that one person brings the country in a month.</summary>
        public double PerPerson => 14 * (1 + 0.3 * Invented) * LevelHelp(Place.Market, 0.1) * (0.6 + Math.Min(1.0, Recognised / 70.0)) * (Knows("Truck") ? 1.15 : 1) * (Knows("Ship") ? 1.15 : 1)
                                   * (1 + 0.2 * S.Firsts) * (1 + 0.005 * Better) * (S.Used.Contains("deepheat") ? 1.1 : 1) * LevelHelp(Place.Port, 0.04) * Happy;
        private double TaxPart => Me.Tax == Tax.Low ? 0.75 : Me.Tax == Tax.High ? 1.35 : 1;

        public double Income()
        {
            double money = S.People * PerPerson * TaxPart * (1 - 0.8 * S.Fitnah.Part);
            foreach (var f in S.Folks) money += f.People * 22 * (f.Calm / 60.0) * TaxPart * (1 - S.Fitnah.Part);
            if (S.BaseUntil > game.Month) money += S.People * 25;
            money += WorkingAway * 400;
            return money / 1e6;
        }

        public double Costs()
        {
            double money = S.Soldiers * (6 + Weapon * 2.2) * (game.AtWar(Me) ? 1.6 : 1);
            if (S.Laws[(int)Law.School]) money += S.People * 2;
            if (S.Pilgrims) foreach (var f in S.Folks) if (f.Holy) money += f.People * 3;
            return money / 1e6 + (Me.Money < 0 ? -Me.Money * 0.02 : 0);
        }

        /// <summary>What the country makes in a year, in millions.</summary>
        public double Economy => (S.People * PerPerson * 60 + FolkPeople * 1500) / 1e6;

        // ---------- Buildings ----------

        /// <summary>Wood and stone for the next level.</summary>
        public double[] BuildPrice(Place place, out double work)
        {
            int level = S.Levels[(int)place];
            double size = Rooms[Mathf.Min(level + 1, Rooms.Length - 1)] - (place == Place.Houses ? Rooms[Mathf.Min(level, Rooms.Length - 1)] : 0);
            double part = place == Place.Houses ? 0.9 : 0.5, cheaper = (Knows("Bricks") ? 0.8 : 1) * (Knows("Steel") ? 0.85 : 1);
            work = Math.Max(1, size * part * 0.16);
            double each = Math.Ceiling(size * part * 0.8 * cheaper);
            return new[] { each, each };
        }

        /// <summary>Why this can't be built, or null.</summary>
        public string WhyNotBuild(Place place)
        {
            int level = S.Levels[(int)place];
            if (S.Building >= 0) return "Your builders are busy.";
            if (level >= MostLevel || place == Place.Houses && Rooms[level] >= Land.Room) return "Nothing can make it better.";
            if (place > Place.Barracks && !Knows(PlaceNeeds[place - Place.Wall])) return PlaceLocked[place - Place.Wall];
            if (level >= 4 && !Knows("Bricks")) return "Invent bricks first.";
            if (level >= 8 && !Knows("Steel")) return "Invent steel first.";
            if (level >= 11 && !Knows("Electricity")) return "Invent electricity first.";
            if (place != Place.Houses && level >= S.Levels[0] + 1) return "Build more houses first.";
            var price = BuildPrice(place, out _);
            return S.Have[2] < price[0] || S.Have[3] < price[1] ? "You need more wood and stone." : null;
        }

        public bool StartBuilding(Place place)
        {
            if (WhyNotBuild(place) != null) return false;
            var price = BuildPrice(place, out double work);
            S.Have[2] -= price[0];
            S.Have[3] -= price[1];
            S.Building = (int)place;
            S.WorkLeft = S.WorkAll = work;
            return true;
        }

        private const int OldWonder = 20; // what old games call the wonder in State.Building

        /// <summary>A building looks better, and bigger, at level 7 and again at level 14.</summary>
        public static int LookOf(int level) => level >= 14 ? 3 : level >= 7 ? 2 : 1;
        /// <summary>How many times a building of this country has changed into a better one.</summary>
        public int Better { get { int n = 0; foreach (int level in S.Levels) n += LookOf(level) - 1; return n; } }

        public double GreenPrice => Math.Max(30, Math.Round(S.People * 1.5));
        public bool CanPlant => S.Green < 10 && S.Have[1] >= GreenPrice && S.NextPlan <= game.Month;

        public bool PlantTrees()
        {
            if (!CanPlant) return false;
            S.Have[1] -= GreenPrice;
            S.Green++;
            S.NextPlan = game.Month + 3;
            if (S.Green == 1) Print("First trees", "People planted the first trees in " + Me.Name + ".");
            if (S.Green == 10 && !S.Used.Contains("green!")) { S.Used.Add("green!"); Print("The land is green!", Me.Name + " made an empty land green. Nobody thought that was possible."); }
            return true;
        }

        private void Build()
        {
            if (S.Building < 0) return;
            S.WorkLeft -= Math.Max(0.35, Output(Job.Builder));
            if (S.WorkLeft > 0) return;
            int level = ++S.Levels[S.Building];
            game.News.Add("Ready: " + PlaceNames[S.Building] + ", level " + level + ".");
            if (LookOf(level) > LookOf(level - 1)) game.News.Add("A new and better building: " + PlaceNames[S.Building] + "!");
            if (S.Building == 0 && level == TownLevel) Print("A town now!", Me.Name + " is not a village any more. It has roads now, and a palace for its leaders.");
            if (S.Building == 0 && level == CityLevel) Print("A real city!", "Tall houses, busy roads and lights everywhere. The village of ten people is a city now.");
            S.Building = -1;
        }

        // ---------- Digging ----------

        private void HideRiches()
        {
            var spots = new List<int>();
            for (int i = 0; i < S.Ground.Length; i++) spots.Add(i);
            // 5 to 8 = iron, coal, oil and gold, 9 = a lake under the ground, 10 = ruins, 11 = an old treasure
            foreach (int what in new[] { 5, 5, 5, 6, 6, 6, 7, 7, 8, 8, 9, 10, 10, 11 })
            {
                int k = random.Next(spots.Count);
                S.Ground[spots[k]] = what;
                spots.RemoveAt(k);
            }
        }

        public double DigPrice => Math.Ceiling(S.People * 0.4);
        public bool CanDig => S.LastDig < game.Month && S.Have[0] > DigPrice;

        /// <summary>Digs one hole. Returns what was found, in words.</summary>
        public string Dig(int tile)
        {
            if (S.Dug[tile] || !CanDig) return null;
            S.Dug[tile] = true;
            S.LastDig = game.Month;
            S.Have[0] -= DigPrice;
            int what = S.Ground[tile];
            if (what >= 5 && what <= 8)
            {
                S.Have[what] += Math.Max(6, S.People * 0.6) * (what == 8 ? 0.15 : 1);
                string name = StuffNames[what].ToLowerInvariant();
                if (S.Mines[what]) return "More " + name + "!";
                S.Mines[what] = true;
                if (!Knows(StuffNames[what])) S.Known.Add(StuffNames[what]);
                Print("They found " + name + "!", "Workers found something in the ground of " + Me.Name + ". Now miners can dig it out.");
                return "You found " + name + "!";
            }
            if (what == 9)
            {
                S.Used.Add("lake");
                S.Have[1] += S.People * 8;
                Print("A lake under the ground!", "There is a big lake deep under " + Me.Name + ".");
                return "A lake under the ground!";
            }
            if (what == 10)
            {
                S.Ideas += Math.Max(6, S.People * 0.5);
                S.Laters.Add(new Later { Id = "ruins", Month = game.Month + 1 });
                return "Old ruins! Your scientists are very excited.";
            }
            if (what == 11)
            {
                S.Have[8] += Math.Max(4, S.People * 0.08);
                return "An old treasure full of gold!";
            }
            S.Have[3] += Math.Max(4, S.People * 0.3);
            S.Have[4] += Math.Max(4, S.People * 0.3);
            return "Only stones and sand.";
        }

        // The deep layer: a machine has to be bought once, and every hole costs millions.
        private void HideDeepRiches()
        {
            S.Deep = new int[S.Ground.Length];
            S.DeepDug = new bool[S.Ground.Length];
            var spots = new List<int>();
            for (int i = 0; i < S.Deep.Length; i++) spots.Add(i);
            // 5 to 8 = a giant mine of iron, coal, oil or gold, 12 = diamonds, 13 = heat from the middle of the Earth, 14 = the bones of a dinosaur
            foreach (int what in new[] { 5, 5, 5, 6, 6, 6, 7, 7, 7, 8, 8, 8, 8, 12, 12, 12, 12, 12, 13, 14, 14 })
            {
                int k = random.Next(spots.Count);
                S.Deep[spots[k]] = what;
                spots.RemoveAt(k);
            }
        }

        /// <summary>In millions, like all money.</summary>
        public const double DrillPrice = 50;
        /// <summary>One deep hole, in millions. A rich country pays more.</summary>
        public double DeepPrice => Math.Max(5, Math.Round(Income() * 0.5));
        public bool CanDigDeep => S.DeepOpen && S.LastDeep < game.Month && Me.Money >= DeepPrice;

        public bool BuyDrill()
        {
            if (S.DeepOpen || Me.Money < DrillPrice) return false;
            Me.Money -= DrillPrice;
            S.DeepOpen = true;
            Print("The giant drill", "A machine as tall as a tower goes deep into the ground of " + Me.Name + ". Nobody knows what is down there.");
            return true;
        }

        /// <summary>Digs one deep hole. Returns what was found, in words.</summary>
        public string DigDeep(int tile)
        {
            if (!CanDigDeep || S.DeepDug[tile]) return null;
            double price = DeepPrice;
            Me.Money -= price;
            S.DeepDug[tile] = true;
            S.LastDeep = game.Month;
            int what = S.Deep[tile];
            if (what >= 5 && what <= 8)
            {
                string name = StuffNames[what].ToLowerInvariant();
                S.Have[what] += Math.Max(100, S.People * 5) * (what == 8 ? 0.1 : 1);
                S.BigMines++;
                S.Mines[what] = true;
                if (!Knows(StuffNames[what])) S.Known.Add(StuffNames[what]);
                return "A giant mine of " + name + "! All your miners get more now.";
            }
            if (what == 12)
            {
                Me.Money += price * 3;
                return "Diamonds! You sold them for $" + Ui.Short(Math.Round(price * 3) * 1e6) + ".";
            }
            if (what == 13)
            {
                S.Used.Add("deepheat");
                Print("Heat from the deep", "Hot water from far below gives " + Me.Name + " free power for ever.");
                return "Heat from the middle of the Earth! It brings you 10% more money for ever.";
            }
            if (what == 14)
            {
                S.Ideas += Math.Max(200, S.People * 3);
                Print("A dinosaur!", "Workers found giant bones deep under " + Me.Name + ". Scientists from the whole world want to see them.");
                return "The bones of a dinosaur! Your scientists have many new ideas.";
            }
            S.Have[3] += Math.Max(50, S.People);
            return "Only hard stone, but a lot of it.";
        }

        // ---------- Inventing ----------

        // Every invention makes the next one harder.
        private double IdeasFor(int step) => 2.2 * Math.Pow(1.33, Invented) * (0.8 + 0.1 * Math.Max(0, step));
        public double MixPrice(string a, string b) => Math.Max(1, Math.Round(IdeasFor(Math.Max(Inventions.Find(a).Step, Inventions.Find(b).Step))));
        private static string PairOf(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "+" + b : b + "+" + a;
        public bool WasTried(string a, string b) => S.Tried.Contains(PairOf(a, b)) || Inventions.Mix(a, b) is Thing t && Knows(t.Name);

        /// <summary>Puts two things together. "Made" is the new thing. When nothing came out of it, the words say why.</summary>
        public string TryMix(string a, string b, out Thing made)
        {
            made = null;
            double price = MixPrice(a, b);
            if (WasTried(a, b)) return "You tried that before.";
            if (S.Ideas < price) return "You need more ideas. Scientists collect them.";
            made = Inventions.Mix(a, b);
            S.Ideas -= made != null ? price : Math.Ceiling(price / 4); // a wrong mix is cheap
            if (made != null) { Learn(made, true); return null; }
            S.Tried.Add(PairOf(a, b));
            if ((Hot(a) || Hot(b)) && Chance(0.3f))
            {
                S.Have[2] *= 0.85;
                Me.Mood = Mathf.Max(0f, Me.Mood - 3f);
                return "BOOM! It exploded, and some of your wood burned.";
            }
            return "Nothing happened. Try something else!";
        }

        private static bool Hot(string thing) => thing == "Fire" || thing == "Gunpowder" || thing == "Fuel" || thing == "Rocket";

        public void Learn(Thing t, bool self)
        {
            if (t == null || Knows(t.Name)) return;
            S.Known.Add(t.Name);
            if (S.Hint == t.Name) S.Hint = "";
            Me.Mood = Mathf.Min(100f, Me.Mood + 3f);
            if (t.WorldFirst)
            {
                S.Firsts++;
                foreach (var r in game.Realms) if (r != Me && !r.Dead) game.Warm(r, 14f);
                Print("First in the world: " + t.Name + "!", "Nobody had this before. Every country wants to buy it from " + Me.Name + ".");
                game.Story.Tell(game.Month, "First in the world: " + t.Name + "!", true);
            }
            else if (self && (Invented == 1 || t.Weapon >= 34 || t.Name == "Glass" || t.Name == "Electricity" || t.Name == "Computer" || t.Name == "Satellite"))
                Print("They invented it: " + t.Name, t.About);
            else game.News.Add("You can make something new: " + t.Name + ".");
        }

        public const int TownLevel = 4, CityLevel = 8, StadiumLevel = 10;

        private Thing NextThing()
        {
            Thing best = null;
            foreach (var t in Inventions.All)
                if (t.A != null && !Knows(t.Name) && Knows(t.A) && Knows(t.B) && (best == null || t.Step < best.Step)) best = t;
            return best;
        }

        public bool HasHint => NextThing() != null;
        public double HintPrice => Math.Max(2, Math.Round(IdeasFor((NextThing()?.Step ?? 1) - 1) * 0.8));

        public bool BuyHint()
        {
            var t = NextThing();
            if (t == null || S.Ideas < HintPrice) return false;
            S.Ideas -= HintPrice;
            S.Hint = t.Name;
            return true;
        }

        /// <summary>The thing that the hint is about, or null.</summary>
        public Thing HintThing => S.Hint == "" || Knows(S.Hint) ? null : Inventions.Find(S.Hint);

        // Something that other countries know and this one doesn't.
        private Thing Foreign(bool weapons = false)
        {
            var list = Inventions.All.FindAll(t => t.A != null && !t.WorldFirst && !Knows(t.Name) && (!weapons || t.Weapon > 0));
            list.Sort((a, b) => a.Step.CompareTo(b.Step));
            return list.Count == 0 ? null : list[random.Next(Math.Min(3, list.Count))];
        }

        // ---------- Trade ----------

        public double Lot(Stuff s) => Math.Max(5, Math.Round(S.People * (s == Stuff.Gold ? 0.05 : 1)));

        public double TradePrice(Stuff s, bool buy)
        {
            double known = Math.Min(1.0, Recognised / 40.0), market = Math.Min(0.24, S.Levels[(int)Place.Market] * 0.03 + S.Levels[(int)Place.Port] * 0.02);
            double part = buy ? 2.0 - 0.7 * known - market : 0.5 + 0.35 * known + market * 0.5;
            return Lot(s) * Worth[(int)s] * part / 1e6;
        }

        public bool Trade(Stuff s, bool buy)
        {
            double lot = Lot(s), price = TradePrice(s, buy);
            if (buy ? Me.Money < price : S.Have[(int)s] < lot) return false;
            Me.Money += buy ? -price : price;
            S.Have[(int)s] += buy ? lot : -lot;
            return true;
        }

        // ---------- Army ----------

        /// <summary>How good the best weapon is.</summary>
        public int Weapon
        {
            get
            {
                int best = 3;
                foreach (string k in S.Known) best = Math.Max(best, Inventions.Find(k)?.Weapon ?? 0);
                return best;
            }
        }
        /// <summary>A tank is best when its gun and its armour fit its size.</summary>
        public int TankHelp => S.Tank.Made ? 2 + (S.Tank.Gun == S.Tank.Size ? 2 : 0) + (S.Tank.Armour == S.Tank.Size ? 2 : 0) + S.Tank.Size + Mathf.Min(6, S.Levels[(int)Place.TankFactory]) : 0;
        private int Lv(Place p) => S.Levels[(int)p];
        public int Strength => Mathf.Clamp(Weapon + TankHelp + Lv(Place.Barracks) + Lv(Place.Armoury) + Lv(Place.Range) / 2 + Lv(Place.Airfield) + Lv(Place.MissileBase) / 2, 1, 100);
        public double WorkingAway => S.WorkAwayUntil > game.Month ? S.WorkAway : 0;
        public double MostSoldiers => Math.Max(0, Workers(Job.Soldier) * (S.Laws[(int)Law.Duty] ? 2 : 1) - WorkingAway);

        private void Army()
        {
            var f = game.WarOf(Me)?.Find(Me.Nation);
            if (f != null)
            {
                double now = f.Active + f.Reserve, lost = Math.Max(0, S.Soldiers - now);
                S.People = Math.Max(1, S.People - lost * (Knows("Shield") ? 0.6 : 0.8) * (1 - 0.04 * Mathf.Min(8, Lv(Place.Airfield))));
                S.Soldiers = now;
            }
            double missing = MostSoldiers - S.Soldiers, more = Math.Abs(missing) < 8 ? missing : missing * (0.15 + (missing > 0 ? 0.04 * Mathf.Min(8, Lv(Place.Range)) : 0));
            S.Soldiers = Math.Max(0, S.Soldiers + more);
            if (f != null) f.Reserve = Math.Max(0, f.Reserve + more);
            Me.Troops = Math.Floor(S.Soldiers);
            Me.BaseStrength = Strength;
            Me.Lead = 1.15f + (S.Traps > game.Month ? 0.5f : 0f) + 0.2f * S.Leaders.FindAll(p => p.Hero != "" && p.Talent == (int)Job.Soldier).Count;
            Me.Courage = 1.5f + (S.Tunnels > game.Month ? 3f : 0f) + 0.25f * Mathf.Min(8, Lv(Place.Wall));
            if (f != null) { f.Strength = Strength; f.Lead = Me.Lead; f.Stand = Me.Courage; f.Strategy = Me.Strategy; f.Riders = Knows("Guns") ? 0.8f : 1.45f; }
        }

        public double TrapPrice => Math.Max(20, Math.Round(S.People * 0.5));

        public bool SetTraps()
        {
            if (S.Traps > game.Month || S.Have[2] < TrapPrice) return false;
            S.Have[2] -= TrapPrice;
            S.Traps = game.Month + 12;
            return true;
        }

        public bool DigTunnels()
        {
            if (S.Tunnels > game.Month || S.Have[3] < TrapPrice) return false;
            S.Have[3] -= TrapPrice;
            S.Tunnels = game.Month + 18;
            return true;
        }

        /// <summary>A few brave soldiers go at night. Returns what happened, or null when it can't be done now.</summary>
        public string NightAttack()
        {
            var war = game.WarOf(Me);
            if (war == null || S.NextNight > game.Month || S.Soldiers < 5) return null;
            var me = war.Find(Me.Nation);
            Fighter enemy = null;
            foreach (var f in war.Fighters) if (!f.Out && f.Side != me.Side && (enemy == null || f.Active > enemy.Active)) enemy = f;
            if (enemy == null) return null;
            S.NextNight = game.Month + 4;
            if (Chance(0.7f))
            {
                double hit = Math.Min(enemy.Active * 0.12, S.Soldiers * 3 + 5);
                enemy.Active = Math.Max(1, enemy.Active - hit);
                enemy.Lost += hit;
                return "It worked! The enemy lost " + Ui.Short(Math.Round(hit)) + " soldiers in the dark.";
            }
            double own = Math.Min(me.Active * 0.1, S.Soldiers * 0.1);
            me.Active = Math.Max(1, me.Active - own);
            return "They were waiting for you. You lost " + Ui.Short(Math.Max(1, Math.Round(own))) + " soldiers.";
        }

        public double TankPrice => Math.Max(20, Math.Round(S.People * 0.12 * (3 + S.Tank.Size + S.Tank.Gun + S.Tank.Armour) * (1 - 0.06 * Mathf.Min(8, Lv(Place.TankFactory)))));

        public bool MakeTank()
        {
            if (!Knows("Tank") || S.Have[5] < TankPrice) return false;
            S.Have[5] -= TankPrice;
            if (!S.Tank.Made) Print("A new tank", "The soldiers of " + Me.Name + " showed their own tank today.");
            S.Tank.Made = true;
            return true;
        }

        // ---------- Time ----------

        private bool Chance(float part) => random.NextDouble() < part;

        internal void Month()
        {
            var p = Me;
            double now = p.Nation.Population, mine = Math.Floor(AllPeople);
            if (now < mine * 0.97) S.People = Math.Max(1, S.People * Math.Max(0.5, now / mine)); // land was lost in a war, and people with it
            for (int i = 0; i < 9; i++)
                S.Have[i] = Math.Min(Math.Max(400, S.People * 60), Math.Max(0, S.Have[i] + Makes((Stuff)i) - Uses((Stuff)i)));
            S.Ideas += Output(Job.Scientist);
            Build();
            Grow();
            Army();
            CareForFolks();
            if (game.Ending != null) return;

            p.LastIncome = Income();
            p.LastCosts = Costs();
            p.Money += p.LastIncome - p.LastCosts;
            float goal = MoodGoal();
            p.Mood = Mathf.Clamp(Mathf.MoveTowards(p.Mood, goal, 1f + Mathf.Abs(goal - p.Mood) * 0.07f), 0f, 100f);
            p.WarMonths = game.AtWar(p) ? p.WarMonths + 1 : 0;
            p.Nation.GdpMillions = Math.Max(0.001, Economy);
            p.Nation.Population = Math.Floor(AllPeople);
            SpreadWord();
            Watch();
            if (game.Ending != null) return;
            Choices();
            CheckWin();
        }

        private void Grow()
        {
            bool hungry = S.Have[0] <= 0, thirsty = S.Have[1] <= 0;
            if (hungry || thirsty)
            {
                S.People = Math.Max(2, S.People * (hungry && thirsty ? 0.93 : 0.965));
                if (hungry) Warn("hungry", "Your people are hungry!", "People are leaving. Give more people the job of farmer, or buy food in the market.");
                else Warn("thirsty", "Your people are thirsty!", "People are leaving. Give more people the job of water carrier, or buy water in the market.");
                return;
            }
            if (S.People >= Room) return;
            double rate = (0.014 + 0.0003 * (Me.Mood - 45)) * (S.Laws[(int)Law.OpenBorders] ? 1.35 : 1) * (Knows("Herbs") ? 1.1 : 1) * (Knows("Medicine") ? 1.2 : 1) * (game.AtWar(Me) ? 0.4 : 1);
            if (Me.Mood < 30f) rate = -0.01;
            S.People = Math.Min(Room, Math.Max(2, S.People + (rate > 0 ? Math.Max(S.People * rate, 0.3) : S.People * rate)));
        }

        private readonly Dictionary<string, int> warned = new Dictionary<string, int>();

        private void Warn(string what, string title, string text)
        {
            if (warned.TryGetValue(what, out int last) && game.Month - last < 24) return;
            warned[what] = game.Month;
            game.Questions.Add(new Question { Title = title, Text = text, Flag = Me.Nation, Yes = "OK" });
        }

        private void Watch()
        {
            var p = Me;
            p.AngryMonths = p.Mood < 14f ? p.AngryMonths + 1 : 0;
            int patience = new[] { 14, 10, 6, 4 }[(int)game.Difficulty];
            if (p.AngryMonths > 0) Warn("furious", "Your people are furious!", "If they stay so angry, they throw you out! Look in the Laws window to see why.");
            if (p.AngryMonths >= patience) { game.Finish(false, "The people were so angry that they threw you out."); return; }
            if (p.Money < 0) Warn("debt", "You ran out of money!", "Sell something in the market, raise taxes or have fewer soldiers. If you owe too much, your country goes bankrupt.");
            if (p.Money < -Math.Max(0.02, Economy * 0.4)) { game.Finish(false, p.Name + " went bankrupt. There is no money left to run the country."); return; }
            if (S.People <= 3 && game.Month > 12) { game.Finish(false, "Almost everybody left. " + p.Name + " is an empty land again."); return; }
            if (S.People >= Room * 0.98 && S.Building != 0 && Rooms[S.Levels[0]] < Land.Room) Warn("room", "All houses are full", "Nobody new can come. Build more houses!");
            foreach (int mark in new[] { 50, 1000, 100000, 1000000 })
            {
                if (S.People < mark || S.Used.Contains("size" + mark)) continue;
                S.Used.Add("size" + mark);
                if (mark == 50) Print("Who are these people?", "Some people built a village in a land that nobody wants. They call it " + p.Name + ".");
                else Print(Ui.Short(mark) + " people live there now", p.Name + " grows and grows. The world is watching.");
            }
        }

        /// <summary>Puts a story on the front page of the newspaper.</summary>
        private void Print(string title, string text)
        {
            Fresh = new Paper { Month = game.Month, Title = title, Text = text };
            S.Papers.Add(Fresh);
            if (S.Papers.Count > 60) S.Papers.RemoveAt(0);
            game.News.Add(title + (char.IsLetterOrDigit(title[title.Length - 1]) ? "." : ""));
        }
    }
}
