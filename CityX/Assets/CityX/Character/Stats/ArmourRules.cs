using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT STOPS A BLOW AGAINST WHAT GETS THROUGH (docs/ARMOUR.md). Armour (the Armor stat and the worn gear together), magic resistance and
    /// block chance are ratings, and the attacker's penetration is one too: A / (A + P + <see cref="HalfPoint"/>) of the blow is stopped. None
    /// of them has a cap (owner, 2026-12-15: "well shouldnt armor penetration be able to go higher than 50%? why are so many of these stats
    /// capped?"), yet none ever stops, or goes through, everything: two players who put as much into each settle just under half however high
    /// they climb, so a fight between equals still ends, and one who skimped on either feels it. My numbers.
    /// </summary>
    public static class ArmourRules
    {
        /// <summary>The rating that stops half of a blow nothing goes through.</summary>
        public const float HalfPoint = 100.0f;

        /// <summary>Everyone's chance to stop a blow outright while blocking, before any points (the owner: "it starts at a lower chance").</summary>
        public const float BaseBlockChance = 0.1f;

        /// <summary>What block chance creeps towards (owner, 2026-12-15: "why couldnt we make block chance go to 99? there would still be ways to counter").</summary>
        public const float MostBlockChance = 0.99f;

        /// <summary>The block rating everyone has: what comes to <see cref="BaseBlockChance"/>.</summary>
        private const float BaseBlockRating = HalfPoint * BaseBlockChance / (MostBlockChance - BaseBlockChance);

        /// <summary>
        /// The sledgehammer's weight goes through what is raised against it: this share of the target's armour and block rating counts for
        /// nothing, beside the wielder's own Armor Penetration (owner, 2026-11-06, asking how a hammer differs from a sword; my suggestion, which
        /// the owner said go to).
        /// </summary>
        public const float HammerPierce = 0.35f;

        /// <summary>The most penetration a blow may carry: far past any level, only there so that a broken number is none.</summary>
        private const float MostPenetration = 1.0e7f;

        /// <summary>Whether a weapon in hand is heavy enough to crush through armour (<see cref="HammerPierce"/>).</summary>
        public static bool Crushes(object weapon) => weapon is ISwordBlade blade && blade.IsHammer;

        /// <summary>
        /// The share of a blow <paramref name="rating"/> stops, against the blow's <paramref name="penetration"/> and, when it is
        /// <paramref name="crushing"/>, a hammer's weight.
        /// </summary>
        public static float Stopped(float rating, float penetration = 0.0f, bool crushing = false)
        {
            float left = rating * (crushing ? 1.0f - HammerPierce : 1.0f);
            return left <= 0.0f ? 0.0f : left / (left + Sane(penetration) + HalfPoint);
        }

        /// <summary>The whole chance to stop a blow outright while blocking with <paramref name="rating"/> of Block Chance, everyone's own included.</summary>
        public static float BlockChance(float rating, float penetration = 0.0f, bool crushing = false)
        {
            return MostBlockChance * Stopped(BaseBlockRating + Mathf.Max(0.0f, rating), penetration, crushing);
        }

        /// <summary>A penetration rating that can be reckoned with: none for a negative one or one that is no number.</summary>
        public static float Sane(float penetration) => penetration > 0.0f ? Mathf.Min(penetration, MostPenetration) : 0.0f;
    }
}
