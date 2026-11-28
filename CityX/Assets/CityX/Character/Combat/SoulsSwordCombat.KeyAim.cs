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
        private Transform _locked;

        /// <summary>The movement keys aim this weapon's swings (SwingAim): a bat.</summary>
        public bool KeysAimSwings => _bat && _equipped;

        /// <summary>Where the swing under way goes (and the body faces by its end), degrees about the vertical.</summary>
        public float SwingYaw => _swingYaw;

        /// <summary>Keys held point <paramref name="yawDegrees"/>: the swing under way comes round to it (nothing without a swing, or for a weapon the keys do not aim).</summary>
        public void SteerSwing(float yawDegrees)
        {
            if (KeysAimSwings && _locked == null)
            {
                Steer(yawDegrees);
            }
        }

        /// <summary>
        /// Holds the swing under way on <paramref name="body"/> (MeleeLock: someone right there as it is swung): aimed at it and turned to it as either
        /// moves, the keys no longer steering it, and its carry and its step stopping short of it, until the swing is over. Any weapon.
        /// </summary>
        public void HoldOn(Transform body)
        {
            if (!IsCommitted || body == null)
            {
                return;
            }
            _locked = body;
            Steer(MeleeLock.YawTo(transform.position, body));
        }

        /// <summary>How long the weapon in hand is, base to tip, metres (0 with none).</summary>
        public float BladeMetres => _equipped && _sword != null ? Vector3.Distance(_sword.BladeBaseWorld, _sword.BladeTipWorld) : 0.0f;

        /// <summary>The swing under way is held on nobody now (aimed away from them).</summary>
        public void LetGo()
        {
            _locked = null;
        }

        /// <summary>The body the swing under way is held on, or null.</summary>
        public Transform LockedBody => _locked;

        /// <summary>The body faces where the swing goes until it is over (the walk under it is not turned back to the camera).</summary>
        public bool FacesItsAim => KeysAimSwings || _locked != null;

        /// <summary>How much nearer the swing may bring the body to the one it is held on before it stands off it, metres (infinity with nobody held).</summary>
        private float RoomToTheHeldBody
        {
            get
            {
                if (_locked == null)
                {
                    return float.PositiveInfinity;
                }
                Vector3 apart = _locked.position - transform.position;
                apart.y = 0.0f;
                float scale = _locomotion != null ? _locomotion.WorldHeight / BodyRig.StandingHeight : 1.0f;
                return apart.magnitude - MeleeLock.StandOffMetres * scale;
            }
        }

        /// <summary>Held on a body and already close to it: stepped no nearer.</summary>
        private bool HeldShortOfIt => RoomToTheHeldBody <= 0.0f;

        private void Steer(float yawDegrees)
        {
            if (!IsCommitted || Mathf.Abs(Mathf.DeltaAngle(_swingYaw, yawDegrees)) < SteerLeastDegrees)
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
