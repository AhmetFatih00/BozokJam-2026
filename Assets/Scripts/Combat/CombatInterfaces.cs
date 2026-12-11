using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Combat
{
    public struct DamageInfo
    {
        public float Amount;
        public Vector2 Knockback;
        public Faction SourceFaction;
        public GameObject Source;
        public bool ReducesHumanity;
        public float HumanityLoss;

        public DamageInfo(
            float amount,
            Vector2 knockback,
            Faction sourceFaction,
            GameObject source,
            bool reducesHumanity = false,
            float humanityLoss = 0f)
        {
            Amount = amount;
            Knockback = knockback;
            SourceFaction = sourceFaction;
            Source = source;
            ReducesHumanity = reducesHumanity;
            HumanityLoss = humanityLoss;
        }
    }

    public interface IDamageable
    {
        Faction Faction { get; }
        bool IsAlive { get; }
        void TakeDamage(DamageInfo info);
    }

    public static class FactionUtility
    {
        public static bool AreHostile(Faction a, Faction b)
        {
            if (a == Faction.Neutral || b == Faction.Neutral) return false;
            if (a == b) return false;

            if (a == Faction.KnightAndAllies)
            {
                return b == Faction.KingsArmy || b == Faction.Betrayers;
            }

            if (b == Faction.KnightAndAllies)
            {
                return a == Faction.KingsArmy || a == Faction.Betrayers;
            }

            // KingsArmy and Betrayers do not fight each other
            return false;
        }
    }
}
