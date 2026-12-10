using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A DRINK MOVING IN ITS BOTTLE (docs/PHIZZ_CAN.md; owner, 2026-12-09, of the plastic PHIZZ bottle: "moving liquid on the inside"): how
    /// far its surface leans, as a slope each way across the world's ground. A push on the bottle piles the drink up on the side it is
    /// leaving, and the surface swings back past level and settles, as a spring with little damping does. Fed the bottle's place each
    /// frame; it works out the pushes itself.
    /// </summary>
    public sealed class LiquidSlosh
    {
        /// <summary>How hard the surface is pulled back to where the push would hold it, and how fast its swing dies (about 1.2 swings a second, a few of them).</summary>
        public const float Stiffness = 58.0f, Damping = 3.4f;

        /// <summary>The slope one metre a second squared of push holds the surface at (gravity's own share), and the hardest push counted.</summary>
        public const float SlopePerPush = 1.0f / 9.81f, HardestPush = 22.0f;

        /// <summary>The steepest the surface is ever shown: past this it would climb out of a bottle's neck.</summary>
        public const float SteepestSlope = 0.5f;

        /// <summary>The longest step taken at once, seconds: a longer frame is taken in several.</summary>
        private const float LongestStep = 1.0f / 90.0f;

        private Vector2 _slope, _rate;
        private Vector3 _place, _speed;
        private bool _begun;

        /// <summary>The surface's rise for each metre along the world's x, and along its z.</summary>
        public Vector2 Slope => _slope;

        public void Step(Vector3 place, float seconds)
        {
            if (seconds <= 0.0f)
            {
                return;
            }
            if (!_begun)
            {
                _begun = true;
                _place = place;
                return;
            }
            Vector3 speed = (place - _place) / seconds;
            Vector3 push = Vector3.ClampMagnitude((speed - _speed) / seconds, HardestPush);
            _place = place;
            _speed = speed;
            // Pushed one way, the drink is left behind: its surface is higher on the side the bottle is leaving.
            Vector2 held = -new Vector2(push.x, push.z) * SlopePerPush;
            int steps = Mathf.Max(1, Mathf.CeilToInt(seconds / LongestStep));
            float step = seconds / steps;
            for (int i = 0; i < steps; i++)
            {
                _rate += ((held - _slope) * Stiffness - _rate * Damping) * step;
                _slope += _rate * step;
            }
            if (_slope.magnitude > SteepestSlope)
            {
                _slope = _slope.normalized * SteepestSlope;
                _rate = Vector2.zero;
            }
        }
    }
}
