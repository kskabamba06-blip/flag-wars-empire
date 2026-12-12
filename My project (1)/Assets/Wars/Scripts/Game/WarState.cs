using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    public enum WarOutcome
    {
        None,
        PlayerWon,
        PlayerLost
    }

    /// <summary>
    /// The rules of the war, kept apart from the scene so they can run (and be tested) without pressing Play.
    /// WarGame drives this from the scene, and AIController plays the computer nations through it.
    /// </summary>
    public class WarState
    {
        public readonly List<Country> Countries;
        public readonly List<Nation> Nations = new List<Nation>();
        public readonly List<string> Log = new List<string>();
        public readonly System.Random Rng;
        public readonly WarSettings Settings;

        public Nation Player { get; private set; }
        public int Turn { get; private set; }

        /// <summary>The first nation to reach the domination share (player or computer).</summary>
        public Nation Winner { get; private set; }
        public WarOutcome Outcome { get; private set; }

        /// <summary>Goes up on every change, so the map knows when to repaint.</summary>
        public int Version { get; private set; }

        public int CountriesToWin => Mathf.CeilToInt(Mathf.Clamp(Settings.DominationShare, 0.05f, 1f) * Countries.Count);
        public bool IsOver => Winner != null || Outcome != WarOutcome.None;

        /// <summary>The opening turns, when no computer nation attacks the player.</summary>
        public bool IsPlayerAtPeace => Player != null && Turn <= Settings.PeaceTurns;

        public WarState(List<Country> countries, WarSettings settings)
        {
            Countries = countries;
            Settings = settings != null ? settings.Clone() : new WarSettings();
            Rng = Settings.RandomSeed != 0 ? new System.Random(Settings.RandomSeed) : new System.Random();
            SetUpNations();
        }

        public static int StartingTroops(Country country) => 2 + country.Production * 2;

        /// <summary>A nation's capital is its original homeland. It always holds it while it exists.</summary>
        public bool IsCapital(Country country) => country != null && country.Owner != null && country.Owner.Homeland == country;

        // At the start every country is its own nation.
        private void SetUpNations()
        {
            const float goldenRatio = 0.618034f;
            const float playerHue = 0.59f; // keep computer nations away from the player's blue
            float hue = (float)Rng.NextDouble();
            float cautionMin = Mathf.Min(Settings.AiCautionMin, Settings.AiCautionMax);
            float cautionMax = Mathf.Max(Settings.AiCautionMin, Settings.AiCautionMax);
            foreach (var country in Countries)
            {
                hue = (hue + goldenRatio) % 1f;
                float h = Mathf.Abs(hue - playerHue) < 0.06f ? (hue + 0.12f) % 1f : hue;
                var nation = new Nation
                {
                    Name = country.Name,
                    Color = Color.HSVToRGB(h, 0.28f + (float)Rng.NextDouble() * 0.2f, 0.82f + (float)Rng.NextDouble() * 0.15f),
                    Homeland = country,
                    Caution = Mathf.Lerp(cautionMin, cautionMax, (float)Rng.NextDouble()),
                };
                nation.Territories.Add(country);
                country.Owner = nation;
                country.Troops = StartingTroops(country);
                country.HasActed = false;
                Nations.Add(nation);
            }
            Version++;
        }

        public void ChoosePlayer(Country country, Color color)
        {
            if (Player != null || country == null) return;

            Player = country.Owner;
            Player.IsPlayer = true;
            Player.Color = color;
            Player.Caution = 1.3f; // used by "Auto turn"
            Turn = 1;
            Log.Clear();
            AddLog($"You lead {Player.Name}. Own {CountriesToWin} countries to win, before a rival does.");
            if (Settings.CapitalSurrender)
                AddLog($"Guard {Player.Homeland.Name}: it is your capital. If it falls, your whole nation surrenders.");
            if (Settings.PeaceTurns > 0)
                AddLog($"No nation will attack you for the first {Settings.PeaceTurns} turns.");
            BeginNationTurn(Player);
        }

        /// <summary>A nation's turn starts: every territory raises troops and may act again. Returns the new troops.</summary>
        public int BeginNationTurn(Nation nation)
        {
            int raised = 0;
            foreach (var t in nation.Territories)
            {
                t.HasActed = false;
                t.Troops += t.Production;
                raised += t.Production;
            }
            if (nation.Homeland != null && nation.Homeland.Owner == nation)
            {
                nation.Homeland.Troops += 1; // capital bonus
                raised += 1;
            }
            Version++;
            return raised;
        }

        /// <summary>Living computer nations in a fresh random order.</summary>
        public List<Nation> ComputerTurnOrder()
        {
            var order = new List<Nation>();
            foreach (var n in Nations)
                if (n.IsAlive && !n.IsPlayer) order.Add(n);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        public void PlayComputerNation(Nation nation)
        {
            if (IsOver || nation.IsPlayer || !nation.IsAlive) return;
            BeginNationTurn(nation);
            AIController.TakeTurn(nation, this);
        }

        /// <summary>After every computer nation has moved: next turn, the player's land raises troops.</summary>
        public void StartNextTurn()
        {
            if (IsOver) return;
            Turn++;
            if (Player != null && Player.IsAlive)
            {
                int raised = BeginNationTurn(Player);
                AddLog($"Turn {Turn}. Your land raised {raised} new troops.");
            }
            Version++;
        }

        public bool CanAttack(Country from, Country to)
        {
            return !IsOver && from != null && to != null && from.Owner != to.Owner && !from.HasActed
                   && from.Troops >= 2 && from.IsNeighbor(to);
        }

        /// <summary>Attack with every troop but one. Returns true if the target was captured.</summary>
        public bool Attack(Country from, Country to) => from != null && Attack(from, to, from.Troops - 1);

        /// <summary>
        /// Attack with some of the troops (the rest stay home; at least one always stays).
        /// Returns true if the target was captured.
        /// </summary>
        public bool Attack(Country from, Country to, int attackers)
        {
            if (!CanAttack(from, to)) return false;

            attackers = Mathf.Clamp(attackers, 1, from.Troops - 1);
            bool sea = from.SeaNeighbors.Contains(to);
            var result = BattleResolver.Resolve(attackers, to.Troops, sea, Rng);
            var attackerNation = from.Owner;
            var defenderNation = to.Owner;
            bool involvesPlayer = attackerNation.IsPlayer || defenderNation.IsPlayer;

            from.Troops -= attackers;
            from.HasActed = true;

            if (result.AttackerWon)
            {
                to.Troops = result.AttackersLeft;
                to.HasActed = true; // troops that just marched in can't attack again this turn
                if (involvesPlayer)
                    AddLog($"{attackerNation.Name} captured {to.Name} from {defenderNation.Name} ({result.AttackersLeft} troops left).");
                Transfer(to, attackerNation);
            }
            else
            {
                to.Troops = result.DefendersLeft;
                if (involvesPlayer)
                    AddLog($"{attackerNation.Name}'s attack on {to.Name} failed. {defenderNation.Name} held with {result.DefendersLeft} troops.");
            }

            Version++;
            CheckForWinner();
            return result.AttackerWon;
        }

        public bool CanMove(Country from, Country to)
        {
            return !IsOver && from != null && to != null && from != to && from.Owner == to.Owner && !from.HasActed
                   && from.Troops >= 2 && from.IsNeighbor(to);
        }

        /// <summary>Move troops between two neighbouring territories of the same nation. Both then count as having acted.</summary>
        public void Move(Country from, Country to, int amount)
        {
            if (!CanMove(from, to)) return;
            amount = Mathf.Clamp(amount, 1, from.Troops - 1);
            from.Troops -= amount;
            to.Troops += amount;
            from.HasActed = true;
            to.HasActed = true;
            if (from.Owner.IsPlayer) AddLog($"Moved {amount} troops from {from.Name} to {to.Name}.");
            Version++;
        }

        private void Transfer(Country country, Nation newOwner)
        {
            var oldOwner = country.Owner;
            bool wasCapital = oldOwner.Homeland == country;
            Give(country, newOwner);

            // Capital taken: the rest of the nation surrenders, and half its troops desert.
            if (Settings.CapitalSurrender && wasCapital && oldOwner.IsAlive)
            {
                int surrendered = oldOwner.Territories.Count;
                foreach (var t in oldOwner.Territories.ToArray())
                {
                    Give(t, newOwner);
                    t.Troops = Mathf.Max(1, (t.Troops + 1) / 2);
                    t.HasActed = true;
                }
                if (oldOwner.IsPlayer || newOwner.IsPlayer || surrendered >= 5)
                    AddLog($"{oldOwner.Name}'s capital fell! {surrendered} more countries surrender to {newOwner.Name}.");
            }

            if (!oldOwner.IsAlive)
            {
                bool notable = oldOwner.IsPlayer || newOwner.IsPlayer || oldOwner.Homeland.Production >= 4;
                if (notable) AddLog($"{oldOwner.Name} has fallen to {newOwner.Name}!");
            }
        }

        private static void Give(Country country, Nation newOwner)
        {
            country.Owner.Territories.Remove(country);
            newOwner.Territories.Add(country);
            country.Owner = newOwner;
        }

        private void CheckForWinner()
        {
            if (IsOver) return;

            if (Player != null && !Player.IsAlive)
            {
                Outcome = WarOutcome.PlayerLost;
                AddLog("Your nation has fallen.");
                return;
            }

            var leader = Leader(includePlayer: true);
            if (leader == null || leader.Territories.Count < CountriesToWin) return;

            Winner = leader;
            if (Player != null) Outcome = leader.IsPlayer ? WarOutcome.PlayerWon : WarOutcome.PlayerLost;
            AddLog(leader.IsPlayer ? "The world is yours!" : $"{leader.Name} has conquered the world.");
        }

        /// <summary>The nation that owns the most countries.</summary>
        public Nation Leader(bool includePlayer)
        {
            Nation best = null;
            foreach (var n in Nations)
            {
                if (!n.IsAlive || (!includePlayer && n.IsPlayer)) continue;
                if (best == null || n.Territories.Count > best.Territories.Count) best = n;
            }
            return best;
        }

        public int AliveNationCount()
        {
            int count = 0;
            foreach (var n in Nations) if (n.IsAlive) count++;
            return count;
        }

        public void AddLog(string message)
        {
            Log.Add(message);
            if (Log.Count > 50) Log.RemoveAt(0);
        }
    }
}
