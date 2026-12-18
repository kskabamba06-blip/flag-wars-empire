using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Online: several people play in one world. One game (the host) runs it, with Player as its own country and Guests for the others.
    /// The other games are mirrors: they only show the world that the host sends them, and send what their player does back.
    /// </summary>
    public partial class Campaign
    {
        /// <summary>The other people in an online game, on the game that runs the world.</summary>
        public readonly List<Realm> Guests = new List<Realm>();
        /// <summary>True in an online game, on every computer.</summary>
        public bool OnlineGame { get; private set; }
        /// <summary>This game only shows a world that another computer runs.</summary>
        public bool Mirror { get; private set; }
        /// <summary>Somebody won the online game, and the world stops.</summary>
        public bool Over { get; private set; }
        /// <summary>Questions for the other players: the host sends them on.</summary>
        public readonly List<(Realm to, Question q)> ForGuests = new List<(Realm, Question)>();
        /// <summary>The end of the game for other players: they lost (and watch on) or somebody won.</summary>
        public readonly List<(Realm who, bool won, string text)> GuestEndings = new List<(Realm, bool, string)>();
        /// <summary>The land is about to be settled: the other players must do the same, after the land that moved so far.</summary>
        public Action<Dictionary<MapNation, MapNation>> Settled;
        /// <summary>On a mirror: sends what the player does to the host.</summary>
        public Action<string> Remote;
        public readonly Dictionary<Realm, float> Shares = new Dictionary<Realm, float>();
        private readonly Dictionary<Realm, float> goals = new Dictionary<Realm, float>();
        private readonly HashSet<Realm> gone = new HashSet<Realm>(); // players who lost

        private bool GoesOn => OnlineGame && !Over;
        /// <summary>Online: the names the players typed, for each of their countries.</summary>
        public readonly Dictionary<Realm, string> PlayerNames = new Dictionary<Realm, string>();
        /// <summary>Goes up when buildings are taken away, so the other players get the whole list again.</summary>
        public int BuildingsGone { get; private set; }

        public bool IsHuman(Realm r) => r != null && !gone.Contains(r) && (r == Player || Guests.Contains(r));

        /// <summary>Everybody who plays and is still in the game.</summary>
        public List<Realm> Humans
        {
            get
            {
                var all = new List<Realm>();
                if (Player != null && !gone.Contains(Player)) all.Add(Player);
                foreach (var g in Guests) if (!gone.Contains(g)) all.Add(g);
                return all;
            }
        }

        public float GoalOf(Realm r) => r == Player || !goals.TryGetValue(r, out float g) ? Goal : g;
        public float ShareOf(Realm r) => r == Player ? PlayerShare : Shares.TryGetValue(r, out float s) ? s : ShareOfWorld(r);

        private void AskTo(Realm who, Question q)
        {
            if (who == null || gone.Contains(who)) return;
            if (who == Player) Questions.Add(q);
            else if (Guests.Contains(who)) ForGuests.Add((who, q));
        }

        private bool Asked(Realm who, MapNation flag) => who == Player ? Questions.Exists(q => q.Flag == flag) : ForGuests.Exists(x => x.to == who && x.q.Flag == flag);

        private void Send(string command) => Remote?.Invoke(command);
        private static string Num(float x) => x.ToString("R", CultureInfo.InvariantCulture);

        // ---------- The host ----------

        /// <summary>Starts an online game on the host. Call after ChoosePlayer, once for each other player.</summary>
        public void AddGuest(MapNation nation)
        {
            OnlineGame = true;
            var r = Of(nation);
            if (r == null || r == Player || Guests.Contains(r)) return;
            r.Tiny = false;
            r.Rescues = Difficulty == Difficulty.Easy ? 2 : Difficulty == Difficulty.Normal ? 1 : 0;
            if (Difficulty == Difficulty.Easy) { r.Money *= 2; r.BaseStrength += 8; r.Martial *= 1.3f; r.Troops = Math.Round(Natural(r)); }
            if (Difficulty >= Difficulty.Hard) r.Money *= Difficulty == Difficulty.Impossible ? 0.4 : 0.6;
            r.Money = Math.Max(r.Money, 1);
            r.PeaceSince = -99;
            Guests.Add(r);
            double strongest = 1;
            foreach (var x in Realms) strongest = Math.Max(strongest, Might(x));
            float more = Difficulty == Difficulty.Easy ? 0.05f : Difficulty == Difficulty.Normal ? 0.07f : 0.1f;
            Shares[r] = ShareOfWorld(r);
            goals[r] = Mathf.Ceil((Shares[r] + more * Mathf.Lerp(0.5f, 1.2f, (float)(Might(r) / strongest))) * 100f) / 100f;
        }

        /// <summary>A player left: a bot leads that country from now on.</summary>
        public void RemoveGuest(Realm r)
        {
            Guests.Remove(r);
            ForGuests.RemoveAll(x => x.to == r);
        }

        /// <summary>A player lost: the country is gone or the people threw them out. The others play on.</summary>
        private void Lose(Realm r, string text)
        {
            if (!OnlineGame) { End(false, text); return; }
            gone.Add(r);
            if (r == Player) { Won = false; Ending = text; }
            else GuestEndings.Add((r, false, text));
            ForGuests.RemoveAll(x => x.to == r);
            News.Add(r.Name + " is out of the game.");
            if (Humans.Count == 0) Over = true;
        }

        /// <summary>A player won the online game: the world stops for everybody.</summary>
        private void Wins(Realm r, string text)
        {
            Over = true;
            End(r == Player, r.Name + " " + text);
            foreach (var g in Guests) GuestEndings.Add((g, g == r, r.Name + " " + text));
        }

        // One player asks another to be allies: the other one decides.
        private void AskHumanFriend(Realm from, Realm to)
        {
            if (from == to || AreFriends(from, to) || AreEnemies(from, to) || Asked(to, from.Nation)) return;
            News.Add(from.Name + " asks " + to.Name + " to be allies.");
            AskTo(to, new Question
            {
                Kind = Ask.Friends, Title = from.Name + " wants to be your ally", Flag = from.Nation, Yes = "Make an alliance", No = "No, thank you",
                Text = (PlayerNames.TryGetValue(from, out string name) ? name : "Another player") + " asks you. Allies help each other in a war, but an ally can betray you too.",
                StillTrue = () => !from.Dead && !to.Dead && !AreEnemies(from, to) && !AreFriends(from, to),
                OnYes = () => { if (!from.Dead && !AreEnemies(from, to)) MakeFriends(from, to); },
                OnNo = () => News.Add(to.Name + " said no to an alliance with " + from.Name + "."),
            });
        }

        /// <summary>Does what another player asked for. Everything is checked here: the other game only asks.</summary>
        public void Do(Realm who, string command)
        {
            if (!IsHuman(who) || who.Dead || Ending != null && !GoesOn || string.IsNullOrEmpty(command)) return;
            var w = command.Split(' ');
            int Int(int i) => i < w.Length && int.TryParse(w[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : -1;
            Realm Other() { int i = Int(1); return i >= 0 && i < Realms.Count && Realms[i] != who && !Realms[i].Dead ? Realms[i] : null; }
            switch (w[0])
            {
                case "recruit": Recruit(who); break;
                case "train": Train(who); break;
                case "home": SendHome(who); break;
                case "peace": if (!(Foe != null && AreEnemies(who, Foe))) AskForPeace(who); break;
                case "tax": if (Int(1) >= 0 && Int(1) <= 2) who.Tax = (Tax)Int(1); break;
                case "way": if (Int(1) >= 0 && Int(1) < Ways.Names.Length && CanUse(who, (WarStrategy)Int(1))) who.Strategy = (WarStrategy)Int(1); break;
                case "war": if (Other() is Realm on && WhyNoWar(who, on) == null) DeclareWar(who, on); break;
                case "friends": if (Other() is Realm f && !f.Tiny) AskToBeFriends(f, who); break;
                case "unfriend": if (Other() is Realm u && AreFriends(who, u)) EndFriendship(who, u); break;
                case "gift": if (Other() is Realm g) Gift(who, g); break;
                case "build":
                    if (Int(1) >= 0 && Int(1) <= 2 && w.Length >= 4 && float.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                        PutUp(who, (Build)Int(1), new Vector2(x, y));
                    break;
            }
        }

        // ---------- A mirror: the world of another computer ----------

        /// <summary>Makes this game show the world of the host. Nothing happens here by itself.</summary>
        public void MakeMirror(MapNation me, Action<string> send)
        {
            Player = Of(me);
            Mirror = OnlineGame = true;
            Remote = send;
            foreach (var war in Wars) war.Close();
            Wars.Clear();
            Questions.Clear();
        }

        // Moves what is drawn a little, until the next news from the host.
        private void Show(float seconds)
        {
            foreach (var war in Wars) war.Show(seconds);
            clock = Mathf.Min(clock + seconds, MonthSeconds * 0.999f);
        }

        internal void MirrorTime(int month, float at)
        {
            if (month != Month) Story.Look(Map, month);
            Month = month;
            clock = at;
        }

        internal void MirrorFriends(List<int> pairs)
        {
            friends.Clear();
            for (int i = 0; i + 1 < pairs.Count; i += 2)
                if (pairs[i] >= 0 && pairs[i] < Realms.Count && pairs[i + 1] >= 0 && pairs[i + 1] < Realms.Count) friends.Add(Key(Realms[pairs[i]], Realms[pairs[i + 1]]));
        }

        internal void MirrorFeelings(List<float> towardMe)
        {
            for (int i = 0; i < towardMe.Count && i < Realms.Count; i++)
                if (Realms[i] != Player) feelings[Key(Realms[i], Player)] = towardMe[i];
        }

        internal List<int> FriendPairs()
        {
            var all = new List<int>();
            foreach (long k in friends) { all.Add((int)(k >> 20)); all.Add((int)(k & 0xFFFFF)); }
            return all;
        }

        internal void MirrorSettle(Dictionary<MapNation, MapNation> heirs)
        {
            foreach (var war in Wars)
                foreach (var f in war.Fighters) Moved.Add(f.Nation);
            Map.KeepBorders(heirs, true);
            LandVersion++;
            CountLand();
            CountBuildings();
        }

        internal void MirrorGoal(float share, float goal)
        {
            PlayerShare = share;
            Goal = goal;
        }

        internal void MirrorEnd(bool won, string text)
        {
            if (won || text.Contains("rules the world")) Over = true;
            End(won, text);
        }

        internal void MirrorBuildings() => CountBuildings();
    }
}
