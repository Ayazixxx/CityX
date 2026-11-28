using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE BASEBALL BAT'S SWINGS (docs/BAT_SWINGS.md; owner, 2026-11-27, with a recording of Saints Row The Third's bat: "it alternates directions and has a
    /// much better feeling of weight that ours, it also moves you forward with the legs animated properly ... try to replicate this whole swinging
    /// animation the best you can with our baseball bat", and "work on the grip too make sure he is gripping it properly and know that there are parts of
    /// it where he holds it in 1 hand for a bit"). Two swings, back and forth for as long as the clicks come: the swing, right to left out of a batter's
    /// coil, and the backswing, left to right, which ends in that coil.
    ///
    /// The BODY, both arms and the hands on the handle included, is a clip made in Blender (<see cref="BatMotion"/>, SourceArt/Bat): nothing here poses an
    /// arm. What the keys say is what the game and the clips must agree on, as with every attack: the timing, the step, the shoulders' turn at each
    /// moment, and about where the hands and the barrel are. Under the clip the arms are the carry's (<see cref="ArmsCarried"/>), so the clip takes the bat
    /// from where it is carried and gives it back there.
    /// </summary>
    public static partial class SwordStrikes
    {
        public const string BatSwingName = "bat_swing";
        public const string BatBackswingName = "bat_backswing";

        public const string BatSwingWalkName = "bat_swing_walk";
        public const string BatSwingRunName = "bat_swing_run";
        public const string BatBackswingWalkName = "bat_backswing_walk";

        /// <summary>The heavy: the owner's recorded baseball strike (2026-11-27).</summary>
        public const string BatHeavyName = "bat_heavy";

        /// <summary>A bat's own swing, standing or on the move.</summary>
        public static bool IsBat(SwordStrikeKind kind) =>
            BatStanding(kind) == SwordStrikeKind.BatSwing || BatStanding(kind) == SwordStrikeKind.BatBackswing || kind == SwordStrikeKind.BatHeavy;

        /// <summary>The bat's swing (right to left), at any pace.</summary>
        public static bool IsBatSwing(SwordStrikeKind kind) => BatStanding(kind) == SwordStrikeKind.BatSwing || kind == SwordStrikeKind.BatHeavy;

        // ---- swung on the move -------------------------------------------------------------------------------------------------------------------
        // Owner, 2026-11-27, of the standing swings' legs slid along by a body still going at its walk or its sprint: "the feet kind of glide across the
        // floor in some of those bat swing animations especially moving to swing hits ... it registers as if their legs are making them move instead
        // of gliding across the floor". A swing thrown on the move is the same swing, body and arms, over legs that stride the ground the body is
        // carried over: its own attack, with its own clip (SourceArt/Bat/bat_pose.py), told to the other players by its own name.

        /// <summary>A bat's swing thrown on the move: the body is carried on at the pace it came in at, on the clip's own striding legs.</summary>
        public static bool IsBatOnTheMove(SwordStrikeKind kind) =>
            kind == SwordStrikeKind.BatSwingWalk || kind == SwordStrikeKind.BatSwingRun || kind == SwordStrikeKind.BatBackswingWalk;

        /// <summary>The swing <paramref name="kind"/> is, thrown standing: its timing, its keys and its blow are that one's.</summary>
        public static SwordStrikeKind BatStanding(SwordStrikeKind kind)
        {
            switch (kind)
            {
                case SwordStrikeKind.BatSwingWalk:
                case SwordStrikeKind.BatSwingRun: return SwordStrikeKind.BatSwing;
                case SwordStrikeKind.BatBackswingWalk: return SwordStrikeKind.BatBackswing;
                default: return kind;
            }
        }

        /// <summary>A body coming in slower than this, m/s, swings standing: the swing's own step is as fast as that.</summary>
        public const float CarriedFromSpeed = 2.0f;

        /// <summary>From this pace, m/s, the swing's legs are the sprint's clip's; under it the walk's.</summary>
        public const float SprintLegsFromSpeed = 5.5f;

        /// <summary>The walk's and the sprint's pace on a body of the usual size, m/s (PlayerLocomotion.WalkSpeed, SprintSpeed), which the clips' strides are made for.</summary>
        public const float WalkPace = 4.0f;

        public const float SprintPace = 7.5f;

        /// <summary>
        /// The swing a body going at <paramref name="pace"/> m/s throws for <paramref name="standing"/>: that one under <see cref="CarriedFromSpeed"/>,
        /// its walking one over it, the sprinting one from <see cref="SprintLegsFromSpeed"/> (the backswing is only ever chained, at a walk at most).
        /// </summary>
        public static SwordStrikeKind BatAtPace(SwordStrikeKind standing, float pace)
        {
            if (pace < CarriedFromSpeed)
            {
                return standing;
            }
            if (standing == SwordStrikeKind.BatBackswing)
            {
                return SwordStrikeKind.BatBackswingWalk;
            }
            return pace >= SprintLegsFromSpeed ? SwordStrikeKind.BatSwingRun : SwordStrikeKind.BatSwingWalk;
        }

        /// <summary>The pace <paramref name="kind"/>'s striding legs are made for, m/s; the stride is drawn out or in for any other.</summary>
        public static float MadeForPace(SwordStrikeKind kind) => kind == SwordStrikeKind.BatSwingRun ? SprintPace : WalkPace;

        /// <summary>A swing thrown on the move goes this much faster than it came in as the blow lands (owner, 2026-11-27: "if you swing while moving it should get a little boost").</summary>
        public const float CarriedBoost = 0.25f;

        /// <summary>After the blow the pace a swing carried eases away over this long, seconds, unless the body's own feet have taken it up by then.</summary>
        public const float CarriedFadeSeconds = 1.0f;

        /// <summary>
        /// The pace a swing thrown on the move carries the body at <paramref name="seconds"/> in, as a share of the pace it came in at: that
        /// pace, <see cref="CarriedBoost"/> faster by the blow (<paramref name="contactSeconds"/>), easing away after it.
        /// </summary>
        public static float CarriedPaceShare(float contactSeconds, float seconds)
        {
            float into = Mathf.SmoothStep(0.0f, 1.0f, seconds / Mathf.Max(contactSeconds, 0.01f));
            float away = Mathf.SmoothStep(0.0f, 1.0f, (seconds - contactSeconds) / CarriedFadeSeconds);
            return (1.0f + CarriedBoost * into) * (1.0f - away);
        }

        /// <summary>
        /// How far that has carried the body by then, in seconds of the pace it came in at (<see cref="CarriedPaceShare"/> summed): what the
        /// clips' feet are planted for (bat_pose.py's seconds_worth: keep the two in step).
        /// </summary>
        public static float CarriedSecondsWorth(float contactSeconds, float seconds)
        {
            float contact = Mathf.Max(contactSeconds, 0.01f);
            if (seconds <= contact)
            {
                float u = Mathf.Clamp01(seconds / contact);
                return Mathf.Max(seconds, 0.0f) + CarriedBoost * contact * (u * u * u - u * u * u * u * 0.5f);
            }
            float v = Mathf.Clamp01((seconds - contact) / CarriedFadeSeconds);
            return contact * (1.0f + CarriedBoost * 0.5f) + (1.0f + CarriedBoost) * CarriedFadeSeconds * (v - v * v * v + v * v * v * v * 0.5f);
        }

        /// <summary>How far into its recovery a bat's swing may be chained, and the keys have the body again (SoulsAttack.ChainAt).</summary>
        public const float BatSwingChainAt = 0.325f;

        public const float BatBackswingChainAt = 0.34f;

        /// <summary>
        /// When the keys have the body again, seconds into a bat's swing (SoulsSwordCombat.TakesTheBody ends: its recovery's tail). Until then
        /// the swing's clip has the legs; after it they are the walk's or the run's if the body is moving.
        /// </summary>
        public static float KeysBackAt(SwordStrikeKind kind)
        {
            float end = ActiveEnd(kind);
            return Seconds(kind) * (end + (1.0f - end) * (IsBatSwing(kind) ? BatSwingChainAt : BatBackswingChainAt));
        }

        /// <summary>The bat's swings as full-body clips with both arms, in Resources (SourceArt/Bat/bat_build.py): one segment a swing.</summary>
        public const string BatMotionPath = "Bat/BatMotion";

        public static BakedMotion BatMotion => BakedMotion.Load(BatMotionPath);

        /// <summary>The swing's plane: round from behind the right shoulder, rising through the front at whoever is ahead, and on round to the left.</summary>
        public static readonly CutPlane BatForehand = new CutPlane(new Vector3(0.0f, 0.31f, 0.95f), new Vector3(-1.0f, -0.1f, 0.0f));

        /// <summary>The backswing's: its mirror.</summary>
        public static readonly CutPlane BatBackhand = new CutPlane(new Vector3(0.0f, 0.31f, 0.95f), new Vector3(1.0f, -0.1f, 0.0f));

        /// <summary>
        /// A two-handed attack's frame under a clip that has both arms: the body the attack's, the arms and the weapon as they are CARRIED. A two-handed
        /// weapon's carry is a pose laid on here, not the Animator's own arms, so that is what the clip fades in over and back out to.
        /// </summary>
        public static SwordFrame ArmsCarried(SwordFrame attack, in SwordFrame carry)
        {
            attack.Hand = carry.Hand;
            attack.Blade = carry.Blade;
            attack.Edge = carry.Edge;
            attack.ElbowOut = carry.ElbowOut;
            attack.ForearmAlign = carry.ForearmAlign;
            attack.FreeHandWeight = 0.0f;
            return attack;
        }

        private static Key[] BuildBatKeys(SwordStrikeKind kind)
        {
            Key carried = CarryKey2H;
            if (IsBatSwing(kind))
            {
                // THE SWING: the batter's coil, the chest turned right round to the right and the knees bent, the bat back over the right shoulder; the
                // hips unwind, the body rises and the barrel comes right round the right side and up through the front; on round to the left hip.
                CutPlane cut = BatForehand;
                Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.62f, 1.55f, 0.05f), cut, -140.0f, elbow: 0.55f, twist: 78.0f, hips: 34.0f,
                    lean: 6.0f, tilt: 4.0f, drop: 0.22f, lead: -1.0f, depth: 0.40f);
                Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(-0.05f, 1.40f, 0.80f), cut, 0.0f, elbow: 0.25f, twist: -12.0f, hips: -22.0f,
                    lean: 10.0f, tilt: 0.0f, drop: 0.06f, lead: -1.0f, depth: 0.65f, reach: 1.0f), new Vector3(0.62f, 1.55f, 0.45f), 30.0f);
                Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(-0.50f, 1.36f, 0.36f), cut, 140.0f, elbow: 0.40f, twist: -70.0f, hips: -38.0f,
                    lean: 12.0f, tilt: -4.0f, drop: 0.12f, lead: -1.0f, depth: 0.60f, reach: 0.6f);
                return WithinTheArm(Assemble(kind, carried, windup, contact, follow));
            }
            else
            {
                // THE BACKSWING: the bat taken round behind on the left, the body sunk over it; the right foot lunges through and the barrel comes up
                // through the front and on round to the right, into the swing's own coil.
                CutPlane cut = BatBackhand;
                Key windup = Pose(0.0f, Ease.Smooth, new Vector3(-0.50f, 1.45f, 0.10f), cut, -140.0f, elbow: -0.5f, twist: -78.0f, hips: -36.0f,
                    lean: 8.0f, tilt: -4.0f, drop: 0.24f, lead: 1.0f, depth: 0.40f);
                Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.12f, 1.40f, 0.80f), cut, 0.0f, elbow: 0.25f, twist: 14.0f, hips: 24.0f,
                    lean: 10.0f, tilt: 0.0f, drop: 0.06f, lead: 1.0f, depth: 0.70f, reach: 1.0f), new Vector3(-0.50f, 1.45f, 0.45f), -30.0f);
                Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.62f, 1.55f, 0.05f), cut, 140.0f, elbow: 0.55f, twist: 78.0f, hips: 34.0f,
                    lean: 6.0f, tilt: 4.0f, drop: 0.18f, lead: 1.0f, depth: 0.60f, reach: 0.6f);
                return WithinTheArm(Assemble(kind, carried, windup, contact, follow));
            }
        }
    }
}
