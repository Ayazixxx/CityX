using CityX.Items;

namespace CityX.Character
{
    /// <summary>Which way a duelist fights (<see cref="DuelistStyle"/>): set on the enemy's brain by its builder.</summary>
    public enum DuelistStyleKind
    {
        /// <summary>The swordsman's: a measured duel behind a guard.</summary>
        Swordsman,

        /// <summary>Crazy Guy's: the kitchen knife's.</summary>
        Knife,

        /// <summary>The chain's: a chain's length off, and now and then down out of the air.</summary>
        Chain,
    }

    /// <summary>
    /// HOW A DUELIST FIGHTS: the numbers <see cref="DuelistMind"/> fights by. The swordsman's are the mind's own constants, as they have always been.
    ///
    /// THE KNIFE'S (owner, 2026-11-16, of Crazy Guy: "make him wield a kitchen knife and utilize its advantages"; docs/KNIFE.md): the knife is quick
    /// and light, a little short in reach, its slashes stagger no one, its guard is thin, and its backstab is the biggest of any weapon (3x,
    /// Backstab.KnifeMultiplier). So he fights close and fast: in tight, flurries of two to four quick cuts with short pauses, hardly ever a guard
    /// (dashing instead, more often), taking the target's back when he has a clear shot at it (<see cref="FlanksForBackstab"/>; owner, 2026-11-17:
    /// "only goes for that when he has a clear shot"), cutting the moment he is behind it, and when a slow blow comes, dashing round it rather than
    /// away (<see cref="DashesRound"/>). Some of the time he dashes past the target's side and cuts from behind it (<see cref="DashPastChance"/>; owner,
    /// 2026-12-02: "maybe they try to dash passed and catch the opponent of guard"). Now and then the icepick stab (its heavy).
    ///
    /// THE CHAIN'S (owner, 2026-12-02: "make chain users use jump attacks"; docs/CHAIN.md): the longest reach of the melee weapons, no guard and no
    /// heavy. So he keeps a chain's length off, lashes whoever is inside it, and now and then jumps in at one a little outside it and brings the
    /// chain down on them out of the air (<see cref="LeapInChance"/>).
    /// </summary>
    public sealed class DuelistStyle
    {
        public float EngageMetres;
        public float StrikeMetres;
        public float SprintBeyondMetres;
        public float CircleMin;
        public float CircleMax;
        public float AttackCooldownMin;
        public float AttackCooldownMax;
        public float BackOffSeconds;
        public float PressSeconds;
        public float GuardStanceChance;
        public float DodgeChance;
        public float HeavyChance;
        public float IntoGuardChance;
        public float DashWhenHitChance;
        public float DashOutChance;
        public float DashInPerSecond;

        /// <summary>A chain is one cut and this many more, chosen between the two (both inclusive).</summary>
        public int ExtraCutsMin;

        public int ExtraCutsMax;

        /// <summary>
        /// With a clear shot at the target's back (already round past its side, <see cref="DuelistMind.ClearShotDegrees"/>) he steps round to it,
        /// and he cuts the moment he is behind it (a backstab). In front of it he fights it face on.
        /// </summary>
        public bool FlanksForBackstab;

        /// <summary>Out of a slow blow he dashes round the target, toward its back, instead of away.</summary>
        public bool DashesRound;

        /// <summary>
        /// His pause over, he steps in to cut instead of circling until the target comes into reach (the swordsman waits for it: a duel; a knife
        /// presses).
        /// </summary>
        public bool StepsInToCut;

        /// <summary>
        /// A spell of circling is one he would jump in from this often, decided as it begins (as the guard stance is): the blow brought down out of the
        /// air at one a little outside his reach. The chain's own air attack; 0 for anyone else.
        /// </summary>
        public float LeapInChance;

        /// <summary>He jumps in from no further off than this, metres: the blow still reaches one who stands still.</summary>
        public float LeapMetres;

        /// <summary>
        /// A spell is one he would dash past the target in this often, decided as it begins: past its side to its back, and a cut at once. Taken only
        /// from close in front of it and with the stamina for both (<see cref="DuelistMind.PassFromMetres"/>).
        /// </summary>
        public float DashPastChance;

        /// <summary>He does not dash past again within this, seconds: a surprise, not his way of fighting.</summary>
        public float DashPastEverySeconds;

