using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHEN EACH FOOT COMES DOWN (docs/FOOT_IK.md, "a footstep is heard as its foot comes down"): shown both feet once a frame, it says which has
    /// just landed, once a step. Whatever sounds or marks a step asks this, never a clock.
    ///
    /// A foot has landed when its sole is back on the clip's own floor (what FootPlanting plants it by) AND it has stopped going forward through
    /// the body. By its height alone the backward walk and the sword guard's walks, which skim the floor in mid-swing, stepped twice a stride;
    /// but a foot on the ground always goes back under the body, and one in its swing forward. A foot that went nowhere in the air (the idle's
    /// sway, the weight shifted) has taken no step.
    ///
    /// PURE: no scene, no bones. PlayerLocomotion.FootLandings shows it the feet. Seconds, and metres of a body of the usual size.
    /// </summary>
    public sealed class FootLandings
    {
        /// <summary>One foot as it is posed this frame, in the body's own frame.</summary>
        public struct Foot
        {
            /// <summary>The ankle, seen from above: x to the body's right, y ahead of it.</summary>
            public Vector2 Place;

            /// <summary>The sole's lowest point over what the body stands on.</summary>
            public float Sole;
        }

        /// <summary>A sole this little over the clip's floor is on the ground: from here FootPlanting draws it there.</summary>
        public const float DownBelow = FootPlanting.PlantBelow;

        /// <summary>A foot lifted past this has left the ground (over <see cref="DownBelow"/>, so one held near it does not come and go)...</summary>
        public const float LiftedAbove = 0.045f;

        /// <summary>...and so has one swung forward this fast, metres a second, with its sole just clear of the floor: some walks hardly lift their feet.</summary>
        public const float SwingSpeed = 1.0f;

        public const float ClearAbove = 0.01f;

        /// <summary>A step takes the foot at least this far forward through the body.</summary>
        public const float LeastStep = 0.12f;

        /// <summary>A foot set down by a body that has all but stopped may still drift forward this fast, metres a second; under a walk it may not.</summary>
        public const float StandingDrift = 0.5f;

        /// <summary>
        /// Slower than this, metres a second, a body always has a foot on the ground, however high both are read (its soles are laid flat to stand
        /// on, and the idle's are then 6 cm over the walk's): waiting for the remembered floor to rise that far, the last step was heard late.
        /// </summary>
        public const float StandsBelow = PlayerLocomotion.FlatFootBelowSpeed;

        /// <summary>Slower than this, metres a second, the body goes nowhere in particular: the way it went last is kept.</summary>
        private const float LeastTravel = 0.1f;

        /// <summary>A gait whose way has turned further than this in a frame (a cosine) is another clip: the feet's jump to it is not a swing.</summary>
        private const float SameWay = 0.8f;

        private readonly bool[] _down = { true, true };
        private readonly bool[] _landed = new bool[2];
        private readonly Vector2[] _last = new Vector2[2];
        private readonly float[] _gone = new float[2];
        private Vector2 _way = Vector2.up;
        private float _floor;
        private bool _hasFloor;
        private bool _watching;
        private float _watchedSeconds;

        /// <summary>Whether a foot came down in the last step: 0 the left, 1 the right.</summary>
        public bool Landed(int foot) => _landed[foot];

        /// <summary>Both feet taken to be on the ground (a landing, a teleport): the next one heard of has been lifted first.</summary>
        public void Reset()
        {
            _watching = false;
            _watchedSeconds = 0.0f;
            _down[0] = _down[1] = true;
            _landed[0] = _landed[1] = false;
        }

        /// <summary>
        /// One frame. <paramref name="travel"/> is the way and the speed the gait goes, metres a second, in the feet's own frame.
        /// <paramref name="carriesOn"/> is false when the feet are read off something else than last frame: their places are then not compared.
        /// </summary>
        public void Step(float deltaTime, in Foot left, in Foot right, Vector2 travel, bool carriesOn = true)
        {
            _landed[0] = _landed[1] = false;
            if (deltaTime <= 0.0f)
            {
                return;
            }
            bool compared = _watching && carriesOn;
            float speed = travel.magnitude;
            if (speed > LeastTravel)
            {
                Vector2 way = travel / speed;
                compared &= Vector2.Dot(way, _way) > SameWay;
                _way = way;
            }
            // The clip's own floor, followed as FootPlanting follows it: a run never brings its feet as low as a walk does. Kept through a gap (a
            // jump) and learnt only from feet watched as long as FootPlanting waits: a landing's first frames still have the jump's legs hanging
            // a quarter of a metre down, and a floor learnt from them left the run that followed unheard.
            _watchedSeconds += deltaTime;
            if (_watchedSeconds >= FootPlanting.FloorSettleSeconds)
            {
                float lowest = Mathf.Min(left.Sole, right.Sole);
                _floor = _hasFloor && speed > StandsBelow ? Mathf.Min(lowest, _floor + FootPlanting.FloorLiftRiseSpeed * deltaTime) : lowest;
                _hasFloor = true;
            }
            _watching = true;
            float drift = Mathf.Max(0.0f, StandingDrift - speed);
            StepFoot(0, deltaTime, left, drift, compared);
            StepFoot(1, deltaTime, right, drift, compared);
        }

        private void StepFoot(int i, float deltaTime, in Foot foot, float drift, bool compared)
        {
            float forward = Vector2.Dot(foot.Place - _last[i], _way) / deltaTime;
            _last[i] = foot.Place;
            if (!compared)
            {
                return;
            }
            float over = foot.Sole - _floor;
            if (_down[i])
            {
                bool swung = forward > SwingSpeed && over > ClearAbove;
                if (!swung && over <= LiftedAbove)
                {
                    return;
                }
                _down[i] = false;
                _gone[i] = 0.0f;
            }
            _gone[i] += Mathf.Max(0.0f, forward) * deltaTime;
            if (over < DownBelow && forward <= drift)
            {
                _down[i] = true;
                _landed[i] = _gone[i] >= LeastStep;
            }
        }
    }
}
