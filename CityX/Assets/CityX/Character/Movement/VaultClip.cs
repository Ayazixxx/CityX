using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE VAULT AS THE BODY'S OWN MOVE (owner, 2026-11-19: the vaults "could use a lot of improvement"; 2026-12-06: "work on improving the
    /// vaulting", then: "ok do the other vaults too"). The path-only vault leant a body over the obstacle with its hands on the top and its
    /// legs hanging. These are clips made in Blender for this body (SourceArt/Vault), one for each kind of obstacle (<see cref="For"/>):
    ///  * <see cref="Speed"/>: a fence or a low wall, over on one hand with the legs thrown out to the side;
    ///  * <see cref="Hurdle"/>: something low, cleared in the run's own stride with no hand on it;
    ///  * <see cref="Kong"/>: straight over on both hands with the knees tucked through, where there is no room to throw the legs out
    ///    (between two posts, through a window);
    ///  * <see cref="High"/>: a wall as high as the chest, a jump onto both hands and the legs swung over;
    ///  * <see cref="Step"/>: something too deep to clear, up onto it with one foot and off the far side.
    ///
    /// Each clip is made over a REFERENCE obstacle, with the body's steady travel taken out of it. The game carries the body itself, at a
    /// steady pace from where the vault starts to where it lands, and fits the clip to the real obstacle three ways:
    ///  * in TIME: the clip is over the middle of its obstacle at <see cref="OverSeconds"/>, and is played faster or slower either side of
    ///    that so the body is over the middle of the real one then (<see cref="Timing"/>);
    ///  * in HEIGHT: the body is carried higher by however much the real top is over the reference's while it is over it, and comes down to
    ///    wherever the ground past it is (<see cref="Height"/>); past a long drop the vault ends in the air and the body falls the rest;
    ///  * the HANDS, or the FOOT: put on the real top while the clip has them there (PlayerLocomotion.SetVaultHand, SetVaultFoot).
    ///
    /// What none of them fits is left to the path-only vault: a low opening that has to be dived through, a high top that is deep as
    /// well, a top that hardly stands over the ground past it.
    /// </summary>
    public sealed class VaultClip
    {
        public const string Resource = "Vault/VaultMotion";

        /// <summary>What a clip puts on the top of the obstacle.</summary>
        public enum Contact
        {
            None,
            OneHand,
            /// <summary>Both hands; the second may let go before the first (<see cref="LetGoSeconds"/>).</summary>
            BothHands,
            Foot,
        }

        // Each clip's own numbers are those of SourceArt/Vault/vault_pose.py (its Move and its events, to the frame): change them in both.
        // VaultClipTests holds the events and the lengths against the exported file.

        public static readonly VaultClip Speed = new VaultClip("speed_l", "speed_r", Contact.OneHand)
        {
            ReferenceTop = 1.0f, ReferenceAt = 1.0f, Travel = 2.45f, Seconds = 0.66f,
            PushSeconds = 6.0f / 60.0f, PlantSeconds = 8.0f / 60.0f, ReleaseSeconds = 19.0f / 60.0f, LandSeconds = 32.0f / 60.0f,
            DownSeconds = 19.0f / 60.0f, FallMetres = 0.48f,
            Aside = 0.42f, OverTop = 0.09f, Pace = 4.4f,
            LowestTop = 0.7f, HighestTop = 1.3f, RoomOverTheTop = 1.7f, EntryHeight = 2.6f,
        };

        public static readonly VaultClip Hurdle = new VaultClip("hurdle_l", "hurdle_r", Contact.None)
        {
            ReferenceTop = 0.55f, ReferenceAt = 1.1f, Travel = 2.3f, Seconds = 0.56f,
            PushSeconds = 5.0f / 60.0f, LandSeconds = 26.0f / 60.0f,
            DownSeconds = 0.33f, FallMetres = 0.27f,
            Pace = 5.0f,
            LowestTop = 0.0f, HighestTop = 0.7f, RoomOverTheTop = 2.15f, EntryHeight = 2.75f,
        };

        public static readonly VaultClip Kong = new VaultClip("kong", "kong", Contact.BothHands)
        {
            ReferenceTop = 1.0f, ReferenceAt = 1.6f, Travel = 3.33f, Seconds = 0.90f,
            PushSeconds = 5.0f / 60.0f, PlantSeconds = 8.0f / 60.0f, ReleaseSeconds = 18.0f / 60.0f, LetGoSeconds = 18.0f / 60.0f,
            LandSeconds = 43.0f / 60.0f,
            DownSeconds = 0.47f, FallMetres = 0.70f,
            Aside = 0.30f, OtherAside = 0.30f, OverTop = 0.09f, Pace = 4.2f,
            LowestTop = 0.55f, HighestTop = 2.1f, RoomOverTheTop = 1.65f, EntryHeight = 2.45f,
        };

        public static readonly VaultClip High = new VaultClip("high_l", "high_r", Contact.BothHands)
        {
            ReferenceTop = 1.7f, ReferenceAt = 1.3f, Travel = 3.15f, Seconds = 1.05f,
            PushSeconds = 7.0f / 60.0f, PlantSeconds = 12.0f / 60.0f, LetGoSeconds = 17.0f / 60.0f, ReleaseSeconds = 31.0f / 60.0f,
            LandSeconds = 51.0f / 60.0f,
            DownSeconds = 31.0f / 60.0f, FallMetres = 1.22f,
            Aside = 0.42f, OtherAside = 0.22f, OverTop = 0.09f, Pace = 3.4f,
            LowestTop = 1.3f, HighestTop = 2.1f, RoomOverTheTop = 1.75f, EntryHeight = 2.6f,
        };

        public static readonly VaultClip Step = new VaultClip("step_l", "step_r", Contact.Foot)
        {
            ReferenceTop = 0.9f, ReferenceAt = 1.5f, Travel = 3.6f, Seconds = 0.90f,
            PushSeconds = 5.0f / 60.0f, PlantSeconds = 19.0f / 60.0f, ReleaseSeconds = 28.0f / 60.0f, LandSeconds = 44.0f / 60.0f,
            DownSeconds = 28.0f / 60.0f, FallMetres = 0.70f,
            Aside = 0.15f, OverTop = 0.135f, Pace = 4.4f,
            LowestTop = 0.0f, HighestTop = 1.3f, RoomOverTheTop = 2.4f, EntryHeight = 2.8f,
        };

        /// <summary>Every clip, in the order other players are told of them by (PlayerVaulting): add to the end.</summary>
        public static readonly VaultClip[] All = { Speed, Hurdle, Kong, High, Step };

        // What every clip shares.

        /// <summary>A top deeper than this, metres, is not cleared in one swing or one stride: it is stepped onto (<see cref="Step"/>).</summary>
        public const float ThickestTop = 0.5f;

        /// <summary>
        /// A landing more than this far below where the vault starts, metres, is not landed by the clip: the vault ends in the air past
        /// the obstacle and the body falls the rest, as it falls from anything.
        /// </summary>
        public const float MostDrop = 1.0f;

        /// <summary>The top stands at least this far over the ground past it, metres: lower and the far side is a step up onto something, not the far side of an obstacle.</summary>
        public const float LeastOverTheLanding = 0.5f;

        /// <summary>Either side of the top a clip is played at most this many times its own speed, so a vault begun pressed against a fence is still seen.</summary>
        public const float FastestPlay = 1.5f;

        /// <summary>The body leaves a vault that ends in the air already coming down at this, metres a second.</summary>
        public const float AirFallSpeed = 1.5f;

        /// <summary>The segment with the left hand on the top (one hand), the left hand staying (both), the left foot on the top, or the left leg leading (none).</summary>
        public readonly string Left;

        public readonly string Right;

        public readonly Contact On;

        /// <summary>How high the top the clip goes over is, metres over the ground it starts on.</summary>
        public float ReferenceTop { get; private set; }

        /// <summary>How far along the clip's travel the middle of its obstacle is, and how far the body travels in it, start to end, metres.</summary>
        public float ReferenceAt { get; private set; }

        public float Travel { get; private set; }

        public float Seconds { get; private set; }

        /// <summary>The foot that takes off is still on the ground until here; the body starts to be carried up to a higher top from here.</summary>
        public float PushSeconds { get; private set; }

        /// <summary>The hand or the foot is on the top from <see cref="PlantSeconds"/> to <see cref="ReleaseSeconds"/>.</summary>
        public float PlantSeconds { get; private set; }

        public float ReleaseSeconds { get; private set; }

        /// <summary>Of two hands, the second is off the top from here (the first stays until <see cref="ReleaseSeconds"/>).</summary>
        public float LetGoSeconds { get; private set; }

        /// <summary>The foot comes down: the body is where it lands, and the run has it from here.</summary>
        public float LandSeconds { get; private set; }

        /// <summary>The body starts to come down from its height over the top.</summary>
        public float DownSeconds { get; private set; }

        /// <summary>How far the hips come down in the clip from over the top to the landing, metres: what a longer drop is timed against.</summary>
        public float FallMetres { get; private set; }

        /// <summary>The hand (or the foot) comes down this far to its own side of the body's line; of two hands, the second this far to the other. Metres.</summary>
        public float Aside { get; private set; }

        public float OtherAside { get; private set; }

        /// <summary>The wrist (or the ankle) is this far over the top it is on, metres.</summary>
        public float OverTop { get; private set; }

        /// <summary>The pace the body is carried over at, metres a second: a sprint slowed, never stopped.</summary>
        public float Pace { get; private set; }

        /// <summary>The clip is for tops between these, metres over the ground the vault starts on.</summary>
        public float LowestTop { get; private set; }

        public float HighestTop { get; private set; }

        /// <summary>
        /// The free height the move needs over the top, metres: the body's own as it goes over, and, under a lintel, enough for the
        /// head as it comes to it (<see cref="EntryHeight"/> over the ground the vault starts on).
        /// </summary>
        public float RoomOverTheTop { get; private set; }

        public float EntryHeight { get; private set; }

        /// <summary>The clip is over the middle of its obstacle.</summary>
        public float OverSeconds => Seconds * ReferenceAt / Travel;

        /// <summary>
        /// How far past the middle of its obstacle the clip comes down by itself, metres. The game's landing is the nearest ground past
        /// the obstacle; where the ground goes on, the body is brought down this far on, and the clip is not hurried to a nearer one.
        /// </summary>
        public float OwnLanding => Travel / Seconds * (LandSeconds - OverSeconds);

        /// <summary>Where the clip is when a vault that ends in the air lets the body go: on its way down, the legs not yet out for the ground.</summary>
        public float AirSeconds => (DownSeconds + LandSeconds) * 0.5f;

        private VaultClip(string left, string right, Contact on)
        {
            Left = left;
            Right = right;
            On = on;
        }

        /// <summary>The clip's segment for one side.</summary>
        public string Segment(bool left) => left ? Left : Right;

        /// <summary>Whether the clip is for a top <paramref name="rise"/> over the start with <paramref name="headroom"/> of free height over it.</summary>
        public bool Takes(float rise, float headroom)
        {
            return rise >= LowestTop && rise <= HighestTop && headroom >= Mathf.Max(RoomOverTheTop, EntryHeight - rise);
        }

        /// <summary>
        /// The move for an obstacle, by its shape: its top <paramref name="rise"/> over where the vault starts and
        /// <paramref name="thickness"/> through, the landing <paramref name="drop"/> below the start (negative: above it), and
        /// <paramref name="headroom"/> of free height over the top (open sky: any large number). <paramref name="roomToSwing"/>: there
        /// is room either side to throw the legs out (PlayerVaulting looks). Null: none fits, and the vault is the path's.
        /// </summary>
        public static VaultClip For(float rise, float thickness, float drop, float headroom, bool roomToSwing)
        {
            if (rise + drop < LeastOverTheLanding)
            {
                return null;
            }
            if (thickness > ThickestTop)
            {
                return Step.Takes(rise, headroom) ? Step : null;
            }
            if (rise < Speed.LowestTop)
            {
                if (Hurdle.Takes(rise, headroom))
                {
                    return Hurdle;
                }
            }
            else
            {
                VaultClip swing = rise <= Speed.HighestTop ? Speed : High;
                if (roomToSwing && swing.Takes(rise, headroom))
                {
                    return swing;
                }
            }
            return Kong.Takes(rise, headroom) ? Kong : null;
        }

        /// <summary>How long the body takes to the middle of the top and from there to the landing, and where the clip is at each moment of it.</summary>
        public readonly struct Timing
        {
            public readonly VaultClip Clip;

            public readonly float BeforeTheTop;

            public readonly float AfterTheTop;

            /// <summary>The vault ends in the air past the obstacle (a long drop), the clip at <see cref="AirSeconds"/>, not at the landing.</summary>
            public readonly bool EndsInTheAir;

            public Timing(VaultClip clip, float beforeTheTop, float afterTheTop, bool endsInTheAir = false)
            {
                Clip = clip;
                BeforeTheTop = Mathf.Max(0.01f, beforeTheTop);
                AfterTheTop = Mathf.Max(0.01f, afterTheTop);
                EndsInTheAir = endsInTheAir;
            }

            /// <summary>Start to landing (or to where the body is let go in the air), seconds.</summary>
            public float Seconds => BeforeTheTop + AfterTheTop;

            /// <summary>Where the clip is when the vault itself is over.</summary>
            public float UntilSeconds => EndsInTheAir ? Clip.AirSeconds : Clip.LandSeconds;

            /// <summary>Where the clip stops being shown: its end, or, let go in the air, where its landing would have been.</summary>
            public float EndSeconds => EndsInTheAir ? Clip.LandSeconds : Clip.Seconds;

            /// <summary>
            /// Where the clip is <paramref name="elapsed"/> seconds into the vault: at <see cref="OverSeconds"/> when the body is over the middle
            /// of the top, at <see cref="UntilSeconds"/> as the vault ends, and at its own speed from there on.
            /// </summary>
            public float ClipSeconds(float elapsed)
            {
                if (Clip == null)
                {
                    return 0.0f;
                }
                if (elapsed <= BeforeTheTop)
                {
                    return Clip.OverSeconds * Mathf.Clamp01(elapsed / BeforeTheTop);
                }
                if (elapsed <= Seconds)
                {
                    return Mathf.Lerp(Clip.OverSeconds, UntilSeconds, (elapsed - BeforeTheTop) / AfterTheTop);
                }
                return Mathf.Min(EndSeconds, UntilSeconds + (elapsed - Seconds));
            }

            /// <summary>How far along its way (0 the start, 1 the landing) the body is: carried at one pace before the top and one after it.</summary>
            public float Along(float elapsed, float toTheTop, float pastTheTop)
            {
                float whole = Mathf.Max(0.001f, toTheTop + pastTheTop);
                if (elapsed <= BeforeTheTop)
                {
                    return toTheTop / whole * Mathf.Clamp01(elapsed / BeforeTheTop);
                }
                return (toTheTop + pastTheTop * Mathf.Clamp01((elapsed - BeforeTheTop) / AfterTheTop)) / whole;
            }
        }

        /// <summary>
        /// The timing for a vault with <paramref name="toTheTop"/> metres to go to the middle of the top and <paramref name="pastTheTop"/> from
        /// there to the landing, which is <paramref name="drop"/> metres below the start. Each part takes what the pace makes it, but never so
        /// little that the clip would flash past, and coming down, never less than a fall from that height takes. Past
        /// <see cref="MostDrop"/> the vault ends in the air.
        /// </summary>
        public Timing TimingFor(float toTheTop, float pastTheTop, float drop)
        {
            bool endsInTheAir = drop > MostDrop;
            float before = Mathf.Max(toTheTop / Pace, OverSeconds / FastestPlay);
            float fall = endsInTheAir ? 1.0f : Mathf.Sqrt(1.0f + Mathf.Max(0.0f, drop) / FallMetres);
            float until = endsInTheAir ? AirSeconds : LandSeconds;
            float after = Mathf.Max(pastTheTop / Pace, (until - OverSeconds) / FastestPlay * fall);
            return new Timing(this, before, after, endsInTheAir);
        }

        /// <summary>
        /// How far over where the vault started the body is carried, with the clip at <paramref name="clipSeconds"/>: up by however much
        /// the real top (<paramref name="rise"/> over the start) is over the reference's while the body is over it (down, for a lower one:
        /// the clip's own hop is the reference's height), and down to the landing, <paramref name="drop"/> below the start, from the top
        /// on. A vault that ends in the air comes down no further than the clip does: the fall is the rest.
        /// </summary>
        public float Height(float clipSeconds, float rise, float drop, bool endsInTheAir = false)
        {
            float over = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(PushSeconds, OverSeconds, clipSeconds))
                - Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(DownSeconds, LandSeconds, clipSeconds));
            float down = endsInTheAir ? 0.0f : Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(OverSeconds, LandSeconds, clipSeconds));
            return (rise - ReferenceTop) * over - drop * down;
        }

        /// <summary>
        /// How much of the body the clip has: all of it once it has come in, and less and less from the landing to its end (let go in
        /// the air: from there to where its landing would have been, into the fall).
        /// </summary>
        public float Weight(float elapsed, float clipSeconds, float blendInSeconds, bool endsInTheAir = false)
        {
            float coming = blendInSeconds > 0.0f ? Mathf.Clamp01(elapsed / blendInSeconds) : 1.0f;
            float from = endsInTheAir ? AirSeconds : LandSeconds;
            float to = endsInTheAir ? LandSeconds : Seconds;
            float going = 1.0f - Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(from, to, clipSeconds));
            return coming * going;
        }

        /// <summary>
        /// How firmly the hand (or the foot) is held on the top: on it from the plant to the release, reaching for it and leaving it
        /// over <paramref name="easeSeconds"/> either side. 0 for a clip that puts nothing on the top.
        /// </summary>
        public float OnTop(float clipSeconds, float easeSeconds = 0.05f) => Held(clipSeconds, ReleaseSeconds, easeSeconds);

        /// <summary>The same for the second of two hands, which may let go first.</summary>
        public float OtherOnTop(float clipSeconds, float easeSeconds = 0.05f) => On == Contact.BothHands ? Held(clipSeconds, LetGoSeconds, easeSeconds) : 0.0f;

        private float Held(float clipSeconds, float until, float easeSeconds)
        {
            if (On == Contact.None)
            {
                return 0.0f;
            }
            if (clipSeconds < PlantSeconds)
            {
                return Mathf.Clamp01(1.0f - (PlantSeconds - clipSeconds) / easeSeconds);
            }
            return Mathf.Clamp01(1.0f - (clipSeconds - until) / easeSeconds);
        }

        public static BakedMotion Motion => BakedMotion.Load(Resource);
    }
}
