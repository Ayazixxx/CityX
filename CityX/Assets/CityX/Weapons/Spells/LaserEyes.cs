using CityX.Character;
using CityX.Core;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE ROBOT'S LASER EYES (docs/SPECIES.md; owner, 2026-12-16: "rocket boosters and robotlike upgrades laser eyes or some shit"): its own ability, which
    /// comes by level (SpeciesSkills). For a few seconds a red beam from each eye to what the crosshair is on, burning it a tick at a time. The body faces
    /// there and the head turns to it, as far as a neck goes; the hands stay free. Another player's copy points its beams where they say. The numbers are mine.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // the beams leave the eyes where the body's pose has put them this frame
    public sealed class LaserEyes : TimedAbility
    {
        public const float DurationSeconds = 2.5f, CooldownSeconds = 20.0f;

        public const float DamagePerSecond = 24.0f, TickSeconds = 0.2f;

        /// <summary>One more event for other players beside a timed ability's: where the beams point (Direction), this often.</summary>
        public const int Aimed = 2;

        private const float AimSendSeconds = 0.1f;

        /// <summary>How far the head turns from the way the body faces, degrees, and how long it takes to get there and back, seconds.</summary>
        private const float NeckDegrees = 65.0f, NeckSeconds = 0.12f;

        private static readonly StaffBeam.Style Red = new StaffBeam.Style
        {
            Name = "LaserEye", Glow = new Color(1.0f, 0.1f, 0.06f), Core = new Color(1.0f, 0.78f, 0.72f), Light = new Color(1.0f, 0.2f, 0.12f),
            GlowWidth = 0.2f, CoreWidth = 0.05f, BandsPerSecond = 9.0f, PulseShare = 0.1f, MotesPerSecond = 16.0f, HumPitch = 1.8f, FlareScale = 0.5f,
        };

        private readonly StaffBeam[] _beams = new StaffBeam[2];
        private PlayerInputReader _reader;
        private Ragdoll _ragdoll;
        private Transform _face;
        private Vector3 _direction;
        private float _sinceTick, _untilSent, _turned;

        public override string Id => SpeciesSkills.LaserEyes;

        public override bool FacesTheCrosshair => IsActive;

        protected override float Lasts => DurationSeconds;

        protected override float Waits => CooldownSeconds;

        /// <summary>Where the beams point.</summary>
        public Vector3 Direction => _direction;

        public override void Bind()
        {
            base.Bind();
            _reader = GetComponent<PlayerInputReader>();
            _ragdoll = GetComponent<Ragdoll>();
        }

        private bool IsLimp => _ragdoll != null && _ragdoll.IsLimp;

        protected override void OnStarted()
        {
            MeshRenderer head = BodySurface.Head(transform);
            _face = head != null ? head.transform : null;
            _direction = transform.forward;
            (_sinceTick, _untilSent) = (TickSeconds, 0.0f);   // the first tick lands at once
            for (int i = 0; i < _beams.Length && _face != null; i++)
            {
                if (_beams[i] == null)
                {
                    _beams[i] = StaffBeam.Make(_face, Red);
                }
                _beams[i].Run();
            }
        }

        protected override void OnEnded()
        {
            foreach (StaffBeam beam in _beams)
            {
                if (beam != null)
                {
                    beam.Stop();
                }
            }
        }

        protected override void WhileOn(float deltaTime)
        {
            if (IsShownOnly || _face == null)
            {
                return;
            }
            if (IsLimp)
            {
                End();   // knocked down: the eyes go where the body is thrown
                return;
            }
            if (_reader != null && _reader.OrbitCamera != null)
            {
                Transform camera = _reader.OrbitCamera.transform;
                _direction = PlayerInputReader.CrosshairDirection(_face.position, camera.position, camera.forward, transform);
            }
            _untilSent -= deltaTime;
            if (_untilSent <= 0.0f)
            {
                _untilSent = AimSendSeconds;
                Send(new AbilityEvent(Aimed, _face.position, _direction));
            }
            Burn(deltaTime);
        }

        /// <summary>The ticks due on what the beams meet. Both burn one thing, as one blow.</summary>
        private void Burn(float deltaTime)
        {
            ArcaneBeamCaster.FirstHit(_face.position, _direction, transform, out Vector3 end, out Collider what);
            IDamageable target = what != null ? what.GetComponentInParent<IDamageable>() : null;
            int due = SpellTicks.Due(ref _sinceTick, deltaTime, TickSeconds);
            if (target == null || due == 0 || (!target.IsAlive && !Dismemberer.TakesCorpseHits(target)))
            {
                return;
            }
            float damage = CombatTuning.DamageFor(DamagePerSecond * TickSeconds * due, PlayerVitals.SpellPowerOf(Vitals));
            float penetration = Vitals != null ? Vitals.Stats.Effect(StatId.ArmorPenetration) : 0.0f;
            DamageContext.Strike(target, damage, _face.position, 0.0f, DamageKind.Magic, penetration, end, gameObject);
        }

        public override void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind != Aimed)
            {
                base.PlayRemote(evt);
            }
            else if (evt.Direction.sqrMagnitude > 1e-4f)
            {
                _direction = evt.Direction.normalized;
            }
        }

        private void LateUpdate()
        {
            _turned = Mathf.MoveTowards(_turned, IsActive ? 1.0f : 0.0f, Time.deltaTime / NeckSeconds);
            if (_face == null || _turned <= 0.0f || IsLimp)
            {
                return;
            }
            Transform neck = _face.parent;
            Vector3 toward = Vector3.RotateTowards(transform.forward, _direction, NeckDegrees * Mathf.Deg2Rad, 0.0f);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(_face.forward, toward), _turned) * neck.rotation;
            if (!IsActive)
            {
                return;
            }
            bool lands = ArcaneBeamCaster.FirstHit(_face.position, _direction, transform, out Vector3 end, out _);
            for (int i = 0; i < _beams.Length; i++)
            {
                if (_beams[i] != null)
                {
                    _beams[i].Aim(EyeAt(i == 0 ? -1 : 1), end, lands, Time.deltaTime);
                }
            }
        }

        /// <summary>Where an eye is on the head, <paramref name="side"/> 1 for the body's right: the premade ones', or where they would be on a face that has none.</summary>
        private Vector3 EyeAt(int side)
        {
            FaceEyes eyes = FaceEyes.On(gameObject);
            FaceLook look = eyes != null ? eyes.Look : default;
            return _face.TransformPoint(Eyes.TurnTo(look.EyesApart, look.EyesUp, side) * Vector3.forward * FusedBodyShape.HeadRadius);
        }
    }
}
