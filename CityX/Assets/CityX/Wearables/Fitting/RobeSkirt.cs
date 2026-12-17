using System.Collections.Generic;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// The skirt of a robe that goes all the way round and down to the feet (the Hooded Cloak; owner, 2026-12-17: "make it wrap around cleanly toward
    /// the bottom", "make sure its functional for player animations without body clipping through"). A coat's four skirt bones swing with the thighs
    /// (GarmentHelperPose), each a stiff board as long as the leg: on a closed robe a knee raised to climb tore them apart. Here the cloth hangs from a
    /// waistline the hips carry, on strands round it (<see cref="Columns"/>) of a few points each (<see cref="Rings"/>), a bone on every point.
    ///
    /// Each strand is laid from the waist down: as far as the cloth goes to its next point, as near to how it hangs as the legs and the floor let it,
    /// so it lies over a raised knee and hangs from there, and what is too long in a crouch bunches up on the floor. Then the strands hold each other to
    /// the cloth's width and out of sharp creases, and what lies between two of them is kept off the legs too.
    ///
    /// Pure: RobeCloth gives it the hips, the legs and the floor as they stand this frame.
    /// </summary>
    public sealed class RobeSkirt
    {
        /// <summary>Strands round the robe, the first straight ahead (SourceArt/BrownCloak/brown_cloak_build.py makes them, a ring after the other from the top).</summary>
        public const int Columns = 12;

        /// <summary>How long the cloth takes to come most of the way to where it would hang, seconds: the hem swings a moment behind the legs.</summary>
        private const float Lag = 0.05f;

        /// <summary>Of the speed the body moves at (m/s), how far aside it blows the cloth from hanging straight, and the most of that.</summary>
        private const float Blown = 0.022f, MostBlown = 0.35f;

        /// <summary>
        /// The cloth gives this much before it pulls, along a strand and from one to the next. Plain cloth does not show the second, and held tighter the
        /// strands beside a leg stretched out sideways drag the ones on it back up and over.
        /// </summary>
        private const float GivesDown = 1.02f, GivesAcross = 1.5f;

        /// <summary>The share of the way a point sharply ahead of or behind the two beside it goes to lie between them, each round.</summary>
        private const float Smooths = 0.25f;

        /// <summary>A strand is turned out from how it hangs in these steps to find its way round a leg, up to the last (over a knee raised to the chest), degrees.</summary>
        private const float TurnStep = 12.0f, MostTurned = 168.0f;

        /// <summary>Of how far a point would hang under the floor, how far out it lies on it: the cloth bunches up there rather than spreading its whole length.</summary>
        private const float SpreadsOnFloor = 0.4f;

        /// <summary>
        /// Cloth coming down to within this of the floor (metres) turns to face as it does hanging. Lain flat it would turn its folds on edge, and their
        /// lower halves would go through the ground.
        /// </summary>
        private const float LaysItsFolds = 0.12f;

        /// <summary>A strand this near a leg stretched out (beside it, metres) goes out along it rather than straight away from the waist.</summary>
        private const float GoesWithLeg = 0.32f;

        /// <summary>
        /// Cloth on the wrong side of a leg went through it when it is still this near, in the leg's radius. Further off it hangs there: the hem of the
        /// front, under a knee raised higher than the hip, was thrown back up over the thigh.
        /// </summary>
        private const float StillBehind = 1.35f;

        /// <summary>A body that moved further than this in a frame (metres) was put there: the cloth hangs as it would at once.</summary>
        private const float Jumped = 2.5f;

        /// <summary>One piece of a leg: its axis and its radius at either end, the cloth's clearance with it.</summary>
        public struct Limb
        {
            public Vector3 From, To;
            public float RadiusFrom, RadiusTo;

            /// <summary>The way it points (<see cref="From"/> to <see cref="To"/>) on a body standing upright, in the robe's own frame; nothing for a ball.</summary>
            public Vector3 Upright;
        }

        public int Rings { get; }

        public int Count => Rings * Columns;

        private readonly Vector3[] _rest, _waistRest, _outRest;
        private readonly Quaternion[] _facingRest;
        private readonly float[] _down, _across, _bulge;
        private readonly int[] _next, _before;

        private readonly Vector3[] _at, _hung, _waist, _out, _local;
        private readonly Quaternion[] _facing;
        private Vector3[] _outer;
        private Vector3 _lastMiddle, _speed;
        private bool _hangs;

        /// <summary><paramref name="rest"/>: every point as the robe is made (its own frame, +Y up, +Z ahead), ring by ring from the top.</summary>
        public RobeSkirt(IReadOnlyList<Vector3> rest)
        {
            Rings = rest.Count / Columns;
            int count = Count;
            _rest = new Vector3[count];
            for (int i = 0; i < count; i++) _rest[i] = rest[i];
            _down = new float[count];
            _across = new float[count];
            _bulge = new float[count];
            _at = new Vector3[count];
            _hung = new Vector3[count];
            _local = new Vector3[count];
            _facing = new Quaternion[count];
            _facingRest = new Quaternion[count];
            _waistRest = new Vector3[Columns];
            _waist = new Vector3[Columns];
            _outRest = new Vector3[Columns];
            _out = new Vector3[Columns];
            _next = new int[count];
            _before = new int[count];
            for (int i = 0; i < count; i++)
            {
                _next[i] = i % Columns == Columns - 1 ? i - Columns + 1 : i + 1;
                _before[i] = i % Columns == 0 ? i + Columns - 1 : i - 1;
            }
            for (int c = 0; c < Columns; c++)
            {
                _waistRest[c] = _rest[c] * 2.0f - _rest[c + Columns];      // a step above the first ring, as far as that is above the second
                _outRest[c] = new Vector3(_rest[c].x, 0.0f, _rest[c].z).normalized;
            }
            for (int i = 0; i < count; i++)
            {
                _down[i] = Vector3.Distance(_rest[i], i < Columns ? _waistRest[i] : _rest[i - Columns]);
                _across[i] = Vector3.Distance(_rest[i], _rest[_next[i]]);
                _bulge[i] = Vector3.Distance(_rest[i], (_rest[_next[i]] + _rest[_before[i]]) * 0.5f);
            }
            FacingOf(_rest, _waistRest, _facingRest, float.NegativeInfinity);
        }

        /// <summary>Where a point is now (world).</summary>
        public Vector3 At(int point) => _at[point];

        /// <summary>The turn of the cloth at a point from how the robe is made (world).</summary>
        public Quaternion Turn(int point) => _facing[point] * Quaternion.Inverse(_facingRest[point]);

        /// <summary>
        /// Hangs the cloth for this frame. <paramref name="hips"/> takes the robe's own frame to the world as the hips carry it (the body's size in it);
        /// <paramref name="legs"/>: the pieces of both legs, thigh and shin first, the first leg's and then the other's, as many each;
        /// <paramref name="floor"/>: the height nothing hangs below; <paramref name="rounds"/>: how often the strands pull each other straight (0 for a
        /// body far off).
        /// </summary>
        public void Settle(Matrix4x4 hips, Limb[] legs, float floor, float dt, int rounds)
        {
            float scale = hips.lossyScale.x;
            Quaternion carried = hips.rotation;
            // Upright the cloth hangs by its weight, whichever way the hips lean; turned over (a flip, a body thrown) it goes with the body.
            Vector3 bodyDown = carried * Vector3.down;
            float weight = Mathf.InverseLerp(-0.2f, 0.6f, -bodyDown.y);
            Vector3 hangs = Vector3.Slerp(bodyDown, Vector3.down, weight);
            Quaternion frame = Quaternion.FromToRotation(bodyDown, hangs) * carried;

            Vector3 middle = hips.MultiplyPoint3x4(new Vector3(0.0f, _waistRest[0].y, 0.0f));
            bool anew = !_hangs || (middle - _lastMiddle).sqrMagnitude > Jumped * Jumped;
            if (anew)
            {
                _speed = Vector3.zero;
            }
            else if (dt > 0.0f)
            {
                _speed = Vector3.Lerp(_speed, (middle - _lastMiddle) / dt, 1.0f - Mathf.Exp(-dt / Lag));
            }
            _lastMiddle = middle;
            _hangs = true;
            Vector3 blown = Vector3.ClampMagnitude(-_speed * (Blown / scale), MostBlown);

            OuterSides(frame, legs);
            for (int c = 0; c < Columns; c++)
            {
                _waist[c] = hips.MultiplyPoint3x4(_waistRest[c]);
                _out[c] = WithTheLegs(_waist[c], frame * _outRest[c], hangs, legs, scale);
                LayStrand(c, frame, blown, legs, floor, scale);
            }

            float ease = anew ? 1.0f : 1.0f - Mathf.Exp(-dt / Lag);
            for (int i = 0; i < _at.Length; i++)
            {
                _at[i] = anew ? _hung[i] : Vector3.Lerp(middle + frame * _local[i], _hung[i], ease);
            }
            for (int round = 0; round < rounds; round++)
            {
                HoldTogether(scale);
                KeepOffTheLegs(legs, floor);
            }
            Quaternion back = Quaternion.Inverse(frame);
            for (int i = 0; i < _at.Length; i++)
            {
                _local[i] = back * (_at[i] - middle);
            }
            FacingOf(_at, _waist, _facing, floor);
        }

        /// <summary>
        /// The side of each leg's piece that each strand lies on (and the cloth between it and the next, after the strands'): the side it is on when the
        /// body stands, turned with the leg. So the robe's front goes over a thigh raised ahead, its back under it.
        /// </summary>
        private void OuterSides(Quaternion frame, Limb[] legs)
        {
            _outer ??= new Vector3[legs.Length * Columns * 2];
            for (int l = 0; l < legs.Length; l++)
            {
                Vector3 along = (legs[l].To - legs[l].From).normalized;
                Quaternion turned = along == Vector3.zero ? frame : Quaternion.FromToRotation(frame * legs[l].Upright, along) * frame;
                for (int c = 0; c < Columns; c++)
                {
                    _outer[(2 * l) * Columns + c] = Square(turned * AllRound(_outRest[c]), along);
                    _outer[(2 * l + 1) * Columns + c] = Square(turned * AllRound(_outRest[c] + _outRest[_next[c]]), along);
                }
            }
        }

        /// <summary>Out from a foot, which points ahead: the robe's front is over it, its back behind the sole once the heel comes up.</summary>
        private static Vector3 AllRound(Vector3 outward) => outward + Vector3.up * outward.z;

        private static Vector3 Square(Vector3 way, Vector3 along)
        {
            way -= along * Vector3.Dot(way, along);
            return way.normalized;
        }

        /// <summary>Which way a strand goes when it has to go out: away from the waist, or along a leg stretched out beside it.</summary>
        private static Vector3 WithTheLegs(Vector3 waist, Vector3 outward, Vector3 down, Limb[] legs, float scale)
        {
            Vector3 way = outward;
            int each = legs.Length / 2;
            for (int leg = 0; leg < 2 && each > 1; leg++)
            {
                Limb thigh = legs[leg * each], shin = legs[leg * each + 1];
                Vector3 hip = thigh.From;
                float upper = Vector3.Distance(thigh.From, thigh.To), whole = upper + Vector3.Distance(shin.From, shin.To);
                Vector3 knee = Vector3.ProjectOnPlane(thigh.To - hip, down) / Mathf.Max(upper, 1e-4f);
                Vector3 foot = Vector3.ProjectOnPlane(shin.To - hip, down) / Mathf.Max(whole, 1e-4f);
                Vector3 reach = knee.sqrMagnitude > foot.sqrMagnitude ? knee : foot;
                float lifted = reach.magnitude;
                if (lifted < 0.3f)
                {
                    continue;
                }
                Vector3 along = reach / lifted;
                Vector3 from = Vector3.ProjectOnPlane(waist - hip, down);
                float beside = (from - along * Vector3.Dot(from, along)).magnitude / scale;
                float share = Mathf.SmoothStep(0.0f, 1.0f, (lifted - 0.3f) / 0.4f) * Mathf.Clamp01(1.0f - beside / GoesWithLeg) *
                    Mathf.Clamp01(Vector3.Dot(outward, along) * 2.0f);
                way += along * (share * 3.0f);
            }
            return way.normalized;
        }

        /// <summary>One strand laid from the waist down (<see cref="_hung"/>), each point turned out from how it would hang until it is clear.</summary>
        private void LayStrand(int column, Quaternion frame, Vector3 blown, Limb[] legs, float floor, float scale)
        {
            Vector3 above = _waist[column], aboveRest = _waistRest[column];
            for (int ring = 0; ring < Rings; ring++)
            {
                int i = ring * Columns + column;
                Vector3 hanging = (frame * (_rest[i] - aboveRest).normalized + blown).normalized * (_down[i] * scale);
                Vector3 axis = Vector3.Cross(hanging, _out[column]);
                Vector3 to = hanging;
                if (axis.sqrMagnitude > 1e-8f && Blocked(above, to, column, legs))
                {
                    float clear = MostTurned, blocked = 0.0f;
                    for (float turned = TurnStep; turned < MostTurned; turned += TurnStep)
                    {
                        if (!Blocked(above, Quaternion.AngleAxis(turned, axis) * hanging, column, legs))
                        {
                            clear = turned;
                            break;
                        }
                        blocked = turned;
                    }
                    for (int halving = 0; halving < 3; halving++)
                    {
                        float half = 0.5f * (clear + blocked);
                        if (Blocked(above, Quaternion.AngleAxis(half, axis) * hanging, column, legs)) blocked = half;
                        else clear = half;
                    }
                    to = Quaternion.AngleAxis(clear, axis) * hanging;
                }
                above += to;
                if (above.y < floor)
                {
                    above += _out[column] * ((floor - above.y) * SpreadsOnFloor);
                    above.y = floor;
                }
                _hung[i] = above;
                aboveRest = _rest[i];
            }
        }

        /// <summary>Whether the next stretch of a strand, or its middle, would lie in a leg. Past a leg altogether it is behind it.</summary>
        private bool Blocked(Vector3 above, Vector3 to, int column, Limb[] legs)
        {
            for (int l = 0; l < legs.Length; l++)
            {
                ref readonly Vector3 outer = ref _outer[2 * l * Columns + column];
                if (Where(legs[l], above.x + to.x, above.y + to.y, above.z + to.z, outer, out _) == Lies.In ||
                    Where(legs[l], above.x + to.x * 0.5f, above.y + to.y * 0.5f, above.z + to.z * 0.5f, outer, out _) == Lies.In)
                {
                    return true;
                }
            }
            return false;
        }

        private enum Lies { Clear, In, Behind }

        /// <summary>
        /// Where a point of the cloth is to a piece of a leg whose <paramref name="outer"/> side it belongs on, and the way out to there: straight out, at a
        /// knee or an ankle too, but for a point past the leg's middle, which goes back over it. Asked thousands of times a frame, so written out in plain
        /// numbers, what is nowhere near the leg first.
        /// </summary>
        private static Lies Where(in Limb leg, float x, float y, float z, in Vector3 outer, out Vector3 way)
        {
            float alongX = leg.To.x - leg.From.x, alongY = leg.To.y - leg.From.y, alongZ = leg.To.z - leg.From.z;
            x -= leg.From.x;
            y -= leg.From.y;
            z -= leg.From.z;
            float length2 = alongX * alongX + alongY * alongY + alongZ * alongZ;
            float t = length2 > 1e-8f ? (x * alongX + y * alongY + z * alongZ) / length2 : -1.0f;
            bool pastTheEnd = t < 0.0f || t > 1.0f;
            t = t < 0.0f ? 0.0f : t > 1.0f ? 1.0f : t;
            x -= alongX * t;
            y -= alongY * t;
            z -= alongZ * t;
            float radius = leg.RadiusFrom + (leg.RadiusTo - leg.RadiusFrom) * t;
            float far2 = x * x + y * y + z * z, radius2 = radius * radius;
            way = default;
            if (far2 > radius2 * (StillBehind * StillBehind))
            {
                return Lies.Clear;
            }
            float high = x * outer.x + y * outer.y + z * outer.z, beside2 = far2 - high * high;
            bool inside = far2 < radius2;
            if (!inside && (pastTheEnd || high > 0.0f || beside2 >= radius2))
            {
                return Lies.Clear;
            }
            if (inside && (pastTheEnd || high > 0.0f) && far2 > 1e-8f)
            {
                float further = radius / Mathf.Sqrt(far2) - 1.0f;
                way = new Vector3(x * further, y * further, z * further);
                return Lies.In;
            }
            way = outer * (Mathf.Sqrt(radius2 - beside2) - high);
            return inside ? Lies.In : Lies.Behind;
        }

        /// <summary>The cloth no longer than it is, down a strand and from one to the next, and not folded sharply between one strand and the two beside it.</summary>
        private void HoldTogether(float scale)
        {
            Vector3[] at = _at;
            for (int i = 0; i < at.Length; i++)
            {
                ref Vector3 point = ref at[i];
                ref Vector3 next = ref at[_next[i]];
                ref Vector3 before = ref at[_before[i]];
                float x = point.x - (next.x + before.x) * 0.5f, y = point.y - (next.y + before.y) * 0.5f, z = point.z - (next.z + before.z) * 0.5f;
                float sharp2 = x * x + y * y + z * z, round = _bulge[i] * scale;
                if (sharp2 > round * round)
                {
                    float sharp = Mathf.Sqrt(sharp2), back = Smooths * (sharp - round) / sharp;
                    point.x -= x * back;
                    point.y -= y * back;
                    point.z -= z * back;
                }
            }
            for (int i = 0; i < at.Length; i++)
            {
                ref Vector3 point = ref at[i];
                ref Vector3 next = ref at[_next[i]];
                float x = next.x - point.x, y = next.y - point.y, z = next.z - point.z;
                float far2 = x * x + y * y + z * z, most = _across[i] * scale * GivesAcross;
                if (far2 > most * most)
                {
                    float far = Mathf.Sqrt(far2), half = 0.5f * (far - most) / far;
                    point.x += x * half;
                    point.y += y * half;
                    point.z += z * half;
                    next.x -= x * half;
                    next.y -= y * half;
                    next.z -= z * half;
                }
            }
            for (int i = 0; i < at.Length; i++)
            {
                ref Vector3 point = ref at[i];
                Vector3 above = i < Columns ? _waist[i] : at[i - Columns];
                float x = point.x - above.x, y = point.y - above.y, z = point.z - above.z;
                float far2 = x * x + y * y + z * z, most = _down[i] * scale * GivesDown;
                if (far2 > most * most)
                {
                    float share = most / Mathf.Sqrt(far2);
                    point.x = above.x + x * share;
                    point.y = above.y + y * share;
                    point.z = above.z + z * share;
                }
            }
        }

        /// <summary>Every point, and the middles between one and the next, across, down and over the corner, on the legs' outer side and over the floor.</summary>
        private void KeepOffTheLegs(Limb[] legs, float floor)
        {
            for (int l = 0; l < legs.Length; l++)
            {
                for (int i = 0; i < _at.Length; i++)
                {
                    int next = _next[i], side = 2 * l * Columns + i % Columns;
                    ref readonly Vector3 outer = ref _outer[side];
                    ref readonly Vector3 between = ref _outer[side + Columns];
                    if (i < Columns) PushUnderTheWaist(legs[l], i, outer);
                    Push(legs[l], i, i, outer);
                    Push(legs[l], i, next, between);
                    if (i + Columns < _at.Length)
                    {
                        Push(legs[l], i, i + Columns, outer);
                        Push(legs[l], i, next + Columns, between);
                    }
                }
            }
            for (int i = 0; i < _at.Length; i++)
            {
                if (_at[i].y < floor) _at[i].y = floor;
            }
        }

        /// <summary>The stretch between the waist, which the hips hold, and a first point: the point alone moves.</summary>
        private void PushUnderTheWaist(in Limb leg, int column, in Vector3 outer)
        {
            ref Vector3 waist = ref _waist[column];
            ref Vector3 at = ref _at[column];
            if (Where(leg, (waist.x + at.x) * 0.5f, (waist.y + at.y) * 0.5f, (waist.z + at.z) * 0.5f, outer, out Vector3 way) == Lies.In)
            {
                at += way * 2.0f;
            }
        }

        /// <summary>The middle between two points (or the one) put on a leg's outer side by moving both. Behind the leg it stays if it hangs there.</summary>
        private void Push(in Limb leg, int a, int b, in Vector3 outer)
        {
            ref Vector3 one = ref _at[a];
            ref Vector3 other = ref _at[b];
            Lies lies = Where(leg, (one.x + other.x) * 0.5f, (one.y + other.y) * 0.5f, (one.z + other.z) * 0.5f, outer, out Vector3 way);
            if (lies == Lies.Clear)
            {
                return;
            }
            if (lies == Lies.Behind)
            {
                Vector3 hung = (_hung[a] + _hung[b]) * 0.5f;
                if (Where(leg, hung.x, hung.y, hung.z, outer, out _) == Lies.Behind)
                {
                    return;
                }
            }
            _at[a] += way;
            if (b != a) _at[b] += way;
        }

        /// <summary>The way the cloth faces at each point, from the points round it; on the floor, outwards.</summary>
        private void FacingOf(Vector3[] at, Vector3[] waist, Quaternion[] facing, float floor)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 across = at[_next[i]] - at[_before[i]];
                Vector3 up = (i < Columns ? waist[i] : at[i - Columns]) - at[i + Columns < at.Length ? i + Columns : i];
                up = Vector3.Lerp(Vector3.up * up.magnitude, up, (at[i].y - floor) / LaysItsFolds);
                Vector3 face = Vector3.Cross(across, up);
                if (face.sqrMagnitude > 1e-10f)
                {
                    facing[i] = Quaternion.LookRotation(face, up);
                }
            }
        }
    }
}
