using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a body holds out in front of it stays out of the wall it faces (owner, 2026-11-18, ten swordsmen pressing at a wall from the street:
    /// "they were poking through at first with their swords and body parts"; asked, "stop the poking too"). The capsule stops the body at a wall
    /// ahead, but the hands and the blade reach past the capsule: the hands keep the body back from the wall as far as they reach into it, and
    /// the blade turns off the wall onto its face.
    ///
    /// A part is in the wall ahead only when the line from the body's own middle out to it, at its height, meets the wall: running into a window
    /// opening, that line goes through the opening and the hands that touch its sides beside it hold nothing back (PlayerLocomotion.WallClearance).
    /// What breaks (glass, planks) is not held off by the hands, so a fist still cracks a pane, nor by the blade while a swing is live, so a cut
    /// still takes a pane out.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>How far clear of a wall a hand's bone is kept, metres on a body of the player's size: the flesh past the bone.</summary>
        private const float HandSkin = 0.04f;

        /// <summary>How far clear of a wall the blade's edge is kept, metres.</summary>
        private const float BladeSkin = 0.02f;

        /// <summary>A surface whose way out is steeper than this (its share up or down) is a floor or a ceiling, not a wall.</summary>
        private const float ReachWallSteepest = 0.7f;

        /// <summary>An underside this far over the feet or lower is a sill's, which a blade is kept out of; higher, a ceiling's. Metres on a body of the player's size.</summary>
        private const float SillsBelow = 1.9f;

        /// <summary>How many walls the blade is turned off in one frame: the one it meets, and each it meets turning off those (a corner, the side of a window).</summary>
        private const int BladeWalls = 4;

        /// <summary>How much further into a wall than it may lean a way to hold the blade still counts as clear of it (a share of its reach): rounding.</summary>
        private const float LeanSlack = 0.001f;

        private static readonly HumanBodyBones[] ReachBones =
        {
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftMiddleDistal, HumanBodyBones.RightMiddleDistal,
        };

        private Transform[] _reachBones;
        private readonly WallStandoff _aheadStandoff = new WallStandoff();
        private readonly Vector3[] _aheadNeeds = new Vector3[16];
        private readonly Vector3[] _handContacts = new Vector3[8];
        private readonly Vector3[] _aheadContacts = new Vector3[8];
        private readonly Vector3[] _bladeWalls = new Vector3[BladeWalls];
        private readonly float[] _bladeLeans = new float[BladeWalls];

        /// <summary>Where the blade was turned to, degrees about the upright, in the last frame it was held off two walls or more.</summary>
        private float _bladeYaw;
        private int _bladeYawFrame = -1;
        // Room for a crowd: a line a metre long through bodies pressed together crosses dozens of their parts, a list of 16 was filled with
        // them in no order, and the wall behind was among what did not fit (SwordsmenAtAWallPlayTests).
        private static RaycastHit[] ReachHits = new RaycastHit[128];

        /// <summary>
        /// Each wall a hand or a fingertip has gone into, found from the body's middle: the way out of it along the ground and how far, written
        /// into <paramref name="into"/>; returns how many. Most are a wall ahead; one beside is the side of an opening the body stands in front
        /// of, a hand reaching past its edge into the wall beside it.
        /// </summary>
        private int HandsIntoWalls(Vector3[] into)
        {
            if (_animator == null)
            {
                return 0;
            }
            if (_reachBones == null)
            {
                _reachBones = new Transform[ReachBones.Length];
                for (int i = 0; i < ReachBones.Length; i++)
                {
                    _reachBones[i] = _animator.GetBoneTransform(ReachBones[i]);
                }
            }
            Vector3 root = transform.position;
            int outs = 0;
            foreach (Transform bone in _reachBones)
            {
                if (bone == null || outs >= into.Length)
                {
                    continue;
                }
                Vector3 point = bone.position;
                Vector3 from = new Vector3(root.x, point.y, root.z);
                if (!WallOnTheWay(from, point, true, out RaycastHit hit))
                {
                    continue;
                }
                Vector3 way = new Vector3(hit.normal.x, 0.0f, hit.normal.z).normalized;
                float depth = Vector3.Dot(hit.point - point, way) + HandSkin * BodyScale;
                if (depth > 0.0f)
                {
                    into[outs++] = way * depth;
                }
            }
            return outs;
        }

        /// <summary>
        /// The hands out of what they are still in once the body has been kept back (KeepTheBodyOutOfWalls): a body that cannot step back,
        /// pressed from behind by a crowd or backed against another wall, bends its elbows instead. Each hand is moved back out, fingertips
        /// included, and the arm solved to it from the shoulder (TwoBoneIK) with the elbow bowing the way it already bows; the hand keeps its
        /// own turn, so what it holds keeps pointing where it pointed.
        /// </summary>
        private void KeepTheHandsOutOfWalls()
        {
            if (_animator == null || IsSitting || InCarSeat || !WorldNear)
            {
                return;
            }
            KeepTheHandOutOfWalls(_rightUpperArm, _rightLowerArm, _handR, 1);
            KeepTheHandOutOfWalls(_leftUpperArm, _leftLowerArm, _handL, 0);
        }

        /// <param name="side">0 the left hand, 1 the right: its fingertip is <see cref="ReachBones"/>[2 + side].</param>
        private void KeepTheHandOutOfWalls(Transform upper, Transform lower, Transform hand, int side)
        {
            if (upper == null || lower == null || hand == null)
            {
                return;
            }
            Vector3 root = transform.position;
            Vector3 move = Vector3.zero;
            float most = 0.0f;
            Transform fingertip = _reachBones != null ? _reachBones[2 + side] : null;
            for (int i = 0; i < 2; i++)
            {
                Vector3 point = i == 0 ? hand.position : fingertip != null ? fingertip.position : hand.position;
                if (!WallOnTheWay(new Vector3(root.x, point.y, root.z), point, true, out RaycastHit hit))
                {
                    continue;
                }
                Vector3 way = new Vector3(hit.normal.x, 0.0f, hit.normal.z).normalized;
                float depth = Vector3.Dot(hit.point - point, way) + HandSkin * BodyScale;
                if (depth > most)
                {
                    most = depth;
                    move = way * depth;
                }
            }
            if (most <= 0.0f)
            {
                return;
            }
            Vector3 middle = (upper.position + hand.position) * 0.5f;
            Quaternion held = hand.rotation;
            TwoBoneIK.Solve(upper, lower, hand, hand.position + move, lower.position - middle);
            hand.rotation = held;
        }

        /// <summary>
        /// THE BLADE OFF THE WALL. If the held blade runs into a wall, the hand is turned about the upright until the tip lies on the wall's face:
        /// pressed at a wall in guard the sword lies along it, a cut that meets a wall scrapes along it. The ground under a blade's tip is
        /// KeepTipAboveGround's. Every body, this one or another player's copy, since it is only the drawn pose.
        ///
        /// IN A CORNER it is held off every wall it has met at once (ClearOfTheWalls). Turned off one wall at a time, each time to the side
        /// it was already on, the blade was turned off the first wall into the second and off the second back into the first, and lay through
        /// whichever it was not turned off last: a sword carried into the corner of a room stood 1.25 m into the wall, and a swordsman at the
        /// side of a window stood a frame with his blade through the glass, turned off the side of the opening (SwordsmenAtAWallPlayTests).
        /// </summary>
        private void KeepTheBladeOutOfWalls()
        {
            ISwordBlade blade = _handR != null ? HeldSword : null;
            if (blade == null || blade.IsChain)   // (a chain has no blade to turn off a wall)
            {
                return;
            }
            if (!_wallRagdollLooked)
            {
                _wallRagdoll = GetComponent<Ragdoll>();
                _wallRagdollLooked = true;
            }
            if (_wallRagdoll != null && _wallRagdoll.IsLimp)
            {
                return;   // a limp body's sword falls where physics drops it
            }
            bool swingLive = SwordCombat != null && SwordCombat.Phase == SoulsPhase.Active;
            // From the hand, which the sword turns about, to the tip: the whole of what it holds out, hilt and all.
            Vector3 root = transform.position;
            Vector3 grip = _handR.position;
            if (WallOnTheWay(new Vector3(root.x, grip.y, root.z), grip, swingLive, out _))
            {
                return;   // the hand itself is past a wall: a body that is not kept out of walls this frame (moved by the network, climbing)
            }
            float held = 0.0f;
            for (int walls = 0; walls < BladeWalls;)
            {
                Vector3 tip = blade.BladeTipWorld;
                Vector3 line = tip - grip;
                float length = line.magnitude;
                if (length < 1e-3f || !WallOnTheWay(grip, tip, swingLive, out RaycastHit hit, root.y + SillsBelow * BodyScale))
                {
                    return;
                }
                // Turned about the upright, so the blade keeps its slope: tipped toward the wall's face instead, a blade held low into the
                // foot of a wall went down into the ground there.
                // A sill come at from below faces no way on the level: its wall is taken to face the body.
                Vector3 normal = Mathf.Abs(hit.normal.y) <= ReachWallSteepest
                    ? new Vector3(hit.normal.x, 0.0f, hit.normal.z).normalized
                    : new Vector3(root.x - hit.point.x, 0.0f, root.z - hit.point.z).normalized;
                Vector3 flat = new Vector3(line.x, 0.0f, line.z);
                float reach = flat.magnitude;
                if (reach < 1e-3f)
                {
                    return;
                }
                // The most of its reach the blade may lean into this wall: with its tip on the wall's face.
                float lean = Mathf.Clamp((BladeSkin - Vector3.Dot(grip - hit.point, normal)) / reach, -1.0f, 1.0f);
                if (Vector3.Dot(flat, normal) / reach >= lean - LeanSlack)
                {
                    return;
                }
                float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                if (walls == 0)
                {
                    // Held as it is posed; in a corner as it lay there a frame ago, so that it does not swing from one wall to the other
                    // while the pose under it sways.
                    held = _bladeYawFrame == Time.frameCount - 1 ? _bladeYaw : yaw;
                }
                _bladeWalls[walls] = normal;
                _bladeLeans[walls] = lean;
                walls++;
                float to = ClearOfTheWalls(walls, held);
                _handR.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(yaw, to), Vector3.up) * _handR.rotation;
                if (walls > 1)
                {
                    _bladeYaw = to;
                    _bladeYawFrame = Time.frameCount;
                }
            }
        }

        /// <summary>
        /// The way to hold the blade, degrees about the upright, nearest <paramref name="held"/> that leans into none of the first
        /// <paramref name="walls"/> walls met further than each allows. It lies on one of them, to one side of it or the other: against one
        /// wall that is the side the blade is on already, and in a corner the one way of each wall's two that goes out of the corner. Where
        /// no way is clear of them all (a nook narrower than the blade is long), straight out from between them.
        /// </summary>
        private float ClearOfTheWalls(int walls, float held)
        {
            float best = held, least = float.MaxValue;
            Vector3 outward = Vector3.zero;
            for (int i = 0; i < walls; i++)
            {
                outward += _bladeWalls[i];
                float faces = Mathf.Atan2(_bladeWalls[i].x, _bladeWalls[i].z) * Mathf.Rad2Deg;
                float off = Mathf.Acos(_bladeLeans[i]) * Mathf.Rad2Deg;
                for (int side = -1; side <= 1; side += 2)
                {
                    float yaw = faces + side * off;
                    float turn = Mathf.Abs(Mathf.DeltaAngle(held, yaw));
                    if (turn < least && LeansIntoNoOther(walls, i, yaw))
                    {
                        best = yaw;
                        least = turn;
                    }
                }
            }
            if (least == float.MaxValue && outward.sqrMagnitude > 1e-6f)
            {
                best = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            }
            return best;
        }

        /// <summary>Held at <paramref name="yaw"/> the blade leans into none of the first <paramref name="walls"/> walls but, at most, the one it lies on (<paramref name="lying"/>).</summary>
        private bool LeansIntoNoOther(int walls, int lying, float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;
            var way = new Vector3(Mathf.Sin(radians), 0.0f, Mathf.Cos(radians));
            for (int i = 0; i < walls; i++)
            {
                if (i != lying && Vector3.Dot(way, _bladeWalls[i]) < _bladeLeans[i] - LeanSlack)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>How many tops and undersides the line is followed past, looking for a wall behind them.</summary>
        private const int PastLedges = 4;

        /// <summary>
        /// The nearest wall of the world's own on the line from <paramref name="from"/> to <paramref name="to"/>: not a body, not anything loose,
        /// and not what breaks when <paramref name="skipBreakables"/>. A top or an underside on the way (a window's ledge) is looked past: a
        /// collider answers a line once, with the first face it meets, so the wall the ledge stands out from, in the same building, would never
        /// be heard of. An underside met lower than <paramref name="sillsBelow"/> is the answer when no wall is found behind it: a blade
        /// held up under a window's sill and on through the open window over it was through the sill's lip and the top of the wall
        /// under it, and nothing said so (a swordsman pressed at a workshop's wall, for a frame: SwordsmenAtAWallPlayTests). Not a
        /// ceiling's, which is over a head; nor ever a top: the ground under a low tip is KeepTipAboveGround's.
        /// </summary>
        private bool WallOnTheWay(Vector3 from, Vector3 to, bool skipBreakables, out RaycastHit nearest, float sillsBelow = float.MinValue)
        {
            nearest = default;
            RaycastHit sill = default;
            bool metSill = false;
            Vector3 line = to - from;
            float left = line.magnitude;
            if (left < 1e-4f)
            {
                return false;
            }
            Vector3 direction = line / left;
            for (int ledge = 0; ledge <= PastLedges && left > 0.0f; ledge++)
            {
                int hits = CityX.Core.Casts.Ray(from, direction, ref ReachHits, left, ~0, QueryTriggerInteraction.Ignore);
                bool found = false;
                for (int i = 0; i < hits; i++)
                {
                    RaycastHit hit = ReachHits[i];
                    Collider collider = hit.collider;
                    if ((found && hit.distance >= nearest.distance) || !IsWall(collider)
                        || (skipBreakables && collider.GetComponentInParent<IBreakableSurface>() != null))
                    {
                        continue;
                    }
                    nearest = hit;
                    found = true;
                }
                if (!found)
                {
                    break;
                }
                if (Mathf.Abs(nearest.normal.y) <= ReachWallSteepest)
                {
                    return true;
                }
                if (!metSill && nearest.normal.y < -ReachWallSteepest && nearest.point.y < sillsBelow)
                {
                    sill = nearest;
                    metSill = true;
                }
                float past = nearest.distance + LookPastLedge;
                from += direction * past;
                left -= past;
            }
            nearest = metSill ? sill : default;
            return metSill;
        }

        /// <summary>
        /// Part of the world, not something in it: not a body (this one or another, or anything else blows land on: a training dummy), not
        /// anything loose, not something held (another sword: a blade on a guard is the clash's to stop, BlockDeflectEffect).
        /// </summary>
        private bool IsWall(Collider collider)
        {
            return collider.attachedRigidbody == null && !(collider is CharacterController) && !collider.transform.IsChildOf(transform)
                && collider.GetComponentInParent<IDamageable>() == null && collider.GetComponentInParent<ISwordBlade>() == null
                && collider.GetComponentInParent<CityX.Items.IEquippableItem>() == null;
        }

        /// <summary>How far past a ledge's face the line is taken up again, metres.</summary>
        private const float LookPastLedge = 0.002f;
    }
}
