using UnityEngine;

namespace Wars
{
    public struct BattleResult
    {
        public bool AttackerWon;
        public int AttackersLeft;
        public int DefendersLeft;
    }

    /// <summary>
    /// Decides a battle. Each side's strength is its troops times a luck roll (75% to 125%);
    /// defenders get a bonus for holding the ground. The loser is wiped out (a defender keeps at least 1),
    /// and the winner loses troops in proportion to how close the fight was.
    /// </summary>
    public static class BattleResolver
    {
        public const float DefenseBonus = 1.2f;
        public const float SeaCrossingPenalty = 0.85f;

        public static BattleResult Resolve(int attackers, int defenders, bool acrossSea, System.Random rng)
        {
            float attack = attackers * Roll(rng) * (acrossSea ? SeaCrossingPenalty : 1f);
            float defend = Mathf.Max(0.5f, defenders * DefenseBonus * Roll(rng));

            if (attack > defend)
            {
                return new BattleResult
                {
                    AttackerWon = true,
                    AttackersLeft = Mathf.Max(1, Mathf.RoundToInt(attackers * (1f - defend / attack))),
                    DefendersLeft = 0,
                };
            }

            return new BattleResult
            {
                AttackerWon = false,
                AttackersLeft = 0,
                DefendersLeft = Mathf.Max(1, Mathf.RoundToInt(defenders * (1f - attack / defend))),
            };
        }

        /// <summary>Rough chance the attack wins, for the HUD and the AI (no randomness used).</summary>
        public static float EstimateOdds(int attackers, int defenders, bool acrossSea)
        {
            float ratio = attackers * (acrossSea ? SeaCrossingPenalty : 1f) / Mathf.Max(0.5f, defenders * DefenseBonus);
            // With both rolls in 0.75..1.25: ratio <= 0.6 never wins, >= 1.67 always wins.
            return Mathf.Clamp01(Mathf.InverseLerp(0.6f, 1.67f, ratio));
        }

        private static float Roll(System.Random rng) => 0.75f + (float)rng.NextDouble() * 0.5f;
    }
}
