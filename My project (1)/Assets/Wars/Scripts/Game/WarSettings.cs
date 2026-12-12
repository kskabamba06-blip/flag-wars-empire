using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Tuning for one war. WarGame shows these in the Inspector; the defaults were picked by
    /// simulating many all-AI wars on the real map (see README "Balance").
    /// </summary>
    [System.Serializable]
    public class WarSettings
    {
        [Tooltip("Share of all countries a nation must own to win (0.5 = half the world).")]
        [Range(0.1f, 1f)]
        public float DominationShare = 0.5f;

        [Tooltip("Capturing a nation's capital makes the whole nation surrender to you (and losing yours ends your game).")]
        public bool CapitalSurrender = true;

        [Tooltip("0 = a different war every game.")]
        public int RandomSeed = 0;

        [Header("Computer nations")]
        [Tooltip("For this many turns no computer nation attacks you, so you can get started. 0 = no peace.")]
        [Min(0)]
        public int PeaceTurns = 3;

        [Tooltip("Lowest and highest caution a computer nation can roll. It only attacks when its army is at least this many times the defenders (after the defence bonus). Lower = braver.")]
        public float AiCautionMin = 1.1f;
        public float AiCautionMax = 1.5f;

        [Tooltip("When attacking from an ordinary territory, keep this share of the strongest other enemy neighbour's army at home.")]
        [Range(0f, 1f)]
        public float AiGarrison = 0.15f;

        [Tooltip("When attacking from a capital, keep this share of the strongest other enemy neighbour's army at home. " +
                 "Used by computer nations once they own 2+ countries, and always by your Auto turn.")]
        [Range(0f, 2f)]
        public float AiCapitalGuard = 1f;

        [Tooltip("Extra pull computer nations feel toward attacking you (0 = you're treated like anyone else).")]
        public float AiFocusOnPlayer = 0f;

        public WarSettings Clone() => (WarSettings)MemberwiseClone();
    }
}
