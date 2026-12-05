using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A FOOT KEPT WHERE IT CAME DOWN (owner, 2026-11-27, of the bat's swings: "the feet kind of glide across the floor ... it registers as if
    /// their legs are making them move instead of gliding across the floor"). A clip's feet are placed from the body, and the body is moved by
    /// the game: a step cut short, a pace a little off the clip's, a frame between the two clocks, or the blend from the stance before, and a
    /// foot that should be standing on the ground is dragged over it. So while the clip says a foot is down (ClipFootfalls) it stays on the
    /// spot it came down on, the leg reaching to it; lifted, it eases back to where the clip has it.
    ///
    /// A spot the body has got too far from (it was stopped short, or thrown on) is drawn along behind it: a leg is only so long.
    /// </summary>
    public sealed class PlantedFoot
    {
        /// <summary>A foot that is down is never further than this from where the clip has it, metres on a body of the usual size.</summary>
        public const float FurthestOff = 0.35f;

        /// <summary>A lifted foot is back on the clip's own path after this long, seconds.</summary>
        public const float LetGoSeconds = 0.1f;

        private bool _down;
        private Vector3 _spot;
        private Vector3 _off;
        private float _sinceLift = LetGoSeconds;

        /// <summary>True while the foot is held on its spot.</summary>
        public bool Down => _down;

        /// <summary>What the body stands on has moved it (PlayerLocomotion.CarriedBy): the spot the foot is held on goes with it.</summary>
        public void Carry(Vector3 moved) => _spot += moved;

        /// <summary>True with nothing held and nothing still easing back: the clip's own place is the foot's.</summary>
        public bool Free => !_down && _sinceLift >= LetGoSeconds;

        /// <summary>
        /// Where the foot goes this frame, given where the clip has it (<paramref name="clip"/>, world) and whether it is
        /// <paramref name="down"/>. Its height is always the clip's: a planted heel still rises.
        /// </summary>
        public Vector3 Place(bool down, Vector3 clip, float deltaTime, float bodyScale = 1.0f)
        {
            if (down)
            {
                if (!_down)
                {
                    // It comes down where it is now (still easing back from its last spot, if it is).
                    _spot = clip + Easing();
                    _down = true;
                }
                Vector3 off = _spot - clip;
                off.y = 0.0f;
                float furthest = FurthestOff * bodyScale;
                if (off.sqrMagnitude > furthest * furthest)
                {
                    off = off.normalized * furthest;
                    _spot = clip + off;
                }
                return new Vector3(_spot.x, clip.y, _spot.z);
            }
            if (_down)
            {
                _down = false;
                _off = _spot - clip;
                _off.y = 0.0f;
                _sinceLift = 0.0f;
            }
            else if (_sinceLift < LetGoSeconds)
            {
                _sinceLift += deltaTime;
            }
            return clip + Easing();
        }

        /// <summary>Lets the foot go at once (the body was put somewhere else).</summary>
        public void Forget()
        {
            _down = false;
            _sinceLift = LetGoSeconds;
        }

        private Vector3 Easing() => _sinceLift >= LetGoSeconds ? Vector3.zero : _off * (1.0f - Mathf.SmoothStep(0.0f, 1.0f, _sinceLift / LetGoSeconds));
    }
}
