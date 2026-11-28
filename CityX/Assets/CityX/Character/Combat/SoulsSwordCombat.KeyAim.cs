using UnityEngine;

namespace CityX.Character
{
    // A BAT'S SWING GOES WHERE THE KEYS POINT (owner, 2026-11-28, "like saints row": SwingAim). The player's input asks for each swing toward the
    // keys held (or the camera, with none), and while a swing plays, keys held steer it: still winding up, it turns into the new way as the wind-up
    // turns into any (SwingTurnDegreesPerSecond); already cutting or recovering, the body comes round to it at a pivot's pace (the owner's clip:
    // about a quarter turn in a third of a second), the swing's carry going on the new way. Only a bat, for now; another machine sees the body
    // turn as it sees any turn of it.
    public sealed partial class SoulsSwordCombat
    {
        /// <summary>How fast a swing past its wind-up comes round to the keys, degrees per second.</summary>
        public const float RedirectDegreesPerSecond = 300.0f;

        /// <summary>Less off the swing's way than this, degrees, the keys leave it alone.</summary>
        public const float SteerLeastDegrees = 1.0f;

        private bool _redirecting;

        /// <summary>The movement keys aim this weapon's swings (SwingAim): a bat.</summary>
        public bool KeysAimSwings => _bat && _equipped;

        /// <summary>Where the swing under way goes (and the body faces by its end), degrees about the vertical.</summary>
        public float SwingYaw => _swingYaw;

        /// <summary>Keys held point <paramref name="yawDegrees"/>: the swing under way comes round to it (nothing without a swing, or for a weapon the keys do not aim).</summary>
        public void SteerSwing(float yawDegrees)
        {
            if (!KeysAimSwings || !IsCommitted || Mathf.Abs(Mathf.DeltaAngle(_swingYaw, yawDegrees)) < SteerLeastDegrees)
            {
                return;
            }
            _swingYaw = yawDegrees;
            if (_phase == SoulsPhase.Startup)
            {
                _turningIntoSwing = true;
            }
            else
            {
                _redirecting = true;
            }
        }

        /// <summary>A swing past its wind-up steered another way: the body turns to it at <see cref="RedirectDegreesPerSecond"/>.</summary>
        private void Redirect(float deltaTime)
        {
            if (!_redirecting)
            {
                return;
            }
            Quaternion aim = Quaternion.Euler(0.0f, _swingYaw, 0.0f);
            float step = RedirectDegreesPerSecond * deltaTime;
            if (Quaternion.Angle(transform.rotation, aim) <= step)
            {
                transform.rotation = aim;
                _redirecting = false;
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, aim, step);
        }
    }
}
