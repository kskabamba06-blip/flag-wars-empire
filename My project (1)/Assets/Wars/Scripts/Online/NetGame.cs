using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wars
{
    [Serializable] public class NetPlayer { public int id; public string name, nation; }
    [Serializable] public class NetWar { public int id; public float clock; public bool old; public string f, units, shots, blasts; }

    /// <summary>Everything that goes between the games of an online room. Most fields are empty in most messages.</summary>
    [Serializable]
    public class NetMsg
    {
        public string k; // what it is
        public string name, nation, text, title, yes, no, third, cells, packed, built;
        public int year, diff, seed, id, month, choice;
        public float at, share, goal;
        public bool won, friendsToo;
        public int builtFrom; // the buildings in "built" come after this many that the guest already has
        public List<NetPlayer> players = new List<NetPlayer>();
        public List<NetWar> wars = new List<NetWar>();
        public List<int> friends = new List<int>();
        public List<float> feel = new List<float>();
        public List<string> news = new List<string>(), heirs = new List<string>();
    }

    /// <summary>
    /// An online game: the room, the players in it, and keeping their worlds the same.
    /// The host runs the world and sends what changes. A guest only shows it, and sends what its player does.
    /// </summary>
    public class NetGame
    {
        public const int MostPlayers = 8;
        private const float TickSeconds = 0.3f;

        public readonly Room Room;
        public bool IsHost => Room.IsHost;
        public Campaign Game { get; private set; }
        /// <summary>Everybody in the room, the host first. Nation is empty until they pick one.</summary>
        public readonly List<NetPlayer> Players = new List<NetPlayer>();
        public string MyName;
        public int Year = -1, Diff = 1;
        /// <summary>The host started: the guest's screen makes the world from these.</summary>
        public int StartSeed;
        public bool Started { get; private set; }
        public string Problem;
        /// <summary>Messages that happened in the room, for the screen: who came and who left.</summary>
        public readonly List<string> Said = new List<string>();

        private readonly Dictionary<int, Realm> realmOf = new Dictionary<int, Realm>();
        private float tickWait;
        private int monthSent = -1, newsSent, newsSeen;
        private readonly Dictionary<LiveWar, int> warIds = new Dictionary<LiveWar, int>();
        private int nextWar = 1, nextAsk = 1;
        private readonly HashSet<LiveWar.Shot> shotsSent = new HashSet<LiveWar.Shot>();
        private readonly HashSet<LiveWar.Blast> blastsSent = new HashSet<LiveWar.Blast>();
        private readonly Dictionary<int, (Realm to, Question q)> asks = new Dictionary<int, (Realm, Question)>();
        private readonly List<int> recorded = new List<int>();
        private readonly Dictionary<int, string> realmsSent = new Dictionary<int, string>(); // what each country looked like when it was last sent
        private int buildingsSent = -1, friendsSent = -1, goneSent;
        // on a guest
        private readonly Dictionary<int, LiveWar> wars = new Dictionary<int, LiveWar>();
        private Tax sentTax;
        private WarStrategy sentWay;
        private float ownChangedAt = -99f;

        public NetGame(Room room, string name)
        {
            Room = room;
            MyName = Clean(name, 20);
            if (room.IsHost) Players.Add(new NetPlayer { id = 1, name = MyName, nation = "" });
        }

        public NetPlayer Me => Players.Find(p => p.id == Room.MyId);
        public string Taken(string nation) => Players.Find(p => p.nation == nation)?.name;

        private static string Clean(string s, int most)
        {
            s = (s ?? "").Trim();
            var b = new System.Text.StringBuilder();
            foreach (char c in s) if (!char.IsControl(c) && b.Length < most) b.Append(c);
            return b.Length > 0 ? b.ToString() : "Player";
        }

        /// <summary>For tests: how many characters went out of each kind.</summary>
        internal static readonly Dictionary<string, long> SentBy = new Dictionary<string, long>();

        private void Send(NetMsg m, int to = 0)
        {
            string text = JsonUtility.ToJson(m);
            SentBy.TryGetValue(m.k, out long before);
            SentBy[m.k] = before + text.Length;
            if (m.k == "tick") { SentBy.TryGetValue("tick-cells", out before); SentBy["tick-cells"] = before + (m.cells?.Length ?? 0); SentBy.TryGetValue("tick-wars", out before); SentBy["tick-wars"] = before + JsonUtility.ToJson(new NetMsg { wars = m.wars }).Length; }
            Room.Send(text, to);
        }

        // ---------- The waiting room ----------

        /// <summary>The host picks the year: everybody sees the map of that year.</summary>
        public void ChooseYear(int year, int diff)
        {
            Year = year;
            Diff = diff;
            foreach (var p in Players) p.nation = "";
            SendLobby();
        }

        /// <summary>Picks a country, or asks the host for it.</summary>
        public void Pick(string nation)
        {
            if (IsHost) { if (Taken(nation) == null) { Players[0].nation = nation; SendLobby(); } }
            else Send(new NetMsg { k = "pick", nation = nation, name = MyName });
        }

        private void SendLobby() => Send(new NetMsg { k = "lobby", year = Year, diff = Diff, players = Players });

        /// <summary>The host starts the world. Players without a country only watch.</summary>
        public void Start(Campaign game, int seed)
        {
            Game = game;
            Started = true;
            foreach (var p in Players)
            {
                var n = game.Map.NationById(p.nation);
                if (n == null) continue;
                var r = game.Of(n);
                realmOf[p.id] = r;
                if (p.id != 1) game.AddGuest(n);
                if (game.Of(n) is Realm named) game.PlayerNames[named] = p.name;
            }
            game.Map.Grid.Record = recorded;
            game.Settled = heirs => SendSettle(heirs);
            newsSeen = newsSent = game.News.Count;
            Send(new NetMsg { k = "start", seed = seed, year = Year, diff = Diff, players = Players });
            SendMonth();
            SendTick();
        }

        /// <summary>The guest makes its mirror of the world after "start".</summary>
        public void Begin(Campaign mirror)
        {
            Game = mirror;
            Started = true;
            var me = Me;
            mirror.MakeMirror(mirror.Map.NationById(me?.nation ?? ""), command => Send(new NetMsg { k = "do", text = command }));
            sentTax = mirror.Player?.Tax ?? Tax.Normal;
            sentWay = mirror.Player?.Strategy ?? WarStrategy.Balanced;
        }

        // ---------- Every frame ----------

        public void Update(float seconds)
        {
            if (Started && Game != null && !IsHost) GuestSends(); // before the news from the host, which would hide a change not sent yet
            for (int i = 0; i < 400 && Room.Poll(out var e); i++)
            {
                try { if (IsHost) HostHears(e); else GuestHears(e); }
                catch (Exception ex) { Debug.LogWarning("Online: " + ex); }
            }
            if (Room.Gone && Problem == null) Problem = Room.Error ?? "The connection was lost.";
            if (!Started || Game == null) return;
            if (IsHost) HostSends(seconds);
        }

        public void Leave()
        {
            Room.Close();
            if (Game != null && Game.Map.Grid.Record == recorded) Game.Map.Grid.Record = null;
            foreach (var w in wars.Values) w.Close();
            wars.Clear();
        }

        // ---------- The host ----------

        private void HostHears(RoomEvent e)
        {
            if (e.Kind == "join")
            {
                if (Started || Players.Count >= MostPlayers) { Send(new NetMsg { k = "full", text = Started ? "This game has already started." : "This room is full." }, e.From); return; }
                Players.Add(new NetPlayer { id = e.From, name = "Player " + e.From, nation = "" });
                SendLobby();
                return;
            }
            if (e.Kind == "leave")
            {
                var p = Players.Find(x => x.id == e.From);
                if (p == null) return;
                Players.Remove(p);
                Said.Add(p.name + " left.");
                if (Started && realmOf.TryGetValue(e.From, out var r)) { Game.RemoveGuest(r); Game.News.Add(p.name + " left. A bot leads " + r.Name + " now."); }
                else SendLobby();
                return;
            }
            if (e.Kind != "msg") return;
            var m = JsonUtility.FromJson<NetMsg>(e.Data);
            var who = Players.Find(x => x.id == e.From);
            if (m == null || who == null) return;
            switch (m.k)
            {
                case "pick":
                    if (Started) return;
                    bool fresh = who.name.StartsWith("Player ");
                    who.name = Clean(m.name, 20);
                    if (fresh) Said.Add(who.name + " came in.");
                    string taken = Taken(m.nation);
                    if (string.IsNullOrEmpty(m.nation) || taken == null || taken == who.name) who.nation = m.nation ?? "";
                    SendLobby();
                    break;
                case "do":
                    if (Started && realmOf.TryGetValue(e.From, out var mine)) Game.Do(mine, m.text);
                    break;
                case "answer":
                    if (!asks.TryGetValue(m.id, out var a) || !realmOf.TryGetValue(e.From, out var answers) || a.to != answers) return;
                    asks.Remove(m.id);
                    Game.ForGuests.RemoveAll(x => x.q == a.q);
                    if (a.q.StillTrue != null && !a.q.StillTrue()) return;
                    (m.choice == 0 ? a.q.OnYes : m.choice == 1 ? a.q.OnNo : a.q.OnThird)?.Invoke();
                    break;
            }
        }

        private void HostSends(float seconds)
        {
            // questions for the other players
            foreach (var (to, q) in Game.ForGuests)
            {
                if (asks.ContainsValue((to, q))) continue;
                int id = nextAsk++;
                asks[id] = (to, q);
                int player = PlayerOf(to);
                if (player > 0) Send(new NetMsg { k = "ask", id = id, title = q.Title, text = q.Words, yes = q.Yes, no = q.No, third = q.Third, nation = q.Flag?.Id }, player);
            }
            foreach (var pair in new List<KeyValuePair<int, (Realm to, Question q)>>(asks))
            {
                var (to, q) = pair.Value;
                if (Game.ForGuests.Contains((to, q)) && (q.StillTrue == null || q.StillTrue())) continue;
                asks.Remove(pair.Key);
                Game.ForGuests.Remove((to, q));
                int player = PlayerOf(to);
                if (player > 0) Send(new NetMsg { k = "drop", id = pair.Key }, player);
            }
            foreach (var (who, won, text) in Game.GuestEndings)
            {
                int player = PlayerOf(who);
                if (player > 0) Send(new NetMsg { k = "end", won = won, text = text }, player);
            }
            Game.GuestEndings.Clear();

            if ((tickWait -= seconds) <= 0f) { tickWait = TickSeconds; SendTick(); }
            if (Game.Month != monthSent) SendMonth();
        }

        private int PlayerOf(Realm r)
        {
            foreach (var pair in realmOf) if (pair.Value == r && pair.Key != 1) return pair.Key;
            return 0;
        }

        private void SendTick()
        {
            var m = new NetMsg { k = "tick", month = Game.Month, at = Game.Clock, cells = PackCells() };
            foreach (var war in Game.Wars) m.wars.Add(Pack(war));
            m.packed = PackRealms(Game.Humans);
            for (; newsSent < Game.News.Count; newsSent++) m.news.Add(Game.News[newsSent]);
            Send(m);
        }

        private void SendMonth()
        {
            monthSent = Game.Month;
            var m = new NetMsg { k = "month", month = Game.Month, at = Game.Clock, cells = PackCells(), packed = PackRealms(Game.Realms) };
            var pairs = Game.FriendPairs();
            int hash = pairs.Count;
            foreach (int x in pairs) hash = hash * 31 + x;
            if (hash != friendsSent) { friendsSent = hash; m.friends = pairs; m.friendsToo = true; }
            if (Game.Buildings.Count != buildingsSent || goneSent != Game.BuildingsGone)
            {
                // new ones are added at the end; when some are gone (a bank closed), all of them go again
                m.builtFrom = Game.Buildings.Count > buildingsSent && buildingsSent >= 0 && goneSent == Game.BuildingsGone ? buildingsSent : 0;
                goneSent = Game.BuildingsGone;
                m.built = PackBuildings(m.builtFrom);
                buildingsSent = Game.Buildings.Count;
            }
            for (; newsSent < Game.News.Count; newsSent++) m.news.Add(Game.News[newsSent]);
            Send(m);
            foreach (var pair in realmOf)
            {
                if (pair.Key == 1) continue;
                var me = pair.Value;
                var f = new NetMsg { k = "me", share = Game.ShareOf(me), goal = Game.GoalOf(me) };
                foreach (var r in Game.Realms) f.feel.Add(Game.Feeling(r, me));
                Send(f, pair.Key);
            }
        }

        private void SendSettle(Dictionary<MapNation, MapNation> heirs)
        {
            var m = new NetMsg { k = "settle", cells = PackCells() };
            foreach (var pair in heirs) { m.heirs.Add(pair.Key.Id); m.heirs.Add(pair.Value.Id); }
            Send(m);
        }

        // The countries that changed since they were last sent, in a few bytes each.
        private string PackRealms(List<Realm> which)
        {
            var all = new MemoryStream();
            var one = new MemoryStream();
            var w = new BinaryWriter(one);
            foreach (var r in which)
            {
                one.SetLength(0);
                w.Write((ushort)r.Index);
                w.Write((float)r.Money); w.Write((float)r.Troops); w.Write((float)r.LastIncome); w.Write((float)r.LastCosts);
                w.Write(r.Mood); w.Write(r.Martial);
                w.Write((byte)r.Tax); w.Write((byte)r.Strategy); w.Write((byte)Mathf.Clamp(r.Training, 0, 255)); w.Write((byte)Mathf.Clamp(r.BaseStrength, 0, 255));
                w.Write((short)Mathf.Clamp(r.AskAgain, -32000, 32000)); w.Write((short)Mathf.Clamp(r.WarMonths, 0, 32000)); w.Write((short)Mathf.Clamp(r.PeaceSince, -32000, 32000));
                w.Write((byte)Mathf.Clamp(r.Rescues, 0, 255)); w.Write(r.Dead);
                w.Flush();
                string key = Convert.ToBase64String(one.GetBuffer(), 0, (int)one.Length);
                if (realmsSent.TryGetValue(r.Index, out string before) && before == key) continue;
                realmsSent[r.Index] = key;
                all.Write(one.GetBuffer(), 0, (int)one.Length);
            }
            return Convert.ToBase64String(all.GetBuffer(), 0, (int)all.Length);
        }

        private string PackBuildings(int from)
        {
            var s = new MemoryStream();
            var w = new BinaryWriter(s);
            for (int i = from; i < Game.Buildings.Count; i++) { var b = Game.Buildings[i]; w.Write((byte)b.Kind); w.Write(b.At.x); w.Write(b.At.y); w.Write((float)b.Worth); }
            w.Flush();
            return Convert.ToBase64String(s.GetBuffer(), 0, (int)s.Length);
        }

        private NetWar Pack(LiveWar war)
        {
            if (!warIds.TryGetValue(war, out int id)) warIds[war] = id = nextWar++;
            var w = new NetWar { id = id, clock = war.Clock, old = war.Old };
            var fs = new MemoryStream();
            var fw = new BinaryWriter(fs);
            foreach (var f in war.Fighters)
            {
                fw.Write((ushort)Game.Map.Nations.IndexOf(f.Nation)); fw.Write((byte)f.Side); fw.Write((byte)f.Strategy); fw.Write((byte)Mathf.Clamp(f.Strength, 0, 255)); fw.Write(f.Out);
                fw.Write(f.Cells); fw.Write(f.StartCells); fw.Write(f.CoreCells); fw.Write(f.StartCore);
                fw.Write((float)f.Active); fw.Write((float)f.Reserve); fw.Write(f.Lead);
            }
            fw.Flush();
            w.f = Convert.ToBase64String(fs.GetBuffer(), 0, (int)fs.Length);
            var us = new MemoryStream();
            var uw = new BinaryWriter(us);
            foreach (var u in war.Units)
            {
                uw.Write((byte)Mathf.Clamp(war.Fighters.IndexOf(u.Of), 0, 255));
                uw.Write((short)Mathf.Clamp(Mathf.RoundToInt(u.At.x * 90f), -32767, 32767)); // about 1 km
                uw.Write((short)Mathf.Clamp(Mathf.RoundToInt(u.At.y * 90f), -32767, 32767));
                uw.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(u.Seen) * 255f));
            }
            uw.Flush();
            w.units = Convert.ToBase64String(us.GetBuffer(), 0, (int)us.Length);
            var ss = new MemoryStream();
            var sw = new BinaryWriter(ss);
            foreach (var s in war.Shots)
            {
                if (!shotsSent.Add(s)) continue;
                sw.Write((byte)Mathf.Clamp(war.Fighters.IndexOf(s.From), 0, 255)); sw.Write(s.Start.x); sw.Write(s.Start.y); sw.Write(s.End.x); sw.Write(s.End.y);
                sw.Write(s.Time); sw.Write(s.T); sw.Write((byte)((s.Ship ? 1 : 0) + (s.March ? 2 : 0)));
            }
            sw.Flush();
            w.shots = Convert.ToBase64String(ss.GetBuffer(), 0, (int)ss.Length);
            var bs = new MemoryStream();
            var bw = new BinaryWriter(bs);
            foreach (var b in war.Blasts)
            {
                if (!blastsSent.Add(b)) continue;
                bw.Write(b.At.x); bw.Write(b.At.y); bw.Write(b.Big);
            }
            bw.Flush();
            w.blasts = Convert.ToBase64String(bs.GetBuffer(), 0, (int)bs.Length);
            if (shotsSent.Count > 4000) shotsSent.RemoveWhere(s => !war.Shots.Contains(s));
            if (blastsSent.Count > 4000) blastsSent.RemoveWhere(b => !war.Blasts.Contains(b));
            return w;
        }

        // The cells that changed hands, as runs: (gap, length, owner) in small numbers.
        private string PackCells()
        {
            if (recorded.Count == 0) return "";
            recorded.Sort();
            var owner = Game.Map.Grid.Owner;
            var bytes = new MemoryStream();
            int end = 0;
            for (int i = 0; i < recorded.Count;)
            {
                int start = recorded[i], who = owner[start], last = start;
                i++;
                while (i < recorded.Count && (recorded[i] == last || recorded[i] == last + 1 && owner[recorded[i]] == who)) last = recorded[i++];
                Write(bytes, start - end);
                Write(bytes, last - start + 1);
                Write(bytes, who);
                end = last + 1;
            }
            recorded.Clear();
            return Convert.ToBase64String(bytes.GetBuffer(), 0, (int)bytes.Length);
        }

        private static void Write(Stream s, int v)
        {
            uint u = (uint)v;
            while (u >= 0x80) { s.WriteByte((byte)(u | 0x80)); u >>= 7; }
            s.WriteByte((byte)u);
        }

        // ---------- A guest ----------

        private void GuestHears(RoomEvent e)
        {
            if (e.Kind == "failed" || e.Kind == "closed") { Problem = Room.Error; return; }
            if (e.Kind == "hello") { Send(new NetMsg { k = "pick", name = MyName, nation = "" }); return; }
            if (e.Kind != "msg") return;
            var m = JsonUtility.FromJson<NetMsg>(e.Data);
            if (m == null) return;
            switch (m.k)
            {
                case "full": Problem = m.text; Room.Close(); break;
                case "lobby":
                    if (Started) return;
                    Year = m.year; Diff = m.diff;
                    foreach (var p in m.players) if (Players.Find(x => x.id == p.id) == null && p.id != Room.MyId && !p.name.StartsWith("Player ")) Said.Add(p.name + " is here.");
                    Players.Clear(); Players.AddRange(m.players);
                    break;
                case "start":
                    Year = m.year; Diff = m.diff; StartSeed = m.seed;
                    Players.Clear(); Players.AddRange(m.players);
                    break;
                case "tick": if (Game != null) Tick(m); break;
                case "month": if (Game != null) Month(m); break;
                case "me": if (Game != null) { Game.MirrorGoal(m.share, m.goal); Game.MirrorFeelings(m.feel); } break;
                case "settle":
                    if (Game == null) return;
                    Cells(m.cells);
                    var heirs = new Dictionary<MapNation, MapNation>();
                    for (int i = 0; i + 1 < m.heirs.Count; i += 2)
                        if (Game.Map.NationById(m.heirs[i]) is MapNation a && Game.Map.NationById(m.heirs[i + 1]) is MapNation b) heirs[a] = b;
                    Game.MirrorSettle(heirs);
                    break;
                case "ask":
                    if (Game == null) return;
                    int id = m.id;
                    Game.Questions.Add(new Question
                    {
                        Title = m.title, Text = m.text, Yes = string.IsNullOrEmpty(m.yes) ? "OK" : m.yes, No = string.IsNullOrEmpty(m.no) ? null : m.no, Third = string.IsNullOrEmpty(m.third) ? null : m.third,
                        Flag = Game.Map.NationById(m.nation), Id = id,
                        OnYes = () => Answer(id, 0), OnNo = () => Answer(id, 1), OnThird = () => Answer(id, 2),
                    });
                    break;
                case "drop": Game?.Questions.RemoveAll(q => q.Id == m.id); break;
                case "end": Game?.MirrorEnd(m.won, m.text); break;
            }
        }

        private void Answer(int id, int choice) => Send(new NetMsg { k = "answer", id = id, choice = choice });

        private void GuestSends()
        {
            var p = Game.Player;
            if (p == null) return;
            if (p.Tax != sentTax) { sentTax = p.Tax; ownChangedAt = Time.unscaledTime; Send(new NetMsg { k = "do", text = "tax " + (int)p.Tax }); }
            if (p.Strategy != sentWay) { sentWay = p.Strategy; ownChangedAt = Time.unscaledTime; Send(new NetMsg { k = "do", text = "way " + (int)p.Strategy }); }
        }

        private void Tick(NetMsg m)
        {
            Cells(m.cells);
            Game.MirrorTime(m.month, m.at);
            ApplyRealms(m.packed);
            Game.News.AddRange(m.news);
            var seen = new HashSet<int>();
            foreach (var w in m.wars) { seen.Add(w.id); Apply(w); }
            foreach (int id in new List<int>(wars.Keys))
            {
                if (seen.Contains(id)) continue;
                Game.Wars.Remove(wars[id]);
                wars[id].Close();
                wars.Remove(id);
            }
        }

        private void Month(NetMsg m)
        {
            Cells(m.cells);
            Game.MirrorTime(m.month, m.at);
            ApplyRealms(m.packed);
            if (m.friendsToo) Game.MirrorFriends(m.friends);
            if (!string.IsNullOrEmpty(m.built))
            {
                var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(m.built)));
                if (m.builtFrom < Game.Buildings.Count) Game.Buildings.RemoveRange(m.builtFrom, Game.Buildings.Count - m.builtFrom);
                while (r.BaseStream.Position + 13 <= r.BaseStream.Length)
                    Game.Buildings.Add(new Building { Kind = (Build)Mathf.Clamp(r.ReadByte(), 0, 2), At = new Vector2(r.ReadSingle(), r.ReadSingle()), Worth = r.ReadSingle() });
            }
            Game.MirrorBuildings();
            Game.News.AddRange(m.news);
        }

        private void ApplyRealms(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return;
            var x = new BinaryReader(new MemoryStream(Convert.FromBase64String(packed)));
            const int size = 2 + 6 * 4 + 4 + 6 + 2;
            while (x.BaseStream.Position + size <= x.BaseStream.Length)
            {
                int i = x.ReadUInt16();
                double money = x.ReadSingle(), troops = x.ReadSingle(), income = x.ReadSingle(), costs = x.ReadSingle();
                float mood = x.ReadSingle(), martial = x.ReadSingle();
                int tax = x.ReadByte(), way = x.ReadByte(), training = x.ReadByte(), strength = x.ReadByte();
                int ask = x.ReadInt16(), war = x.ReadInt16(), peace = x.ReadInt16(), rescues = x.ReadByte();
                bool dead = x.ReadBoolean();
                if (i >= Game.Realms.Count) continue;
                var r = Game.Realms[i];
                bool mine = r == Game.Player, waiting = mine && Time.unscaledTime - ownChangedAt < 3f; // our own change is still on its way
                r.Money = money; r.Troops = troops; r.LastIncome = income; r.LastCosts = costs; r.Mood = mood; r.Martial = martial;
                if (!waiting) { r.Tax = (Tax)Mathf.Clamp(tax, 0, 2); r.Strategy = (WarStrategy)Mathf.Clamp(way, 0, Ways.Names.Length - 1); if (mine) { sentTax = r.Tax; sentWay = r.Strategy; } }
                r.Training = training; r.BaseStrength = strength; r.AskAgain = ask; r.WarMonths = war; r.PeaceSince = peace; r.Rescues = rescues; r.Dead = dead;
            }
        }

        private void Apply(NetWar w)
        {
            if (!wars.TryGetValue(w.id, out var war))
            {
                war = new LiveWar(Game.Map.Grid) { Old = w.old };
                wars[w.id] = war;
                Game.Wars.Add(war);
            }
            war.ShowAt(w.clock);
            const int each = 2 + 4 + 16 + 12;
            var fb = string.IsNullOrEmpty(w.f) ? new byte[0] : Convert.FromBase64String(w.f);
            int count = fb.Length / each;
            bool same = war.Fighters.Count == count;
            for (int i = 0; same && i < count; i++) same = Game.Map.Nations.IndexOf(war.Fighters[i].Nation) == BitConverter.ToUInt16(fb, i * each);
            if (!same)
            {
                war.Fighters.Clear();
                war.Units.Clear();
                war.Shots.Clear();
                for (int i = 0; i < count; i++)
                {
                    int n = BitConverter.ToUInt16(fb, i * each);
                    if (n < Game.Map.Nations.Count) war.Fighters.Add(new Fighter { Nation = Game.Map.Nations[n], Number = (ushort)(n + 1) });
                }
                if (war.Fighters.Count != count) { war.Fighters.Clear(); return; }
            }
            var fr = new BinaryReader(new MemoryStream(fb));
            foreach (var f in war.Fighters)
            {
                fr.ReadUInt16();
                f.Side = fr.ReadByte(); f.Strategy = (WarStrategy)Mathf.Clamp(fr.ReadByte(), 0, Ways.Names.Length - 1); f.Strength = fr.ReadByte(); f.Out = fr.ReadBoolean();
                f.Cells = fr.ReadInt32(); f.StartCells = fr.ReadInt32(); f.CoreCells = fr.ReadInt32(); f.StartCore = fr.ReadInt32();
                f.Active = fr.ReadSingle(); f.Reserve = fr.ReadSingle(); f.Lead = fr.ReadSingle();
            }
            var ub = string.IsNullOrEmpty(w.units) ? new byte[0] : Convert.FromBase64String(w.units);
            int units = ub.Length / 6;
            bool rebuild = war.Units.Count != units;
            if (rebuild) war.Units.Clear();
            for (int i = 0; i < units; i++)
            {
                int o = i * 6, fi = ub[o];
                if (fi >= war.Fighters.Count) fi = 0;
                var at = new Vector2((short)(ub[o + 1] | ub[o + 2] << 8) / 90f, (short)(ub[o + 3] | ub[o + 4] << 8) / 90f);
                float seen = ub[o + 5] / 255f;
                if (rebuild) { war.Units.Add(new LiveWar.Unit { Of = war.Fighters[fi], At = at, Goal = at, Seen = seen }); continue; }
                var u = war.Units[i];
                u.Of = war.Fighters[fi];
                u.Goal = at;
                if ((u.At - at).sqrMagnitude > 4f) { u.At = at; u.Seen = seen; } // it jumped (a landing or a lost place)
            }
            if (!string.IsNullOrEmpty(w.shots))
            {
                var sr = new BinaryReader(new MemoryStream(Convert.FromBase64String(w.shots)));
                while (sr.BaseStream.Position + 26 <= sr.BaseStream.Length)
                {
                    int fi = sr.ReadByte();
                    var s = new LiveWar.Shot { Start = new Vector2(sr.ReadSingle(), sr.ReadSingle()), End = new Vector2(sr.ReadSingle(), sr.ReadSingle()), Time = Mathf.Max(0.05f, sr.ReadSingle()), T = sr.ReadSingle() };
                    int how = sr.ReadByte();
                    s.Ship = (how & 1) != 0;
                    s.March = (how & 2) != 0;
                    if (fi >= war.Fighters.Count) continue;
                    s.From = war.Fighters[fi];
                    war.Shots.Add(s);
                }
            }
            if (!string.IsNullOrEmpty(w.blasts))
            {
                var br = new BinaryReader(new MemoryStream(Convert.FromBase64String(w.blasts)));
                while (br.BaseStream.Position + 9 <= br.BaseStream.Length)
                    war.Blasts.Add(new LiveWar.Blast { At = new Vector2(br.ReadSingle(), br.ReadSingle()), Big = br.ReadBoolean() });
            }
        }

        private void Cells(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return;
            var bytes = Convert.FromBase64String(packed);
            var grid = Game.Map.Grid;
            int pos = 0, end = 0, total = LandGrid.W * LandGrid.H;
            int Read()
            {
                uint v = 0;
                for (int shift = 0; pos < bytes.Length && shift < 35; shift += 7)
                {
                    byte b = bytes[pos++];
                    v |= (uint)(b & 0x7F) << shift;
                    if (b < 0x80) break;
                }
                return (int)v;
            }
            while (pos < bytes.Length)
            {
                int start = end + Read(), length = Read(), who = Read();
                if (start < 0 || length <= 0 || start + length > total || who > ushort.MaxValue) return;
                for (int c = start; c < start + length; c++)
                    if (grid.Owner[c] != who) grid.SetOwner(c, (ushort)who);
                end = start + length;
            }
        }
    }
}