        public static readonly DuelistStyle Swordsman = new DuelistStyle
        {
            EngageMetres = DuelistMind.EngageMetres,
            StrikeMetres = DuelistMind.StrikeMetres,
            SprintBeyondMetres = DuelistMind.SprintBeyondMetres,
            CircleMin = DuelistMind.CircleMin,
            CircleMax = DuelistMind.CircleMax,
            AttackCooldownMin = DuelistMind.AttackCooldownMin,
            AttackCooldownMax = DuelistMind.AttackCooldownMax,
            BackOffSeconds = DuelistMind.BackOffSeconds,
            PressSeconds = DuelistMind.PressSeconds,
            GuardStanceChance = DuelistMind.GuardStanceChance,
            DodgeChance = DuelistMind.DodgeChance,
            HeavyChance = DuelistMind.HeavyChance,
            IntoGuardChance = DuelistMind.IntoGuardChance,
            DashWhenHitChance = DuelistMind.DashWhenHitChance,
            DashOutChance = DuelistMind.DashOutChance,
            DashInPerSecond = DuelistMind.DashInPerSecond,
            ExtraCutsMin = 0,
            ExtraCutsMax = 1,
        };

        public static readonly DuelistStyle Knife = new DuelistStyle
        {
            EngageMetres = 2.6f,
            StrikeMetres = DuelistMind.StrikeMetres * KnifeRules.ReachShare,
            SprintBeyondMetres = 5.0f,
            CircleMin = 0.6f,
            CircleMax = 1.4f,
            AttackCooldownMin = 0.35f,
            AttackCooldownMax = 0.9f,
            BackOffSeconds = 0.4f,
            PressSeconds = DuelistMind.PressSeconds / KnifeRules.SwingSpeed,
            GuardStanceChance = 0.05f,
            DodgeChance = 0.7f,
            HeavyChance = 0.2f,
            IntoGuardChance = 0.1f,
            DashWhenHitChance = 0.5f,
            DashOutChance = 0.6f,
            DashInPerSecond = 0.8f,
            ExtraCutsMin = 1,
            ExtraCutsMax = 3,
            FlanksForBackstab = true,
            DashesRound = true,
            StepsInToCut = true,
            DashPastChance = 0.35f,
            DashPastEverySeconds = 6.0f,
        };

        public static readonly DuelistStyle Chain = new DuelistStyle
        {
            EngageMetres = 4.5f,
            StrikeMetres = DuelistMind.StrikeMetres * ChainRules.ReachShare,
            SprintBeyondMetres = DuelistMind.SprintBeyondMetres,
            CircleMin = DuelistMind.CircleMin,
            CircleMax = DuelistMind.CircleMax,
            AttackCooldownMin = DuelistMind.AttackCooldownMin,
            AttackCooldownMax = DuelistMind.AttackCooldownMax,
            BackOffSeconds = DuelistMind.BackOffSeconds,
            PressSeconds = DuelistMind.PressSeconds,
            DodgeChance = DuelistMind.DodgeChance,
            DashWhenHitChance = DuelistMind.DashWhenHitChance,
            DashOutChance = DuelistMind.DashOutChance,
            ExtraCutsMin = 0,
            ExtraCutsMax = 1,
            LeapInChance = 0.5f,
            LeapMetres = 5.6f,
        };

        /// <summary>
        /// BARE FISTS: a hobo with no weapon left (owner, 2026-12-02: weapons can be traded off him; docs/HOBO_TALK.md). Their reach is short
        /// (MeleeAttacker.FistReachMetres and the step into the blow), so he comes in to punch, two to four of the chain, guarding now and then.
        /// </summary>
        public static readonly DuelistStyle Fists = new DuelistStyle
        {
            EngageMetres = 2.6f,
            StrikeMetres = 1.7f,
            SprintBeyondMetres = 6.0f,
            CircleMin = 0.8f,
            CircleMax = 1.8f,
            AttackCooldownMin = 0.6f,
            AttackCooldownMax = 1.5f,
            BackOffSeconds = 0.5f,
            PressSeconds = 0.35f,
            GuardStanceChance = 0.3f,
            DodgeChance = 0.2f,
            HeavyChance = 0.15f,
            IntoGuardChance = 0.2f,
            DashWhenHitChance = 0.2f,
            DashOutChance = 0.2f,
            DashInPerSecond = 0.2f,
            ExtraCutsMin = 1,
            ExtraCutsMax = 3,
            StepsInToCut = true,
        };

        public static DuelistStyle For(DuelistStyleKind kind) =>
            kind == DuelistStyleKind.Knife ? Knife : kind == DuelistStyleKind.Chain ? Chain : Swordsman;

        /// <summary>How the weapon in his hand (an item's id) is fought with: a knife and a chain each their own way, anything else the swordsman's.</summary>
        public static DuelistStyle ForWeapon(string itemId)
        {
            switch (itemId)
            {
                case ItemRegistry.KitchenKnife:
                case ItemRegistry.ButterKnife:
                case ItemRegistry.PlasticFork:
                case ItemRegistry.PlasticSpoon:
                case ItemRegistry.PlasticKnife:
                    return Knife;
                case ItemRegistry.Chain:
                    return Chain;
                default:
                    return Swordsman;
            }
        }

        /// <summary>A copy to change a number of (the styles themselves are shared by everyone who fights by them): for a test or the tournament.</summary>
        public DuelistStyle Copy() => (DuelistStyle)MemberwiseClone();
    }
}
