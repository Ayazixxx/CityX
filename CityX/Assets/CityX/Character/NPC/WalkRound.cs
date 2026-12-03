using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// ROUND WHAT IS IN THE WAY (docs/HOBO.md; owner, 2026-12-02: "make it so hobos ... walk around them if they are in their path"): given the way a body
    /// means to go, the nearest way to it that the whole body fits down. A lamp post is passed with a small turn a few strides before it; a wall is
    /// followed to its end. One side is kept to till the way ahead is clear again, so he does not dither before a post or double back along a wall;
    /// a side with no way left down it turns him to the other.
    ///
    /// Pure: what is clear is asked through <see cref="Clear"/> (<see cref="WalkRoundProbe"/> asks the physics). Not a path: a pocket deeper than he
    /// sees can hold him, which is for whoever steers him to notice (StreetStroll turns round). NpcSteering, the older one, feels ahead with three
    /// thin rays at the chest, so a post fits between them and a bin is under them.
    /// </summary>
    public sealed class WalkRound
    {
        /// <summary>How far is clear that way, metres (up to what was asked), keeping <paramref name="margin"/> metres off things beside the body.</summary>
        public delegate float Clear(float yawDegrees, float margin);

        /// <summary>How far ahead he looks, walking and running, metres.</summary>
        public const float WalkReachMetres = 3.0f, RunReachMetres = 4.5f;

        public const float LookAgainSeconds = 0.1f;

        public const float TurnStepDegrees = 15.0f;

        /// <summary>The most he turns from his way to one side: then the other is tried, degrees.</summary>
        public const float MostTurnDegrees = 165.0f;

        /// <summary>Room wanted beside the body: straight on, on the way round something, and before he goes straight on again, metres.</summary>
        public const float StraightMargin = 0.04f, RoundMargin = 0.15f, BackMargin = 0.25f;

        /// <summary>No way has more than this clear: he is shut in, metres.</summary>
        public const float ShutInMetres = 0.4f;

        private readonly float _secondLookAfter;
        private float _untilLook, _turn, _side;
        private bool _looked;

        /// <summary>
        /// <paramref name="secondLook"/>: how long after his first look he looks again, 0 to 1 of <see cref="LookAgainSeconds"/>. A crowd that set off
        /// together, each with his own, does not look all in the same frame ever after (a look among them is dozens of casts).
        /// </summary>
        public WalkRound(float secondLook = 1.0f)
        {
            _secondLookAfter = LookAgainSeconds * Mathf.Clamp01(secondLook);
        }

        /// <summary>How far he is turned from the way he means to go, degrees (right positive; 0: nothing in the way).</summary>
        public float Turn => _turn;

        public void Reset()
        {
            _untilLook = _turn = _side = 0.0f;
            _looked = false;
        }

        /// <summary>The way to go this frame, degrees, meaning to go <paramref name="wanted"/> and now going <paramref name="facing"/>.</summary>
        public float Way(float wanted, float facing, float reach, Clear clear, float deltaTime)
        {
            _untilLook -= deltaTime;
            if (_untilLook <= 0.0f)
            {
                _untilLook = _looked ? LookAgainSeconds : _secondLookAfter;
                _looked = true;
                Look(wanted, facing, reach, clear);
            }
            return Mathf.Repeat(wanted + _turn, 360.0f);
        }

        private void Look(float wanted, float facing, float reach, Clear clear)
        {
            if (clear(wanted, _side == 0.0f ? StraightMargin : BackMargin) >= reach)
            {
                _turn = _side = 0.0f;
                return;
            }
            float right = Least(1.0f, wanted, reach, clear, out float rightMost, out float rightMostTurn);
            float left = Least(-1.0f, wanted, reach, clear, out float leftMost, out float leftMostTurn);
            if (right > MostTurnDegrees && left > MostTurnDegrees)
            {
                // Nowhere clear all the way: the way with the most room.
                _turn = Mathf.Max(rightMost, leftMost) <= ShutInMetres ? 0.0f : rightMost >= leftMost ? rightMostTurn : -leftMostTurn;
                return;
            }
            if (_side == 0.0f)
            {
                // Alike, the side he is already turning to; or his right, so that two who meet pass each other.
                float lean = Mathf.DeltaAngle(wanted, facing);
                _side = right < left ? 1.0f : left < right ? -1.0f : lean < -TurnStepDegrees ? -1.0f : 1.0f;
            }
            float turn = _side > 0.0f ? right : left;
            if (turn > MostTurnDegrees)
            {
                _side = -_side;
                turn = _side > 0.0f ? right : left;
            }
            _turn = _side * turn;
        }

        /// <summary>The least turn to a side that is clear (more than the most: none is), and the most room there is that way.</summary>
        private static float Least(float side, float wanted, float reach, Clear clear, out float most, out float mostTurn)
        {
            most = mostTurn = 0.0f;
            for (float turn = TurnStepDegrees; turn <= MostTurnDegrees; turn += TurnStepDegrees)
            {
                float room = clear(wanted + side * turn, RoundMargin);
                if (room >= reach)
                {
                    return turn;
                }
                if (room > most)
                {
                    most = room;
                    mostTurn = turn;
                }
            }
            return 360.0f;
        }
    }

    /// <summary>How far a body on its feet can go a way, asked of the physics for <see cref="WalkRound"/>.</summary>
    public static class WalkRoundProbe
    {
        /// <summary>Lower than this is stepped over, not walked round: the kerb, a stair's riser (the controller's own step is 0.4), metres.</summary>
        public const float StepMetres = 0.45f;

        /// <summary>Ground this level or more is walked up (45 degrees).</summary>
        private const float WalkableNormalY = 0.7f;

        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>
        /// Metres clear along <paramref name="yawDegrees"/>, up to <paramref name="reach"/>, for a body with this controller. Slopes and stairs are
        /// followed up. <paramref name="past"/> (who he is after) is not in the way. With <paramref name="mindsDrops"/> a drop ahead is as a wall.
        /// </summary>
        public static float Clear(CharacterController body, float yawDegrees, float reach, float margin, bool mindsDrops, Transform past = null)
        {
            Vector3 way = Quaternion.Euler(0.0f, yawDegrees, 0.0f) * Vector3.forward;
            float room = Sweep(body, way, 0.0f, reach, margin, past, out RaycastHit hit);
            if (room < reach && Climbs(hit, way, body.transform.position, out float gradient))
            {
                room = Sweep(body, way, gradient, reach, margin, past, out hit);
                if (room < reach && Climbs(hit, way, body.transform.position, out _))
                {
                    room = reach;   // steeper or flatter further on: still a way up
                }
            }
            return mindsDrops && room > 0.0f && !GroundAhead(body.transform.position, way, Mathf.Min(room, NpcWanderProbe.StrideMetres)) ? 0.0f : room;
        }

        private static bool GroundAhead(Vector3 feet, Vector3 way, float ahead) =>
            Physics.Raycast(feet + way * ahead + Vector3.up * NpcWanderProbe.WalkerChestMetres, Vector3.down,
                NpcWanderProbe.WalkerChestMetres + NpcWanderProbe.DeepestStepDownMetres, Solid, QueryTriggerInteraction.Ignore);

        private const int Solid = Physics.DefaultRaycastLayers & GlassFracture.AllButShards;

        /// <summary>The whole body, over what it steps over, swept along. Already against something at that width, it is swept at its own.</summary>
        private static float Sweep(CharacterController body, Vector3 way, float gradient, float reach, float margin, Transform past, out RaycastHit nearest)
        {
            Transform self = body.transform;
            float scale = self.lossyScale.y, height = body.height * scale;
            for (; ; margin = -body.skinWidth)
            {
                float radius = body.radius * scale + margin;
                Vector3 low = self.position + Vector3.up * (StepMetres + radius), high = self.position + Vector3.up * Mathf.Max(StepMetres + radius, height - radius);
                Vector3 along = new Vector3(way.x, gradient, way.z);
                float stretch = along.magnitude;
                int count = Physics.CapsuleCastNonAlloc(low, high, radius, along / stretch, Hits, reach * stretch, Solid, QueryTriggerInteraction.Ignore);
                nearest = default;
                float room = reach;
                bool touching = false;
                for (int i = 0; i < count; i++)
                {
                    Transform what = Hits[i].transform;
                    if (what.IsChildOf(self) || (past != null && what.IsChildOf(past)))
                    {
                        continue;
                    }
                    touching |= Hits[i].distance <= 0.0f;
                    if (Hits[i].distance / stretch < room)
                    {
                        room = Hits[i].distance / stretch;
                        nearest = Hits[i];
                    }
                }
                if (!touching || margin < 0.0f)
                {
                    return room;
                }
            }
        }

        /// <summary>Whether what was met is a slope or the next step up (no more over the ground before it than a step), and how steeply it goes up.</summary>
        private static bool Climbs(in RaycastHit hit, Vector3 way, Vector3 feet, out float gradient)
        {
            gradient = 0.0f;
            if (hit.collider == null || hit.distance <= 0.0f)
            {
                return false;
            }
            float topY = hit.point.y;
            if (hit.normal.y < WalkableNormalY)
            {
                Vector3 over = hit.point + way * 0.12f + Vector3.up * StepMetres, before = hit.point - way * 0.2f + Vector3.up * 0.1f;
                if (!Physics.Raycast(over, Vector3.down, out RaycastHit top, StepMetres + 0.1f, Solid, QueryTriggerInteraction.Ignore) || top.normal.y < WalkableNormalY
                    || !Physics.Raycast(before, Vector3.down, StepMetres + 0.1f, Solid, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }
                topY = top.point.y;
            }
            float ahead = Mathf.Max(0.2f, Vector3.Dot(hit.point - feet, way));
            gradient = Mathf.Max(0.0f, topY - feet.y) / ahead;
            return gradient <= 1.0f;
        }
    }
}
