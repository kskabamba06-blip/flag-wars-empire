using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Wars
{
    public enum Difficulty { Easy, Normal, Hard, Impossible }
    public enum Tax { Low, Normal, High }
    public enum Build { Bank, Base, Hospital }
    public enum Ask { Nothing, Peace, Help, Friends, War }

    /// <summary>One country in the game against bots, led by the player or by a bot.</summary>
    public class Realm
    {
        public MapNation Nation;
        public Power Power;         // what history says about it, or null
        public double Money;        // millions
        public double Troops;
        public float Mood = 65f;    // 0 = the people are furious, 100 = very happy
        public Tax Tax = Tax.Normal;
        public WarStrategy Strategy;
        public int Training;        // strength bought with money
        public float Martial = 1f;  // how big its army is for its size
        public int BaseStrength;
        /// <summary>Only in Face the Legends: the army at the start. A country that shrinks can still call many soldiers, and a legend's army grows slower than its land.</summary>
        public double StartArmy;
        public bool IsLegend;
        public float Lead = 1f;     // a legend's soldiers fight as if they were this many times more
        public float Courage;       // how much harder it defends the last of its land
        public bool Dead;
        public bool Tiny;           // a few islands or very few people: it lives in peace and never plays politics
        public int AngryMonths, Rescues, WarMonths, PeaceSince = -99, AskAgain;
        public double LastIncome, LastCosts;
        public int Banks, Bases, Hospitals; // counted every month from the land it holds
        public double BankIncome;
        public double FirstPeople;
        internal int Index;
        internal int NextMercy, NextOffer = 3; // for the other players in an online game

        public string Name => Nation.Name;
        public int Strength => Mathf.Clamp(BaseStrength + Training + Bases * 3, 1, 100);
    }

    /// <summary>A building stands on the map. Whoever holds the land under it owns it.</summary>
    [Serializable]
    public class Building
    {
        public Build Kind;
        public Vector2 At;
        public double Worth; // what a bank earns in a month
        public Building Copy() => (Building)MemberwiseClone();
    }

    /// <summary>Something the player must answer.</summary>
    public class Question
    {
        public Ask Kind;
        public string Title, Text, Yes, No;
        public int Id;               // online: the host's number for it
        public Func<string> Fresh;   // instead of Text: worked out at the moment it is read
        public Func<bool> StillTrue; // when this says no, the question makes no sense any more and goes away
        public MapNation Flag;
        public string Third;         // a third answer, or null
        public Action OnYes, OnNo, OnThird;
        public string Words => Fresh != null ? Fresh() : Text;
    }

    /// <summary>
    /// The game against bots, starting in a historic year: money, buildings, happy or angry people, armies, wars and friends.
    /// It has no drawing in it, so it can be tested on its own. The fighting on the map is in LiveWar.
    /// </summary>
    public partial class Campaign
    {
        public float MonthSeconds => Legend != null ? Legend.MonthSeconds : Home != null ? 8f : 4f;
        private const int MostWars = 5;

        public readonly EditableMap Map;
        public readonly Era Era;
        public readonly Difficulty Difficulty;
        /// <summary>Set in Face the Legends: the conqueror who comes for the player.</summary>
        public readonly Legend Legend;
        public readonly Realm Foe;
        /// <summary>Set in "From Zero": the player's own country that began with ten people.</summary>
        public Homeland Home { get; private set; }
        /// <summary>The time of the year now: 0 = the start of January, 1 = the end of December.</summary>
        public float Season => Mathf.Repeat((Era.Month - 1 + Month + Mathf.Clamp01(clock / MonthSeconds)) / 12f, 1f);
        /// <summary>The year now, for the names of the cities.</summary>
        public int YearNow => Era.Year + (Era.Month - 1 + Month) / 12;
        private const int HoldCapital = 3; // months
        private int capitalMonths;
        public readonly List<Realm> Realms = new List<Realm>();
        public readonly List<LiveWar> Wars = new List<LiveWar>();
        public readonly List<Building> Buildings = new List<Building>();
        public readonly List<string> News = new List<string>();
        public readonly List<Question> Questions = new List<Question>();
        public Realm Player { get; private set; }
        public int Month { get; private set; }      // since the start
        /// <summary>Why the game is over, or null. "Won" says which way.</summary>
        public string Ending { get; private set; }
        public bool Won { get; private set; }
        /// <summary>The part of the world's land the player must hold to win.</summary>
        public float Goal { get; private set; }
        public float PlayerShare { get; private set; }
        /// <summary>Goes up when borders are settled after a war.</summary>
        public int LandVersion { get; private set; }
        public readonly HashSet<MapNation> Moved = new HashSet<MapNation>();
        /// <summary>What happened on the map in every month, for the movie.</summary>
        public Chronicle Story { get; private set; } = new Chronicle();

        private readonly Dictionary<MapNation, Realm> byNation = new Dictionary<MapNation, Realm>();
        private readonly HashSet<long> friends = new HashSet<long>();
        private readonly Dictionary<long, float> feelings = new Dictionary<long, float>(); // -100 hates, 100 loves
        private readonly HashSet<long> neighbours = new HashSet<long>();
        private readonly System.Random random;
        private readonly Dictionary<string, int> advised = new Dictionary<string, int>();
        private float clock;
        private bool wonBefore;
        private int told; // how much of the news the story has read
        private int nextOffer = 3; // the month when somebody may ask the player to be friends again
        private int nextMercy;     // the month when the enemies may offer peace to a losing player again

        private static readonly string[] MonthNames = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        public string Date => DateOf(Month);
        /// <summary>How far the month has gone, in seconds.</summary>
        public float Clock => clock;
        public string DateOf(int month) => MonthNames[(Era.Month - 1 + month) % 12] + " " + Era.YearText((Era.Month - 1 + month) / 12);

        public Campaign(EditableMap map, Era era, Difficulty difficulty, int seed = 0, Legend legend = null, bool fromZero = false)
        {
            Map = map;
            Era = era;
            Difficulty = difficulty;
            Legend = legend;
            random = seed == 0 ? new System.Random() : new System.Random(seed);
            foreach (var n in map.Nations)
            {
                var r = new Realm { Nation = n, Power = era.Find(n.Id), Index = Realms.Count };
                r.BaseStrength = StrengthOf(era, n);
                if (r.Power != null && r.Power.Army > 0) r.Martial = (float)Math.Max(0.1, r.Power.Army * 1000 / Natural(r));
                r.Troops = Math.Round(Natural(r));
                r.Money = Math.Round(Economy(r) * 0.25);
                r.Strategy = (WarStrategy)random.Next(4);
                r.FirstPeople = n.Population;
                r.Tiny = r.Power == null && (n.Population < 250000 || n.AreaKm2 < 2500);
                Realms.Add(r);
                byNation[n] = r;
            }
            foreach (string group in fromZero ? Homeland.Allies : era.Friends)
            {
                var ids = group.Split(' ');
                foreach (string a in ids)
                    foreach (string b in ids)
                        if (a != b && ById(a) is Realm x && ById(b) is Realm y) { friends.Add(Key(x, y)); Feel(x, y, 60f); }
            }
            if (legend != null)
            {
                Foe = ById(legend.Nation);
                Foe.IsLegend = true;
                Foe.Courage = 6f;
                // The two rivals never liked each other.
                if (ById(legend.Rivals[0]) is Realm one && ById(legend.Rivals[1]) is Realm two && !AreFriends(one, two)) Feel(one, two, -45f);
            }
            CountLand();
            foreach (var r in Realms) StartBuildings(r);
            CountBuildings();
        }

        /// <summary>How well a country's soldiers fight at the start, from 1 to 100: what history says, or from how rich its people are.</summary>
        public static int StrengthOf(Era era, MapNation n)
        {
            var power = era.Find(n.Id);
            if (power != null && power.Strength > 0) return power.Strength;
            double perPerson = n.GdpMillions / Math.Max(0.01, n.Population / 1e6);
            return Mathf.Clamp((int)(18 + 22 * Math.Log10(1 + perPerson / Math.Max(1, era.MoneyPerMillion) * 9)), 18, 60);
        }

        public void ChoosePlayer(MapNation nation)
        {
            Player = Of(nation);
            Player.Tiny = false;
            Player.Rescues = Difficulty == Difficulty.Easy ? 2 : Difficulty == Difficulty.Normal ? 1 : 0;
            if (Difficulty == Difficulty.Easy) { Player.Money *= 2; Player.BaseStrength += 8; Player.Martial *= 1.3f; Player.Troops = Math.Round(Natural(Player)); }
            if (Difficulty >= Difficulty.Hard) Player.Money *= Difficulty == Difficulty.Impossible ? 0.4 : 0.6;
            Player.Money = Math.Max(Player.Money, 1);
            PlayerShare = ShareOfWorld(Player);
            Story.Look(Map, 0);
            if (Legend != null)
            {
                Foe.Lead = Legend.Power[Legend.RivalNumber(nation.Id)];
                Player.Courage = Legend.Courage[Legend.RivalNumber(nation.Id)];
                Foe.StartArmy = Natural(Foe);
                Player.StartArmy = Natural(Player);
                HistoryHappens();
                return;
            }
            // To win, a weak country needs less new land than the strongest one in the world.
            double strongest = 1;
            foreach (var r in Realms) strongest = Math.Max(strongest, Might(r));
            float more = Difficulty == Difficulty.Easy ? 0.05f : Difficulty == Difficulty.Normal ? 0.07f : 0.1f;
            Goal = Mathf.Ceil((PlayerShare + more * Mathf.Lerp(0.5f, 1.2f, (float)(Might(Player) / strongest))) * 100f) / 100f;
            HistoryHappens();
        }

        /// <summary>"From Zero": the player leads ten people in an empty land.</summary>
        public void StartFromZero(FreeLand land, int seed = 0)
        {
            Player = ById(FreeLand.NationId);
            Player.Tiny = false;
            Player.Money = 0;
            Player.Mood = 60f;
            Home = new Homeland(this, land, seed);
            Player.Troops = 0;
            PlayerShare = ShareOfWorld(Player);
            Goal = Home.LandGoal;
            HistoryHappens();
            foreach (string id in land.Near) if (ById(id) is Realm r) Feel(Player, r, -5f);
            Story.Look(Map, 0);
        }

        internal void Finish(bool won, string text) => End(won, text);
        internal void Warm(Realm r, float change) => Feel(Player, r, change);

        // ---------- Finding things ----------

        public Realm Of(MapNation n) => n != null && byNation.TryGetValue(n, out var r) ? r : null;
        private Realm ById(string id) => Realms.Find(r => r.Nation.Id == id);
        private static long Key(Realm a, Realm b)
        {
            long x = a.Index, y = b.Index;
            return x < y ? x << 20 | y : y << 20 | x;
        }

        public bool AreFriends(Realm a, Realm b) => a != b && friends.Contains(Key(a, b));
        public List<Realm> FriendsOf(Realm r) => Realms.FindAll(x => !x.Dead && AreFriends(x, r));
        public bool AreNeighbours(Realm a, Realm b) => neighbours.Contains(Key(a, b));
        public float Feeling(Realm a, Realm b) => feelings.TryGetValue(Key(a, b), out float f) ? f : 0f;
        private void Feel(Realm a, Realm b, float change) => feelings[Key(a, b)] = Mathf.Clamp(Feeling(a, b) + change, -100f, 100f);

        public LiveWar WarOf(Realm r) => Wars.Find(w => w.Find(r.Nation) is Fighter f && !f.Out);
        public bool AtWar(Realm r) => WarOf(r) != null;
        public bool AreEnemies(Realm a, Realm b)
        {
            var war = WarOf(a);
            var f = war?.Find(b.Nation);
            return f != null && !f.Out && f.Side != war.Find(a.Nation).Side;
        }

        public float ShareOfWorld(Realm r)
        {
            double all = 0;
            foreach (var x in Realms) all += x.Nation.AreaKm2;
            return (float)(r.Nation.AreaKm2 / Math.Max(1, all));
        }

        // ---------- Money ----------

        /// <summary>What the country makes in a year, in millions.</summary>
        public static double Economy(Realm r) => Math.Max(r.Nation.Id == FreeLand.NationId ? 0.01 : 20, r.Nation.GdpMillions);
        /// <summary>The army a country of this size has when nothing special happens.</summary>
        public static double Natural(Realm r)
        {
            double army = Math.Max(r.Nation.Id == FreeLand.NationId ? 1 : 400, (r.Nation.Population * 0.003 + r.Nation.GdpMillions * 0.4) * r.Martial);
            if (r.StartArmy <= 0) return army;
            if (r.IsLegend) return army > r.StartArmy ? r.StartArmy * Math.Pow(army / r.StartArmy, 0.33) : army;
            return Math.Max(army, r.StartArmy * 0.55);
        }
        public static double MostTroops(Realm r) => Math.Round(Natural(r) * (1.6 + 0.3 * r.Bases));

        public double Income(Realm r, Tax tax)
        {
            double part = tax == Tax.Low ? 0.011 : tax == Tax.Normal ? 0.016 : 0.023;
            double work = r.Mood < 25f ? 0.5 : r.Mood < 45f ? 0.85 : 1; // angry people stop working
            double level = !IsHuman(r) ? new[] { 0.85, 1, 1.25, 1.45 }[(int)Difficulty] : new[] { 1.2, 1, 0.9, 0.8 }[(int)Difficulty];
            return (Economy(r) * part + r.BankIncome) * work * level;
        }

        public double Costs(Realm r)
        {
            double soldiers = Economy(r) * 0.0095 * r.Troops / Natural(r) * (AgainstLegend(r) ? 1.35 : AtWar(r) ? 1.7 : 1);
            double buildings = Economy(r) * (0.0004 * r.Bases + 0.0005 * r.Hospitals);
            double debt = r.Money < 0 ? -r.Money * 0.02 : 0;
            return soldiers + buildings + debt;
        }

        // The player can't end this war, so the people give what they can and get tired more slowly.
        private bool AgainstLegend(Realm r) => r == Player && Foe != null && AreEnemies(r, Foe);

        /// <summary>The bank stops lending here, and the country is bankrupt.</summary>
        public double DebtLimit(Realm r) => -Economy(r) * 0.22;

        public double Price(Realm r, Build what)
        {
            double part = what == Build.Bank ? 0.085 * (1 + 0.28 * r.Banks) : what == Build.Base ? 0.07 * (1 + 0.2 * r.Bases) : 0.05 * (1 + 0.2 * r.Hospitals);
            return Math.Max(1, Math.Round(Economy(r) * part));
        }

        /// <summary>What a new bank earns in a month. The price goes up with every bank but this doesn't, so more and more banks are not always wise.</summary>
        public static double BankPays(Realm r) => Economy(r) * 0.0045;

        public double RecruitPrice(Realm r) => Math.Max(1, Math.Round(Economy(r) * 0.018));
        public double RecruitCount(Realm r) => Math.Round(Natural(r) * 0.15);
        public double TrainPrice(Realm r) => Math.Max(1, Math.Round(Economy(r) * 0.03 * (1 + r.Training * 0.12)));
        public double GiftPrice(Realm to, Realm from = null)
        {
            from ??= Player;
            return Home != null ? Math.Min(Economy(to) * 0.02, Math.Max(0.0003, Economy(from) * 0.05)) : Math.Max(1, Math.Round(Math.Min(Economy(to) * 0.02, from != null ? Economy(from) * 0.05 : 1e9)));
        }

        /// <summary>Puts up a building on the country's own land. False when it can't.</summary>
        public bool PutUp(Realm r, Build what, Vector2 at)
        {
            if (Mirror) { Send("build " + (int)what + " " + Num(at.x) + " " + Num(at.y)); return r.Money >= Price(r, what) && Map.NationAt(at) == r.Nation; }
            double price = Price(r, what);
            if (r.Money < price || Map.NationAt(at) != r.Nation) return false;
            r.Money -= price;
            Buildings.Add(new Building { Kind = what, At = at, Worth = BankPays(r) });
            CountBuildings();
            return true;
        }

        public bool Recruit(Realm r)
        {
            if (Mirror) { Send("recruit"); return true; }
            double price = RecruitPrice(r), more = Math.Min(RecruitCount(r), MostTroops(r) - r.Troops);
            if (r.Money < price || more < 1) return false;
            r.Money -= price;
            r.Troops += more;
            r.Mood -= 1.5f;
            var f = WarOf(r)?.Find(r.Nation);
            if (f != null) f.Reserve += more;
            return true;
        }

        public bool Train(Realm r)
        {
            if (Mirror) { Send("train"); return true; }
            double price = TrainPrice(r);
            if (r.Money < price || r.Strength >= 100 || r.Training >= 40) return false;
            r.Money -= price;
            r.Training += 2;
            return true;
        }

        /// <summary>Not in a war, except in Face the Legends, where the war has no end.</summary>
        public bool CanSendHome(Realm r) => r.Troops > 1000 && (!AtWar(r) || r == Player && Legend != null);

        /// <summary>Sends soldiers home: cheaper, and their families are happy.</summary>
        public void SendHome(Realm r)
        {
            if (Mirror) { Send("home"); return; }
            double fewer = Math.Min(r.Troops * 0.5, RecruitCount(r));
            if (!CanSendHome(r)) return;
            if (WarOf(r)?.Find(r.Nation) is Fighter f)
            {
                double waiting = Math.Min(f.Reserve, fewer);
                f.Reserve -= waiting;
                f.Active = Math.Max(1, f.Active - (fewer - waiting));
            }
            r.Troops -= fewer;
            r.Mood += 1.5f;
        }

        public bool Gift(Realm from, Realm to)
        {
            if (Mirror) { Send("gift " + to.Index); return from.Money >= GiftPrice(to, from); }
            double price = GiftPrice(to, from);
            if (from.Money < price) return false;
            from.Money -= price;
            to.Money += price;
            Feel(from, to, 18f);
            return true;
        }

        private void StartBuildings(Realm r)
        {
            int size = Economy(r) > 100000 ? 2 : Economy(r) > 8000 ? 1 : 0;
            for (int i = 0; i < size; i++)
                foreach (var what in new[] { Build.Bank, Build.Base })
                    if (RandomPlace(r) is Vector2 at) Buildings.Add(new Building { Kind = what, At = at, Worth = Economy(r) * 0.0025 });
        }

        private Vector2? RandomPlace(Realm r)
        {
            var big = new List<MapRegion>();
            foreach (var region in r.Nation.Regions)
                if (region.AreaKm2 > 300 && Map.NationAt(region.Center) == r.Nation) big.Add(region);
            if (big.Count == 0) return null;
            MapRegion best = null; // of a few tries, the one farthest from other buildings
            float far = -1f;
            for (int i = 0; i < 5; i++)
            {
                var region = big[random.Next(big.Count)];
                float near = 999f;
                foreach (var b in Buildings) near = Mathf.Min(near, (b.At - region.Center).sqrMagnitude);
                if (near <= far) continue;
                far = near;
                best = region;
            }
            return best.Center;
        }

        private void CountBuildings()
        {
            foreach (var r in Realms) { r.Banks = r.Bases = r.Hospitals = 0; r.BankIncome = 0; }
            foreach (var b in Buildings)
            {
                var r = Of(Map.NationAt(b.At));
                if (r == null) continue;
                if (b.Kind == Build.Bank) { r.Banks++; r.BankIncome += b.Worth; }
                else if (b.Kind == Build.Base) r.Bases++;
                else r.Hospitals++;
            }
        }

        /// <summary>Where the people's mood is heading, with the reasons.</summary>
        public float MoodGoal(Realm r, List<string> why = null)
        {
            float goal = 62f;
            void Add(float change, string reason)
            {
                goal += change;
                if (Mathf.Abs(change) >= 1f) why?.Add((change > 0 ? "+" : "") + Mathf.RoundToInt(change) + "  " + reason);
            }
            Add(r.Tax == Tax.Low ? 14f : r.Tax == Tax.High ? -22f : 0f, r.Tax == Tax.Low ? "low taxes" : "high taxes");
            Add(Mathf.Min(24f, 24f * r.Hospitals / (r.Hospitals + 2f)), "hospitals");
            float tired = !IsHuman(r) || Difficulty == Difficulty.Normal ? 1f : Difficulty == Difficulty.Easy ? 0.7f : Difficulty == Difficulty.Hard ? 1.2f : 1.4f;
            if (AgainstLegend(r)) tired = 0.55f;
            if (AtWar(r)) Add(-Mathf.Min(30f, 5f + r.WarMonths * 0.6f) * tired, "tired of war");
            if (r.Money < 0) Add(-16f, "the country is in debt");
            if (IsHuman(r) && r.Money > Economy(r) * 0.6) Add(-(float)Math.Min(28, (r.Money / Economy(r) - 0.6) * 12), "you keep too much money for yourself");
            double extra = r.Troops / Natural(r) - 1.3;
            if (extra > 0) Add(-(float)Math.Min(16, extra * 22), "too many soldiers");
            if (IsHuman(r) && Difficulty >= Difficulty.Hard) Add(Difficulty == Difficulty.Hard ? -5f : -10f, Difficulty == Difficulty.Hard ? "a hard life" : "a very hard life");
            if (IsHuman(r) && Difficulty == Difficulty.Easy) Add(6f, "an easy life");
            return Mathf.Clamp(goal, 0f, 100f);
        }

        // ---------- Time ----------

        /// <summary>Plays on by some seconds (already multiplied by the speed button).</summary>
        public void Play(float seconds)
        {
            if (Mirror) { Show(seconds); return; }
            if (Ending != null && !GoesOn || Player == null) return;
            foreach (var war in Wars.ToArray())
            {
                war.Season = Season;
                war.Play(Home != null ? seconds * 0.6f : seconds);
                CitiesTaken(war);
                News.AddRange(war.News);
                war.News.Clear();
                foreach (var f in war.Fighters)
                    if (f.Out && !Of(f.Nation).Dead) Fall(Of(f.Nation), f.LastEnemy?.Nation);
                if (war.Winner >= 0) EndWar(war);
                if (Ending != null && !GoesOn) return;
            }
            foreach (var h in Humans) OfferMercy(h);
            for (clock += seconds; clock >= MonthSeconds && (Ending == null || GoesOn); clock -= MonthSeconds) NextMonth();
        }

        // A lost city hurts: its people are sad, and the winner takes the gold in its banks.
        private void CitiesTaken(LiveWar war)
        {
            foreach (var (city, lost, won) in war.Taken)
            {
                Realm from = Of(lost.Nation), by = Of(won.Nation);
                if (city.Size == 3 || city.Size == 2 && (IsHuman(from) || IsHuman(by))) News.Add(by.Name + " took " + city.NameIn(YearNow) + ".");
                if (Legend != null || Home != null && (from == Player || by == Player)) continue; // there every battle is already hard enough
                double gold = Economy(from) * 0.006 * city.Size;
                from.Mood = Mathf.Max(0f, from.Mood - 1.5f * city.Size);
                from.Money -= gold * 0.5;
                by.Mood = Mathf.Min(100f, by.Mood + 1f * city.Size);
                by.Money += gold;
            }
            war.Taken.Clear();
        }

        private void NextMonth()
        {
            Month++;
            PassMonth();
            WriteStory();
        }

        // The movie shows what matters to the player: his wars and friends, and the legend's.
        private void WriteStory()
        {
            Story.Look(Map, Month);
            int lines = 0;
            for (; told < News.Count; told++)
            {
                string line = News[told];
                bool ours = line.Contains(Player.Name), his = Foe != null && line.Contains(Foe.Name);
                bool matters = line.Contains("declared war") || line.Contains("attacks!") || line.Contains("surrendered") || line.Contains("joined the war") || line.Contains("made peace") || (ours && line.Contains("are allies now")) || line.Contains(" took ");
                if (!matters || !(ours || his || line.StartsWith("You took")) || ++lines > 2) continue;
                Story.Tell(Month, line);
            }
        }

        private void PassMonth()
        {
            if (Legend != null && Month % 3 == 0 && Wars.Count > 0) SettleLand(); // this war never ends, so people and money move with the land on the way
            else CountBuildings();
            foreach (var r in Realms)
            {
                if (r.Dead || r == Player && Home != null) continue;
                var f = WarOf(r)?.Find(r.Nation);
                if (f != null)
                {
                    r.Troops = f.Active + f.Reserve;
                    f.Strength = r.Strength;
                    if (Legend == null && !IsHuman(r) && Chance(Difficulty == Difficulty.Easy ? 0.04f : Difficulty == Difficulty.Normal ? 0.15f : 0.4f)) r.Strategy = BestWay(r);
                    if (!CanUse(r, r.Strategy)) r.Strategy = WarStrategy.Balanced;
                    f.Strategy = r.Strategy;
                    f.NoShips = NoShipsYet(r);
                    r.WarMonths++;
                    if (AgainstLegend(r)) // volunteers come to save their country
                    {
                        double more = Math.Min(Natural(r) * 0.02, Natural(r) - r.Troops);
                        if (more > 0) { r.Troops += more; f.Reserve += more; }
                    }
                }
                else
                {
                    r.WarMonths = 0;
                    double normal = Natural(r);
                    if (r.Troops < normal) r.Troops = Math.Min(normal, r.Troops + normal * 0.02); // young people join the army
                }
                r.LastIncome = Income(r, r.Tax);
                r.LastCosts = Costs(r);
                r.Money += r.LastIncome - r.LastCosts;
                r.Mood = Mathf.Clamp(Mathf.MoveTowards(r.Mood, MoodGoal(r), 1f + Mathf.Abs(MoodGoal(r) - r.Mood) * 0.05f), 0f, 100f);
            }
            foreach (var h in Humans)
                foreach (var friend in FriendsOf(h))
                    if (!IsHuman(friend) && Feeling(friend, h) > 30f) Feel(friend, h, -0.35f); // friendship fades when nobody cares for it
            foreach (var r in Realms)
                if (!r.Dead && !r.Tiny && !IsHuman(r)) { if (r == Foe) Conquer(); else Think(r); }
            if (Home != null)
            {
                PlayerShare = ShareOfWorld(Player);
                if (Player.Dead) return;
                Home.Month();
                WorldFear();
            }
            else foreach (var h in Humans) { CheckPlayer(h); if (Over) return; }
            if (Ending != null && !GoesOn) return;
            if (Legend != null) TellStory();
            HistoryHappens();
            foreach (var war in Wars.ToArray()) ThinkAboutPeace(war);
        }

        /// <summary>What the land is like where this country fights now. In peace: what its own land is like.</summary>
        public float[] LandOf(Realm r)
        {
            var war = WarOf(r);
            var f = war?.Find(r.Nation);
            var land = f != null ? war.FrontLand(f) : null;
            if (land != null) return land;
            land = new float[Ways.Lands];
            var one = new float[Ways.Lands];
            double all = 0;
            foreach (var place in r.Nation.Regions)
            {
                Ways.At(place.Center, Season, one);
                double big = Math.Max(1, place.AreaKm2);
                for (int i = 0; i < land.Length; i++) land[i] = (float)((land[i] * all + one[i] * big) / (all + big));
                all += big;
            }
            return land;
        }

        /// <summary>Whether this country can fight this way now: the year must fit, and in From Zero the player must have invented it.</summary>
        public bool CanUse(Realm r, WarStrategy way)
        {
            if (Home == null || r != Player) return Ways.Allowed(way, YearNow);
            return way switch
            {
                WarStrategy.AirAttack => Home.Knows("Aircraft"),
                WarStrategy.Drones => Home.Knows("Drone"),
                WarStrategy.Trenches => Home.Knows("Guns"),
                WarStrategy.Cavalry => !Home.Knows("Tank"),
                _ => true,
            };
        }

        public WarStrategy BestWay(Realm r)
        {
            var f = WarOf(r)?.Find(r.Nation);
            return Ways.Best(LandOf(r), w => CanUse(r, w), f != null && f.Cells < f.StartCells * 0.85f);
        }

        private void CheckPlayer(Realm p)
        {
            if (p.Dead) return;
            if (Legend == null && p.WarMonths > 1 && WarOf(p)?.Find(p.Nation) is Fighter own && WarOf(p).FrontLand(own) is float[] land)
            {
                var best = BestWay(p);
                if (Ways.Fit(p.Strategy, land) < -0.15f && Ways.Fit(best, land) > 0.15f)
                    Advise(p, "land", "The land is against you", "\"" + Ways.Names[(int)p.Strategy] + "\" is weak on the land where you fight. \"" + Ways.Names[(int)best] + "\" is much better there. You can change it in the Army window.");
            }
            if (p.Money < DebtLimit(p)) { Bankrupt(p); if (p.Dead || Ending != null && !GoesOn) return; }
            else if (p.Money < 0 && p.LastIncome < p.LastCosts)
                Advise(p, "money", "You ran out of money!", "You are borrowing money now, and you lose more every month. If you owe too much, your country goes bankrupt. " + (AgainstLegend(p) ? "Raise taxes or send some soldiers home." : "Raise taxes, send soldiers home or make peace."));

            p.AngryMonths = p.Mood < 15f ? p.AngryMonths + 1 : 0;
            string calm = AgainstLegend(p) ? "Lower the taxes or build a hospital." : "Lower the taxes, build a hospital or make peace.";
            int patience = Difficulty == Difficulty.Easy ? 12 : Difficulty == Difficulty.Normal ? 8 : 5;
            if (p.AngryMonths > 0) Advise(p, "furious", "Your people are furious!", "Make them happier in the next " + Months(patience - p.AngryMonths + 1) + ", or they throw you out! " + calm);
            else if (p.Mood < 30f) Advise(p, "angry", "Your people are angry", "Angry people work less, so you earn less. " + calm);
            if (p.AngryMonths >= patience) { Lose(p, "The people were so angry that they threw you out."); return; }

            float share = ShareOfWorld(p);
            if (p == Player) PlayerShare = share;
            else Shares[p] = share;
            if (Legend != null) CheckLegend();
            else if (!wonBefore && share >= GoalOf(p))
            {
                wonBefore = true;
                if (Guests.Count == 0) End(true, "You hold " + Mathf.RoundToInt(share * 100f) + "% of the world's land. " + p.Name + " rules the world!");
                else Wins(p, "holds " + Mathf.RoundToInt(share * 100f) + "% of the world's land. " + p.Name + " rules the world!");
            }
        }

        public static string Months(int count) => count + (count == 1 ? " month" : " months");
        private static string Count(double people) => people.ToString("N0", CultureInfo.InvariantCulture);

        // Tells the player what is going wrong and what to do, but not again and again.
        private void Advise(Realm p, string what, string title, string text)
        {
            what += p.Index;
            if (advised.TryGetValue(what, out int last) && Month - last < 30) return;
            advised[what] = Month;
            AskTo(p, new Question { Title = title, Text = text, Flag = p.Nation, Yes = "OK" });
        }

        private void Bankrupt(Realm r)
        {
            if (IsHuman(r) && r.Rescues <= 0) { Lose(r, r.Name + " went bankrupt. There is no money left to run the country."); return; }
            r.Rescues--;
            r.Money = Math.Round(Economy(r) * 0.03);
            r.Troops = Math.Round(r.Troops * 0.5);
            var f = WarOf(r)?.Find(r.Nation);
            if (f != null) { f.Active *= 0.5; f.Reserve *= 0.5; }
            r.Mood -= 20f;
            for (int i = Buildings.Count - 1; i >= 0; i--)
                if (Buildings[i].Kind == Build.Bank && Map.NationAt(Buildings[i].At) == r.Nation) { Buildings.RemoveAt(i); BuildingsGone++; }
            CountBuildings();
            if (IsHuman(r))
                AskTo(r, new Question { Title = "You went bankrupt!", Flag = r.Nation, Yes = "I'll be careful", Text = "All your banks closed and half of your soldiers went home. " + (r.Rescues > 0 ? "You can be saved " + r.Rescues + " more time." : "Next time the game is over.") });
            else News.Add(r.Name + " went bankrupt.");
        }

        private void End(bool won, string text)
        {
            Won = won;
            Ending = text;
            Story.Look(Map, Month); // the last picture of the movie
        }

        /// <summary>After winning, the player can play on.</summary>
        public void PlayOn() => Ending = null;

        // ---------- War ----------

        /// <summary>Why this war can't start, or null when it can.</summary>
        public string WhyNoWar(Realm from, Realm on)
        {
            if (from == on || from.Dead || on.Dead) return "That can't be.";
            if (AreEnemies(from, on)) return "You are already at war with " + on.Name + ".";
            LiveWar a = WarOf(from), b = WarOf(on);
            if (a != null && a == b) return on.Name + " fights on your side in this war.";
            if (a != null && b != null) return on.Name + " is busy in another war. Finish yours first.";
            if (a == null && b == null && Wars.Count >= MostWars + (IsHuman(from) || from == Foe ? 2 : 0)) return "There are too many wars in the world right now.";
            return null;
        }

        /// <summary>Starts a war, or joins the war the other country is already in. Friends may join in.</summary>
        public bool DeclareWar(Realm from, Realm on, bool betrayal = false, bool history = false)
        {
            if (Mirror) { Send("war " + on.Index); return true; }
            if (WhyNoWar(from, on) != null) return false;
            if (AreFriends(from, on)) betrayal = true;
            friends.Remove(Key(from, on));
            Feel(from, on, -90f);
            LiveWar mine = WarOf(from), theirs = WarOf(on), war;
            if (theirs != null) { war = theirs; Enter(war, from, 1 - war.Find(on.Nation).Side); }
            else if (mine != null) { war = mine; Enter(war, on, 1 - war.Find(from.Nation).Side); }
            else
            {
                war = new LiveWar(Map.Grid, random.Next(1, int.MaxValue)) { SurrenderAt = 0.2f, Range = Era.Range, Old = Era.Old, Even = Legend != null, Terrain = Legend == null };
                war.Fighters.Add(FighterFor(from, 0));
                war.Fighters.Add(FighterFor(on, 1));
                war.Season = Season;
                war.Start(Map);
                war.WithCities(YearNow);
                Wars.Add(war);
            }
            News.Add(betrayal ? from.Name + " betrayed " + on.Name + " and attacks!" : from.Name + " declared war on " + on.Name + "!");
            if (IsHuman(from)) { from.Mood -= betrayal ? 12f : 5f; if (betrayal) foreach (var r in Realms) Feel(from, r, -12f); }
            if (IsHuman(on) && on != Player && IsHuman(from)) AskTo(on, new Question { Title = "War!", Flag = from.Nation, Yes = "Defend the country", Text = from.Name + " declared war on you." });
            CallFriends(war, on, from, history ? 0.97f : 0.8f, history);
            if (!betrayal) CallFriends(war, from, on, history ? 0.97f : 0.55f, history);
            return true;
        }

        private Fighter FighterFor(Realm r, int side) => new Fighter
        {
            Nation = r.Nation, Side = side, Strength = r.Strength, Strategy = r.Strategy,
            Active = Math.Round(r.Troops * 0.7), Reserve = Math.Round(r.Troops * 0.3),
            Stand = r.Courage, Core = r == Player && Legend != null ? Legend.HomeOf(r.Nation.Id) : default,
            Riders = Home != null && r == Player ? (Home.Knows("Guns") ? 0.8f : 1.45f) : -1f,
            Lead = r.Lead, Heart = r.IsLegend ? LandGrid.CellAt(Legend.Capital) : -1, Reach = r.IsLegend ? Legend.Reach : 999f, Follows = Foe != null && AreFriends(r, Foe), NoShips = NoShipsYet(r),
        };

        // When the player lives on an island, the legend must build a fleet first. In the other games it never gets one, like in real history.
        private bool NoShipsYet(Realm r) => Foe != null && Player != null && Legend.BySea != null && (Month < Legend.FleetAfter || Legend.BySea != Player.Nation.Id) && (r == Foe || AreFriends(r, Foe));

        private void Enter(LiveWar war, Realm r, int side) => war.Join(Map, FighterFor(r, side));

        private void CallFriends(LiveWar war, Realm who, Realm against, float chance, bool andTheirs = false, Realm first = null)
        {
            int side = war.Find(who.Nation).Side;
            first ??= who; // friends of friends come for the one who asked first
            foreach (var friend in FriendsOf(who))
            {
                if (friend.Tiny || AtWar(friend) || war.Find(friend.Nation) != null) continue;
                if (AreFriends(friend, against)) continue; // stays out of a fight between two friends
                if (IsHuman(friend))
                {
                    var asks = who;
                    var f = friend;
                    AskTo(f, new Question
                    {
                        Kind = Ask.Help, Title = asks.Name + " asks for help", Flag = asks.Nation, Yes = "Join the war", No = "Stay out",
                        Fresh = () => WhoFights(war, asks, side) + " You have " + Count(f.Troops) + ". If you stay out, your alliance ends.",
                        StillTrue = () => Wars.Contains(war) && !AtWar(f) && war.Find(asks.Nation) is Fighter now && !now.Out,
                        OnYes = () => { if (Wars.Contains(war) && !AtWar(f) && war.Find(asks.Nation) != null) { Enter(war, f, side); Feel(f, asks, 25f); News.Add(f.Name + " joined the war."); } },
                        OnNo = () => { friends.Remove(Key(f, asks)); Feel(f, asks, -35f); },
                    });
                    continue;
                }
                if (Chance(chance))
                {
                    Enter(war, friend, side);
                    News.Add(friend.Name + " joined the war on the side of " + first.Name + ".");
                    if (andTheirs) CallFriends(war, friend, against, chance * 0.9f, false, first);
                }
                else if (IsHuman(who))
                {
                    friends.Remove(Key(friend, who));
                    Feel(friend, who, -20f);
                    News.Add(friend.Name + " broke its promise and does not help you!");
                }
            }
        }

        // "Your ally X is at war with A, B, C and 2 more. The enemies have 5,000,000 soldiers, and your ally's side has 3,000,000."
        private static string WhoFights(LiveWar war, Realm ally, int side)
        {
            double theirs = 0, ours = 0;
            var enemies = new List<Fighter>();
            foreach (var f in war.Fighters)
            {
                if (f.Out) continue;
                if (f.Side == side) { ours += f.Active + f.Reserve; continue; }
                theirs += f.Active + f.Reserve;
                enemies.Add(f);
            }
            enemies.Sort((a, b) => (b.Active + b.Reserve).CompareTo(a.Active + a.Reserve));
            string names = string.Join(", ", enemies.GetRange(0, Math.Min(3, enemies.Count)).ConvertAll(f => f.Nation.Name));
            if (enemies.Count > 3) names += " and " + (enemies.Count - 3) + " more";
            return "Your ally " + ally.Name + " is at war with " + names + ". " + (enemies.Count == 1 ? "The enemy has " : "The enemies have ") + Count(theirs)
                   + " soldiers, and your ally's side has " + Count(ours) + ".";
        }

        /// <summary>Takes away questions that make no sense any more, like peace with a country you don't fight now.</summary>
        public void DropOldQuestions() => Questions.RemoveAll(q => q.StillTrue != null && !q.StillTrue());

        // Writes the land that was taken into the map, so people, money and provinces go with it.
        private void SettleLand()
        {
            var heirs = new Dictionary<MapNation, MapNation>();
            foreach (var war in Wars)
            {
                foreach (var f in war.Fighters) Moved.Add(f.Nation);
                foreach (var pair in war.Heirs()) heirs[pair.Key] = pair.Value;
            }
            Settled?.Invoke(heirs); // the other players settle the same land, in the same moment
            Map.KeepBorders(heirs, true);
            LandVersion++;
            CountLand();
            CountBuildings();
        }

        private void EndWar(LiveWar war, bool settled = false)
        {
            if (!settled) SettleLand();
            Wars.Remove(war);
            war.Close();
            foreach (var f in war.Fighters)
            {
                var r = Of(f.Nation);
                if (f.Out) { if (!r.Dead) Fall(r, f.LastEnemy?.Nation); continue; }
                BackHome(r, f);
                if (war.Winner >= 0) r.Mood = Mathf.Min(100f, r.Mood + 14f);
            }
            if (war.Winner >= 0)
            {
                var winners = war.Fighters.FindAll(f => f.Side == war.Winner && !f.Out);
                if (winners.Count > 0) News.Add("The war is over. " + winners[0].Nation.Name + (winners.Count > 1 ? " and its allies" : "") + " won!");
            }
        }

        private void BackHome(Realm r, Fighter f)
        {
            r.Troops = Math.Max(0, f.Active + f.Reserve);
            r.WarMonths = 0;
            r.PeaceSince = Month;
        }

        private void Fall(Realm r, MapNation to)
        {
            r.Dead = true;
            r.Troops = 0;
            if (IsHuman(r)) Lose(r, r.Name + " lost the war" + (to != null ? " against " + to.Name : "") + ". Your country is gone.");
        }

        /// <summary>A country makes peace with everyone it fights. Everybody keeps the land they hold.</summary>
        public void MakePeace(Realm r)
        {
            var war = WarOf(r);
            if (war == null) return;
            SettleLand();
            var f = war.Find(r.Nation);
            war.Leave(f);
            BackHome(r, f);
            News.Add(r.Name + " made peace.");
            if (IsHuman(r))
                foreach (var other in war.Fighters)
                    if (other.Side == f.Side && !other.Out) Feel(r, Of(other.Nation), -20f); // left alone in the war
            if (!war.Fighters.Exists(x => x.Side == 0 && !x.Out) || !war.Fighters.Exists(x => x.Side == 1 && !x.Out)) EndWar(war, true);
        }

        /// <summary>From 0 (no chance) to 1 (they want it too): would the other side let this country leave the war?</summary>
        public float PeaceChance(Realm r)
        {
            var war = WarOf(r);
            if (war == null) return 0f;
            if (Foe != null && AreEnemies(r, Foe)) return 0f; // the legend never stops
            var me = war.Find(r.Nation);
            double ours = 0, theirs = 0, land = 0;
            int count = 0;
            foreach (var f in war.Fighters)
            {
                if (f.Out) continue;
                double power = (f.Active + f.Reserve) * (0.5 + f.Strength / 100.0);
                if (f.Side == me.Side) ours += power;
                else { theirs += power; land += f.Cells / (double)Math.Max(1, f.StartCells); count++; }
            }
            double chance = 0.25 + 0.5 * (ours / Math.Max(1, theirs) - 0.8) + 0.8 * (1 - land / Math.Max(1, count)) + war.Clock / MonthSeconds * 0.012;
            return Mathf.Clamp01((float)chance - (Difficulty >= Difficulty.Hard && IsHuman(r) ? (Difficulty == Difficulty.Hard ? 0.15f : 0.25f) : 0f));
        }

        /// <summary>After a "no" the player must wait a few months before asking again. For peace, ask with the player's own country.</summary>
        public bool CanAsk(Realm r) => Month >= r.AskAgain;

        /// <summary>The player asks for peace. False when the enemy says no.</summary>
        public bool AskForPeace(Realm who = null)
        {
            who ??= Player;
            if (Mirror) { Send("peace"); return false; }
            if (!CanAsk(who)) return false;
            who.AskAgain = Month + 3;
            if (!Chance(PeaceChance(who)))
            {
                News.Add(who == Player || !IsHuman(who) ? "The enemy said no to peace. Try again later." : "The enemies of " + who.Name + " said no to peace.");
                return false;
            }
            MakePeace(who);
            return true;
        }

        // A player who is losing badly can give up the land that is lost instead of the whole country: often on easy, sometimes on normal, never on hard.
        private void OfferMercy(Realm p)
        {
            if (Difficulty >= Difficulty.Hard || Legend != null || p.Dead || Month < (p == Player ? nextMercy : p.NextMercy)) return;
            var me = WarOf(p)?.Find(p.Nation);
            if (me == null || me.Cells > me.StartCells * 0.45 && me.Active + me.Reserve > me.StartTroops * 0.12) return;
            if (p == Player) nextMercy = Month + (Difficulty == Difficulty.Easy ? 6 : 60);
            else p.NextMercy = Month + (Difficulty == Difficulty.Easy ? 6 : 60);
            AskTo(p, new Question
            {
                Title = "You are losing the war!", Flag = p.Nation, Yes = "Make peace", No = "Fight on",
                Text = "Your enemies offer you peace. They keep the land they took, and you keep the rest of your country. If you fight on, you can lose everything.",
                StillTrue = () => AtWar(p),
                OnYes = () => MakePeace(p),
            });
        }

        // Nobody makes a separate peace with the legend, and his allies only stop when he does.
        private bool InLegendWar(Realm r) => Foe != null && (AreEnemies(r, Foe) || AreFriends(r, Foe) && AtWar(r) && WarOf(r) == WarOf(Foe));

        private void ThinkAboutPeace(LiveWar war)
        {
            if (!Wars.Contains(war) || war.Clock < MonthSeconds * 10) return;
            foreach (var f in war.Fighters.ToArray())
            {
                var r = Of(f.Nation);
                if (f.Out || IsHuman(r) || r == Foe || r.Dead || !Wars.Contains(war) || InLegendWar(r)) continue;
                double left = f.Cells / (double)Math.Max(1, f.StartCells);
                double army = (f.Active + f.Reserve) / f.StartTroops;
                float wants = (left < 0.7 ? 0.06f : 0f) + (army < 0.3 ? 0.08f : 0f) + (r.Mood < 25f ? 0.06f : 0f) + (r.WarMonths > 48 ? 0.04f : 0f);
                if (!Chance(wants)) continue;
                var human = Humans.Find(h => !h.Dead && AreEnemies(h, r));
                if (human == null) { if (Chance(PeaceChance(r) + 0.3f)) MakePeace(r); continue; }
                if (Asked(human, f.Nation) || Month < r.AskAgain) continue;
                r.AskAgain = Month + 8;
                AskTo(human, new Question
                {
                    Kind = Ask.Peace, Title = r.Name + " wants peace", Flag = f.Nation, Yes = "Make peace", No = "Fight on",
                    Text = "They stop fighting, and everybody keeps the land they hold now.",
                    StillTrue = () => AreEnemies(human, r),
                    OnYes = () => MakePeace(r),
                });
                return;
            }
        }

        // ---------- Friends ----------

        public float FriendChance(Realm a, Realm b)
        {
            if (AreFriends(a, b) || AreEnemies(a, b) || a.Tiny || b.Tiny || a == Foe || b == Foe || (a == Player || b == Player) && (FollowsLegend(a) || FollowsLegend(b))) return 0f;
            float chance = 0.3f + Feeling(a, b) / 90f;
            foreach (var x in Realms)
                if (!x.Dead && x != a && x != b && Feeling(a, x) < -40f && Feeling(b, x) < -40f) { chance += 0.25f; break; } // the same enemy
            chance -= 0.08f * Mathf.Max(0, FriendsOf(a).Count - 2);
            if (Difficulty == Difficulty.Easy) chance += 0.15f;
            if (Difficulty >= Difficulty.Hard) chance -= Difficulty == Difficulty.Hard ? 0.15f : 0.25f;
            if (Home != null && (a == Player || b == Player)) // nobody makes an alliance with a village
                chance = Home.Knows(a == Player ? b : a) ? chance * Mathf.Clamp01(Mathf.Log10((float)Math.Max(1, Home.S.People)) / 5f) : 0f;
            return Mathf.Clamp01(chance);
        }

        /// <summary>An ally of the legend marches when he calls, and never helps the player.</summary>
        public bool FollowsLegend(Realm r) => Foe != null && AreFriends(r, Foe);

        /// <summary>The player asks for friendship. False when they say no.</summary>
        public bool AskToBeFriends(Realm r, Realm from = null)
        {
            from ??= Player;
            if (Mirror) { Send("friends " + r.Index); return false; }
            if (IsHuman(r)) { AskHumanFriend(from, r); return false; }
            if (!CanAsk(r)) return false;
            if (!Chance(FriendChance(from, r)))
            {
                r.AskAgain = Month + 3;
                Feel(from, r, -4f);
                News.Add(r.Name + " does not want to be " + (from == Player ? "your" : from.Name + "'s") + " ally now. A gift may help.");
                return false;
            }
            MakeFriends(from, r);
            return true;
        }

        private void MakeFriends(Realm a, Realm b)
        {
            friends.Add(Key(a, b));
            Feel(a, b, 25f);
            News.Add(a.Name + " and " + b.Name + " are allies now.");
        }

        public void EndFriendship(Realm a, Realm b)
        {
            if (Mirror) { Send("unfriend " + b.Index); return; }
            friends.Remove(Key(a, b));
            Feel(a, b, -30f);
            News.Add(a.Name + " and " + b.Name + " are not allies any more.");
        }

        // ---------- What bots do ----------

        private bool Chance(float part) => random.NextDouble() < part;

        private static double Might(Realm r) => r.Troops * (0.5 + r.Strength / 100.0) * r.Lead;

        private void Think(Realm r)
        {
            if (r.Money < DebtLimit(r)) { Bankrupt(r); return; }
            bool war = AtWar(r);
            double gain = Income(r, Tax.Normal) - Costs(r);
            r.Tax = r.Mood < 35f ? Tax.Low : (r.Money < 0 || (war && gain < 0)) && r.Mood > 45f ? Tax.High : Tax.Normal;
            if (r.Mood < 8f && war && r.WarMonths > 12 && !InLegendWar(r) && Chance(0.15f)) { MakePeace(r); r.Mood = 35f; return; }
            if (!war && r.Money < 0) SendHome(r);

            if (r.Money > Economy(r) * 0.05)
            {
                if (war && Chance(0.5f)) Recruit(r);
                else if (Chance(0.12f))
                {
                    var what = r.Mood < 45f && r.Hospitals < 4 ? Build.Hospital : r.Banks <= r.Bases && r.Banks < 5 ? Build.Bank : r.Bases < 4 ? Build.Base : Build.Bank;
                    if (r.Money > Price(r, what) && r.Banks + r.Bases + r.Hospitals < 10 && RandomPlace(r) is Vector2 at) PutUp(r, what, at);
                }
                else if (Chance(0.06f)) Train(r);
            }
            if (war) return;

            float eager = new[] { 0.4f, 1f, 1.9f, 2.6f }[(int)Difficulty];
            if (Legend != null) eager *= 0.5f; // the story is about the legend
            if (Chance(0.02f)) LookForFriend(r);
            if (Legend == null && Humans.Exists(h => AreFriends(r, h) && MayBetray(r, eager, h))) return;
            if (r.Mood < 40f || r.Money < 0 || Month - r.PeaceSince < 24 || Month < 8 || Wars.Count >= MostWars) return;
            if (Chance(0.006f * eager)) LookForWar(r, eager);
        }

        // After a war the player has some quiet time to build the country up again.
        private bool PlayerRests => Rests(Player);
        private bool Rests(Realm h) => Month - h.PeaceSince < (Difficulty == Difficulty.Easy ? 30 : Difficulty == Difficulty.Normal ? 15 : 5);

        // A friend turns on the player when it feels little for them and they look weak.
        private bool MayBetray(Realm r, float eager, Realm h)
        {
            if (Home != null && (Home.S.People < 5000 || Home.S.BaseUntil > Month || !AreNeighbours(r, h))) return false;
            if (Month < 12 || Rests(h) || !AreNeighbours(r, h) && !Chance(0.3f)) return false;
            float chance = 0.005f * eager;
            float feeling = Feeling(r, h);
            chance *= feeling > 85f ? 0.15f : feeling > 50f ? 0.7f : 1.8f;
            if (Might(r) > Might(h)) chance *= 1.8f;
            if (AtWar(h)) chance *= 1.5f;
            if (!Chance(chance)) return false;
            if (!DeclareWar(r, h, true)) return false;
            AskTo(h, new Question { Title = "Betrayed!", Flag = r.Nation, Yes = "They will be sorry", Text = r.Name + " was your ally, but now its army attacks you." });
            return true;
        }

        private void LookForFriend(Realm r)
        {
            if (FriendsOf(r).Count >= 3 || FollowsLegend(r)) return;
            bool Strong(Realm h) => Might(r) > Might(h) * 0.5 && (Home == null || Home.S.People >= 1000 && Home.Knows(r)); // far away countries only ask a player when both are strong
            bool Room(Realm h) => (Home == null || Home.S.People >= 1000 && Home.Knows(r)) && Month >= (h == Player ? nextOffer : h.NextOffer) && FriendsOf(h).Count < 5;
            var near = Realms.FindAll(x => !x.Dead && !x.Tiny && x != r && !AreFriends(x, r) && !FollowsLegend(x) && Feeling(x, r) > -20f
                                           && (!IsHuman(x) || Room(x)) && (AreNeighbours(x, r) || IsHuman(x) && Strong(x) && Chance(0.2f)));
            if (near.Count == 0) return;
            var other = near[random.Next(near.Count)];
            if (!IsHuman(other))
            {
                if (Chance(FriendChance(r, other))) MakeFriends(r, other);
                return;
            }
            if (Asked(other, r.Nation)) return;
            if (other == Player) nextOffer = Month + 9; else other.NextOffer = Month + 9;
            AskTo(other, new Question
            {
                Kind = Ask.Friends, Title = r.Name + " wants to be your ally", Flag = r.Nation, Yes = "Make an alliance", No = "No, thank you",
                Text = "Allies help each other in a war. But be careful: an ally can betray you.",
                StillTrue = () => !r.Dead && !AreEnemies(r, other) && !AreFriends(r, other),
                OnYes = () => { if (!r.Dead && !AreEnemies(r, other)) MakeFriends(r, other); },
                OnNo = () => Feel(r, other, -8f),
            });
        }

        private void LookForWar(Realm r, float eager)
        {
            Realm best = null;
            double bestScore = 1.25; // only attacks someone clearly weaker
            foreach (var x in Realms)
            {
                if (x.Dead || x.Tiny || x == r || x == Foe || Legend != null && x == Player || AreFriends(x, r) || !AreNeighbours(x, r) || AtWar(x)) continue;
                if (x == Player && Home != null && (Home.S.BaseUntil > Month || Home.S.People < 20000 || Feeling(r, Player) > -15f)) continue; // too small to matter
                if (IsHuman(x) && (Rests(x) || Month < (Difficulty == Difficulty.Easy ? 48 : Difficulty == Difficulty.Normal ? 18 : 8))) continue;
                double help = 0;
                foreach (var f in FriendsOf(x)) help += Might(f) * 0.4;
                double score = Might(r) / Math.Max(1, Might(x) + help) * (1 - Feeling(x, r) / 150.0) * (0.7 + random.NextDouble() * 0.6);
                if (IsHuman(x)) score *= (0.75 + 0.25 * eager) * (Home == null ? 1 : 1 - 0.08 * Mathf.Min(8, Home.S.Levels[(int)Place.MissileBase]));
                score = Math.Min(score, 3 + random.NextDouble());
                if (score <= bestScore) continue;
                bestScore = score;
                best = x;
            }
            if (best == null) return;
            DeclareWar(r, best);
            if (IsHuman(best)) AskTo(best, new Question { Title = "War!", Flag = r.Nation, Yes = "Defend the country", Text = r.Name + " declared war on you." });
        }

        // ---------- From Zero ----------

        // Nobody likes a new country that takes land from the others: the more it has, the more enemies it finds.
        private void WorldFear()
        {
            if (PlayerShare < 0.008f || !Chance(0.012f + PlayerShare * 0.5f)) return;
            foreach (var r in Realms)
                if (r != Player && !r.Dead && !AreFriends(r, Player)) Feel(r, Player, -3f);
            if (AtWar(Player) || PlayerRests) return;
            Realm strongest = null;
            foreach (var x in Realms)
                if (!x.Dead && !x.Tiny && x != Player && !AtWar(x) && Feeling(x, Player) < -25f && Might(x) < Might(Player) * 3 && (strongest == null || Might(x) > Might(strongest))) strongest = x;
            if (strongest == null || !DeclareWar(strongest, Player)) return;
            Questions.Add(new Question { Title = "War!", Flag = strongest.Nation, Yes = "Defend the country", Text = strongest.Name + " says that your country takes too much land. It declared war on you." });
        }

        // ---------- The legend ----------

        /// <summary>The part of the homeland that the player still holds in the war with the legend, or 1. The game is lost at 0.2.</summary>
        public float HomeLeft => WarOf(Player)?.Find(Player.Nation) is Fighter f ? Mathf.Clamp01(f.Left) : 1f;

        /// <summary>How many months the player must still survive.</summary>
        public int MonthsLeft => Legend != null ? Mathf.Max(0, Legend.Last - Month) : 0;

        /// <summary>"With Napoleon in command, they fight as if they were 3 times as many. "</summary>
        public string LeadText => Foe.Lead < 1.15f ? "" : "With " + Legend.Name + " in command, they fight as if they were " + Foe.Lead.ToString("0.#", CultureInfo.InvariantCulture) + " times as many. ";

        // What the legend does in a month: the army grows, and there is always a next land to take.
        private void Conquer()
        {
            var r = Foe;
            r.Mood = 80f;
            r.Money = Math.Max(r.Money, Economy(r) * 0.3);
            MoreSoldiers(Natural(r) * (r.Troops < Natural(r) ? 0.05 : 0.02));
            var f = WarOf(r)?.Find(r.Nation);
            bool war = f != null;
            bool bySea = Legend.BySea == Player.Nation.Id && AreEnemies(r, Player); // an island can only be reached by ships
            r.Strategy = war && f.Cells < f.StartCells * 0.85f ? WarStrategy.StrongDefence : bySea ? WarStrategy.NavalAttack : WarStrategy.FastAttack;
            if (Month >= Legend.ComesAfter[Legend.RivalNumber(Player.Nation.Id)] && !Player.Dead && !AreEnemies(r, Player)) { LegendAttacks(Player, false); return; }
            if (!war && Month - r.PeaceSince < 2) return;
            int enemies = war ? Realms.FindAll(x => !x.Dead && AreEnemies(x, r)).Count : 0;
            if (war && (enemies >= 3 || !Chance(0.05f))) return; // another front
            // The strongest neighbour that it can surely beat, or else the weakest.
            Realm best = null, weakest = null;
            double most = 0, least = double.MaxValue;
            foreach (var x in Realms)
            {
                if (x.Dead || x.Tiny || x == r || x == Player || AreFriends(x, r) || !AreNeighbours(x, r) || AreEnemies(x, r) || AtWar(x) && war || !InReach(x)) continue;
                double might = Might(x);
                foreach (var friend in FriendsOf(x)) if (friend != Player) might += Might(friend) * 0.5;
                if (might < least) { least = might; weakest = x; }
                if (might > most && might * 1.8 < Might(r)) { most = might; best = x; }
            }
            if (best == null && !war) best = weakest;
            if (best != null) LegendAttacks(best, false);
        }

        private bool InReach(Realm r)
        {
            foreach (var region in r.Nation.Regions)
                if ((region.Center - Legend.Capital).magnitude < Legend.Reach * 0.8f) return true;
            return false;
        }

        private void MoreSoldiers(double more)
        {
            var f = WarOf(Foe)?.Find(Foe.Nation);
            double room = MostTroops(Foe) - (f != null ? f.Active + f.Reserve : Foe.Troops);
            more = Math.Min(more, Math.Max(0, room)); // less than nothing: the army gets smaller
            if (f != null)
            {
                if (more < 0) f.Active = Math.Max(1, f.Active + more); else f.Reserve += more;
            }
            Foe.Troops = Math.Max(1, Foe.Troops + more);
        }

        private void LegendAttacks(Realm on, bool history)
        {
            if (AtWar(Foe) && AtWar(on)) // both are busy in different wars: the legend leaves its own
            {
                if (on != Player) return;
                MakePeace(Foe);
            }
            if (!DeclareWar(Foe, on, false, history) || on != Player) return;
            if (Legend.BySea == Player.Nation.Id && Month < Legend.FleetAfter)
            {
                Questions.Add(new Question
                {
                    Title = Legend.Name + " wants your island!", Flag = Foe.Nation, Yes = "Defend the island",
                    Text = Legend.Name + " has " + Count(Foe.Troops) + " soldiers, but no fleet to bring them to you. He is building one, and it will be ready in " + Months(Legend.FleetAfter - Month) + ". Use this time well! You have " + Count(Player.Troops) + " soldiers. There will be no peace.",
                });
                return;
            }
            Questions.Add(new Question
            {
                Title = Legend.Name + " is coming!", Flag = Foe.Nation, Yes = "Defend the country",
                Text = "The army of " + Legend.The(Foe.Name) + " marches against you: " + Count(Foe.Troops) + " soldiers, strength " + Foe.Strength + ". " + LeadText + "You have " + Count(Player.Troops) + " soldiers. There will be no peace.",
            });
        }

        private void TellStory()
        {
            if (Foe.Dead) return;
            if (Legend.BySea == Player.Nation.Id && Month == Legend.FleetAfter)
                Questions.Add(new Question
                {
                    Title = "The fleet is ready!", Flag = Foe.Nation, Yes = "To the coast!",
                    Text = "In real history, " + Legend.Name + " never crossed the sea to attack your island. This time a new fleet is ready, and it sails for your coast! " + LeadText,
                });
            foreach (var s in Legend.Story)
            {
                if (s.month != Month) continue;
                if (Array.Find(Legend.Leaves, x => x.month == Month).nation is string id && !ChangeSides(ById(id))) continue;
                MoreSoldiers(Natural(Foe) * s.army);
                Questions.Add(new Question { Title = s.title, Text = s.text, Flag = Foe.Nation, Yes = "OK" });
                Story.Tell(Month, s.title.Contains(" ") ? s.title : Legend.Name + ": " + s.title, true); // a name alone says little in the movie
            }
        }

        // An ally of the legend leaves him and joins his enemies. False when that can't happen any more.
        private bool ChangeSides(Realm r)
        {
            if (r == null || r.Dead || !AreFriends(r, Foe)) return false;
            if (AtWar(r)) MakePeace(r);
            foreach (var friend in FriendsOf(Foe)) friends.Remove(Key(r, friend));
            return DeclareWar(r, Foe, true, true);
        }

        private void CheckLegend()
        {
            if (wonBefore) return;
            bool mine = HoldsCapital();
            capitalMonths = mine ? capitalMonths + 1 : 0;
            if (mine && capitalMonths == 1) News.Add("You took " + Legend.CapitalName + "! Hold it for " + HoldCapital + " months to win.");
            if (Foe.Dead) Win(Foe.Name + " is gone. You did what nobody in history could do: you beat " + Legend.Name + "!");
            else if (capitalMonths >= HoldCapital) Win("You hold " + Legend.CapitalName + ", the heart of the enemy's land. You beat " + Legend.Name + "!");
            else if (Month >= Legend.Last) Win(Legend.EndText);
        }

        // The player needs most of the land around it: one ship full of soldiers is not enough.
        public float CapitalShare { get; private set; } // of the land around the legend's capital
        public int CapitalMonthsLeft => capitalMonths > 0 ? Math.Max(1, HoldCapital - capitalMonths) : 0;

        private bool HoldsCapital()
        {
            const int around = 22; // about 2 degrees
            int middle = LandGrid.CellAt(Legend.Capital), me = Realms.IndexOf(Player) + 1, mine = 0, land = 0;
            for (int y = -around; y <= around; y += 2)
                for (int x = -around; x <= around; x += 2)
                {
                    int owner = x * x + y * y <= around * around ? Map.Grid.Owner[LandGrid.Step(middle, x, y)] : 0;
                    if (owner == 0) continue;
                    land++;
                    if (owner == me) mine++;
                }
            CapitalShare = land > 0 ? (float)mine / land : 0f;
            return Map.Grid.Owner[middle] == me && mine > land * 0.7f;
        }

        private void Win(string text)
        {
            wonBefore = true;
            End(true, text);
        }

        // Wars that really happened start on time, unless the player leads that country.
        private void HistoryHappens()
        {
            foreach (var w in Era.Wars)
            {
                if (w.month != Month) continue;
                Realm from = ById(w.from), on = ById(w.to);
                if (from == null || on == null || from.Dead || on.Dead || AreEnemies(from, on)) continue;
                if (from == Foe && from != null) { LegendAttacks(on, true); continue; }
                if (IsHuman(from) && Month > 0)
                {
                    AskTo(from, new Question
                    {
                        Kind = Ask.War, Title = "A big decision", Flag = on.Nation, Yes = "Declare war", No = "Keep the peace",
                        Text = "In the real " + Era.YearText((Era.Month - 1 + Month) / 12) + ", " + from.Name + " went to war with " + on.Name + ". What do you do?",
                        StillTrue = () => !from.Dead && !on.Dead && !AreEnemies(from, on),
                        OnYes = () => DeclareWar(from, on),
                    });
                    continue;
                }
                if (!IsHuman(from) && Month > 0 && AreFriends(from, on)) continue;
                bool started = DeclareWar(from, on, false, true);
                if (started && IsHuman(on)) AskTo(on, new Question { Title = "War!", Flag = from.Nation, Yes = "Defend the country", Text = from.Name + " declared war on you." });
            }
        }

        // ---------- Land ----------

        private HashSet<(int, int)>[] meet; // who meets whom in each square of the map

        // Who lives next to whom, over land or over a narrow sea.
        private void CountLand()
        {
            const int w = LandGrid.W, h = LandGrid.H, overSea = 14;
            Map.GetReady();
            neighbours.Clear();
            var owner = Map.Grid.Owner;
            if (meet == null) Array.Fill(Map.Grid.NeighbourTiles, true);
            meet ??= new HashSet<(int, int)>[Map.Grid.NeighbourTiles.Length];
            for (int tile = 0; tile < meet.Length; tile++)
            {
                if (!Map.Grid.NeighbourTiles[tile]) continue;
                Map.Grid.NeighbourTiles[tile] = false;
                var here = meet[tile] ??= new HashSet<(int, int)>();
                here.Clear();
                int first = LandGrid.FirstCell(tile), left = first % w, bottom = first / w, lastA = 0, lastB = 0;
                for (int y = bottom; y < bottom + LandGrid.Tile; y++)
                for (int x = left, cell = y * w + left; x < left + LandGrid.Tile; x++, cell++)
                {
                    int a = owner[cell];
                    if (a == 0) continue;
                    int b = owner[x < w - 1 ? cell + 1 : cell + 1 - w], c = y < h - 1 ? owner[cell + w] : a;
                    if (b == a && c == a) continue;
                    for (int i = 2; b == 0 && i <= overSea; i++) b = owner[y * w + (x + i) % w];
                    for (int i = 2; c == 0 && i <= overSea && y + i < h; i++) c = owner[cell + i * w];
                    if (b != 0 && b != a && (a != lastA || b != lastB)) { here.Add((a, b)); lastA = a; lastB = b; }
                    if (c != 0 && c != a) here.Add((a, c));
                }
            }
            foreach (var here in meet)
                foreach (var (a, b) in here) neighbours.Add(Key(Realms[a - 1], Realms[b - 1]));
        }

        // ---------- Saving ----------

        [Serializable] public class SavedRealm { public string id; public double money, troops, startArmy, people; public float mood, martial; public int tax, strategy, training, strength, angry, rescues, peace, ask; public bool dead; }
        [Serializable] public class SavedPair { public string a, b; public float feeling; public bool friends; }
        [Serializable] public class SavedWar { public List<string> red = new List<string>(), blue = new List<string>(); public List<int> redLand = new List<int>(), blueLand = new List<int>(); }
        [Serializable]
        public class Saved
        {
            public int year, month, difficulty, capital, home;
            public string player, map, legend;
            public bool fromZero;
            public Homeland.State homeland;
            public Chronicle.Saved story;
            public float goal;
            public bool wonBefore;
            public List<SavedRealm> realms = new List<SavedRealm>();
            public List<SavedPair> pairs = new List<SavedPair>();
            public List<SavedWar> wars = new List<SavedWar>();
            public List<Building> buildings = new List<Building>();
        }

        public string ToJson()
        {
            if (Wars.Count > 0) SettleLand(); // land taken so far, and soldiers still in the field
            foreach (var war in Wars)
                foreach (var f in war.Fighters) if (!f.Out) Of(f.Nation).Troops = f.Active + f.Reserve;
            var s = new Saved { year = Era.Year, month = Month, difficulty = (int)Difficulty, player = Player.Nation.Id, legend = Legend?.Id, map = Map.ToJson(), story = Story.Save(), goal = Goal, wonBefore = wonBefore, capital = capitalMonths, home = WarOf(Player)?.Find(Player.Nation).StartCore ?? 0, fromZero = Home != null, homeland = Home?.S };
            foreach (var r in Realms)
                s.realms.Add(new SavedRealm
                {
                    id = r.Nation.Id, money = r.Money, troops = r.Troops, people = r.FirstPeople, startArmy = r.StartArmy, mood = r.Mood, martial = r.Martial, tax = (int)r.Tax, strategy = (int)r.Strategy,
                    training = r.Training, strength = r.BaseStrength, angry = r.AngryMonths, rescues = r.Rescues, peace = r.PeaceSince, ask = r.AskAgain, dead = r.Dead,
                });
            for (int i = 0; i < Realms.Count; i++)
                for (int k = i + 1; k < Realms.Count; k++)
                {
                    float feeling = Feeling(Realms[i], Realms[k]);
                    bool f = AreFriends(Realms[i], Realms[k]);
                    if (f || feeling != 0f) s.pairs.Add(new SavedPair { a = Realms[i].Nation.Id, b = Realms[k].Nation.Id, feeling = feeling, friends = f });
                }
            foreach (var war in Wars)
            {
                var w = new SavedWar();
                foreach (var f in war.Fighters)
                {
                    if (f.Out) continue;
                    (f.Side == 0 ? w.red : w.blue).Add(f.Nation.Id);
                    (f.Side == 0 ? w.redLand : w.blueLand).Add(f.StartCells);
                }
                s.wars.Add(w);
            }
            foreach (var b in Buildings) s.buildings.Add(b.Copy());
            return JsonUtility.ToJson(s);
        }

        /// <summary>Goes on with a saved game. The map must already show the saved borders, with its grid in step.</summary>
        public Campaign(EditableMap map, Era era, Saved s) : this(map, era, (Difficulty)Mathf.Clamp(s.difficulty, 0, 3), 0, Legend.Find(s.legend), s.fromZero)
        {
            Month = Mathf.Max(0, s.month);
            Story = Chronicle.From(s.story);
            Story.Look(map, Month);
            Buildings.Clear();
            if (s.buildings != null) Buildings.AddRange(s.buildings);
            friends.Clear();
            feelings.Clear();
            foreach (var x in s.realms)
            {
                var r = ById(x.id);
                if (r == null) continue;
                r.Money = x.money; r.Troops = Math.Max(0, x.troops); r.StartArmy = Math.Max(0, x.startArmy); r.Mood = x.mood; r.Martial = x.martial; r.Tax = (Tax)Mathf.Clamp(x.tax, 0, 2);
                r.Strategy = (WarStrategy)Mathf.Clamp(x.strategy, 0, Ways.Names.Length - 1); r.Training = x.training; r.BaseStrength = x.strength;
                if (x.people > 0) r.FirstPeople = x.people;
                r.AngryMonths = x.angry; r.Rescues = x.rescues; r.PeaceSince = x.peace; r.AskAgain = x.ask; r.Dead = x.dead;
            }
            foreach (var p in s.pairs)
            {
                Realm a = ById(p.a), b = ById(p.b);
                if (a == null || b == null) continue;
                feelings[Key(a, b)] = p.feeling;
                if (p.friends) friends.Add(Key(a, b));
            }
            Player = ById(s.player);
            if (Player == null) return;
            Player.Tiny = false;
            if (s.fromZero && s.homeland != null && !string.IsNullOrEmpty(s.homeland.Land)) Home = new Homeland(this, s.homeland);
            if (Foe != null) { Foe.Lead = Legend.Power[Legend.RivalNumber(s.player)]; Player.Courage = Legend.Courage[Legend.RivalNumber(s.player)]; }
            nextOffer = Month + 3;
            Goal = s.goal;
            wonBefore = s.wonBefore;
            capitalMonths = s.capital;
            PlayerShare = ShareOfWorld(Player);
            CountBuildings();
            foreach (var w in s.wars)
            {
                var war = new LiveWar(map.Grid) { SurrenderAt = 0.2f, Range = era.Range, Old = era.Old, Even = Legend != null, Terrain = Legend == null };
                foreach (string id in w.red) if (ById(id) is Realm r) war.Fighters.Add(FighterFor(r, 0));
                foreach (string id in w.blue) if (ById(id) is Realm r) war.Fighters.Add(FighterFor(r, 1));
                if (!war.Ready) continue;
                war.Start(map);
                war.WithCities(YearNow);
                HowBigBefore(war, w.red, w.redLand);
                HowBigBefore(war, w.blue, w.blueLand);
                if (war.Find(Player.Nation) is Fighter me && me.StartCore > 0) me.StartCore = Mathf.Max(me.StartCore, s.home);
                Wars.Add(war);
            }
        }

        // How much land each country had when the war began, not when the game was saved.
        private static void HowBigBefore(LiveWar war, List<string> who, List<int> land)
        {
            for (int i = 0; land != null && i < land.Count && i < who.Count; i++)
                if (war.Fighters.Find(x => x.Nation.Id == who[i]) is Fighter f && land[i] > 1) f.StartCells = land[i];
        }
    }
}
