using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The sword attacks: five with a one-handed sword, five with a two-handed one, and each hold's running attack (the first light of a
    /// body that is sprinting).
    /// </summary>
    public enum SwordStrikeKind
    {
        /// <summary>One-handed: a horizontal slash, right to left, at chest height (the owner's choice for the first attack).</summary>
        Slash1H,

        /// <summary>One-handed: the backhand that follows, a diagonal cut from the upper left down to the right.</summary>
        Cut1H,

        /// <summary>
        /// The knife's heavy: the ICEPICK STAB. The knife spun upside down in the fist as the hand is raised above the head, then driven down
        /// in front (owner, 2026-11-15). Named a thrust for the network's sake: the name is what travels.
        /// </summary>
        Thrust1H,

        /// <summary>One-handed heavy: an overhead cut from behind the head, down the middle.</summary>
        Overhead1H,

        /// <summary>Two-handed: the finisher, a wide diagonal from over the right shoulder down to the lower left, with a long step.</summary>
        Cut2H,

        /// <summary>Two-handed: the flat BACKHAND, left to right at chest height, the right foot passing forward (the second light).</summary>
        Reverse2H,

        /// <summary>Two-handed: the flat FOREHAND, right to left at chest height, the whole body turning through it (the first light).</summary>
        Sweep2H,

        /// <summary>Two-handed heavy: the overhead slam, a long hold at the top then everything into the floor.</summary>
        Slam2H,

        /// <summary>One-handed: the last of the three lights, a big diagonal from over the right shoulder down to the lower left, the whole body stepping through it.</summary>
        Finisher1H,

        /// <summary>Two-handed, a hammer's third light: raised overhead and smashed straight down the middle (owner, 2026-11-05, the sledgehammer).</summary>
        Smash2H,

        /// <summary>One-handed, at a sprint: the running attack, the diagonal cut brought down with the run behind it (the legs run on under it).</summary>
        Run1H,

        /// <summary>Two-handed, at a sprint: the running attack.</summary>
        Run2H,

        /// <summary>The spear's first light (docs/SPEAR.md): a quick jab straight out from the hip, side on.</summary>
        SpearJab,

        /// <summary>The spear's second light: a thrust on a higher line, at the neck.</summary>
        SpearThrust,

        /// <summary>The spear's third light, the chain's end: drawn right back and driven out in a long lunge.</summary>
        SpearLunge,

        /// <summary>The spear's heavy: wound back on the right and swung level round the front, the whole shaft's reach.</summary>
        SpearSweep,

        /// <summary>The spear at a sprint: the lunge driven in with the run behind it.</summary>
        SpearRun,

        /// <summary>The bo staff's first light (docs/BO_STAFF.md): a chop from over the right shoulder down across the front.</summary>
        StaffChop,

        /// <summary>The staff's second light: a level backhand swept flat round the front at the middle.</summary>
        StaffSweep,

        /// <summary>The staff's third light, the chain's end: a rising blow from low on the right up past the left shoulder.</summary>
        StaffRising,

        /// <summary>The staff's heavy: wound right round to the right, held, and let go flat round the front with the whole body.</summary>
        StaffSpin,

        /// <summary>The chain's first light (docs/CHAIN.md): lashed from over the right shoulder down across the front to the lower left.</summary>
        ChainLash,

        /// <summary>The chain's second light: the backhand, from over the left shoulder down to the lower right. The two alternate for as long as the clicks come.</summary>
        ChainBackhand,

        /// <summary>The chain swung in the air: the body arched back, then jack-knifed and the chain brought straight down ahead.</summary>
        ChainAir,

        /// <summary>The chain on someone lying on the ground: raised straight up and whipped down onto them.</summary>
        ChainGround,

        /// <summary>The baseball bat's swing (docs/BAT_SWINGS.md): right to left out of a batter's coil, the left hand letting go after it.</summary>
        BatSwing,

        /// <summary>The bat's backswing: left to right, ending in the swing's coil. The two alternate for as long as the clicks come.</summary>
        BatBackswing,

        /// <summary>The bat's swing thrown at a walk: the same swing over legs that stride on (SwordStrikes.IsBatOnTheMove).</summary>
        BatSwingWalk,

        /// <summary>The bat's swing thrown at a sprint.</summary>
        BatSwingRun,

        /// <summary>The bat's backswing with the body still carried on by the swing before it.</summary>
        BatBackswingWalk,

        /// <summary>The bat's heavy: the owner's recorded baseball strike (SourceArt/Bat/bat_heavy_read.py).</summary>
        BatHeavy,
    }

    /// <summary>
    /// What the sword arm, the torso, the hips, the feet and the free hand are doing at one moment, in terms that do not depend on the rig:
    /// where the sword hand is relative to its shoulder (body axes, arm lengths), which way the blade points and which way its edge faces (body
    /// axes), how the shoulders and the hips are turned, the lean and tilt, how far the hips sink, the stance the feet stand in, and where the
    /// other hand is when it is not on the grip.
    /// </summary>
    public struct SwordFrame
    {
        /// <summary>Anything to apply at all.</summary>
        public bool Active;

        /// <summary>0 = the animation's own arm and torso, 1 = this pose.</summary>
        public float Weight;

        /// <summary>The sword (right) hand's offset from the right shoulder: x to the body's right, y up, z forward, in arm lengths (shoulder to wrist).</summary>
        public Vector3 Hand;

        /// <summary>The blade's direction, hilt to tip, in the body's axes (unit).</summary>
        public Vector3 Blade;

        /// <summary>The way the cutting edge faces, perpendicular to the blade, in the body's axes (unit). It leads every cut.</summary>
        public Vector3 Edge;

        /// <summary>How far the sword arm's elbow is pushed out to the side rather than hanging down (0 to 1); below 0, across the chest instead (a backhand, to -1).</summary>
        public float ElbowOut;

        /// <summary>The SHOULDERS' turn about the vertical, degrees, positive to the body's right (the hips' share included).</summary>
        public float TwistDegrees;

        /// <summary>The HIPS' turn about the vertical, degrees, positive to the right: they lead a cut and the shoulders follow.</summary>
        public float HipTwistDegrees;

        /// <summary>The torso's lean forward, degrees (negative leans back).</summary>
        public float LeanDegrees;

        /// <summary>The torso's sideways tilt, degrees, positive dropping the right shoulder.</summary>
        public float TiltDegrees;

        /// <summary>How far the hips sink toward the ground, metres: the legs bend to keep the feet planted.</summary>
        public float HipDrop;

        /// <summary>Which foot leads the stance: -1 the left foot forward, 1 the right, 0 square (see <see cref="SwordFootwork"/>).</summary>
        public float StanceLead;

        /// <summary>How far apart the feet are front to back, in leg lengths (hip to ankle): a lunge opens it.</summary>
        public float StanceDepth;

        /// <summary>0 to 1: how much the feet stand in the stance and step (SwordFootwork) rather than following the walk clip.</summary>
        public float Footwork;

        /// <summary>Which feet may set off on a new step at this moment.</summary>
        public FootSteps Steps;

        /// <summary>True when the free hand is on the grip too (the support hand follows the sword); false and it is placed by <see cref="FreeHand"/>.</summary>
        public bool TwoHanded;

        /// <summary>The free (left) hand's offset from the left shoulder, same units as <see cref="Hand"/> (x toward the body's middle); only with a one-handed sword.</summary>
        public Vector3 FreeHand;

        public float FreeElbowOut;

        /// <summary>0 to 1: how much the free hand is placed at all (0 leaves it to the walk clip: the carry).</summary>
        public float FreeHandWeight;

        /// <summary>0 to 1: how far through the cut it is (1 at the contact), for effects.</summary>
        public float Reach;

        /// <summary>0 to 1: how much the elbow is placed so the forearm runs straight into the hand (no bent wrist) rather than where the key bows it. The held stances (carry, ready, guard) use it; the cuts keep their authored elbows.</summary>
        public float ForearmAlign;

        /// <summary>
        /// How far a one-handed sword hand may roll round the handle to keep its wrist within a wrist's bend, degrees
        /// (PlayerLocomotion.WithinAWristsBend); 0, not at all (every pose but an attack's). Set by <see cref="SwordStrikes.WristRollDegrees"/>.
        /// </summary>
        public float WristRollDegrees;

        /// <summary>0 to 1: how far a one-handed sword arm's elbow goes where the forearm runs easily into the hand (SwordElbow) rather than where <see cref="ElbowOut"/> bows it. An attack's.</summary>
        public float ElbowFindsTheGrip;

        /// <summary>
        /// 0 to 1: how far the arm keeps to the body's own axes under an attack's clip instead of turning with the clip's shoulders
        /// (PlayerLocomotion.ArmAxesUnderTheClip). A spear's thrust: turned with shoulders that lead or trail the keys' own turn, a point
        /// 1.75 m out swings a foot to the side on its way to the target.
        /// </summary>
        public float HoldsItsLine;
    }

    /// <summary>
    /// PROCEDURAL SWORD ATTACKS. Each attack is a handful of keyframes of the SWORD (where the hand is, which way the blade points, which way the
    /// edge faces) and the BODY (shoulders, hips, lean, the stance of the feet), joined the way a good sword animation is built:
    ///
    ///  * a WIND-UP that eases into a short HOLD at the top (the anticipation);
    ///  * a STRIKE that accelerates all the way into the contact, so the blade is at its fastest the moment it lands, along an ARC;
    ///  * a FOLLOW-THROUGH that carries the blade on at the same speed and decelerates (no dead stop at the contact: the strike and the
    ///    follow-through sweep the blade at the same average rate, so its speed is continuous where they meet), then a slower RECOVERY;
    ///  * the HIPS LEAD and the shoulders follow (the kinetic chain: hips wind up and unwind first), the body leans into the cut and sinks;
    ///  * the FEET take a stance and STEP into the cut (the stance opens, SwordFootwork steps the feet to it), the swordsman's advancing step;
    ///  * the EDGE LEADS: a cut's blade turns within one PLANE (<see cref="CutPlane"/>), and the edge is the plane's tangent, so the cutting side
    ///    (the spike sword's spikes) is always the side that arrives.
    ///
    /// (Owner, 2026-10-16: "my character holds and swings the sword awkwardly ... make the character is not turned in any awkward way and make
    /// sure his feet dont lock up during combat animations while moving", "i like the two handed horizontal slashes of this linked game", and
    /// "use the spikesword as guide ... the side with the spikes" should be hitting the enemy.) The two-handed light chain is two flat slashes,
    /// forehand then backhand, then the diagonal finisher.
    ///
    /// The keys are written as POINTS in the body's own standing frame (metres: x right, y up from the ground, z forward), turned into offsets
    /// from the turned shoulder here, so a key reads as "the hands at the right of the chest" rather than as arm-length arithmetic.
    ///
    /// Pure data and maths (no scene): the paths can be tested, and PlayerLocomotion only has to put the hand where a frame says, point the
    /// blade the way it says (two-bone IK on the arm, then the wrist), and turn the hips and spine.
    /// </summary>
    public static partial class SwordStrikes
    {
        public const string Slash1HName = "sword1h_slash";
        public const string Cut1HName = "sword1h_cut";
        public const string Thrust1HName = "sword1h_thrust";
        public const string Overhead1HName = "sword1h_overhead";
        public const string Finisher1HName = "sword1h_finisher";
        public const string Cut2HName = "sword2h_cut";
        public const string Reverse2HName = "sword2h_reverse";
        public const string Sweep2HName = "sword2h_sweep";
        public const string Slam2HName = "sword2h_slam";
        public const string Smash2HName = "sword2h_smash";
        public const string Run1HName = "sword1h_run";
        public const string Run2HName = "sword2h_run";
        public const string SpearJabName = "spear_jab";
        public const string SpearThrustName = "spear_thrust";
        public const string SpearLungeName = "spear_lunge";
        public const string SpearSweepName = "spear_sweep";
        public const string SpearRunName = "spear_run";

        /// <summary>The held guard poses, played as states so another player's copy raises the same guard.</summary>
        public const string Guard1HName = "sword1h_guard";

        public const string Guard2HName = "sword2h_guard";

        /// <summary>The parry flourish: a held guard snapped forward for a moment when it catches a blow in its first instant.</summary>
        public const string ParryName = "sword_parry";

        /// <summary>
        /// THE REBOUND (owner, 2026-10-17: "implement a stagger system for if you swing at a block"): a blade that struck a guard is thrown
        /// back off it -- the sword arm knocked up and back past the shoulder, the shoulders turned open and the body leaning away -- held a
        /// moment wide open, then gathered back into the ready stance. Played on the attacker for as long as SoulsSwordCombat stuns it, and
        /// announced by name like a swing, so other players see whose blow bounced.
        /// </summary>
        public const string Rebound1HName = "sword1h_rebound";

        public const string Rebound2HName = "sword2h_rebound";

        /// <summary>How long the rebound takes, seconds: thrown back, held open, gathered back.</summary>
        public const float ReboundSeconds = 0.6f;

        public static string ReboundName(bool oneHanded) => oneHanded ? Rebound1HName : Rebound2HName;

        /// <summary>True for a rebound state name, with which hold it is.</summary>
        public static bool TryGetRebound(string animation, out bool oneHanded)
        {
            oneHanded = animation == Rebound1HName;
            return animation == Rebound1HName || animation == Rebound2HName;
        }

        public static readonly SwordStrikeKind[] All =
        {
            SwordStrikeKind.Slash1H, SwordStrikeKind.Cut1H, SwordStrikeKind.Thrust1H, SwordStrikeKind.Overhead1H,
            SwordStrikeKind.Cut2H, SwordStrikeKind.Reverse2H, SwordStrikeKind.Sweep2H, SwordStrikeKind.Slam2H, SwordStrikeKind.Finisher1H,
            SwordStrikeKind.Smash2H, SwordStrikeKind.Run1H, SwordStrikeKind.Run2H,
            SwordStrikeKind.SpearJab, SwordStrikeKind.SpearThrust, SwordStrikeKind.SpearLunge, SwordStrikeKind.SpearSweep, SwordStrikeKind.SpearRun,
            SwordStrikeKind.StaffChop, SwordStrikeKind.StaffSweep, SwordStrikeKind.StaffRising, SwordStrikeKind.StaffSpin,
            SwordStrikeKind.ChainLash, SwordStrikeKind.ChainBackhand, SwordStrikeKind.ChainAir, SwordStrikeKind.ChainGround,
            SwordStrikeKind.BatSwing, SwordStrikeKind.BatBackswing,
            SwordStrikeKind.BatSwingWalk, SwordStrikeKind.BatSwingRun, SwordStrikeKind.BatBackswingWalk, SwordStrikeKind.BatHeavy,
        };

        public static bool TryGet(string animation, out SwordStrikeKind kind)
        {
            switch (animation)
            {
                case Slash1HName: kind = SwordStrikeKind.Slash1H; return true;
                case Cut1HName: kind = SwordStrikeKind.Cut1H; return true;
                case Thrust1HName: kind = SwordStrikeKind.Thrust1H; return true;
                case Overhead1HName: kind = SwordStrikeKind.Overhead1H; return true;
                case Finisher1HName: kind = SwordStrikeKind.Finisher1H; return true;
                case Cut2HName: kind = SwordStrikeKind.Cut2H; return true;
                case Reverse2HName: kind = SwordStrikeKind.Reverse2H; return true;
                case Sweep2HName: kind = SwordStrikeKind.Sweep2H; return true;
                case Slam2HName: kind = SwordStrikeKind.Slam2H; return true;
                case Smash2HName: kind = SwordStrikeKind.Smash2H; return true;
                case Run1HName: kind = SwordStrikeKind.Run1H; return true;
                case Run2HName: kind = SwordStrikeKind.Run2H; return true;
                case SpearJabName: kind = SwordStrikeKind.SpearJab; return true;
                case SpearThrustName: kind = SwordStrikeKind.SpearThrust; return true;
                case SpearLungeName: kind = SwordStrikeKind.SpearLunge; return true;
                case SpearSweepName: kind = SwordStrikeKind.SpearSweep; return true;
                case SpearRunName: kind = SwordStrikeKind.SpearRun; return true;
                case StaffChopName: kind = SwordStrikeKind.StaffChop; return true;
                case StaffSweepName: kind = SwordStrikeKind.StaffSweep; return true;
                case StaffRisingName: kind = SwordStrikeKind.StaffRising; return true;
                case StaffSpinName: kind = SwordStrikeKind.StaffSpin; return true;
                case ChainLashName: kind = SwordStrikeKind.ChainLash; return true;
                case ChainBackhandName: kind = SwordStrikeKind.ChainBackhand; return true;
                case ChainAirName: kind = SwordStrikeKind.ChainAir; return true;
                case ChainGroundName: kind = SwordStrikeKind.ChainGround; return true;
                case BatSwingName: kind = SwordStrikeKind.BatSwing; return true;
                case BatBackswingName: kind = SwordStrikeKind.BatBackswing; return true;
                case BatSwingWalkName: kind = SwordStrikeKind.BatSwingWalk; return true;
                case BatSwingRunName: kind = SwordStrikeKind.BatSwingRun; return true;
                case BatBackswingWalkName: kind = SwordStrikeKind.BatBackswingWalk; return true;
                case BatHeavyName: kind = SwordStrikeKind.BatHeavy; return true;
                default: kind = SwordStrikeKind.Slash1H; return false;
            }
        }

        /// <summary>True for a guard state name, with which hold it is.</summary>
        public static bool TryGetGuard(string animation, out bool oneHanded)
        {
            oneHanded = animation == Guard1HName;
            return animation == Guard1HName || animation == Guard2HName;
        }

        /// <summary>A strike, a guard or the parry: anything this plays instead of the Animator.</summary>
        public static bool Has(string animation) => TryGet(animation, out _) || TryGetGuard(animation, out _) || animation == ParryName
            || TryGetRebound(animation, out _);

        public static string NameOf(SwordStrikeKind kind)
        {
            switch (kind)
            {
                case SwordStrikeKind.Slash1H: return Slash1HName;
                case SwordStrikeKind.Cut1H: return Cut1HName;
                case SwordStrikeKind.Thrust1H: return Thrust1HName;
                case SwordStrikeKind.Overhead1H: return Overhead1HName;
                case SwordStrikeKind.Finisher1H: return Finisher1HName;
                case SwordStrikeKind.Cut2H: return Cut2HName;
                case SwordStrikeKind.Reverse2H: return Reverse2HName;
                case SwordStrikeKind.Sweep2H: return Sweep2HName;
                case SwordStrikeKind.Smash2H: return Smash2HName;
                case SwordStrikeKind.Run1H: return Run1HName;
                case SwordStrikeKind.Run2H: return Run2HName;
                case SwordStrikeKind.SpearJab: return SpearJabName;
                case SwordStrikeKind.SpearThrust: return SpearThrustName;
                case SwordStrikeKind.SpearLunge: return SpearLungeName;
                case SwordStrikeKind.SpearSweep: return SpearSweepName;
                case SwordStrikeKind.SpearRun: return SpearRunName;
                case SwordStrikeKind.StaffChop: return StaffChopName;
                case SwordStrikeKind.StaffSweep: return StaffSweepName;
                case SwordStrikeKind.StaffRising: return StaffRisingName;
                case SwordStrikeKind.StaffSpin: return StaffSpinName;
                case SwordStrikeKind.ChainLash: return ChainLashName;
                case SwordStrikeKind.ChainBackhand: return ChainBackhandName;
                case SwordStrikeKind.ChainAir: return ChainAirName;
                case SwordStrikeKind.ChainGround: return ChainGroundName;
                case SwordStrikeKind.BatSwing: return BatSwingName;
                case SwordStrikeKind.BatBackswing: return BatBackswingName;
                case SwordStrikeKind.BatSwingWalk: return BatSwingWalkName;
                case SwordStrikeKind.BatSwingRun: return BatSwingRunName;
                case SwordStrikeKind.BatBackswingWalk: return BatBackswingWalkName;
                case SwordStrikeKind.BatHeavy: return BatHeavyName;
                default: return Slam2HName;
            }
        }

        public static string GuardName(bool oneHanded) => oneHanded ? Guard1HName : Guard2HName;

        public static bool IsOneHanded(SwordStrikeKind kind)
        {
            return kind == SwordStrikeKind.Slash1H || kind == SwordStrikeKind.Cut1H
                || kind == SwordStrikeKind.Thrust1H || kind == SwordStrikeKind.Overhead1H || kind == SwordStrikeKind.Finisher1H
                || kind == SwordStrikeKind.Run1H || IsChain(kind);
        }

        public static bool IsHeavy(SwordStrikeKind kind) => kind == SwordStrikeKind.Overhead1H || kind == SwordStrikeKind.Slam2H || kind == SwordStrikeKind.SpearSweep
            || kind == SwordStrikeKind.StaffSpin || kind == SwordStrikeKind.BatHeavy;

        /// <summary>A spear's attack (docs/SPEAR.md): thrusts, and the heavy's sweep. Held in both hands when the other is free, as the two-handed attacks are.</summary>
        public static bool IsSpear(SwordStrikeKind kind) => kind >= SwordStrikeKind.SpearJab && kind <= SwordStrikeKind.SpearRun;

        /// <summary>The swing is heard as a heavy one: the heavies, and a chain's finisher.</summary>
        public static bool SoundsHeavy(SwordStrikeKind kind) =>
            IsHeavy(kind) || kind == SwordStrikeKind.Finisher1H || kind == SwordStrikeKind.Run1H || kind == SwordStrikeKind.Run2H
            || kind == SwordStrikeKind.SpearLunge || kind == SwordStrikeKind.SpearRun
            || kind == SwordStrikeKind.StaffRising;

        /// <summary>
        /// THE PHASES OF AN ATTACK, in seconds (owner, 2026-10-23: "attacks should have clear anticipation -> acceleration -> impact -> recovery.
        /// Light attacks feel snappy; heavy ones feel powerful. Avoid floaty or weightless swings"): the WIND-UP (the anticipation), a HOLD at
        /// the top (a light's is a few frames, so the click is answered at once; a heavy's a real pause, the telegraph), the STRIKE (accelerating
        /// all the way into the contact), the FOLLOW-THROUGH (the blade carrying on past the target, losing its speed), the SETTLE (the
        /// follow-through's pose held a moment: the weight of the blade arriving, as an animator holds the frame after a blow) and the RECOVERY
        /// to the ready stance (a heavy's overshoots it and settles back, like a weight coming to rest). The keys' times come from these, so an
        /// attack is tuned here in seconds, and the game's own windows (SoulsAttack.FromStrike) follow.
        /// </summary>
        public readonly struct StrikeTiming
        {
            public readonly float WindUp, Hold, Strike, Follow, Settle, Recover;

            public StrikeTiming(float windUp, float hold, float strike, float follow, float settle, float recover)
            {
                WindUp = windUp;
                Hold = hold;
                Strike = strike;
                Follow = follow;
                Settle = settle;
                Recover = recover;
            }

            /// <summary>Seconds from the start to the contact: how long a click takes to land.</summary>
            public float Contact => WindUp + Hold + Strike;

            public float Total => Contact + Follow + Settle + Recover;
        }

        // The follow-through's seconds are its degrees over the strike's rate (see BuildKeys), so the blade carries its speed through the
        // contact. A light lands about 0.4 s after the click and a two-handed one nearer half a second: a wind-up an opponent can read
        // (2026-11-13; it was 0.3 s). A heavy is held at the top for a third of a second and lands in 0.8-1.0 s. The clips are made to
        // these numbers (SourceArt/SwordMoves/sword_moves_pose.py): change one, change the other.
        public static StrikeTiming TimingOf(SwordStrikeKind kind)
        {
            switch (kind)
            {
                case SwordStrikeKind.Slash1H: return new StrikeTiming(0.22f, 0.06f, 0.12f, 0.05f, 0.12f, 0.24f);
                case SwordStrikeKind.Cut1H: return new StrikeTiming(0.20f, 0.05f, 0.12f, 0.06f, 0.10f, 0.24f);
                // The knife's stab: raised (and the knife spun over) quickly, held up a beat where it can be seen coming, driven down.
                case SwordStrikeKind.Thrust1H: return new StrikeTiming(0.26f, 0.10f, 0.10f, 0.06f, 0.08f, 0.30f);
                // The blade is in the ground and the body stays down over it a quarter of a second before it rises (the reference holds it longer still).
                case SwordStrikeKind.Overhead1H: return new StrikeTiming(0.34f, 0.30f, 0.13f, 0.12f, 0.26f, 0.34f);
                // The chain's end: a bigger wind-up the target can see coming, the blow's pose held, and a long recovery in which the fighter is open.
                case SwordStrikeKind.Finisher1H: return new StrikeTiming(0.30f, 0.12f, 0.13f, 0.10f, 0.12f, 0.55f);
                case SwordStrikeKind.Cut2H: return new StrikeTiming(0.30f, 0.10f, 0.15f, 0.115f, 0.08f, 0.32f);
                case SwordStrikeKind.Reverse2H: return new StrikeTiming(0.24f, 0.06f, 0.14f, 0.12f, 0.06f, 0.26f);
                case SwordStrikeKind.Sweep2H: return new StrikeTiming(0.26f, 0.07f, 0.14f, 0.13f, 0.07f, 0.27f);
                // The running attacks: the chain's last cut brought down on the run, quicker up (the run is the wind-up) and with a long
                // recovery, in which the runner cannot attack again.
                case SwordStrikeKind.Run1H: return new StrikeTiming(0.24f, 0.06f, 0.13f, 0.05f, 0.15f, 0.40f);
                case SwordStrikeKind.Run2H: return new StrikeTiming(0.26f, 0.07f, 0.15f, 0.115f, 0.10f, 0.42f);
                // A light, so no long hold, but with a hammer's weight: a higher wind-up than the diagonal, and a longer recovery once it lands.
                case SwordStrikeKind.Smash2H: return new StrikeTiming(0.28f, 0.08f, 0.13f, 0.11f, 0.09f, 0.34f);
                // THE SPEAR (docs/SPEAR.md): thrusts are quicker out and back than cuts (a jab lands a third of a second after the click, a sword's light 0.4)
                // and stop where they land; the chain's lunge is drawn right back first and leaves the fighter stretched out and open; the
                // sweep is the heavy, held wound up for a third of a second.
                case SwordStrikeKind.SpearJab: return new StrikeTiming(0.20f, 0.04f, 0.09f, 0.04f, 0.06f, 0.20f);
                case SwordStrikeKind.SpearThrust: return new StrikeTiming(0.20f, 0.05f, 0.10f, 0.04f, 0.07f, 0.22f);
                case SwordStrikeKind.SpearLunge: return new StrikeTiming(0.28f, 0.12f, 0.11f, 0.05f, 0.14f, 0.50f);
                case SwordStrikeKind.SpearRun: return new StrikeTiming(0.20f, 0.06f, 0.11f, 0.05f, 0.14f, 0.42f);
                case SwordStrikeKind.SpearSweep: return new StrikeTiming(0.38f, 0.32f, 0.15f, 0.13f, 0.14f, 0.40f);
                // THE BO STAFF (docs/BO_STAFF.md): swung from the hips like the two-handed blades, a little quicker than a greatsword (a pole is lighter); the chain's
                // rising blow is wound low and held a beat; the heavy is held wound up a third of a second, the tell.
                case SwordStrikeKind.StaffChop: return new StrikeTiming(0.24f, 0.06f, 0.13f, 0.10f, 0.07f, 0.26f);
                case SwordStrikeKind.StaffSweep: return new StrikeTiming(0.24f, 0.06f, 0.14f, 0.13f, 0.07f, 0.28f);
                case SwordStrikeKind.StaffRising: return new StrikeTiming(0.28f, 0.08f, 0.14f, 0.12f, 0.10f, 0.50f);
                case SwordStrikeKind.StaffSpin: return new StrikeTiming(0.40f, 0.30f, 0.16f, 0.15f, 0.14f, 0.40f);
                // THE CHAIN (docs/CHAIN.md): the two lashes are quick up and long through, a little quicker than a one-handed sword's cuts (the reference's swings
                // come one after another); the one in the air is quicker still (a jump is short); the one onto a body on the ground is raised and held a beat.
                // The clips are made to these (SourceArt/Chain/chain_pose.py).
                case SwordStrikeKind.ChainLash: return new StrikeTiming(0.20f, 0.05f, 0.12f, 0.08f, 0.10f, 0.25f);
                case SwordStrikeKind.ChainBackhand: return new StrikeTiming(0.20f, 0.05f, 0.12f, 0.08f, 0.10f, 0.25f);
                case SwordStrikeKind.ChainAir: return new StrikeTiming(0.19f, 0.05f, 0.11f, 0.08f, 0.10f, 0.20f);
                case SwordStrikeKind.ChainGround: return new StrikeTiming(0.26f, 0.08f, 0.12f, 0.10f, 0.16f, 0.30f);
                // THE BAT (docs/BAT_SWINGS.md): quick into the coil and through (the recording's swings land a quarter of a second after they start), then a long
                // follow-through held: the swing's at the left hip before the bat is let fall back, the backswing's in the coil the next swing goes from.
                // The clips are made to these (SourceArt/Bat/bat_pose.py).
                case SwordStrikeKind.BatSwing:
                case SwordStrikeKind.BatSwingWalk:
                case SwordStrikeKind.BatSwingRun: return new StrikeTiming(0.20f, 0.04f, 0.11f, 0.11f, 0.16f, 0.40f);
                case SwordStrikeKind.BatBackswing:
                case SwordStrikeKind.BatBackswingWalk: return new StrikeTiming(0.20f, 0.04f, 0.11f, 0.12f, 0.15f, 0.36f);
                // The heavy, the owner's recorded strike (2026-11-27): into his stance, the front leg lifted and held coiled there (the heavy's pause
                // at the top, its tell), the stride and the bat level through the front 0.93 s in, the finish over the left shoulder held, back to the carry.
                case SwordStrikeKind.BatHeavy: return new StrikeTiming(0.45f, 0.35f, 0.13f, 0.56f, 0.20f, 0.35f);
                default: return new StrikeTiming(0.42f, 0.38f, 0.16f, 0.13f, 0.18f, 0.38f);
            }
        }

        /// <summary>The blade is live from this far into the strike (0-1) -- once it is moving in earnest -- to this far into the follow-through.</summary>
        public const float LiveFromStrikeShare = 0.25f;

        public const float LiveToFollowShare = 0.7f;

        /// <summary>How long the whole attack takes, seconds: wind-up, hold, strike, follow-through, settle and recovery.</summary>
        public static float Seconds(SwordStrikeKind kind) => TimingOf(kind).Total;

        /// <summary>Where in the attack (0-1) the strike leaves the hold: the blade starts to move in earnest, and the swing is heard.</summary>
        public static float StrikeStart(SwordStrikeKind kind)
        {
            StrikeTiming t = TimingOf(kind);
            return (t.WindUp + t.Hold) / t.Total;
        }

        /// <summary>Where in the attack (0-1) the blade becomes dangerous: a quarter of the way into the strike.</summary>
        public static float ActiveStart(SwordStrikeKind kind)
        {
            StrikeTiming t = TimingOf(kind);
            return (t.WindUp + t.Hold + t.Strike * LiveFromStrikeShare) / t.Total;
        }

        /// <summary>Where in the attack (0-1) the blade stops being dangerous: into the follow-through, before it has slowed.</summary>
        public static float ActiveEnd(SwordStrikeKind kind)
        {
            StrikeTiming t = TimingOf(kind);
            return (t.Contact + t.Follow * LiveToFollowShare) / t.Total;
        }

        /// <summary>How long the wrist takes to give, or to firm up for the blade's live window, seconds.</summary>
        public const float WristGivesOverSeconds = 0.06f;

        /// <summary>
        /// While the blade can hit, how far the hand may roll round the handle, degrees: enough to take the worst out of the wrist a backhand
        /// bends (a single-edged sword in a fist whose knuckles face its edge), little enough that the edge still leads (owner, 2026-10-16).
        /// </summary>
        public const float MostLiveWristRollDegrees = 40.0f;

        /// <summary>
        /// How far a one-handed hand may roll round the handle to keep a wrist's bend <paramref name="progress"/> into an attack (0-1), degrees:
        /// <see cref="MostLiveWristRollDegrees"/> while the blade can hit, and as far as it needs outside that, eased between them over
        /// <see cref="WristGivesOverSeconds"/>. The second cut's hand had folded back on the wrist (owner, 2026-11-14: "the arm bends strangly").
        /// </summary>
        public static float WristRollDegrees(SwordStrikeKind kind, float progress)
        {
            if (StrikesTheGround(kind))
            {
                return 0.0f;   // the blade held in the ground: the wrist holds firm (a roll would sink the tip)
            }
            float ramp = WristGivesOverSeconds / Mathf.Max(Seconds(kind), 1e-3f);
            float before = 1.0f - Mathf.InverseLerp(ActiveStart(kind) - ramp, ActiveStart(kind), progress);
            float after = Mathf.InverseLerp(ActiveEnd(kind), ActiveEnd(kind) + ramp, progress);
            return Mathf.Lerp(MostLiveWristRollDegrees, 180.0f, Mathf.SmoothStep(0.0f, 1.0f, Mathf.Max(before, after)));
        }

        /// <summary>The moment of contact (0-1): the end of the strike, where the blade is fastest and the reach is 1.</summary>
        public static float ContactFraction(SwordStrikeKind kind)
        {
            StrikeTiming t = TimingOf(kind);
            return t.Contact / t.Total;
        }

        // ---- the attacks' full-body clips -------------------------------------------------------------------------------------------------

        /// <summary>
        /// The attacks as full-body clips, in Resources (docs/SWORD_FULL_BODY.md): one segment an attack, named as the attack is
        /// (<see cref="NameOf"/>), made in Blender to <see cref="TimingOf"/>'s seconds and <see cref="StepMetres"/>' stride. An attack with no
        /// segment is posed from its keys (<see cref="Evaluate"/>), as every attack is under its clip.
        /// </summary>
        public const string MotionPath = "Swords/SwordMotion";

        public static BakedMotion Motion => BakedMotion.Load(MotionPath);

        /// <summary>
        /// The one-handed attacks whose SWORD ARM is posed in Blender too (SourceArt/SwordMoves/sword_arms_1h.py): the same body, with the arm,
        /// the forearm and the hand, laid over the arm the keys pose (PlayerLocomotion.ApplyBakedPose). Owner, 2026-11-15, after the arm worked
        /// out from the keys ended the cuts with the forearm turned over and the fingers facing back: "ITS JUST A DIAGONAL SLASH HOW FUCKING
        /// HARD IS THAT". The sword stays in its own hold: the arm was posed holding it so.
        /// </summary>
        public const string ArmMotionPath = "Swords/SwordMotion1H";

        public static BakedMotion ArmMotion => BakedMotion.Load(ArmMotionPath);

        /// <summary>The clip <paramref name="kind"/> plays: the one with its sword arm, if it has one, else its body's.</summary>
        public static BakedMotion MotionFor(SwordStrikeKind kind)
        {
            if (IsChain(kind))
            {
                return ChainMotion;
            }
            if (IsBat(kind))
            {
                return BatMotion;
            }
            BakedMotion arms = ArmMotion;
            return arms != null && arms.HasSegment(NameOf(kind)) ? arms : Motion;
        }

        /// <summary>Whether <paramref name="kind"/> has a full-body clip.</summary>
        public static bool HasClip(SwordStrikeKind kind)
        {
            BakedMotion motion = MotionFor(kind);
            return motion != null && motion.HasSegment(NameOf(kind));
        }

        /// <summary>
        /// How far an attack thrown STANDING steps the body, metres: the stride its clip's feet are planted for. A body the keys are
        /// moving is not stepped at all: the keys carry it, at its full pace (owner, 2026-11-13: "You should be able to move freely with
        /// zero slowdown"), and its legs are its walk's or its run's. The running attack is only ever thrown on the run: no step.
        /// </summary>
        public static float StepMetres(SwordStrikeKind kind)
        {
            switch (kind)
            {
                case SwordStrikeKind.Run1H:
                case SwordStrikeKind.Run2H:
                case SwordStrikeKind.BatSwingWalk:
                case SwordStrikeKind.BatSwingRun:
                case SwordStrikeKind.BatBackswingWalk:
                case SwordStrikeKind.BatHeavy:
                case SwordStrikeKind.ChainAir:
                case SwordStrikeKind.SpearRun: return 0.0f;
                case SwordStrikeKind.ChainLash: return 0.45f;
                case SwordStrikeKind.ChainBackhand: return 0.40f;
                case SwordStrikeKind.ChainGround: return 0.20f;
                case SwordStrikeKind.BatSwing: return 0.50f;
                case SwordStrikeKind.BatBackswing: return 0.65f;
                case SwordStrikeKind.SpearJab: return 0.30f;
                case SwordStrikeKind.SpearThrust: return 0.40f;
                case SwordStrikeKind.SpearLunge: return 0.80f;
                case SwordStrikeKind.SpearSweep: return 0.45f;
                case SwordStrikeKind.StaffChop: return 0.40f;
                case SwordStrikeKind.StaffSweep: return 0.40f;
                case SwordStrikeKind.StaffRising: return 0.50f;
                case SwordStrikeKind.StaffSpin: return 0.55f;
                case SwordStrikeKind.Slash1H: return 0.45f;
                case SwordStrikeKind.Cut1H: return 0.50f;
                case SwordStrikeKind.Finisher1H: return 0.55f;
                case SwordStrikeKind.Overhead1H: return 0.50f;
                case SwordStrikeKind.Thrust1H: return 0.60f;
                case SwordStrikeKind.Sweep2H: return 0.45f;
                case SwordStrikeKind.Reverse2H: return 0.50f;
                case SwordStrikeKind.Cut2H: return 0.55f;
                case SwordStrikeKind.Smash2H: return 0.40f;
                default: return 0.50f;
            }
        }

        /// <summary>The step starts this far into the startup: the wind-up's first half stands still.</summary>
        public const float StepStartShare = 0.5f;

        /// <summary>
        /// How much of its step (0-1) a swing has taken <paramref name="elapsedSeconds"/> in: from halfway through its startup to the end of
        /// its live window, eased off the mark and into the landing, so the body surges into the cut.
        /// </summary>
        public static float StepShare(float startupSeconds, float windowSeconds, float elapsedSeconds) =>
            Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(startupSeconds * StepStartShare, windowSeconds, elapsedSeconds));

        /// <summary>How far <paramref name="kind"/>'s clip has had the body stepped <paramref name="seconds"/> into it, metres.</summary>
        public static float Stepped(SwordStrikeKind kind, float seconds)
        {
            if (IsBatOnTheMove(kind))
            {
                return MadeForPace(kind) * SteppedInSecondsWorth(KeysBackAt(kind), seconds);
            }
            float total = Seconds(kind);
            return StepMetres(kind) * StepShare(total * ActiveStart(kind), total * ActiveEnd(kind), seconds);
        }

        // ---- into the ground -------------------------------------------------------------------------------------------------------------------

        /// <summary>The blow is driven into the ground and throws sparks from where its tip strikes: the one-handed heavy (owner, 2026-11-13).</summary>
        public static bool StrikesTheGround(SwordStrikeKind kind) => kind == SwordStrikeKind.Overhead1H;

        /// <summary>The sparks fly this long after the contact, seconds: the blade is posed after the attack's clock has moved, so a frame on it is where it struck.</summary>
        public const float GroundStrikeLagSeconds = 0.02f;

        /// <summary>When <paramref name="kind"/>'s blade strikes the ground, seconds into it.</summary>
        public static float GroundStrikeSeconds(SwordStrikeKind kind) => TimingOf(kind).Contact + GroundStrikeLagSeconds;

        /// <summary>A tip further than this above the ground has not struck it, metres: a short blade (a knife) swung from a body that is running, say.</summary>
        public const float GroundStrikeReach = 0.35f;

        // ---- the reverse grip -----------------------------------------------------------------------------------------------------------------
        // Owner, 2026-11-15: the knife's heavy is "a downward stab motion holding the knife upside down", and "make the flip to upside down
        // quick and natural". The knife spins half a turn in the fist (ISwordBlade.HoldReversed) inside the fast part of the raise, where the
        // eye is following the arm, in about a tenth of a second, easing out a little past upside down and settling back as a spun thing does;
        // it spins back once the stab has landed and the arm is coming down. The keys are written for the knife's own hold (the hand as it
        // holds it either way), so the pose turns the hand as it would anyway and the spin shows inside it.

        /// <summary>How long the knife takes to spin over in the fist, seconds on the attack's clock (a knife swings KnifeRules.SwingSpeed faster).</summary>
        public const float GripFlipSeconds = 0.12f;

        /// <summary>The spin starts this far into the wind-up, seconds: once the hand is under way (started sooner, it spun at the hip, pointing back, before the arm rose).</summary>
        public const float GripFlipFromSeconds = 0.08f;

        /// <summary>How far past upside down the spin goes before it settles, as an ease-out-back's pull (1: about 5%, 9 degrees).</summary>
        private const float GripFlipPull = 1.0f;

        /// <summary>The share of the stab's wind-up the hand takes to come up from wherever it was: snatched up, so the spin happens in the raise and the fist is at the top for the hold.</summary>
        public const float StabTakeoverShareOfWindUp = 0.6f;

        /// <summary>
        /// How long <paramref name="kind"/> takes over from the pose the body is in (the carry, the last attack's recovery), seconds: across
        /// its wind-up and hold, so the body is wholly in it as the strike leaves; the knife's stab in part of its wind-up. Taken over across
        /// the whole hold, the fist was still at the face when the stab came down, and the knife spun over by the thigh before the arm rose.
        /// </summary>
        public static float TakeoverSeconds(SwordStrikeKind kind)
        {
            StrikeTiming timing = TimingOf(kind);
            return ReversesGrip(kind) ? timing.WindUp * StabTakeoverShareOfWindUp : timing.WindUp + timing.Hold;
        }

        /// <summary>The attack is made with the knife upside down in the fist (the icepick stab).</summary>
        public static bool ReversesGrip(SwordStrikeKind kind) => kind == SwordStrikeKind.Thrust1H;

        /// <summary>
        /// How far the knife has spun into the reverse grip <paramref name="seconds"/> into <paramref name="kind"/> (on its own clock): 0 in
        /// its own hold, 1 upside down, a little over 1 as the spin settles. Over in the wind-up; spun back in the recovery.
        /// </summary>
        public static float GripFlip(SwordStrikeKind kind, float seconds)
        {
            if (!ReversesGrip(kind))
            {
                return 0.0f;
            }
            StrikeTiming timing = TimingOf(kind);
            float over = SpinEase((seconds - GripFlipFromSeconds) / GripFlipSeconds);
            float back = SpinEase((seconds - (timing.Contact + timing.Follow + timing.Settle)) / GripFlipSeconds);
            return over - back;
        }

        /// <summary>Fast off the mark, a touch past the end and back (an ease-out-back): a flick, not a turn.</summary>
        private static float SpinEase(float u)
        {
            if (u <= 0.0f)
            {
                return 0.0f;
            }
            if (u >= 1.0f)
            {
                return 1.0f;
            }
            float v = u - 1.0f;
            return 1.0f + (GripFlipPull + 1.0f) * v * v * v + GripFlipPull * v * v;
        }

        /// <summary>
        /// Which way the knife itself points <paramref name="t01"/> into <paramref name="kind"/> (body axes): the frame's blade, turned by the
        /// spin in the fist. Upside down, the hold's blade points the other way about (the keys say where the hand holds it).
        /// </summary>
        public static Vector3 HeldBladeAt(SwordStrikeKind kind, float t01)
        {
            SwordFrame frame = Evaluate(kind, t01);
            float spin = GripFlip(kind, Mathf.Clamp01(t01) * Seconds(kind)) * Mathf.PI;
            return (Mathf.Cos(spin) * frame.Blade + Mathf.Sin(spin) * frame.Edge).normalized;
        }

        // ---- on the move ------------------------------------------------------------------------------------------------------------------------
        // Owner, 2026-11-13: "You need to have the sword movements conserve momentum and move freely while attacking. It feels bad right
        // now because you are slowed down every time you attack. You should be able to move freely with zero slowdown"; and, earlier the
        // same day, "if you are sprinting it does a different attack". An attack takes nothing from the body's movement: the keys walk,
        // sprint and steer it through every swing as if no sword were swung, its legs are its walk's or its run's, and the attack is the
        // arms and the torso over them (docs/SWORD_MOMENTUM.md). The first light of a body that is sprinting is the running attack.

        /// <summary>Going forward at least this fast, m/s (a sprint is 7.5, a walk 4), the first light is the running attack.</summary>
        public const float RunOpenerFromSpeed = 5.8f;

        /// <summary>The first light for a body going forward at <paramref name="forwardSpeed"/> m/s: the chain's first cut, or at a sprint the running attack.</summary>
        public static SwordStrikeKind OpenerFor(bool oneHanded, float forwardSpeed)
        {
            if (forwardSpeed >= RunOpenerFromSpeed)
            {
                return oneHanded ? SwordStrikeKind.Run1H : SwordStrikeKind.Run2H;
            }
            return oneHanded ? SwordStrikeKind.Slash1H : SwordStrikeKind.Sweep2H;
        }

        /// <summary>
        /// The body's own speed over the ground, m/s, between which an attack's clip gives the legs back to the walk: under the first
        /// the body is standing (the clip's stride, the attack's step), over the second it is on the move (the walk's or the run's legs,
        /// no step), and between the two the legs are mixed.
        /// </summary>
        public const float LegsStandBelowSpeed = 0.4f;

        public const float LegsWalkFromSpeed = 1.6f;

        /// <summary>
        /// How much of an attack's clip the LEGS take, 0 to 1, for a body going at <paramref name="ownSpeed"/> m/s by its own movement (not
        /// counting the attack's step), <paramref name="seconds"/> into it: all of it standing, none of it on the move. The running attack's legs are always the run's.
        /// </summary>
        public static float ClipLegs(SwordStrikeKind kind, float ownSpeed, float seconds = 0.0f)
        {
            // (In the air there is no walk to give the legs to; and a bat's swing has the whole body, however it came in, until the keys have
            // it again: SoulsSwordCombat.TakesTheBody. From then its legs are the walk's or the run's if it is moving, as any attack's.)
            return IsRunningAttack(kind) ? 0.0f : kind == SwordStrikeKind.ChainAir || (IsBat(kind) && kind != SwordStrikeKind.BatHeavy && seconds < KeysBackAt(kind))
                ? 1.0f : StandingShare(ownSpeed);   // (the heavy does not take the body: its legs are its clip's only standing)
        }

        /// <summary>The first light of a body that is sprinting: thrown only on the run, so its legs are never its clip's.</summary>
        public static bool IsRunningAttack(SwordStrikeKind kind) => kind == SwordStrikeKind.Run1H || kind == SwordStrikeKind.Run2H || kind == SwordStrikeKind.SpearRun;

        /// <summary>How far a body going at <paramref name="ownSpeed"/> m/s by its own movement counts as standing, 0 to 1: what an attack's own step and its clip's legs are scaled by.</summary>
        public static float StandingShare(float ownSpeed) => 1.0f - Mathf.InverseLerp(LegsStandBelowSpeed, LegsWalkFromSpeed, ownSpeed);

        // ---- the body the keys are written against -------------------------------------------------------------------------------------

        /// <summary>Shoulder to wrist, metres: the unit of the hand offsets.</summary>
        public static readonly float ArmMetres = BodyRig.WristT * BodyRig.ArmLength;

        /// <summary>The right shoulder in the body's standing frame with the shoulders turned <paramref name="twistDegrees"/> (to the right): the turn swings it back.</summary>
        public static Vector3 RightShoulder(float twistDegrees)
        {
            float r = twistDegrees * Mathf.Deg2Rad;
            return new Vector3(BodyRig.ShoulderX * Mathf.Cos(r), BodyRig.ShoulderY, -BodyRig.ShoulderX * Mathf.Sin(r));
        }

        /// <summary>The left shoulder likewise: a turn to the right brings it forward.</summary>
        public static Vector3 LeftShoulder(float twistDegrees)
        {
            float r = twistDegrees * Mathf.Deg2Rad;
            return new Vector3(-BodyRig.ShoulderX * Mathf.Cos(r), BodyRig.ShoulderY, BodyRig.ShoulderX * Mathf.Sin(r));
        }

        /// <summary>A frame's wrist as a point in the body's standing frame (metres), the inverse of how the keys are written.</summary>
        public static Vector3 HandPoint(in SwordFrame frame) => RightShoulder(frame.TwistDegrees) + frame.Hand * ArmMetres;

        /// <summary>
        /// The plane a cut's blade turns in: at angle 0 it points along <see cref="Forward"/>, and as the angle grows it turns toward
        /// <see cref="Across"/>. The edge is the plane's tangent, the way the blade is moving, so it leads by construction.
        /// </summary>
        public readonly struct CutPlane
        {
            public readonly Vector3 Forward;
            public readonly Vector3 Across;

            public CutPlane(Vector3 forward, Vector3 across)
            {
                Forward = forward.normalized;
                Across = (across - Forward * Vector3.Dot(across, Forward)).normalized;
            }

            public Vector3 Blade(float degrees)
            {
                float r = degrees * Mathf.Deg2Rad;
                return (Mathf.Cos(r) * Forward + Mathf.Sin(r) * Across).normalized;
            }

            /// <summary>The way the blade moves as the angle grows: where its edge must face.</summary>
            public Vector3 Edge(float degrees)
            {
                float r = degrees * Mathf.Deg2Rad;
                return (-Mathf.Sin(r) * Forward + Mathf.Cos(r) * Across).normalized;
            }
        }

        /// <summary>The flat forehand: right to left, a hair downhill toward the left (the blade rises a little behind the right shoulder).</summary>
        public static readonly CutPlane ForehandFlat = new CutPlane(new Vector3(0.0f, -0.05f, 1.0f), new Vector3(-1.0f, -0.2f, 0.0f));

        /// <summary>The flat backhand: left to right, the mirror of the forehand.</summary>
        public static readonly CutPlane BackhandFlat = new CutPlane(new Vector3(0.0f, -0.05f, 1.0f), new Vector3(1.0f, -0.2f, 0.0f));

        /// <summary>The two-handed finisher: from over the right shoulder, around and down across the front to the lower left (a 28 degree diagonal).</summary>
        public static readonly CutPlane DiagonalDown = new CutPlane(new Vector3(0.247f, -0.165f, 0.955f), new Vector3(-0.883f, -0.442f, 0.152f));

        /// <summary>
        /// The one-handed chain's first cut: from over the right shoulder steeply down across the front to the lower left (47 degrees off the
        /// level). The plane holds the straight-ahead, so seen from behind (the game's camera) the tip draws one straight diagonal (owner,
        /// 2026-11-14: "i dont like this change of direction mid swing", "im still seeing the trails switching direction"): tipped off it, as
        /// it was, the arc's projection bent, the tip falling straight down and then sliding across along the ground.
        /// </summary>
        public static readonly CutPlane SteepDown = new CutPlane(Vector3.forward, new Vector3(-0.68f, -0.73f, 0.0f));

        /// <summary>Its mirror, the chain's second: from over the left shoulder steeply down across the front to the lower right.</summary>
        public static readonly CutPlane SteepDownBackhand = new CutPlane(Vector3.forward, new Vector3(0.68f, -0.73f, 0.0f));

        /// <summary>Straight down the middle: from behind the head over the top and down in front (the heavies).</summary>
        public static readonly CutPlane Overhead = new CutPlane(Vector3.forward, Vector3.down);

        // ---- the ready stances, guards and carries ----------------------------------------------------------------------------------------

        /// <summary>
        /// The stance the attacks start from and return to, held for a while after the last one (in place of the carry). Two-handed: a MIDDLE
        /// GUARD, the hands in front of the belly, the blade forward and up at the opponent's face, the edge down, the left foot forward and
        /// the knees a little bent. One-handed: the hand at the waist with the point forward and up, the free arm left to the clips (relaxed
        /// at the side, swinging with the walk: see <see cref="FreeHandRelaxed"/>).
        /// </summary>
        public static SwordFrame Ready(bool oneHanded)
        {
            SwordFrame frame = oneHanded ? Frame(ReadyKey1H, 1.0f, false) : Frame(ReadyKey2H, 1.0f, true);
            // (One-handed, the elbow is placed for the cocked wrist. Two-handed, it hangs: both fists are on the handle, and the keys' edge is
            // where a hanging forearm comes from.)
            frame.ForearmAlign = oneHanded ? 1.0f : 0.0f;
            if (oneHanded)
            {
                frame.FreeHandWeight = 0.0f;
            }
            return frame;
        }

        /// <summary>The stance <paramref name="kind"/> starts from and returns to: its hold's, or a spear's own.</summary>
        public static SwordFrame ReadyFor(SwordStrikeKind kind) =>
            IsSpear(kind) ? Frame(SpearReadyKey, 1.0f, true) : IsStaff(kind) ? Frame(StaffReadyKey, 1.0f, true)
            : IsChain(kind) ? ChainFrame(ChainReadyKey) : IsBat(kind) ? Frame(CarryKey2H, 1.0f, true) : Ready(IsOneHanded(kind));

        /// <summary>The held guard: one-handed, the blade across the body at chest height and the free arm relaxed (the clips'); two-handed, the blade up across the front, edge out.</summary>
        public static SwordFrame Guard(bool oneHanded)
        {
            SwordFrame frame = oneHanded ? Frame(GuardKey1H, 1.0f, false) : Frame(GuardKey2H, 1.0f, true);
            frame.ForearmAlign = 1.0f;
            if (oneHanded)
            {
                frame.FreeHandWeight = 0.0f;
            }
            return frame;
        }

        /// <summary>
        /// THE TWO-HANDED CARRY: the sword held while nothing is being done with it (walking about, standing). Both fists on the handle before
        /// the belly, the arms hanging with the elbows low at the ribs, the blade up and ahead and out to the right, where the game's camera
        /// sees it past the head; with <paramref name="run01"/> rising to 1 at a sprint, the hands come up to the chest and the blade stands
        /// steeper. (Owner, 2026-11-13, of the carry that pointed forward and down: "the way he holds the two handed sword is totally wrong,
        /// his arms are all bent awkardly". Two fists closed across one handle can only hold it across both forearms: with the arms hanging
        /// that is a blade pointing up and ahead. Pointing down it took the forearms from above, the elbows thrown up and out.) The legs are the walk's own (no footwork). A ONE-HANDED sword is carried by its own clips instead (the sword1h_* locomotion,
        /// SwordCarryArm), not posed.
        /// </summary>
        public static SwordFrame Carry(float run01)
        {
            float t = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01(run01));
            SwordFrame frame = Lerp(Frame(CarryKey2H, 1.0f, true), Frame(TrailKey2H, 1.0f, true), t);
            frame.Footwork = 0.0f;
            frame.FreeHandWeight = 0.0f;
            frame.ForearmAlign = 0.0f;
            return frame;
        }

        /// <summary>
        /// THE FREE (LEFT) HAND OF A ONE-HANDED SWORD, RELAXED (owner, 2026-10-17, of it held low in front of the stomach after a swing: "i dont
        /// like the way left arm is in holding shield position after swinging. make it relaxed or look at what most one handed sword animations
        /// do with the other hand when not holding anything"). With nothing in it, games and fencers keep the empty hand out of the way: hanging
        /// loose at the side between swings (the stance and the guard leave it to the clips, so it hangs standing and swings walking), and in a
        /// cut swinging against the sword for balance, like a tennis player's other arm: forward while the sword is wound back on the right, drawn
        /// back as it crosses. This is where it hangs, from the left shoulder in arm lengths (out to the left, down, a touch forward): 96% of the
        /// arm's reach, so the elbow keeps only a soft bend (at 85% it bent 65 degrees and stuck out like a hand on the hip).
        /// </summary>
        public static readonly Vector3 FreeHandRelaxed = new Vector3(-0.20f, -0.94f, 0.06f);

        /// <summary>How far the free hand swings forward and back against the sword in a cut, arm lengths.</summary>
        public const float FreeHandBalanceSwing = 0.12f;

        /// <summary>The relaxed free arm's elbow: a little out, mostly back (a soft hanging bend).</summary>
        public const float FreeHandElbowOut = 0.1f;

        private static readonly Key ReadyKey2H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.10f, 1.40f, 0.42f), blade: new Vector3(0.0f, 0.588f, 0.809f),
            edge: new Vector3(-0.84f, -0.44f, 0.32f), elbow: 0.25f, twist: 10.0f, hips: 6.0f, lean: 4.0f, tilt: 0.0f, drop: 0.08f, lead: -1.0f, depth: 0.35f);

        private static readonly Key ReadyKey1H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.30f, 1.34f, 0.36f), blade: new Vector3(-0.10f, 0.50f, 0.86f),
            edge: Vector3.down, elbow: 0.30f, twist: 12.0f, hips: 6.0f, lean: 3.0f, tilt: 0.0f, drop: 0.08f, lead: -0.5f, depth: 0.30f);

        // THE TWO-HANDED HOLD IS A HAMMER GRIP (2026-10-28, SwordWeapon.DefaultGripRotation): the handle lies across the palm and the forearm
        // runs into the hand along the knuckles, which is where the EDGE faces. So every two-handed key's edge is also where its forearm comes
        // from, and a key whose edge ran along the blade's own line (the old hold's, with the handle along the forearm) would bend the wrist
        // double: the guard holds the blade near upright with the forearms coming in from the sides. The ready stance and the carries
        // (2026-11-13) are written the other way about: the arm hangs as it will (no forearm alignment), and the key's edge is the side that
        // hanging forearm comes from, so the wrist is bent 8 to 28 degrees (SwordGripCapture logs it).
        private static readonly Key GuardKey2H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.12f, 1.52f, 0.42f), blade: new Vector3(-0.15f, 0.95f, 0.27f),
            edge: new Vector3(-0.7f, 0.1f, 0.7f), elbow: 0.35f, twist: 5.0f, hips: 4.0f, lean: 5.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.40f);

        private static readonly Key GuardKey1H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.34f, 1.77f, 0.40f), blade: new Vector3(-0.62f, 0.75f, 0.24f),
            edge: Vector3.forward, elbow: 0.50f, twist: 15.0f, hips: 8.0f, lean: 3.0f, tilt: 0.0f, drop: 0.09f, lead: -0.5f, depth: 0.35f);

        // The two-handed carries hold the grip clear of the belly (the torso is 0.26 m round the spine): at 0.22 m forward the left hand, lower on
        // the handle, sat inside it and both elbows went through the body (owner, 2026-10-19, of the bat). Half a metre out and right of the
        // middle, both arms reach it with their elbows low and clear the body (SwordArmsClearPlayTests).
        private static readonly Key CarryKey2H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.12f, 1.32f, 0.48f), blade: new Vector3(0.314f, 0.669f, 0.674f),
            edge: new Vector3(-0.62f, -0.40f, 0.68f), elbow: 0.10f, twist: 0.0f, hips: 0.0f, lean: 0.0f, tilt: 0.0f, drop: 0.0f, lead: -1.0f, depth: 0.30f);

        private static readonly Key TrailKey2H = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.18f, 1.42f, 0.42f), blade: new Vector3(0.187f, 0.866f, 0.464f),
            edge: new Vector3(-0.63f, -0.26f, 0.73f), elbow: 0.10f, twist: 0.0f, hips: 0.0f, lean: 0.0f, tilt: 0.0f, drop: 0.0f, lead: -1.0f, depth: 0.30f);

        // ---- THE SPEAR'S HELD POSES (docs/SPEAR.md) ----

        /// <summary>Where a spear's attacks start from and go back to: side on, the rear hand low at the right hip, the point up at the enemy's chest.</summary>
        private static readonly Key SpearReadyKey = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.38f, 1.26f, 0.0f), blade: new Vector3(-0.22f, 0.28f, 0.935f),
            edge: new Vector3(-0.3f, -0.9f, 0.2f), elbow: 0.25f, twist: 36.0f, hips: 18.0f, lean: 4.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.45f);

        // Carried in the right hand alone at the hip, a little up from level, the point ahead and the butt behind beside the leg; at a run more
        // level still.
        private static readonly Key SpearCarryKey = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.44f, 1.20f, 0.12f), blade: new Vector3(-0.04f, 0.40f, 0.915f),
            edge: new Vector3(0.0f, -0.9f, 0.4f), elbow: 0.10f, twist: 0.0f, hips: 0.0f, lean: 0.0f, tilt: 0.0f, drop: 0.0f, lead: -1.0f, depth: 0.30f);

        private static readonly Key SpearTrailKey = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.46f, 1.28f, 0.04f), blade: new Vector3(-0.03f, 0.22f, 0.975f),
            edge: new Vector3(0.0f, -0.95f, 0.25f), elbow: 0.10f, twist: 0.0f, hips: 0.0f, lean: 0.0f, tilt: 0.0f, drop: 0.0f, lead: -1.0f, depth: 0.30f);

        // The shaft across the front, the point up to the left and the butt low out to the right: a staff's block.
        private static readonly Key SpearGuardKey = Pose(0.0f, Ease.Smooth, hand: new Vector3(0.38f, 1.30f, 0.32f), blade: new Vector3(-0.55f, 0.80f, 0.25f),
            edge: new Vector3(0.6f, 0.3f, 0.75f), elbow: 0.30f, twist: 12.0f, hips: 6.0f, lean: 4.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.40f);

        /// <summary>
        /// THE SPEAR'S CARRY: in the right hand alone, low at the side, the left arm the walk's own (a spear is not marched about in both hands);
        /// with <paramref name="run01"/> rising to 1 at a sprint it lies more level. The legs are the walk's.
        /// </summary>
        public static SwordFrame SpearCarry(float run01)
        {
            float t = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01(run01));
            SwordFrame frame = Lerp(Frame(SpearCarryKey, 1.0f, false), Frame(SpearTrailKey, 1.0f, false), t);
            frame.Footwork = 0.0f;
            frame.FreeHandWeight = 0.0f;
            frame.ForearmAlign = 0.0f;
            return frame;
        }

        /// <summary>The spear's held guard (with no shield): the shaft across the front in both hands.</summary>
        public static SwordFrame SpearGuard()
        {
            SwordFrame frame = Frame(SpearGuardKey, 1.0f, true);
            frame.ForearmAlign = 0.0f;
            return frame;
        }


        // ---- the keyframes -------------------------------------------------------------------------------------------------------------

        private enum Ease
        {
            /// <summary>Smoothstep: a wind-up (anticipation is never faster than the action), a light's recovery.</summary>
            Smooth,

            /// <summary>Fast off the mark, decelerating into the key (a cubic): a follow-through losing its speed.</summary>
            SlowIn,

            /// <summary>Slow off the mark, accelerating hard into the key (a cubic): the strike, fastest at the contact, a whip not a wave.</summary>
            Snap,

            /// <summary>Straight: a hold (the pose does not change).</summary>
            Linear,

            /// <summary>Decelerating into the key, a little past it, and back: a heavy's recovery settling into the stance like a weight coming to rest.</summary>
            Overshoot,
        }

        /// <summary>How far past the key an <see cref="Ease.Overshoot"/> goes: easeOutBack's usual constant, a tenth of the travel (2-4 cm of hand).</summary>
        private const float OvershootPull = 1.7f;

        private struct Key
        {
            public float T;
            public Vector3 Hand;
            public Vector3 Blade;
            public Vector3 Edge;
            public float ElbowOut;
            public float Twist;
            public float Hips;
            public float Lean;
            public float Tilt;
            public float Drop;
            public float Lead;
            public float Depth;
            public Ease Ease;
            public float Reach;
            public bool HasControl;
            public Vector3 Control;
            public bool HasVia;
            public Vector3 BladeVia;
            public bool OnPlane;
            public CutPlane Plane;
            public float Angle;
            public bool HasFreeHand;
            public Vector3 FreeHand;
            public bool IsStaged;
            public bool RollsOver;
            public Vector3 RolledEdge;
        }

        /// <summary>
        /// A key, from the wrist's POINT in the body's standing frame (turned into its offset from the shoulder as turned by
        /// <paramref name="twist"/>), the blade, and the way the edge should face (made perpendicular to the blade).
        /// </summary>
        private static Key Pose(float t, Ease ease, Vector3 hand, Vector3 blade, Vector3 edge, float elbow, float twist, float hips, float lean,
            float tilt, float drop, float lead, float depth, float reach = 0.0f)
        {
            Vector3 b = blade.normalized;
            Vector3 e = edge - b * Vector3.Dot(edge, b);
            if (e.sqrMagnitude < 1e-6f)
            {
                e = Vector3.Cross(b, Vector3.up);
                if (e.sqrMagnitude < 1e-6f) e = Vector3.Cross(b, Vector3.forward);
            }
            return new Key
            {
                T = t, Hand = (hand - RightShoulder(twist)) / ArmMetres, Blade = b, Edge = e.normalized, ElbowOut = elbow, Twist = twist, Hips = hips,
                Lean = lean, Tilt = tilt, Drop = drop, Lead = lead, Depth = depth, Ease = ease, Reach = reach,
            };
        }

        /// <summary>A key whose blade lies in a cut's plane at <paramref name="degrees"/>, its edge the plane's tangent (leading the cut).</summary>
        private static Key Pose(float t, Ease ease, Vector3 hand, CutPlane plane, float degrees, float elbow, float twist, float hips, float lean,
            float tilt, float drop, float lead, float depth, float reach = 0.0f)
        {
            Key key = Pose(t, ease, hand, plane.Blade(degrees), plane.Edge(degrees), elbow, twist, hips, lean, tilt, drop, lead, depth, reach);
            key.OnPlane = true;
            key.Plane = plane;
            key.Angle = degrees;
            return key;
        }

        /// <summary>The hand travels on an arc into this key, bowed toward <paramref name="point"/> (the body's standing frame), not a straight chord.</summary>
        private static Key Arc(Key key, Vector3 point, float twistOnTheWay)
        {
            key.HasControl = true;
            key.Control = (point - RightShoulder(twistOnTheWay)) / ArmMetres;
            return key;
        }

        /// <summary>The blade passes near this direction halfway through the segment into this key (for a key not on a cut's plane).</summary>
        private static Key Via(Key key, Vector3 bladeVia)
        {
            key.HasVia = true;
            key.BladeVia = bladeVia.normalized;
            return key;
        }

        /// <summary>
        /// The hand put on the line from the shoulder along the blade, <paramref name="share"/> of an arm's length out: at the hit the sword
        /// continues the arm, as every guide to a cut has it (the wrist straight behind the edge, the arm and the blade one line; docs/SWORD_GRIP_SYSTEM.md).
        /// With the hand left at shoulder height and the blade down, the second cut's hand hung the sword from a wrist bent sideways
        /// (owner, 2026-11-15: "why is his wrist twisted like that").
        /// </summary>
        private static Key ArmAlongBlade(Key key, float share)
        {
            key.Hand = key.Blade * share;
            return key;
        }

        /// <summary>
        /// A key written with the knife UPSIDE DOWN in the fist (<see cref="ReversesGrip"/>): its blade and edge are where the knife points, and
        /// the key keeps where the hand holding it so points the knife's own hold, which is the other way about (the spin in the fist turns
        /// the blade half round toward its edge, and the edge with it).
        /// </summary>
        private static Key Upturned(Key key)
        {
            key.Blade = -key.Blade;
            key.Edge = -key.Edge;
            return key;
        }

        /// <summary>The free hand goes here at this key (from the left shoulder, arm lengths), not where it hangs relaxed: a big blow's arm working against the sword.</summary>
        private static Key FreeArm(Key key, Vector3 freeHand)
        {
            key.HasFreeHand = true;
            key.FreeHand = freeHand;
            return key;
        }

        /// <summary>
        /// Through the follow-through into this key the hand rolls over: the edge, leading the blade into the contact, comes round to face
        /// <paramref name="edge"/> (the body's standing frame) by the key, as a wrist gives once the cut has landed. Held leading all the way,
        /// a cut swinging on round behind turns the edge backwards and folds the hand back on the forearm with it (owner, 2026-11-14, of the
        /// second cut: "the arm bends strangly"; the wrist was bent 154 degrees).
        /// </summary>
        private static Key RollsOver(Key key, Vector3 edge)
        {
            key.RollsOver = true;
            key.RolledEdge = edge.normalized;
            return key;
        }

        /// <summary>
        /// A two-handed swing's wrists turning over as it follows through into this key: the edge, leading the blade up to the contact, is
        /// <paramref name="degrees"/> of the way round by way of UP by the key (the upper hand goes over the top) and stays there. The next swing is
        /// wound up with the edge facing the other way; left to its wind-up, the whole half turn came in two frames with the blade at a stand, and a
        /// board span about its own length in the hands (owner, 2026-12-17: "one swing ... where it does this weird spin thing").
        /// </summary>
        private static Key TurnsOver(Key key, float degrees)
        {
            Vector3 up = (Vector3.up - key.Blade * key.Blade.y).normalized;
            key.Edge = Vector3.RotateTowards(key.Edge, up, degrees * Mathf.Deg2Rad, 0.0f);
            return RollsOver(key, key.Edge);
        }

        /// <summary>
        /// How far each of the two-handed lights turns over, degrees (<see cref="TurnsOver"/>): what leaves the least turn in any one frame both
        /// on into the next swing and back to the ready stance (SwordStrikesTests.ATwoHandedWeaponDoesNotSpinInTheHandsBetweenSwings).
        /// </summary>
        private const float ForehandTurnsOver = 55.0f;

        private const float BackhandTurnsOver = 60.0f;

        /// <summary>Less than the others, and the hands carried a little wider: more, and the lower arm goes into the belly (SwordArmsClearPlayTests).</summary>
        private const float FinisherTurnsOver = 35.0f;

        /// <summary>
        /// The strike into this key is STAGED: everything arrives together at the contact, but the hips and the weight set off first, then the shoulders, then
        /// the arm, and the blade (the Snap's cubic) last. All moving as one, the swing reads as an arm waving a stiff body about.
        /// </summary>
        private static Key Staged(Key key)
        {
            key.IsStaged = true;
            return key;
        }

        /// <summary>The powers of a staged strike's ease: the lower, the sooner that part of the body is under way. The blade keeps the Snap's 3.</summary>
        private const float StagedHipsPower = 1.5f;

        private const float StagedShouldersPower = 2.0f;

        private const float StagedHandPower = 2.5f;

        private static Key Hold(Key key, float t)
        {
            key.T = t;
            key.Ease = Ease.Linear;
            return key;
        }

        private static Key At(Key key, float t)
        {
            key.T = t;
            return key;
        }

        /// <summary>How far a heavy's hold creeps on back, metres and degrees: a moving hold, never a dead one.</summary>
        private const float CreepMetres = 0.03f;

        private const float CreepLeanDegrees = 2.0f;

        /// <summary>A heavy's hold at the top: not frozen but still gathering, the hand drawn a little further back and the lean deepening, slowly.</summary>
        private static Key Creep(Key key, float t)
        {
            key.T = t;
            key.Ease = Ease.Smooth;
            key.Hand.z -= CreepMetres / ArmMetres;
            key.Lean -= CreepLeanDegrees;
            return key;
        }

        /// <summary>
        /// An attack's keys in order, timed by <see cref="TimingOf"/>: the ready stance, the wind-up, its hold (a heavy's creeping), the contact,
        /// the follow-through, its settle, and the ready stance again (a heavy's reached with an overshoot).
        /// </summary>
        private static Key[] Assemble(SwordStrikeKind kind, Key ready, Key windup, Key contact, Key follow)
        {
            StrikeTiming tm = TimingOf(kind);
            float total = tm.Total;
            bool heavy = IsHeavy(kind);
            float holdEnd = (tm.WindUp + tm.Hold) / total;
            float followEnd = (tm.Contact + tm.Follow) / total;
            Key back = At(ready, 1.0f);
            back.Ease = heavy ? Ease.Overshoot : Ease.Smooth;
            return new[]
            {
                ready,
                At(windup, tm.WindUp / total),
                heavy ? Creep(windup, holdEnd) : Hold(windup, holdEnd),
                At(contact, tm.Contact / total),
                At(follow, followEnd),
                Hold(follow, followEnd + tm.Settle / total),
                back,
            };
        }

        private static readonly Key[][] Cache = new Key[System.Enum.GetValues(typeof(SwordStrikeKind)).Length][];

        private static Key[] KeysFor(SwordStrikeKind kind)
        {
            int index = (int)kind;
            if (Cache[index] == null)
            {
                Cache[index] = BuildKeys(kind);
            }
            return Cache[index];
        }

        // THE STRIKE AND THE FOLLOW-THROUGH SWEEP THE BLADE AT THE SAME AVERAGE RATE (degrees of its plane over seconds): the strike (Snap)
        // arrives at three times its average, the follow-through (SlowIn) leaves at three times its own, so with the two averages equal the
        // blade does not stop dead at the contact. A light's follow-through seconds in TimingOf = its degrees / the strike's rate; the heavies
        // stop dead on purpose (they hit the ground). The poses here carry no times of their own: Assemble sets them from TimingOf.
        private static Key[] BuildKeys(SwordStrikeKind kind)
        {
            Key ready1 = ReadyKey1H;
            Key ready2 = ReadyKey2H;
            switch (kind)
            {
                case SwordStrikeKind.StaffChop:
                case SwordStrikeKind.StaffSweep:
                case SwordStrikeKind.StaffRising:
                case SwordStrikeKind.StaffSpin:
                    return BuildStaffKeys(kind);
                case SwordStrikeKind.ChainLash:
                case SwordStrikeKind.ChainBackhand:
                case SwordStrikeKind.ChainAir:
                case SwordStrikeKind.ChainGround:
                    return BuildChainKeys(kind);
                case SwordStrikeKind.BatSwing:
                case SwordStrikeKind.BatBackswing:
                case SwordStrikeKind.BatSwingWalk:
                case SwordStrikeKind.BatSwingRun:
                case SwordStrikeKind.BatBackswingWalk:
                case SwordStrikeKind.BatHeavy:
                    return BuildBatKeys(kind);
                case SwordStrikeKind.Sweep2H:
                {
                    // THE FOREHAND: wound up beside the right shoulder like a bat, the blade back over it, hips and shoulders turned right; the
                    // hips lead round, the arms reach out across the front at chest height with the blade flat, and it carries on round to the
                    // left with the shoulders past the hips; the stance opens into the step. 130 degrees in 0.136 s, 120 more in 0.126 s.
                    CutPlane cut = ForehandFlat;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.45f, 1.58f, 0.0f), cut, -135.0f, elbow: 0.55f, twist: 45.0f, hips: 20.0f,
                        lean: -3.0f, tilt: 4.0f, drop: 0.09f, lead: -1.0f, depth: 0.40f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.04f, 1.48f, 0.70f), cut, -5.0f, elbow: 0.25f, twist: -10.0f, hips: -25.0f,
                        lean: 6.0f, tilt: 2.0f, drop: 0.12f, lead: -1.0f, depth: 0.60f, reach: 1.0f), new Vector3(0.55f, 1.52f, 0.55f), 17.5f);
                    Key follow = TurnsOver(Pose(0.0f, Ease.SlowIn, new Vector3(-0.42f, 1.44f, 0.36f), cut, 115.0f, elbow: 0.40f, twist: -55.0f, hips: -40.0f,
                        lean: 3.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.55f, reach: 0.6f), ForehandTurnsOver);
                    return Assemble(kind, ready2, windup, contact, follow);
                }
                case SwordStrikeKind.Reverse2H:
                {
                    // THE BACKHAND, the return: the hands crossed to the left shoulder, the blade back over it, everything turned left; then flat
                    // across the front to the right at chest height, the hips leading round, the right foot passing forward into the step.
                    CutPlane cut = BackhandFlat;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(-0.22f, 1.60f, 0.14f), cut, -135.0f, elbow: 0.30f, twist: -45.0f, hips: -22.0f,
                        lean: -2.0f, tilt: -4.0f, drop: 0.09f, lead: -0.2f, depth: 0.40f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.16f, 1.48f, 0.66f), cut, -5.0f, elbow: 0.30f, twist: 12.0f, hips: 25.0f,
                        lean: 6.0f, tilt: -2.0f, drop: 0.12f, lead: 1.0f, depth: 0.55f, reach: 1.0f), new Vector3(-0.50f, 1.52f, 0.60f), -16.5f);
                    Key follow = TurnsOver(Pose(0.0f, Ease.SlowIn, new Vector3(0.62f, 1.42f, 0.20f), cut, 115.0f, elbow: 0.35f, twist: 50.0f, hips: 38.0f,
                        lean: 3.0f, tilt: 0.0f, drop: 0.10f, lead: 1.0f, depth: 0.50f, reach: 0.6f), BackhandTurnsOver);
                    return Assemble(kind, ready2, windup, contact, follow);
                }
                case SwordStrikeKind.Cut2H:
                case SwordStrikeKind.Run2H:
                {
                    // THE FINISHER (and, brought down on the run, the running attack): both hands up at the right shoulder, the blade back over it; around the right side and down across the
                    // front to the lower left with a long step and the hips sinking, the body leaning in behind it.
                    CutPlane cut = DiagonalDown;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.40f, 1.80f, -0.02f), cut, -127.5f, elbow: 0.60f, twist: 40.0f, hips: 18.0f,
                        lean: -5.0f, tilt: -3.0f, drop: 0.08f, lead: -1.0f, depth: 0.35f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.0f, 1.38f, 0.62f), cut, 10.0f, elbow: 0.30f, twist: -20.0f, hips: -30.0f,
                        lean: 12.0f, tilt: 5.0f, drop: 0.14f, lead: -1.0f, depth: 0.70f, reach: 1.0f), new Vector3(0.55f, 1.60f, 0.50f), 10.0f);
                    Key follow = TurnsOver(Pose(0.0f, Ease.SlowIn, new Vector3(-0.48f, 1.36f, 0.34f), cut, 115.0f, elbow: 0.40f, twist: -55.0f, hips: -42.0f,
                        lean: 10.0f, tilt: 5.0f, drop: 0.13f, lead: -1.0f, depth: 0.65f, reach: 0.6f), FinisherTurnsOver);
                    return Assemble(kind, ready2, windup, contact, follow);
                }
                case SwordStrikeKind.Slam2H:
                {
                    // The slam: high overhead leaning back (the hands above the brow and in front of it: over the head the handle ran through it), the longest hold of any attack, then down the middle with a long step and the hips
                    // sinking hard, the tip scraping the floor. It stops dead on purpose: it hits the ground.
                    CutPlane cut = Overhead;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.12f, 2.50f, 0.38f), cut, -140.0f,
                        elbow: 0.50f, twist: 5.0f, hips: 0.0f, lean: -12.0f, tilt: 0.0f, drop: 0.06f, lead: -1.0f, depth: 0.40f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.12f, 1.55f, 0.76f), cut, 24.0f,
                        elbow: 0.25f, twist: -5.0f, hips: -5.0f, lean: 20.0f, tilt: 0.0f, drop: 0.18f, lead: -1.0f, depth: 0.75f, reach: 1.0f),
                        new Vector3(0.15f, 2.45f, 0.45f), 0.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.12f, 1.36f, 0.66f), cut, 27.0f,
                        elbow: 0.30f, twist: -5.0f, hips: -5.0f, lean: 24.0f, tilt: 0.0f, drop: 0.20f, lead: -1.0f, depth: 0.75f, reach: 0.6f);
                    return Assemble(kind, ready2, windup, contact, follow);
                }
                case SwordStrikeKind.Smash2H:
                {
                    // THE HAMMER'S SMASH: both hands raised above the brow, a little right of it and in front (over the head the handle ran through it), the hammer's head back behind, then straight down the
                    // middle onto whatever is in front, the hips sinking and the body bending over the blow. A light: no long hold.
                    CutPlane cut = Overhead;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.22f, 2.52f, 0.30f), cut, -140.0f,
                        elbow: 0.50f, twist: 5.0f, hips: 0.0f, lean: -8.0f, tilt: 0.0f, drop: 0.05f, lead: -1.0f, depth: 0.40f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.10f, 1.52f, 0.72f), cut, 22.0f,
                        elbow: 0.25f, twist: -5.0f, hips: -5.0f, lean: 18.0f, tilt: 0.0f, drop: 0.16f, lead: -1.0f, depth: 0.70f, reach: 1.0f),
                        new Vector3(0.12f, 2.35f, 0.42f), 0.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.10f, 1.38f, 0.64f), cut, 26.0f,
                        elbow: 0.30f, twist: -5.0f, hips: -5.0f, lean: 22.0f, tilt: 0.0f, drop: 0.18f, lead: -1.0f, depth: 0.70f, reach: 0.6f);
                    return Assemble(kind, ready2, windup, contact, follow);
                }
                case SwordStrikeKind.Slash1H:
                case SwordStrikeKind.Run1H:
                {
                    // THE CHAIN'S FIRST CUT (owner, 2026-11-13, of a reference combo: "make the animation exactly like this gif ... two sort of
                    // downward/diagonal slashes and then 1 horizontal slash"; docs/SWORD_GIF_COMBO.md), and, brought down on the run, the
                    // running attack. The hand rises over the right shoulder with the blade back behind the head, the body coiled against the
                    // cut and leaning away, the free arm reaching ahead; the left foot strides out through the wind-up. Then ONE STRAIGHT
                    // DIAGONAL, from the upper right down across the front to the lower left (owner, 2026-11-14: "the first slash changes
                    // direction mid slash ... just make it diagonal": the hand used to come forward over the top, then across, then level
                    // off round behind): the hand goes down one line the whole way and the blade ends pointing down the cut, the body
                    // dropping into a deep lunge behind it, the free arm swinging back against it, long and low (owner, 2026-10-17).
                    CutPlane cut = SteepDown;
                    Key windup = FreeArm(Pose(0.0f, Ease.Smooth, new Vector3(0.70f, 2.12f, -0.10f), cut, -94.0f, elbow: 0.70f, twist: 50.0f, hips: 22.0f,
                        lean: -10.0f, tilt: -6.0f, drop: 0.12f, lead: -1.0f, depth: 0.70f), new Vector3(-0.18f, -0.72f, 0.60f));
                    Key contact = FreeArm(Staged(Arc(Pose(0.0f, Ease.Snap, new Vector3(0.0f, 1.62f, 0.76f), cut, 10.0f, elbow: 0.60f, twist: -25.0f, hips: -32.0f,
                        lean: 30.0f, tilt: 10.0f, drop: 0.18f, lead: -1.0f, depth: 0.95f, reach: 1.0f), new Vector3(0.38f, 1.80f, 0.42f), 12.5f)), new Vector3(-0.42f, -0.78f, -0.38f));
                    Key follow = FreeArm(RollsOver(Pose(0.0f, Ease.SlowIn, new Vector3(-0.34f, 1.64f, 0.48f), cut, 46.0f, elbow: 0.45f, twist: -60.0f, hips: -46.0f,
                        lean: 28.0f, tilt: 8.0f, drop: 0.20f, lead: -1.0f, depth: 0.90f, reach: 0.6f), new Vector3(-0.82f, 0.57f, 0.0f)), new Vector3(-0.44f, -0.76f, -0.40f));
                    return Assemble(kind, ready1, windup, contact, follow);
                }
                case SwordStrikeKind.Cut1H:
                {
                    // THE SECOND: the hand crosses past the left shoulder, where the game's camera can see it, the blade up and back over
                    // it, the right foot stepping through; then one straight diagonal, the first cut's mirror, down across the front to
                    // the lower right, the free arm swinging forward against it.
                    CutPlane cut = SteepDownBackhand;
                    Key windup = FreeArm(Pose(0.0f, Ease.Smooth, new Vector3(-0.40f, 1.92f, 0.30f), cut, -90.0f, elbow: 0.40f, twist: -48.0f, hips: -24.0f,
                        lean: -6.0f, tilt: -4.0f, drop: 0.12f, lead: 1.0f, depth: 0.45f), new Vector3(-0.40f, -0.78f, -0.36f));
                    Key contact = FreeArm(Staged(Arc(ArmAlongBlade(Pose(0.0f, Ease.Snap, new Vector3(0.47f, 1.65f, 0.34f), cut, 10.0f, elbow: 0.0f, twist: 25.0f, hips: 30.0f,
                        lean: 16.0f, tilt: -6.0f, drop: 0.15f, lead: 1.0f, depth: 0.62f, reach: 1.0f), 0.85f), new Vector3(-0.04f, 1.70f, 0.50f), -12.0f)), new Vector3(-0.38f, -0.76f, 0.48f));
                    Key follow = FreeArm(ArmAlongBlade(Pose(0.0f, Ease.SlowIn, new Vector3(0.72f, 1.42f, 0.12f), cut, 50.0f, elbow: 0.0f, twist: 48.0f, hips: 40.0f,
                        lean: 13.0f, tilt: -4.0f, drop: 0.14f, lead: 1.0f, depth: 0.58f, reach: 0.6f), 0.85f), new Vector3(-0.38f, -0.74f, 0.52f));
                    return Assemble(kind, ready1, windup, contact, follow);
                }
                case SwordStrikeKind.Finisher1H:
                {
                    // THE THIRD: THE LEVEL SLASH, RIGHT TO LEFT (owner, 2026-11-15: "switch the direction of the third swing make it a horizontal
                    // swing right to left", "you can reuse the old horizontal swing animation"): the chain's old first cut as it was before the
                    // reference combo (2026-11-13), on the finisher's timing. Coiled against the cut: the arm out to the right at chest height with
                    // the blade trailing behind, the hips and shoulders wound with it, the free arm ahead, and the left foot striding out through the
                    // wind-up so it is down before the blade arrives. A flat arc across the front, the power travelling up from the hips (Staged),
                    // the body driving in over the front foot and the free arm swinging back.
                    CutPlane cut = ForehandFlat;
                    Key windup = FreeArm(Pose(0.0f, Ease.Smooth, new Vector3(0.85f, 1.58f, -0.08f), cut, -140.0f, elbow: 0.60f, twist: 55.0f, hips: 28.0f,
                        lean: -6.0f, tilt: 5.0f, drop: 0.12f, lead: -1.0f, depth: 0.60f), new Vector3(-0.18f, -0.72f, 0.60f));
                    Key contact = FreeArm(Staged(Arc(Pose(0.0f, Ease.Snap, new Vector3(-0.02f, 1.50f, 0.78f), cut, -8.0f, elbow: 0.25f, twist: -15.0f, hips: -28.0f,
                        lean: 16.0f, tilt: 4.0f, drop: 0.15f, lead: -1.0f, depth: 0.72f, reach: 1.0f), new Vector3(0.80f, 1.55f, 0.55f), 20.0f)), new Vector3(-0.42f, -0.78f, -0.38f));
                    Key follow = FreeArm(Pose(0.0f, Ease.SlowIn, new Vector3(-0.52f, 1.42f, 0.42f), cut, 110.0f, elbow: 0.40f, twist: -55.0f, hips: -40.0f,
                        lean: 13.0f, tilt: 1.0f, drop: 0.14f, lead: -1.0f, depth: 0.68f, reach: 0.6f), new Vector3(-0.44f, -0.76f, -0.40f));
                    return Assemble(kind, ready1, windup, contact, follow);
                }
                case SwordStrikeKind.Thrust1H:
                {
                    // THE ICEPICK STAB (owner, 2026-11-15, with a picture of a masked killer's knife raised overhead point down: "a downward
                    // stab motion holding the knife upside down"). The fist goes up beside the head, the elbow out, the knuckles forward and
                    // the knife spun upside down in it (GripFlip), point down at the target; the free hand reaches out ahead as if to grab;
                    // held a beat; then the fist is driven down in front, the knife at the chest, the body bending over the blow and the free
                    // arm thrown back. Written with the knife as it points (Upturned): the wrist stays square behind it, the knife across the
                    // forearm, as a reverse grip holds it.
                    Key windup = FreeArm(Upturned(Pose(0.0f, Ease.Smooth, new Vector3(0.62f, 2.56f, 0.16f), new Vector3(-0.05f, -0.75f, 0.66f),
                        new Vector3(0.0f, -0.66f, -0.75f), elbow: 0.80f, twist: 25.0f, hips: 12.0f, lean: -6.0f, tilt: -4.0f, drop: 0.08f, lead: -1.0f,
                        depth: 0.45f)), new Vector3(0.10f, -0.35f, 0.78f));
                    Key contact = FreeArm(Staged(Arc(Upturned(Pose(0.0f, Ease.Snap, new Vector3(0.22f, 2.02f, 0.78f), new Vector3(-0.05f, -0.90f, 0.40f),
                        new Vector3(0.0f, -0.40f, -0.90f), elbow: 0.45f, twist: -12.0f, hips: -10.0f, lean: 16.0f, tilt: 4.0f, drop: 0.15f, lead: -1.0f,
                        depth: 0.75f, reach: 1.0f)), new Vector3(0.34f, 2.52f, 0.58f), 8.0f)), new Vector3(-0.42f, -0.78f, -0.38f));
                    Key follow = FreeArm(Upturned(Pose(0.0f, Ease.SlowIn, new Vector3(0.18f, 1.55f, 0.62f), new Vector3(0.0f, -0.92f, -0.38f),
                        new Vector3(0.0f, 0.38f, -0.92f), elbow: 0.30f, twist: -15.0f, hips: -12.0f, lean: 24.0f, tilt: 4.0f, drop: 0.20f, lead: -1.0f,
                        depth: 0.75f, reach: 0.6f)), new Vector3(-0.44f, -0.76f, -0.40f));
                    return Assemble(kind, ready1, windup, contact, follow);
                }
                // ---- THE SPEAR (docs/SPEAR.md) ----
                // Fought SIDE ON, the left side to the enemy, the rear (right) hand low at the right hip with the shaft under that arm (couched):
                // the hand runs forward along the right side, never across the chest, so the butt passes beside the body and not through it
                // (drawn back, the hand is half a metre out from the middle: nearer, the shaft ahead of it brushed the ribs);
                // the shoulders stay turned to the right even as a thrust lands, which is also what lets the left hand reach the shaft. A
                // thrust's point goes out along one straight line and stops (no arc, no carry-through). The key's edge is the side the forearm
                // comes from (the two-handed keys' rule): from above with the hand low, from the right as the hand goes out.
                case SwordStrikeKind.SpearJab:
                {
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.52f, 1.30f, -0.34f), new Vector3(-0.28f, 0.16f, 0.95f), new Vector3(-0.4f, -0.9f, 0.1f),
                        elbow: 0.35f, twist: 52.0f, hips: 26.0f, lean: 0.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.42f);
                    Key contact = Pose(0.0f, Ease.Snap, new Vector3(0.28f, 1.48f, 0.40f), new Vector3(-0.16f, 0.08f, 0.98f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.60f, twist: 24.0f, hips: 8.0f, lean: 10.0f, tilt: 0.0f, drop: 0.12f, lead: -1.0f, depth: 0.60f, reach: 1.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.28f, 1.48f, 0.44f), new Vector3(-0.16f, 0.08f, 0.98f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.60f, twist: 20.0f, hips: 6.0f, lean: 12.0f, tilt: 0.0f, drop: 0.12f, lead: -1.0f, depth: 0.60f, reach: 0.6f);
                    return Assemble(kind, SpearReadyKey, windup, contact, follow);
                }
                case SwordStrikeKind.SpearThrust:
                {
                    // The second: on a higher line, the hand rising past the ribs and the point going in at the neck.
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.52f, 1.46f, -0.24f), new Vector3(-0.29f, 0.14f, 0.95f), new Vector3(-0.5f, -0.85f, 0.1f),
                        elbow: 0.50f, twist: 56.0f, hips: 28.0f, lean: -2.0f, tilt: 0.0f, drop: 0.10f, lead: -1.0f, depth: 0.45f);
                    Key contact = Pose(0.0f, Ease.Snap, new Vector3(0.28f, 1.66f, 0.42f), new Vector3(-0.16f, 0.20f, 0.97f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.70f, twist: 20.0f, hips: 6.0f, lean: 12.0f, tilt: 0.0f, drop: 0.13f, lead: -1.0f, depth: 0.65f, reach: 1.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.28f, 1.66f, 0.46f), new Vector3(-0.16f, 0.20f, 0.97f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.70f, twist: 16.0f, hips: 4.0f, lean: 14.0f, tilt: 0.0f, drop: 0.13f, lead: -1.0f, depth: 0.65f, reach: 0.6f);
                    return Assemble(kind, SpearReadyKey, windup, contact, follow);
                }
                case SwordStrikeKind.SpearLunge:
                case SwordStrikeKind.SpearRun:
                {
                    // THE LUNGE (and, on the run, the running attack): the hand drawn right back behind the hip and the body coiled over the rear
                    // leg, then everything driven out along the shaft, the body stretched low over a long stride.
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.60f, 1.32f, -0.40f), new Vector3(-0.30f, 0.18f, 0.94f), new Vector3(-0.4f, -0.9f, 0.1f),
                        elbow: 0.35f, twist: 64.0f, hips: 32.0f, lean: -6.0f, tilt: -3.0f, drop: 0.14f, lead: -1.0f, depth: 0.36f);
                    Key contact = Pose(0.0f, Ease.Snap, new Vector3(0.26f, 1.42f, 0.48f), new Vector3(-0.15f, 0.10f, 0.98f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.60f, twist: 16.0f, hips: 0.0f, lean: 24.0f, tilt: 2.0f, drop: 0.24f, lead: -1.0f, depth: 0.95f, reach: 1.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.26f, 1.40f, 0.52f), new Vector3(-0.15f, 0.10f, 0.98f), new Vector3(-0.9f, -0.4f, 0.0f),
                        elbow: 0.60f, twist: 12.0f, hips: -2.0f, lean: 26.0f, tilt: 2.0f, drop: 0.25f, lead: -1.0f, depth: 0.95f, reach: 0.6f);
                    return Assemble(kind, SpearReadyKey, windup, contact, follow);
                }
                case SwordStrikeKind.SpearSweep:
                {
                    // THE SWEEP (the heavy): a BACKHAND, left to right. The point carried across to the left with the shoulders turned after it,
                    // the rear hand staying by the right hip as the pivot; then the body unwinds to the right and the front hand drives the whole
                    // shaft level round the front. Left to right because of where the hands are on a spear: wound up over the right shoulder
                    // as a bat is, the shaft pointed away behind and the front hand could not hold it (it dragged the spear across the neck).
                    // The butt swings round behind the right hip, clear of the body.
                    CutPlane cut = BackhandFlat;
                    Key windup = Pose(0.0f, Ease.Smooth, new Vector3(0.34f, 1.52f, 0.52f), cut, -70.0f, elbow: 0.30f, twist: -16.0f, hips: -8.0f,
                        lean: -3.0f, tilt: -3.0f, drop: 0.10f, lead: -1.0f, depth: 0.40f);
                    Key contact = Arc(Pose(0.0f, Ease.Snap, new Vector3(0.40f, 1.40f, 0.30f), cut, -5.0f, elbow: 0.35f, twist: 40.0f, hips: 30.0f,
                        lean: 16.0f, tilt: -2.0f, drop: 0.16f, lead: -1.0f, depth: 0.60f, reach: 1.0f), new Vector3(0.30f, 1.38f, 0.30f), 5.0f);
                    Key follow = Pose(0.0f, Ease.SlowIn, new Vector3(0.46f, 1.40f, 0.15f), cut, 60.0f, elbow: 0.45f, twist: 62.0f, hips: 44.0f,
                        lean: 4.0f, tilt: 0.0f, drop: 0.11f, lead: -1.0f, depth: 0.55f, reach: 0.6f);
                    return Assemble(kind, SpearReadyKey, windup, contact, follow);
                }
                default:
                {
                    // THE ONE-HANDED HEAVY: INTO THE GROUND (owner, 2026-11-13: "a fourth downward slash that hits the ground and has like a
                    // sparks effect from the ground ... to replace our charged attack"). Raised over the head and drawn back behind it, the
                    // body arched back under it and held there (the tell); then over the top and down the middle, the body folding into a
                    // deep lunge after it, the hand driven down by the front knee and the blade into the ground ahead (the clip's lunge takes
                    // the hand lower than these keys alone do, and KeepTipAboveGround rests the tip on the ground; SwordPoseDriver throws the sparks), the free arm thrown up behind. It stops dead: it hit the ground.
                    CutPlane cut = Overhead;
                    Key windup = FreeArm(Pose(0.0f, Ease.Smooth, new Vector3(0.45f, 2.45f, -0.16f), cut, -165.0f,
                        elbow: 0.55f, twist: 12.0f, hips: 5.0f, lean: -12.0f, tilt: 0.0f, drop: 0.06f, lead: -0.5f, depth: 0.40f), new Vector3(0.10f, -0.35f, 0.78f));
                    Key contact = FreeArm(Arc(Pose(0.0f, Ease.Snap, new Vector3(0.40f, 1.20f, 0.52f), cut, 27.0f,
                        elbow: 0.20f, twist: -10.0f, hips: -8.0f, lean: 40.0f, tilt: 0.0f, drop: 0.30f, lead: -1.0f, depth: 0.85f, reach: 1.0f),
                        new Vector3(0.50f, 2.35f, 0.40f), 1.0f), new Vector3(-0.50f, 0.05f, -0.72f));
                    Key follow = FreeArm(Pose(0.0f, Ease.SlowIn, new Vector3(0.40f, 1.16f, 0.48f), cut, 28.0f,
                        elbow: 0.30f, twist: -12.0f, hips: -10.0f, lean: 44.0f, tilt: 0.0f, drop: 0.34f, lead: -1.0f, depth: 0.85f, reach: 0.6f), new Vector3(-0.50f, 0.10f, -0.72f));
                    return Assemble(kind, ready1, windup, contact, follow);
                }
            }
        }

        // ---- evaluation -----------------------------------------------------------------------------------------------------------------

        private static float Eased(Ease ease, float u)
        {
            u = Mathf.Clamp01(u);
            switch (ease)
            {
                case Ease.Smooth: return u * u * (3.0f - 2.0f * u);
                case Ease.SlowIn: return 1.0f - (1.0f - u) * (1.0f - u) * (1.0f - u);
                case Ease.Snap: return u * u * u;
                case Ease.Overshoot:
                {
                    float v = u - 1.0f;
                    return 1.0f + (OvershootPull + 1.0f) * v * v * v + OvershootPull * v * v;
                }
                default: return u;
            }
        }

        private static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float u)
        {
            float v = 1.0f - u;
            return v * v * a + 2.0f * v * u * c + u * u * b;
        }

        /// <summary>The pose at <paramref name="t01"/> (0 to 1) through an attack of the given kind.</summary>
        public static SwordFrame Evaluate(SwordStrikeKind kind, float t01)
        {
            t01 = Mathf.Clamp01(t01);
            SwordFrame frame = Sample(KeysFor(kind), t01, !IsOneHanded(kind));
            frame.HoldsItsLine = IsSpear(kind) && !IsHeavy(kind) ? 1.0f : 0.0f;
            if (IsChain(kind))
            {
                frame.FreeHandWeight = 0.0f;   // both arms are the clip's (ChainMotion)
            }
            frame.Steps = StepsAt(kind, t01);
            return frame;
        }

        /// <summary>
        /// ONE STEP A CUT, AND BOTH FEET DOWN FOR THE BLOW (the one-handed chain): only the foot the cut strides on may step, and it may not set off once it could
        /// not land before the contact. Nothing else leaves the ground until the blow's pose has been held, unless the leg can no longer reach it. Left to the stance
        /// alone, the feet shuffled back and forth and were often in the air as the blade landed. They catch up in the recovery.
        /// </summary>
        private static FootSteps StepsAt(SwordStrikeKind kind, float t01)
        {
            FootSteps stride;
            switch (kind)
            {
                case SwordStrikeKind.Slash1H:
                case SwordStrikeKind.Finisher1H:
                    stride = FootSteps.OnlyLeft;
                    break;
                case SwordStrikeKind.Cut1H:
                    stride = FootSteps.OnlyRight;
                    break;
                default:
                    return FootSteps.Any;
            }
            StrikeTiming timing = TimingOf(kind);
            float seconds = t01 * timing.Total;
            if (seconds > timing.Contact + timing.Follow + timing.Settle)
            {
                return FootSteps.Any;
            }
            return seconds < timing.Contact - SwordFootwork.StepSeconds ? stride : FootSteps.None;
        }

        private static Key[] _rebound1H;
        private static Key[] _rebound2H;

        /// <summary>The pose at <paramref name="t01"/> (0 to 1) through a rebound off a guard (<see cref="Rebound1HName"/>).</summary>
        public static SwordFrame Rebound(bool oneHanded, float t01)
        {
            Key[] keys = oneHanded ? (_rebound1H ?? (_rebound1H = BuildRebound(true))) : (_rebound2H ?? (_rebound2H = BuildRebound(false)));
            return Sample(keys, Mathf.Clamp01(t01), !oneHanded);
        }

        /// <summary>
        /// Thrown back: the hand up beside and behind the shoulder, the blade pointing up and back over it, the edge out at whoever blocked it,
        /// the shoulders turned open to the right and the body leaning away (fast out of the contact, slowing as it goes); held there a moment,
        /// wide open; then gathered back into the ready stance. The start is wherever the cut was when it struck (the pose driver takes over
        /// from it).
        /// </summary>
        private static Key[] BuildRebound(bool oneHanded)
        {
            Key ready = oneHanded ? ReadyKey1H : ReadyKey2H;
            Key thrown = oneHanded
                ? FreeArm(Pose(0.24f, Ease.SlowIn, new Vector3(0.78f, 2.02f, -0.12f), new Vector3(0.45f, 0.80f, -0.40f), Vector3.forward,
                    elbow: 0.75f, twist: 42.0f, hips: 18.0f, lean: -16.0f, tilt: -5.0f, drop: 0.10f, lead: -0.5f, depth: 0.60f), new Vector3(-0.35f, -0.50f, 0.72f))
                : Pose(0.24f, Ease.SlowIn, new Vector3(0.50f, 2.02f, -0.02f), new Vector3(0.30f, 0.85f, -0.43f), Vector3.forward,
                    elbow: 0.60f, twist: 42.0f, hips: 18.0f, lean: -15.0f, tilt: -4.0f, drop: 0.10f, lead: -1.0f, depth: 0.60f);
            return new[] { ready, thrown, Hold(thrown, 0.50f), At(ready, 1.0f) };
        }

        /// <summary>
        /// A blade stopped on a guard at fighting distance: rising steeply to cross the blocker's blade, its point above and short of their head, the hand out to the right where
        /// the game's camera sees it past the player's own head. Left where the strike had it, a blade 1.4 m long
        /// at under 2 m went through the blocker and under their guard, and the freeze held it there. Where the two blades cross varies a little with the distance; a pose
        /// (not an aim at the real guard) so another player's copy, told only the rebound's name, shows the same.
        /// </summary>
        private static readonly Vector3 StoppedHand1H = new Vector3(0.42f, 1.72f, 0.42f);

        private static readonly Vector3 StoppedHand2H = new Vector3(0.22f, 1.66f, 0.42f);

        private static readonly Vector3 StoppedBlade = new Vector3(-0.25f, 0.80f, 0.55f);

        /// <summary>One-handed, the blade stands steeper: the chain's first cut comes down out of a deeper lunge, nearer the blocker, and the point has to stay short of their head.</summary>
        private static readonly Vector3 StoppedBlade1H = new Vector3(-0.25f, 0.88f, 0.40f);

        /// <summary><paramref name="from"/> (the cut as the blade struck) <paramref name="t"/> of the way to stopped on the guard: the blade and the hand only, the body stays as it was.</summary>
        public static SwordFrame StoppedOnGuard(in SwordFrame from, bool oneHanded, float t)
        {
            SwordFrame stopped = from;
            stopped.Hand = ((oneHanded ? StoppedHand1H : StoppedHand2H) - RightShoulder(from.TwistDegrees)) / ArmMetres;
            stopped.Blade = (oneHanded ? StoppedBlade1H : StoppedBlade).normalized;
            stopped.Edge = (Vector3.forward - stopped.Blade * Vector3.Dot(Vector3.forward, stopped.Blade)).normalized;   // the edge on the guard
            return Lerp(from, stopped, t);
        }

        /// <summary>How long a guard that took a blow takes to come back, seconds.</summary>
        public const float GuardJoltSeconds = 0.34f;

        /// <summary>The share of that it takes to be knocked back: sudden, then a slower recovery.</summary>
        private const float GuardJoltPeakShare = 0.18f;

        /// <summary>
        /// <paramref name="frame"/> as a blow knocks it back, <paramref name="t01"/> of the way through <see cref="GuardJoltSeconds"/>: the hand driven in toward the chest
        /// and up, the tip knocked back, the shoulders turned and the body leaning away and sinking under the weight of it. Nothing at either end.
        /// </summary>
        public static SwordFrame GuardJolted(SwordFrame frame, float t01)
        {
            t01 = Mathf.Clamp01(t01);
            float shape = t01 < GuardJoltPeakShare ? t01 / GuardJoltPeakShare : 1.0f - (t01 - GuardJoltPeakShare) / (1.0f - GuardJoltPeakShare);
            float amount = Mathf.SmoothStep(0.0f, 1.0f, shape);
            frame.Hand += new Vector3(0.05f, 0.12f, -0.24f) * amount;
            frame.Blade = Vector3.Slerp(frame.Blade, (frame.Blade + new Vector3(0.0f, 0.3f, -0.7f)).normalized, amount);
            frame.TwistDegrees += 10.0f * amount;
            frame.LeanDegrees -= 12.0f * amount;
            frame.HipDrop += 0.05f * amount;
            return frame;
        }

        /// <summary>The pose at <paramref name="t01"/> along a run of keys.</summary>
        private static SwordFrame Sample(Key[] keys, float t01, bool twoHanded)
        {

            int i = 0;
            while (i < keys.Length - 2 && t01 >= keys[i + 1].T)
            {
                i++;
            }
            Key a = keys[i];
            Key b = keys[i + 1];
            float span = Mathf.Max(b.T - a.T, 1e-4f);
            float through = (t01 - a.T) / span;
            float u = Eased(b.Ease, through);
            // The hand and the body may overshoot (Ease.Overshoot runs u past 1 and back); the blade's turn, the elbow and the feet never do.
            float uc = Mathf.Clamp01(u);
            float staged = Mathf.Clamp01(through);
            float hipsU = b.IsStaged ? Mathf.Pow(staged, StagedHipsPower) : u;
            float shouldersU = b.IsStaged ? Mathf.Pow(staged, StagedShouldersPower) : u;
            float handU = b.IsStaged ? Mathf.Pow(staged, StagedHandPower) : u;

            Vector3 blade;
            Vector3 edge;
            if (a.OnPlane && b.OnPlane && a.Plane.Forward == b.Plane.Forward && a.Plane.Across == b.Plane.Across)
            {
                // Both ends in the same cut's plane: the blade turns IN the plane (a flat slash stays flat), the edge its tangent (leading).
                float angle = Mathf.Lerp(a.Angle, b.Angle, uc);
                blade = a.Plane.Blade(angle);
                edge = a.Plane.Edge(angle) * Mathf.Sign(b.Angle - a.Angle + 1e-6f);
                if (Mathf.Abs(b.Angle - a.Angle) < 1e-3f)
                {
                    edge = a.Edge;   // a hold: the edge stays as the key has it
                }
                else if (b.RollsOver)
                {
                    Vector3 rolled = b.RolledEdge - blade * Vector3.Dot(b.RolledEdge, blade);
                    if (rolled.sqrMagnitude > 1e-6f)
                    {
                        edge = Vector3.Slerp(edge, rolled.normalized, uc);
                    }
                }
            }
            else
            {
                blade = b.HasVia ? Vector3.Slerp(Vector3.Slerp(a.Blade, b.BladeVia, uc), Vector3.Slerp(b.BladeVia, b.Blade, uc), uc) : Vector3.Slerp(a.Blade, b.Blade, uc);
                edge = Vector3.Slerp(a.Edge, b.Edge, uc);
            }

            var key = new Key
            {
                Hand = b.HasControl ? Bezier(a.Hand, b.Control, b.Hand, handU) : Vector3.LerpUnclamped(a.Hand, b.Hand, handU),
                Blade = blade,
                Edge = edge,
                ElbowOut = Mathf.Lerp(a.ElbowOut, b.ElbowOut, uc),
                Twist = Mathf.LerpUnclamped(a.Twist, b.Twist, shouldersU),
                Hips = Mathf.LerpUnclamped(a.Hips, b.Hips, hipsU),
                Lean = Mathf.LerpUnclamped(a.Lean, b.Lean, shouldersU),
                Tilt = Mathf.LerpUnclamped(a.Tilt, b.Tilt, shouldersU),
                Drop = Mathf.LerpUnclamped(a.Drop, b.Drop, hipsU),
                Lead = Mathf.Lerp(a.Lead, b.Lead, uc),
                Depth = Mathf.Lerp(a.Depth, b.Depth, uc),
                Reach = Mathf.Lerp(a.Reach, b.Reach, uc),
            };
            if (a.HasFreeHand || b.HasFreeHand)
            {
                key.HasFreeHand = true;
                // Round from the shoulder, as an arm swings: straight across the chord it would fold in passing.
                key.FreeHand = Vector3.Slerp(FreeHandFor(a), FreeHandFor(b), uc);
            }
            return Frame(key, 1.0f, twoHanded);
        }

        private static SwordFrame Frame(Key key, float weight, bool twoHanded)
        {
            Vector3 blade = key.Blade.sqrMagnitude > 1e-6f ? key.Blade.normalized : Vector3.forward;
            Vector3 edge = key.Edge - blade * Vector3.Dot(key.Edge, blade);
            if (edge.sqrMagnitude < 1e-6f)
            {
                edge = Vector3.Cross(blade, Vector3.up);
            }
            return new SwordFrame
            {
                Active = true,
                Weight = weight,
                Hand = key.Hand,
                Blade = blade,
                Edge = edge.normalized,
                ElbowOut = key.ElbowOut,
                TwistDegrees = key.Twist,
                HipTwistDegrees = key.Hips,
                LeanDegrees = key.Lean,
                TiltDegrees = key.Tilt,
                HipDrop = key.Drop,
                StanceLead = key.Lead,
                StanceDepth = key.Depth,
                Footwork = 1.0f,
                TwoHanded = twoHanded,
                FreeHand = twoHanded ? Vector3.zero : FreeHandFor(key),
                FreeElbowOut = FreeHandElbowOut,
                FreeHandWeight = twoHanded ? 0.0f : 1.0f,
                Reach = key.Reach,
            };
        }

        /// <summary>The free hand through a one-handed attack: hanging relaxed at the side, swinging against the cut for balance (<see cref="FreeHandRelaxed"/>).</summary>
        private static Vector3 FreeHandFor(Key key)
        {
            if (key.HasFreeHand)
            {
                return key.FreeHand;
            }
            // Forward while the sword hand is out on the right (wound up), back as it crosses to the left (the cut through): against the sword.
            float balance = Mathf.Clamp((key.Hand.x - 0.15f) * 0.5f, -1.0f, 1.0f) * FreeHandBalanceSwing;
            return FreeHandRelaxed + new Vector3(0.0f, 0.0f, balance);
        }

        /// <summary>
        /// Halfway (by <paramref name="t"/>) between two poses: positions and angles straight, the blade and edge turned, the hands' hold from
        /// <paramref name="b"/>. How one attack takes over from the pose the body is actually in (the last one's recovery, a guard, the carry).
        /// </summary>
        public static SwordFrame Lerp(in SwordFrame a, in SwordFrame b, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 blade = Vector3.Slerp(a.Blade, b.Blade, t);
            if (blade.sqrMagnitude < 1e-6f) blade = b.Blade;
            blade.Normalize();
            Vector3 edge = Vector3.Slerp(a.Edge, b.Edge, t);
            edge -= blade * Vector3.Dot(edge, blade);
            if (edge.sqrMagnitude < 1e-6f) edge = Vector3.Cross(blade, Vector3.up);
            return new SwordFrame
            {
                Active = true,
                Weight = Mathf.Lerp(a.Weight, b.Weight, t),
                Hand = Vector3.Lerp(a.Hand, b.Hand, t),
                Blade = blade,
                Edge = edge.normalized,
                ElbowOut = Mathf.Lerp(a.ElbowOut, b.ElbowOut, t),
                TwistDegrees = Mathf.Lerp(a.TwistDegrees, b.TwistDegrees, t),
                HipTwistDegrees = Mathf.Lerp(a.HipTwistDegrees, b.HipTwistDegrees, t),
                LeanDegrees = Mathf.Lerp(a.LeanDegrees, b.LeanDegrees, t),
                TiltDegrees = Mathf.Lerp(a.TiltDegrees, b.TiltDegrees, t),
                HipDrop = Mathf.Lerp(a.HipDrop, b.HipDrop, t),
                StanceLead = Mathf.Lerp(a.StanceLead, b.StanceLead, t),
                StanceDepth = Mathf.Lerp(a.StanceDepth, b.StanceDepth, t),
                Footwork = Mathf.Lerp(a.Footwork, b.Footwork, t),
                Steps = b.Steps,
                TwoHanded = b.TwoHanded,
                FreeHand = Vector3.Lerp(a.FreeHand, b.FreeHand, t),
                FreeElbowOut = Mathf.Lerp(a.FreeElbowOut, b.FreeElbowOut, t),
                FreeHandWeight = Mathf.Lerp(a.FreeHandWeight, b.FreeHandWeight, t),
                Reach = Mathf.Lerp(a.Reach, b.Reach, t),
                ForearmAlign = Mathf.Lerp(a.ForearmAlign, b.ForearmAlign, t),
                WristRollDegrees = Mathf.Lerp(a.WristRollDegrees, b.WristRollDegrees, t),
                ElbowFindsTheGrip = Mathf.Lerp(a.ElbowFindsTheGrip, b.ElbowFindsTheGrip, t),
                HoldsItsLine = Mathf.Lerp(a.HoldsItsLine, b.HoldsItsLine, t),
            };
        }

        /// <summary>
        /// The blade's tip relative to the right shoulder, in body metres, for a frame: the hand plus the blade, for checking reach and clearance
        /// (<paramref name="armLength"/> metres from the shoulder to the wrist, <paramref name="bladeLength"/> metres from the wrist to the tip).
        /// </summary>
        public static Vector3 TipOffset(in SwordFrame frame, float armLength, float bladeLength)
        {
            return frame.Hand * armLength + frame.Blade * bladeLength;
        }
    }
}
