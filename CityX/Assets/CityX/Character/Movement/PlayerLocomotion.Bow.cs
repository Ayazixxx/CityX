using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// HOLDING, DRAWING AND LOOSING A BOW (docs/ARCHERY.md; owner, 2026-10-28: "make the drawback animations with the string on the bow, maybe
    /// research red dead as a guide", and 2026-12-06: "it feels really crappy ... make it feel like hanzo from overwatch or like red dead
    /// bows"). THE ARROW'S LINE RUNS BESIDE THE HEAD, not through it: this body's head is a ball as wide as its shoulders, and an arrow drawn
    /// to the cheek from a square-on chest went into the face, with the bow and the whole draw hidden behind the head from the camera over the
    /// right shoulder. So the line is laid from an anchor outside the right jaw along the aim, and the body is put round it as an archer's:
    /// turned side-on, the left shoulder leading and the head turned back along the aim; the bow arm across to the line with the bow canted
    /// in the fist; the string hand's fingers hooked on the string under the arrow's nock, its forearm behind the arrow. NOT WANTED, the bow
    /// rides the back (owner, 2026-12-06: "make it so the bow is on his back and he grabs it"): the bow hand reaches behind the waist for
    /// its grip and brings it round to the aim while the string hand fetches an arrow (<see cref="BowTakeSeconds"/>). AIMED, the arrow is
    /// on the string already and the bow is held in close. THE DRAW is all pull, quick at first and settling to the anchor, the bow pushed
    /// out as the string comes back and the shoulders opening with it. THE LOOSE: the fingers open and the hand flicks back along the line,
    /// carries on over the shoulder to the quiver, and brings the next arrow to the string (<see cref="BowRenockSeconds"/>), while the bow
    /// arm and the shoulders ease back in. Posed after the Animator by two-bone IK, the bow itself placed in the fist from here (it hangs
    /// from the bone it is kept on: the spine, a slingshot the hand), on this body and on other players' copies alike: whoever has the bow calls
    /// <see cref="HoldBow"/> every frame it is up and <see cref="LooseBow"/> when it shoots. A slingshot is held and drawn in its own
    /// <see cref="DrawStyle"/> (PlayerLocomotion.Slingshot.cs).
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>How long the arms take to come up to the aim (and down) with a weapon already in the hand (the slingshot), seconds.</summary>
        public const float BowRaiseSeconds = 0.18f;

        /// <summary>A weapon with its own lowered hold (the slingshot) is upright at the aim by this share of the raise: 1 / this.</summary>
        public const float BowUprightByRaise = 2.0f;

        /// <summary>
        /// A BOW RIDES THE BACK until it is wanted (owner, 2026-12-06: "make it so the bow is on his back and he grabs it when you hold right
        /// click or hold click, or just press click"): taking it off the back and up to the aim, an arrow brought to its string from the
        /// quiver meanwhile, takes this long, seconds, and putting it back the same.
        /// </summary>
        public const float BowTakeSeconds = 0.3f;

        /// <summary>The share of it by which the bow hand has reached back to the grip on the back; the rest brings the bow round to the aim.</summary>
        public const float BowReachBy = 0.4f;

        /// <summary>
        /// The share of it by which the string arm is wholly on its own way: from the quiver, where it goes at once, forward to the string
        /// with an arrow (the last leg of <see cref="BowRenockSeconds"/>, so the arrow is there a moment before the bow is).
        /// </summary>
        public const float BowStringArmBy = 0.6f;

        /// <summary>The bow is off the back and in the fist by this share of the way round to the aim: 1 / this.</summary>
        public const float BowInFistByRaise = 4.0f;

        /// <summary>Which way the bow arm's elbow points as its hand reaches behind the waist: out to the left, this much back and down.</summary>
        public const float BowReachElbowBack = 0.7f;

        public const float BowReachElbowDown = 0.2f;

        /// <summary>How long one <see cref="HoldBow"/> keeps the bow up, seconds.</summary>
        public const float BowHoldSeconds = 0.1f;

        /// <summary>
        /// The anchor the arrow's nock is drawn to, from the head's middle in head radii: this far to the right, up (down when negative) and
        /// forward. Outside the corner of the right jaw: the string hand and the arrow clear of the head, and seen past it from the camera.
        /// </summary>
        public static readonly Vector3 BowAnchor = new Vector3(1.3f, -0.45f, 0.25f);

        /// <summary>How far ahead of the anchor the bow's grip is held at full draw, metres (on the built body): the arrow's length, less its head (the arm's reach: nearer, the bow arm is crooked).</summary>
        public const float BowDrawLength = 0.86f;

        /// <summary>...and aimed with the string not drawn: the bow held in closer, pushed out as the string comes back.</summary>
        public const float BowAimedLength = 0.62f;

        /// <summary>
        /// How far behind the grip the string rests, metres: the depth of the bow's one curve from its grip to the line between its tips, and
        /// where the string hand holds the nock with the bow undrawn (BowWeapon.StringRest).
        /// </summary>
        public const float BowNockBehind = 0.26f;

        /// <summary>How far above the grip's middle the arrow lies, metres: on top of the bow hand's fist.</summary>
        public const float BowArrowAbove = 0.07f;

        /// <summary>How far the torso turns side-on (the left shoulder leading), degrees: aimed, and opened further at full draw. The head turns back by the same.</summary>
        public const float BowAimedSideOnDegrees = 35.0f;

        public const float BowDrawnSideOnDegrees = 52.0f;

        /// <summary>How far the bow is canted from upright in the fist, its top limb away from the head, degrees (Hanzo's and Arthur Morgan's tilt).</summary>
        public const float BowCantDegrees = 15.0f;

        /// <summary>
        /// The pull against the draw: quick off the rest and settling into the anchor (1 - (1 - draw)^this), so a short draw visibly bends
        /// the bow and the last of a full one is the strain of holding it.
        /// </summary>
        public const float BowPullEase = 2.0f;

        /// <summary>How fast the bow arm and the shoulders ease back in after a loose, per second (they open with the pull at once).</summary>
        public const float BowCloseInPerSecond = 3.5f;

        /// <summary>
        /// AFTER A LOOSE, the string hand's way back to the string with the next arrow, seconds in all: off the string and straight back along
        /// the arrow's line (the follow-through), on over the shoulder to the quiver, and forward again to the string with an arrow.
        /// </summary>
        public const float BowRenockSeconds = 0.5f;

        /// <summary>The shares of it by which the follow-through ends and the hand is at the quiver (the arrow in it from there on).</summary>
        public const float BowFollowThroughBy = 0.22f;

        public const float BowQuiverBy = 0.52f;

        /// <summary>How far back along the line the hand flicks off the string, metres.</summary>
        public const float BowFollowThroughMetres = 0.16f;

        /// <summary>The quiver's mouth, from the right shoulder in the turned chest's frame: this far out to the right, up and back, metres.</summary>
        public static readonly Vector3 BowQuiver = new Vector3(0.14f, 0.12f, -0.26f);

        /// <summary>
        /// THE HOOK: the first three fingers bent round the string, the arrow's nock between the index and the middle one, the little
        /// finger and the thumb folded away. The string lies in the fingers' first joints (<see cref="BowHookInHand"/>).
        /// </summary>
        public static FingerAmounts BowHook => new FingerAmounts(0.55f, 0.55f, 0.6f, 1.0f, 0.75f);

        /// <summary>Where the hook holds the string, in the right hand bone's frame at the hand's modelled size: between the index and the middle fingers' joints.</summary>
        public static Vector3 BowHookInHand
        {
            get
            {
                FingerAmounts hook = BowHook;
                return (HandGrip.KnuckleInHand(0, hook) + HandGrip.KnuckleInHand(1, hook)) * 0.5f;
            }
        }

        /// <summary>The string hand's flick off a slingshot's pouch on the loose: this far back and out, over this long, seconds.</summary>
        public static readonly Vector3 BowReleaseFlick = new Vector3(0.05f, 0.02f, -0.09f);

        public const float BowReleaseSeconds = 0.22f;

        /// <summary>How fast the draw follows the draw it is told, per second (a copy's, and the eased one here).</summary>
        public const float BowDrawFollowPerSecond = 6.0f;

        /// <summary>
        /// How a drawn weapon is drawn: the bow's (a long pull to beside the jaw, the next arrow fetched from the quiver after the loose) or a
        /// slingshot's (the pebble already in the pouch, a shorter pull, the pouch held at the fork's height, above the grip).
        /// </summary>
        public readonly struct DrawStyle
        {
            /// <summary>How far back from the grip the string hand comes at full draw, metres.</summary>
            public readonly float DrawLength;

            /// <summary>How far above the grip the string hand holds the shot, metres.</summary>
            public readonly float NockAbove;

            /// <summary>Posed as Bully's slingshot (PlayerLocomotion.Slingshot.cs): side-on, the fork arm straight, the pouch drawn to the cheek.</summary>
            public readonly bool Slingshot;

            public DrawStyle(float drawLength, float nockAbove, bool slingshot = false)
            {
                DrawLength = drawLength;
                NockAbove = nockAbove;
                Slingshot = slingshot;
            }

            public static DrawStyle Bow => new DrawStyle(BowDrawLength, BowArrowAbove);
        }

        private Transform _bow;
        private DrawStyle _bowStyle = DrawStyle.Bow;
        private float _bowRaise;
        private float _bowHold;
        private float _bowDraw;
        private float _bowDrawWanted;
        private float _bowRelease;
        private float _bowOpen;
        private float _bowSinceLoose = float.MaxValue;
        private float _bowLoosedPull;
        private Vector3 _bowAim = Vector3.forward;
        private bool _bowOnBack;
        private bool _bowLoweredSettled;
        private Vector3 _bowLoweredPosition;
        private Quaternion _bowLoweredRotation = Quaternion.identity;

        /// <summary>How far the bow is up at the aim, 0 hanging .. 1 aimed.</summary>
        public float BowRaise => _bowRaise;

        /// <summary>How far along the draw the body is, 0..1 (following the draw it is told).</summary>
        public float BowDraw => _bowDraw;

        /// <summary>How far the string is pulled back, 0..1: a bow's quick off the rest and settling into the anchor, a slingshot's as its draw.</summary>
        public float BowPull => _bowStyle.Slingshot ? _bowDraw : 1.0f - Mathf.Pow(1.0f - _bowDraw, BowPullEase);

        /// <summary>The string hand has the shot: an arrow, but for the moments after a loose until the hand has been to the quiver; a slingshot's pebble always.</summary>
        public bool BowArrowInHand => _bowStyle.Slingshot || _bowSinceLoose >= BowRenockSeconds * BowQuiverBy;

        /// <summary>The string hand's fingers are hooked on a bow's string (or round the arrow it is fetching): open only as they let it go.</summary>
        private bool BowHooking => _bow != null && !_bowStyle.Slingshot && _bowRaise > 0.5f && _bowSinceLoose >= BowRenockSeconds * BowFollowThroughBy;

        /// <summary>A bow kept on the back is in the bow hand's fist: from the moment the hand has reached it there until it is put back.</summary>
        private bool BowInFist => _bow != null && _bowOnBack && _bowRaise >= BowReachBy;

        /// <summary>The bow is up and can be drawn: one kept on the back has been taken off it and brought round, an arrow on its string.</summary>
        public bool BowTaken => _bow != null && (!_bowOnBack || _bowRaise >= 1.0f);

        /// <summary>
        /// Where the string hand holds the string now (world): the nock, where the arrow sits, in the hook of a bow's string hand; a
        /// slingshot's pouch, between the pinching fingertips.
        /// </summary>
        public Vector3 BowNock => _handR == null ? transform.position
            : _bowStyle.Slingshot ? SlingshotPinchPoint : _handR.TransformPoint(BowHookInHand * HandScale);

        /// <summary>
        /// A bow (or a slingshot, drawn in its own <paramref name="style"/>) is now this body's. Lowered, it stays where it was put on the bone
        /// it hangs from: a slingshot in the left hand (its own hold, which the owner tunes on the live Transform in the editor), a bow
        /// <paramref name="onTheBack"/>, which the left hand reaches back for and takes when it is wanted.
        /// </summary>
        public void SetBow(Transform bow, DrawStyle style, bool onTheBack)
        {
            _bow = bow;
            _bowStyle = style;
            _bowOnBack = onTheBack && bow != null;
            _bowLoweredSettled = true;
            if (bow != null)
            {
                _bowLoweredPosition = bow.localPosition;
                _bowLoweredRotation = bow.localRotation;
            }
            _bowRaise = 0.0f;
            _bowDraw = 0.0f;
            _bowDrawWanted = 0.0f;
            _bowRelease = 0.0f;
            _bowOpen = 0.0f;
            _bowSinceLoose = float.MaxValue;
        }

        public void ClearBow(Transform bow)
        {
            if (bow == null || _bow == bow)
            {
                _bow = null;
                _bowRaise = 0.0f;
                _bowDraw = 0.0f;
            }
        }

        /// <summary>The bow is up at <paramref name="aim"/>, drawn <paramref name="draw"/> (0..1): called every frame it is aimed or drawn.</summary>
        public void HoldBow(Vector3 aim, float draw)
        {
            _bowHold = BowHoldSeconds;
            if (aim.sqrMagnitude > 1e-6f)
            {
                _bowAim = aim.normalized;
            }
            _bowDrawWanted = Mathf.Clamp01(draw);
        }

        /// <summary>The arrow is loosed: the draw is gone at once, the string hand flicks back off the string and (a bow's) fetches the next arrow.</summary>
        public void LooseBow()
        {
            _bowLoosedPull = BowPull;
            _bowDraw = 0.0f;
            _bowDrawWanted = 0.0f;
            _bowRelease = BowReleaseSeconds;
            _bowSinceLoose = 0.0f;
        }

        private void ApplyBowPose()
        {
            if (_bow == null || _leftUpperArm == null || _leftLowerArm == null || _handL == null || _rightUpperArm == null || _rightLowerArm == null || _handR == null)
            {
                return;
            }
            float deltaTime = Mathf.Max(0.0f, Time.deltaTime);
            bool wanted = _bowHold > 0.0f;
            _bowHold = Mathf.Max(0.0f, _bowHold - deltaTime);
            _bowRelease = Mathf.Max(0.0f, _bowRelease - deltaTime);
            if (wanted && _bowOnBack && _bowRaise <= 0.0f)
            {
                // Taken off the back: the string hand goes by the quiver, as it does after a loose, and has an arrow on the string as the bow comes up.
                _bowSinceLoose = BowRenockSeconds * BowQuiverBy;
            }
            _bowRaise = Mathf.MoveTowards(_bowRaise, wanted ? 1.0f : 0.0f, deltaTime / (_bowOnBack ? BowTakeSeconds : BowRaiseSeconds));
            _bowDraw = Mathf.MoveTowards(_bowDraw, wanted ? _bowDrawWanted : 0.0f, BowDrawFollowPerSecond * deltaTime);
            _bowSinceLoose = Mathf.Min(_bowSinceLoose + deltaTime, BowRenockSeconds * 2.0f);
            _bowOpen = Mathf.Max(BowPull, Mathf.MoveTowards(_bowOpen, 0.0f, BowCloseInPerSecond * deltaTime));
            float scale = WorldHeight / BodyRig.StandingHeight;
            if (_bowRaise <= 0.0f)
            {
                // Down: left where it is on its bone, so an edit to its Transform holds; back down from an aim, put back where it was.
                if (_bowLoweredSettled)
                {
                    _bowLoweredPosition = _bow.localPosition;
                    _bowLoweredRotation = _bow.localRotation;
                }
                else
                {
                    _bow.localPosition = _bowLoweredPosition;
                    _bow.localRotation = _bowLoweredRotation;
                    _bowLoweredSettled = true;
                }
                return;
            }
            _bowLoweredSettled = false;

            // From the hand, up in one move. From the back, the bow hand first reaches for the grip there and then brings the bow round to the
            // aim, while the string hand goes to the quiver and comes to the string with an arrow.
            float reach = _bowOnBack ? Mathf.SmoothStep(0.0f, 1.0f, _bowRaise / BowReachBy) : 1.0f;
            float raise = Mathf.SmoothStep(0.0f, 1.0f, _bowOnBack ? (_bowRaise - BowReachBy) / (1.0f - BowReachBy) : _bowRaise);
            float stringArm = _bowOnBack ? Mathf.SmoothStep(0.0f, 1.0f, _bowRaise / BowStringArmBy) : raise;

            Vector3 aim = _bowAim;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, aim);
            up = up.sqrMagnitude > 1e-6f ? up.normalized : transform.up;
            Vector3 right = Vector3.Cross(up, aim).normalized;
            Vector3 weaponUp = up;

            if (_bowOnBack && raise < 1.0f)
            {
                BowWhereKept(out Vector3 grip, out Quaternion slung);
                ReachForTheBowOnTheBack(grip, slung * Vector3.up, reach, scale);
            }
            if (_bowStyle.Slingshot)
            {
                if (raise > 0.0f)
                {
                    weaponUp = PoseSlingshotArms(raise, aim, up, right, scale);
                }
            }
            else
            {
                weaponUp = PoseBowArms(raise, stringArm, aim, up, right, scale);
            }

            // The bow in the left fist (its origin the grip's middle, +Y up its limbs, +Z the way it shoots), upright along the aim. A slingshot
            // is turned out of its own hold upright to the aim in the first part of the raise, so even a quick shot leaves it straight (owner,
            // 2026-11-16: "make him hold it straight when firing"). A bow comes off the back into the fist as the hand leaves with it, and turns
            // to the aim as it is brought round.
            Vector3 palm = _handL.position + _handL.rotation * new Vector3(-PalmOffsetMetres * scale, 0.0f, 0.0f);
            Quaternion raised = Quaternion.LookRotation(aim, weaponUp);
            BowWhereKept(out Vector3 loweredAt, out Quaternion lowered);
            float place = Mathf.Clamp01(raise * (_bowOnBack ? BowInFistByRaise : BowUprightByRaise));
            _bow.SetPositionAndRotation(Vector3.Lerp(loweredAt, palm, place), Quaternion.Slerp(lowered, raised, _bowOnBack ? raise : place));
        }

        /// <summary>Where the bow is kept while it is down, now (world): in its own hold on the bone it hangs from.</summary>
        private void BowWhereKept(out Vector3 position, out Quaternion rotation)
        {
            Transform bone = _bow.parent;
            position = bone != null ? bone.TransformPoint(_bowLoweredPosition) : _bowLoweredPosition;
            rotation = bone != null ? bone.rotation * _bowLoweredRotation : _bowLoweredRotation;
        }

        /// <summary>
        /// The bow hand reaches behind the waist to the <paramref name="grip"/> of the bow on the back, <paramref name="weight"/> of the way,
        /// its thumb up the bow's limbs (<paramref name="limbs"/>) as it will hold it.
        /// </summary>
        private void ReachForTheBowOnTheBack(Vector3 grip, Vector3 limbs, float weight, float scale)
        {
            Vector3 alongArm = (grip - _leftUpperArm.position).normalized;
            Vector3 elbow = -transform.right - transform.forward * BowReachElbowBack + Vector3.down * BowReachElbowDown;
            TwoBoneIK.Solve(_leftUpperArm, _leftLowerArm, _handL, grip - alongArm * (PalmOffsetMetres * scale), elbow, weight);
            _handL.rotation = Quaternion.Slerp(_handL.rotation, StraightWrist(_handL, _leftLowerArm, limbs), weight);
        }

        /// <summary>
        /// Poses the body for an aimed bow <paramref name="raise"/> of the way up -- side-on round the arrow's line, the bow arm across to it,
        /// the string hand on the string (<paramref name="stringArm"/> of the way: ahead of the bow arm while the bow comes off the back),
        /// drawing, or off it fetching the next arrow -- and gives back the way the bow's limbs point (canted).
        /// </summary>
        private Vector3 PoseBowArms(float raise, float stringArm, Vector3 aim, Vector3 up, Vector3 right, float scale)
        {
            // Side-on: the torso turned so the left shoulder leads, more as the draw opens the shoulders; the head turned back along the aim.
            if (_spine != null)
            {
                float degrees = Mathf.Lerp(BowAimedSideOnDegrees, BowDrawnSideOnDegrees, _bowOpen) * raise;
                Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up);
                _spine.rotation = turn * _spine.rotation;
                if (_head != null)
                {
                    _head.rotation = Quaternion.Inverse(turn) * _head.rotation;
                }
            }

            float headRadius = FusedBodyShape.HeadRadius * scale;
            Vector3 headCentre = _head != null ? _head.position : _rightUpperArm.position + up * (0.4f * scale);
            Vector3 anchor = headCentre + (right * BowAnchor.x + up * BowAnchor.y + aim * BowAnchor.z) * headRadius;
            Vector3 limbs = Quaternion.AngleAxis(-BowCantDegrees, aim) * up;

            // The bow arm: the grip under the arrow's line, in close when only aimed and pushed out as the string comes back. The wrist runs
            // straight on from the forearm, so the hand's middle (where the grip lies) is a palm's reach past the wrist along the arm.
            Vector3 grip = anchor + aim * (Mathf.Lerp(BowAimedLength, _bowStyle.DrawLength, _bowOpen) * scale) - limbs * (_bowStyle.NockAbove * scale);
            Vector3 alongArm = (grip - _leftUpperArm.position).normalized;
            TwoBoneIK.Solve(_leftUpperArm, _leftLowerArm, _handL, grip - alongArm * (PalmOffsetMetres * scale), -right + Vector3.down * 0.3f, raise);
            _handL.rotation = Quaternion.Slerp(_handL.rotation, StraightWrist(_handL, _leftLowerArm, limbs), raise);

            // The arrow's line as the fist has it (the arm may not reach all the way): from on top of the fist straight back. While the fist is
            // still on its way up, the line is where it is going.
            Vector3 fist = Vector3.Lerp(grip, _handL.position + _handL.rotation * new Vector3(-PalmOffsetMetres * scale, 0.0f, 0.0f), raise);
            Vector3 rest = fist + limbs * (_bowStyle.NockAbove * scale);
            Vector3 OnLine(float pull) => rest - aim * (Mathf.Lerp(BowNockBehind, _bowStyle.DrawLength, pull) * scale);

            // The string hand: on the string at the nock, drawn back along the line to the anchor; after a loose, off the string and back along
            // the line, over the shoulder to the quiver, and forward to the string again with an arrow.
            Vector3 nock = OnLine(BowPull);
            float reach = 0.0f;
            float sinceLoose = _bowSinceLoose / BowRenockSeconds;
            if (sinceLoose < 1.0f)
            {
                Vector3 shoulders = (_rightUpperArm.position - _leftUpperArm.position).normalized;
                Vector3 chest = Vector3.Cross(shoulders, Vector3.up);
                Vector3 quiver = _rightUpperArm.position + (shoulders * BowQuiver.x + Vector3.up * BowQuiver.y + chest * BowQuiver.z) * scale;
                Vector3 loosedAt = OnLine(_bowLoosedPull);
                Vector3 flicked = loosedAt - aim * (BowFollowThroughMetres * scale * Mathf.Max(_bowLoosedPull, 0.3f));
                if (sinceLoose < BowFollowThroughBy)
                {
                    float t = sinceLoose / BowFollowThroughBy;
                    nock = Vector3.Lerp(loosedAt, flicked, 1.0f - (1.0f - t) * (1.0f - t));
                }
                else if (sinceLoose < BowQuiverBy)
                {
                    float t = Mathf.SmoothStep(0.0f, 1.0f, (sinceLoose - BowFollowThroughBy) / (BowQuiverBy - BowFollowThroughBy));
                    nock = Vector3.Lerp(flicked, quiver, t);
                    reach = t;
                }
                else
                {
                    float t = Mathf.SmoothStep(0.0f, 1.0f, (sinceLoose - BowQuiverBy) / (1.0f - BowQuiverBy));
                    nock = Vector3.Lerp(quiver, nock, t);
                    reach = 1.0f - t;
                }
            }
            // Hooked on the string: the fingers toward the bow, the palm in toward the face, the thumb up (+X runs down the right hand to the
            // fingers, -Y is the palm, +Z the thumb: HandGrip), the forearm behind the arrow. Reaching for the quiver the palm turns back to it.
            Quaternion hooked = Quaternion.LookRotation(up, Vector3.Cross(up, aim));
            Quaternion reaching = Quaternion.LookRotation(Vector3.Cross(aim, up), aim);
            Quaternion hand = Quaternion.Slerp(hooked, reaching, reach * 0.6f);
            Vector3 wrist = nock - hand * (BowHookInHand * HandScale * _handR.lossyScale.x);
            TwoBoneIK.Solve(_rightUpperArm, _rightLowerArm, _handR, wrist, right * 0.5f - aim + Vector3.up * 0.3f, stringArm);
            _handR.rotation = Quaternion.Slerp(_handR.rotation, hand, stringArm);
            return limbs;
        }
    }
}
