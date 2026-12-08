using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// How fast a viewer went between two looks, and whether that is passing through: faster than anyone runs (a jetpack, wings, a
    /// fall). What is made for someone who stays (a room's furniture, the enemies of a street) waits while it is so: made for a flyer
    /// it is left behind unseen, and making it stops the frame (docs/PERFORMANCE.md, "Flying").
    /// </summary>
    public sealed class PassingPace
    {
        /// <summary>Above a sprint (7.5 m/s, a tenth more with the camera's rush) with room to spare, metres a second.</summary>
        public const float PassingFromSpeed = 10.5f;

        /// <summary>Faster than anything flies: the viewer was put somewhere else, which is not passing, metres a second.</summary>
        public const float MovedElsewhereSpeed = 150.0f;

        private Vector3 _last;
        private float _lastTime;
        private bool _noted;

        /// <summary>The speed between the last two looks, metres a second (0 before the second).</summary>
        public float Speed { get; private set; }

        public bool Passing => Speed > PassingFromSpeed && Speed < MovedElsewhereSpeed;

        /// <summary>Notes where the viewer is at <paramref name="time"/> (seconds) and says whether it is passing through.</summary>
        public bool Note(Vector3 position, float time)
        {
            float elapsed = time - _lastTime;
            Speed = _noted && elapsed > 0.0f ? Vector3.Distance(position, _last) / elapsed : 0.0f;
            _last = position;
            _lastTime = time;
            _noted = true;
            return Passing;
        }
    }
}
