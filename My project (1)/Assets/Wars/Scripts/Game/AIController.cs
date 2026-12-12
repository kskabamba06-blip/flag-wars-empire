using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Plays one turn for a computer nation (and for the player's "Auto turn" button):
    /// 1) attack neighbours where the odds beat its caution, keeping some troops home
    ///    (more in the capital, since losing it means surrender), and go for enemy capitals,
    /// 2) pull troops into a threatened capital,
    /// 3) march spare troops from safe inland territories toward the front line.
    /// </summary>
    public static class AIController
    {
        public static void TakeTurn(Nation nation, WarState war)
        {
            Attack(nation, war);
            if (!nation.IsAlive || war.IsOver) return;
            GuardCapital(nation, war);
            Reinforce(nation, war);
        }

        private static void Attack(Nation nation, WarState war)
        {
            var settings = war.Settings;

            // Strongest territories go first.
            var order = nation.Territories.OrderByDescending(t => t.Troops).ToList();
            foreach (var from in order)
            {
                if (war.IsOver || !nation.IsAlive) return;
                if (from.Owner != nation || from.HasActed || from.Troops < 3) continue;
                bool guardCapital = from == nation.Homeland && GuardsCapital(nation, settings);

                Country best = null;
                int bestArmy = 0;
                float bestScore = 0f;
                foreach (var target in from.Neighbors)
                {
                    if (target.Owner == nation) continue;
                    if (target.Owner.IsPlayer && war.IsPlayerAtPeace) continue;

                    // Keep enough troops home to put off the other enemies next door.
                    int threat = 0;
                    foreach (var other in from.Neighbors)
                        if (other.Owner != nation && other != target && other.Troops > threat) threat = other.Troops;
                    float share = guardCapital ? settings.AiCapitalGuard : settings.AiGarrison;
                    int keep = Mathf.Max(1, Mathf.CeilToInt(threat * share));
                    int army = from.Troops - keep;
                    if (army < 2) continue;

                    bool sea = from.SeaNeighbors.Contains(target);
                    float ratio = army * (sea ? BattleResolver.SeaCrossingPenalty : 1f)
                                  / (target.Troops * BattleResolver.DefenseBonus);
                    if (ratio < nation.Caution) continue;

                    // Prefer sure wins, rich land, enemy capitals, and finishing off weak nations.
                    float odds = BattleResolver.EstimateOdds(army, target.Troops, sea);
                    float score = odds * 10f + target.Production;
                    if (settings.CapitalSurrender && war.IsCapital(target))
                        score += 3f + Mathf.Min(10, target.Owner.Territories.Count);
                    if (target.Owner.Territories.Count <= 2) score += 2f;
                    if (target.Owner.IsPlayer) score += settings.AiFocusOnPlayer;
                    if (score > bestScore) { bestScore = score; best = target; bestArmy = army; }
                }

                if (best != null) war.Attack(from, best, bestArmy);
            }
        }

        // Which capitals keep the bigger guard (AiCapitalGuard x the strongest enemy next door) when attacking:
        // - a computer nation's capital once it holds other countries together. A one-country computer nation keeps only
        //   the normal garrison, or almost nobody would attack at the start and the war would stall.
        // - always the player's (Auto turn): the player moves first, so every computer nation gets a shot at it
        //   before the player's next turn, and losing it loses the game.
        private static bool GuardsCapital(Nation nation, WarSettings settings)
        {
            if (nation.IsPlayer) return settings.CapitalSurrender || nation.Territories.Count == 1;
            return settings.CapitalSurrender && nation.Territories.Count > 1;
        }

        // If enemies next to the capital outnumber it, bring in troops from the territories around it.
        private static void GuardCapital(Nation nation, WarState war)
        {
            if (!war.Settings.CapitalSurrender || nation.Territories.Count < 2) return;
            var capital = nation.Homeland;
            if (capital == null || capital.Owner != nation) return;

            int threat = 0;
            foreach (var n in capital.Neighbors)
                if (n.Owner != nation && n.Troops > threat) threat = n.Troops;
            if (threat * war.Settings.AiCapitalGuard <= capital.Troops) return;

            foreach (var n in capital.Neighbors)
            {
                if (n.Owner != nation || n.HasActed || n.Troops < 2) continue;
                // Pulling troops off a front leaves that territory open, so only take what it can spare.
                int localThreat = 0;
                foreach (var m in n.Neighbors)
                    if (m.Owner != nation && m.Troops > localThreat) localThreat = m.Troops;
                int spare = n.Troops - Mathf.Max(1, Mathf.CeilToInt(localThreat * war.Settings.AiGarrison));
                if (spare >= 1) war.Move(n, capital, spare);
                if (capital.Troops >= threat * war.Settings.AiCapitalGuard) return;
            }
        }

        private static void Reinforce(Nation nation, WarState war)
        {
            // Distance (in steps through our own land) from each territory to the front line.
            var distance = new Dictionary<Country, int>();
            var queue = new Queue<Country>();
            foreach (var t in nation.Territories)
            {
                if (t.BordersEnemy) { distance[t] = 0; queue.Enqueue(t); }
            }
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var n in c.Neighbors)
                {
                    if (n.Owner != nation || distance.ContainsKey(n)) continue;
                    distance[n] = distance[c] + 1;
                    queue.Enqueue(n);
                }
            }

            foreach (var from in nation.Territories.ToList())
            {
                if (from.HasActed || from.Troops < 2 || from.BordersEnemy) continue;
                if (!distance.TryGetValue(from, out int d)) continue; // cut off from the front

                Country step = null;
                foreach (var n in from.Neighbors)
                {
                    if (n.Owner == nation && distance.TryGetValue(n, out int nd) && nd < d) { step = n; break; }
                }
                if (step != null) war.Move(from, step, from.Troops - 1);
            }
        }
    }
}
