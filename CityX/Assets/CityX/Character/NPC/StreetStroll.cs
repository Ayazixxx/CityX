using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A WALK DOWN THE STREET (docs/HOBO.md; owner, 2026-12-02: "make them walk down the sidewalks and wait for traffic lights to turn green to cross
    /// streets"): along the pavement from corner to corner, round the corner or over a painted crossing (StreetCrossings), where there are lights only
    /// on the white walking figure, standing at the kerb till then; a stop to stand about now and then. Something he cannot get past, or no built
    /// ground ahead, turns him round.
    ///
    /// Pure, for any NPC on foot (NpcWander is for one with no street): the brain says where the body is, and walks it to <see cref="Goal"/>.
    /// </summary>
    public sealed class StreetStroll
    {
        public enum Stage
        {
            Lost = 0,
            Along = 1,
            ToCrossing = 2,
            Waiting = 3,
            Crossing = 4,
            Standing = 5,
        }

        /// <summary>How far off a pavement may be for him to make for it, metres.</summary>
        public const double FindPavementMetres = 25.0;

        public const float ArriveMetres = 1.2f;

        /// <summary>
        /// He makes for the point of his line this far ahead, metres, not for its far end: pushed aside by a lamp post he comes back to the middle of the
        /// pavement, where making straight for a corner 100 m off he went on along the kerb.
        /// </summary>
        public const double AimAheadMetres = 5.0;

        /// <summary>At a corner with a crossing, how often he takes it rather than going on round the block.</summary>
        public const float CrossChance = 0.55f;

        public const float WalkSecondsMin = 15.0f, WalkSecondsMax = 45.0f, StandSecondsMin = 2.0f, StandSecondsMax = 7.0f;

        /// <summary>At the kerb he looks both ways this long, lights or none.</summary>
        public const float LookSecondsMin = 0.8f, LookSecondsMax = 2.2f;

        /// <summary>No nearer to where he is going for this long while he walks: he is stuck, and turns round.</summary>
        public const float StuckSeconds = 4.0f;

        /// <summary>Stuck this many times running: the street is given up for a while (<see cref="Stage.Lost"/>).</summary>
        public const int StuckTimesMost = 3;

        public const float LostSeconds = 20.0f;

        /// <summary>This far from where he was stuck, he is past it, metres.</summary>
        public const float PastItMetres = 4.0f;

        private readonly PlanWorld _plan;
        private readonly System.Random _random;
        private readonly double _share;
        private readonly List<StreetCrossing> _crossings = new List<StreetCrossing>(4);
        private StreetCrossing _crossing;
        private int _block = -1, _side, _direction = 1;
        private float _left, _untilRest, _nearest, _sinceNearer;
        private int _stuck;
        private Vec2 _goal, _lineFrom, _stuckAt;

        public StreetStroll(PlanWorld plan, int seed)
        {
            _plan = plan;
            _random = new System.Random(seed);
            _share = 0.4 + 0.3 * _random.NextDouble();   // each keeps his own line along the pavement
        }

        public Stage Now { get; private set; }

        /// <summary>The crossing he is at or on (<see cref="Stage.ToCrossing"/>, <see cref="Stage.Waiting"/>, <see cref="Stage.Crossing"/>).</summary>
        public StreetCrossing At => _crossing;

        /// <summary>Where he is walking to, over the ground.</summary>
        public Vector2 Goal => new Vector2((float)_goal.X, (float)_goal.Y);

        /// <summary>Where to head for this moment from <paramref name="position"/>: along his line, back to it if he is off it.</summary>
        public Vector2 Aim(Vector2 position)
        {
            Vec2 line = _goal - _lineFrom;
            double length = line.Length;
            if (!Walks || length < 0.01)
            {
                return Goal;
            }
            Vec2 on = StreetCrossings.NearestOn(_lineFrom, _goal, new Vec2(position.x, position.y));
            double along = System.Math.Min(length, (on - _lineFrom).Length + AimAheadMetres);
            Vec2 aim = _lineFrom + line * (along / length);
            return new Vector2((float)aim.X, (float)aim.Y);
        }

        /// <summary>Whether he walks this moment (false: he stands).</summary>
        public bool Walks => Now == Stage.Along || Now == Stage.ToCrossing || Now == Stage.Crossing;

        /// <summary>He is somewhere else now (a fight or a flight moved him): the nearest pavement is found again.</summary>
        public void Reset() => GiveUp(0.0f);

        private void GiveUp(float seconds)
        {
            Now = Stage.Lost;
            _left = seconds;
            _stuck = 0;
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        /// <summary>One frame. False when there is no street for him here: he wanders (NpcWander).</summary>
        public bool Tick(Vector2 position, bool groundAhead, double clock, bool flashingLate, float deltaTime)
        {
            var here = new Vec2(position.x, position.y);
            _left -= deltaTime;
            switch (Now)
            {
                case Stage.Lost:
                    if (_left > 0.0f)
                    {
                        return false;
                    }
                    if (!StreetCrossings.TryNearestPavement(_plan, here, FindPavementMetres, _share, out _block, out _side, out _))
                    {
                        GiveUp(LostSeconds);
                        return false;
                    }
                    _direction = _random.Next(2) == 0 ? 1 : -1;
                    _untilRest = Range(WalkSecondsMin, WalkSecondsMax);
                    GoAlong();
                    return true;
                case Stage.Standing:
                    if (_left <= 0.0f)
                    {
                        _untilRest = Range(WalkSecondsMin, WalkSecondsMax);
                        GoAlong();
                    }
                    return true;
                case Stage.Waiting:
                    if (_left <= 0.0f && _crossing.MayStepOff(clock, flashingLate))
                    {
                        Set(Stage.Crossing, _crossing.To);
                    }
                    return true;
            }

            float away = (float)(_goal - here).Length;
            if (away < ArriveMetres)
            {
                Arrive();
                return true;
            }
            if (away < _nearest - 0.3f)
            {
                _nearest = away;
                _sinceNearer = 0.0f;
            }
            else
            {
                _sinceNearer += deltaTime;
            }
            if (_stuck > 0 && (here - _stuckAt).Length > PastItMetres)
            {
                _stuck = 0;
            }
            if (!groundAhead || _sinceNearer > StuckSeconds)
            {
                _stuckAt = here;
                return TurnRound();
            }
            _untilRest -= deltaTime;
            if (Now == Stage.Along && _untilRest <= 0.0f)
            {
                Now = Stage.Standing;
                _left = Range(StandSecondsMin, StandSecondsMax);
            }
            return true;
        }

        private void Set(Stage stage, Vec2 goal)
        {
            Now = stage;
            _lineFrom = stage == Stage.Crossing ? _crossing.From : goal;
            _goal = goal;
            _nearest = float.MaxValue;
            _sinceNearer = 0.0f;
        }

        private int Corners => _plan.Data.Blocks[_block].Inner.Count;

        /// <summary>The corner he is walking to along his side.</summary>
        private int CornerAhead => _direction > 0 ? (_side + 1) % Corners : _side;

        private void GoAlong()
        {
            PlanBlock block = _plan.Data.Blocks[_block];
            Set(Stage.Along, StreetCrossings.PavementCorner(block, CornerAhead, _share));
            _lineFrom = StreetCrossings.PavementCorner(block, _direction > 0 ? _side : (_side + 1) % Corners, _share);
        }

        private void Arrive()
        {
            switch (Now)
            {
                case Stage.Along:
                    AtCorner();
                    break;
                case Stage.ToCrossing:
                    Set(Stage.Waiting, _crossing.To);   // he faces the far side
                    _left = Range(LookSecondsMin, LookSecondsMax);
                    break;
                case Stage.Crossing:
                    _block = _crossing.ToBlock;
                    _side = _crossing.ToSide;
                    // On down the street, away from the junction he crossed at.
                    _direction = (_plan.Data.Blocks[_block].Poly[_side] - _crossing.Node.P).Length < 0.01 ? 1 : -1;
                    GoAlong();
                    break;
            }
        }

        private void AtCorner()
        {
            int corner = CornerAhead;
            StreetCrossings.At(_plan, _block, corner, _crossings);
            if (_crossings.Count > 0 && _random.NextDouble() < CrossChance)
            {
                _crossing = _crossings[_random.Next(_crossings.Count)];
                Set(Stage.ToCrossing, _crossing.From);
                return;
            }
            int next = _direction > 0 ? corner : (corner + Corners - 1) % Corners;
            if (StreetCrossings.Walkable(_plan.Data.Blocks[_block], next))
            {
                _side = next;
            }
            else
            {
                _direction = -_direction;   // no pavement round the corner: back the way he came
            }
            GoAlong();
        }

        private bool TurnRound()
        {
            if (++_stuck >= StuckTimesMost)
            {
                GiveUp(LostSeconds);
                return false;
            }
            if (Now == Stage.Crossing)
            {
                // Back to the kerb he left: never left standing in the road.
                (_crossing.From, _crossing.To) = (_crossing.To, _crossing.From);
                (_crossing.ToBlock, _block) = (_block, _crossing.ToBlock);
                (_crossing.ToSide, _side) = (_side, _crossing.ToSide);
                Set(Stage.Crossing, _crossing.To);
                return true;
            }
            _direction = -_direction;
            GoAlong();
            return true;
        }
    }
}
