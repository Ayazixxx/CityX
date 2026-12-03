using UnityEngine;

namespace CityX.Character
{
    /// <summary>A mind an enemy's level of detail asks (NpcDetail): whom he fights, and whether anything is under way that has to run every frame.</summary>
    public interface IDetailedMind
    {
        /// <summary>The living opponent he is after, or null.</summary>
        IOpponent Fighting { get; }

        /// <summary>He fights, reels, dashes, lies or falls: nothing that decides a blow or a fall is left out.</summary>
        bool Busy { get; }
    }

    /// <summary>
    /// What an enemy far off or out of sight may do less of (owner, 2026-12-03, asked whether they should get the cheaper treatment other players'
    /// bodies get: "lets do that why not make this game run as smoothly as possible"; docs/CROWD_TEST.md). The crowd's tiers (CrowdTiers), for a
    /// body THIS machine may be running: his blows come from his pose, so one who fights keeps the pose they need wherever he is, and one who
    /// fights a player, or has any player within reach, is always in full. Pure.
    /// </summary>
    public static class NpcDetailRules
    {
        /// <summary>With a player (this machine's or another's) this near him, metres, he is in full, whoever looks.</summary>
        public const float ReachOfAPlayer = CrowdTiers.FullWithin;

        /// <summary>This near the camera, metres, he is in full; further off his feet, fingers and coat hang as the clip has them.</summary>
        public const float FullWithin = 20.0f;

        /// <summary>
        /// Further off than this his small pieces (hair, shoes) cast no shadow; than <see cref="ShadowWithin"/>, nothing of him does. (The sun's shadows
        /// get coarser at 31 m and again at 91, PC_RPAsset's cascades; he is some 60 pixels tall on a 1600 line screen when his goes.)
        /// </summary>
        public const float WholeShadowWithin = 35.0f;

        public const float ShadowWithin = 70.0f;

        /// <summary>He has to go this much past each of them before he is thinned, so one walking along the line does not flicker, metres.</summary>
        public const float Slack = 4.0f;

        /// <summary>Off the screen this long before he is taken as unseen: a camera swinging past him changes nothing, seconds.</summary>
        public const float UnseenAfter = 0.5f;

        /// <summary>Unseen and calm, he thinks and steps in one frame of this many, for all the time since the last.</summary>
        public const int UnseenThinksEvery = 3;

        /// <summary>
        /// With another player's body this near him, metres, he steps in every frame all the same: their screen shows each step as it was taken
        /// here (NetworkedBodyMotion), and one frame of three would be a walk in hops. Further off a hop is a pixel of theirs.
        /// </summary>
        public const float OthersSeeWithin = 120.0f;

        /// <summary>How he stands to whoever looks and whoever he fights, this frame.</summary>
        public struct Look
        {
            /// <summary>From the camera (<see cref="Apparent"/>).</summary>
            public float Metres;

            /// <summary>How long he has been off the screen, seconds; 0 while he is on it.</summary>
            public float UnseenFor;

            public bool PlayerWithinReach;
            public bool FightsAPlayer;

            /// <summary><see cref="IDetailedMind.Busy"/>.</summary>
            public bool Busy;
        }

        public static CrowdTier Tier(CrowdTier now, in Look look)
        {
            if (look.FightsAPlayer || look.PlayerWithinReach)
            {
                return CrowdTier.Full;
            }
            if (look.UnseenFor >= UnseenAfter)
            {
                return look.Busy ? CrowdTier.Light : CrowdTier.Unseen;
            }
            return look.Metres <= FullWithin + (now == CrowdTier.Full ? Slack : 0.0f) ? CrowdTier.Full : CrowdTier.Light;
        }

        /// <summary>His shadow by how far off he is; a body in full (<paramref name="tier"/>) casts all of it however far.</summary>
        public static ShadowShare Shadow(ShadowShare now, CrowdTier tier, float metres)
        {
            if (tier == CrowdTier.Full || metres <= WholeShadowWithin + (now == ShadowShare.Whole ? Slack : 0.0f))
            {
                return ShadowShare.Whole;
            }
            return metres <= ShadowWithin + (now == ShadowShare.None ? 0.0f : Slack) ? ShadowShare.BigPieces : ShadowShare.None;
        }

        /// <summary>He thinks and steps in one frame of this many. <paramref name="othersNear"/>: another player is within <see cref="OthersSeeWithin"/>.</summary>
        public static int ThinksEvery(CrowdTier tier, bool othersNear) => tier == CrowdTier.Unseen && !othersNear ? UnseenThinksEvery : 1;

        /// <summary>
        /// How far off something <paramref name="metres"/> away looks, in the game's usual view: through a sight (a narrower view) it is as if nearer.
        /// </summary>
        public static float Apparent(float metres, float fieldOfView) =>
            metres * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(ThirdPersonCamera.DefaultFieldOfView * 0.5f * Mathf.Deg2Rad);
    }
}
