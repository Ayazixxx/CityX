using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A STAFF THAT SPRAYS A LIQUID WHILE ITS CLICK IS HELD (docs/STAFFS.md): what the water staff's caster and the lava staff's share. Held, a
    /// jet from the staff's head along the crosshair (<see cref="LiquidJet"/>), thrown: it flies the arc of a thing thrown
    /// (<see cref="LiquidArc"/>), and whoever that arc comes down on, or passes within the stream's width of, takes a tick of the liquid's damage
    /// every so often, as a spell (Spell Power, the caster's Armor Penetration, no blood), and whatever else the liquid does to a body
    /// (<see cref="OnBody"/>) and to where it lands (<see cref="OnLanding"/>). It drinks mana while held and stops when the mana is gone.
    ///
    /// Other players see it (<see cref="IReplicatedAbility"/>): the jet starting on this body's staff, where it points (sent ten times a
    /// second), and stopping. Only this machine's jet hurts; what a copy's jet shows on the bodies in it is the liquid's (<see cref="ShownOnBody"/>).
    /// </summary>
    public abstract class LiquidJetCaster : MonoBehaviour, IStaffCaster, IReplicatedAbility
    {
        /// <summary>The events other players are sent (<see cref="AbilityEvent.Kind"/>): Origin the staff's head, Direction the jet's.</summary>
        public const int JetStarted = 0;
        public const int JetAimed = 1;
        public const int JetStopped = 2;

        /// <summary>A copy's jet runs on this long past the last word of it, seconds: a missed aim event is not a stop.</summary>
        public const float RemoteGraceSeconds = 0.4f;

        /// <summary>How often other players are told where the jet points while it is held, seconds.</summary>
        public const float AimSendSeconds = 0.1f;

        /// <summary>
        /// A liquid's stream as the rules see it: the arc it is thrown in (how fast it leaves the staff, its fall as a share of gravity,
        /// how long it is followed and how its steps are bunched, as it is drawn), how wide it is round that arc, what it costs and what it does.
        /// </summary>
        protected readonly struct Stream
        {
            public readonly float Speed, GravityShare, FlightSeconds, Bunch, Radius, DamagePerTick, TickSeconds, ManaPerSecond;

            public Stream(float speed, float gravityShare, float flightSeconds, float bunch, float radius, float damagePerTick, float tickSeconds,
                float manaPerSecond)
            {
                Speed = speed;
                GravityShare = gravityShare;
                FlightSeconds = flightSeconds;
                Bunch = bunch;
                Radius = radius;
                DamagePerTick = damagePerTick;
                TickSeconds = tickSeconds;
                ManaPerSecond = manaPerSecond;
            }
        }

        public abstract string AbilityId { get; }

        public event System.Action<AbilityEvent> Fired;

        private readonly StreamTicks _ticks = new StreamTicks();
        private StreamFeed _feed;
        private readonly List<IDamageable> _inStream = new List<IDamageable>();
        private readonly List<Component> _bodies = new List<Component>();
        private readonly List<Vector3> _centres = new List<Vector3>();
        private readonly List<Vector3> _flows = new List<Vector3>();
        private static Collider[] Overlaps = new Collider[64];
        private readonly Vector3[] _arc = new Vector3[LiquidJet.Segments + 1];
        private readonly Vector3[] _flow = new Vector3[LiquidJet.Segments + 1];
        private PlayerVitals _vitals;
        private PlayerLocomotion _locomotion;
        private LiquidJet _jet;
        private LiquidJet _remoteJet;
        private float _aimSendIn;
        private float _remoteLeft;

        /// <summary>This body's jet is on.</summary>
        public bool IsSpraying { get; private set; }

        /// <summary>The bodies the jet is on this frame.</summary>
        public IReadOnlyList<IDamageable> InStream => _inStream;

        protected abstract Stream Rules { get; }

        /// <summary>What its ticks are made of, for the species that take more from it (SpeciesTraits).</summary>
        protected virtual BlowElement Element => BlowElement.None;

        /// <summary>The liquid's jet, drawn on <paramref name="tip"/> (the staff's head).</summary>
        protected abstract LiquidJet MakeJet(Transform tip);

        /// <summary>
        /// The jet is on <paramref name="target"/> this frame (this machine's own jet), flowing along <paramref name="direction"/> where it
        /// meets them: what the liquid does to it besides its damage.
        /// </summary>
        protected abstract void OnBody(IDamageable target, Component body, Vector3 direction);

        /// <summary>The jet lands at <paramref name="point"/> this frame (this machine's own jet).</summary>
        protected abstract void OnLanding(Vector3 point, float deltaTime);

        /// <summary>Whether another player's jet shows anything on the bodies in it (<see cref="ShownOnBody"/>): they are only looked for if so.</summary>
        protected virtual bool ShowsOnBodies => false;

        /// <summary>Another player's jet is on <paramref name="target"/>: what of it is shown here (their machine does the rest).</summary>
        protected virtual void ShownOnBody(IDamageable target)
        {
        }

        private void Awake()
        {
            Bind();
        }

        /// <summary>Public and idempotent, for tests where Awake never runs (the casters' idiom).</summary>
        public void Bind()
        {
            _vitals = GetComponent<PlayerVitals>();
            _locomotion = GetComponent<PlayerLocomotion>();
        }

        public void TickStaff(bool held, Transform tip, Vector3 eye, Vector3 look, float deltaTime)
        {
            bool alive = _vitals == null || !_vitals.IsDead;
            bool spraying = held && alive && _feed.Draw(_vitals, Rules.ManaPerSecond, deltaTime);
            if (!spraying)
            {
                Stop();
                return;
            }
            Vector3 from = StaffItem.ShotFrom(this, tip);
            Vector3 direction = PlayerInputReader.CrosshairDirection(from, eye, look, transform);
            if (!IsSpraying)
            {
                StartTheStream(tip, from, direction);
            }
            _locomotion?.HoldStaffOut();
            Spray(from, direction, deltaTime);
            _aimSendIn -= deltaTime;
            if (_aimSendIn <= 0.0f)
            {
                _aimSendIn = AimSendSeconds;
                Fired?.Invoke(new AbilityEvent(JetAimed, from, direction));
            }
        }

        public void CancelStaffCharge()
        {
            Stop();
        }

        private void StartTheStream(Transform tip, Vector3 from, Vector3 direction)
        {
            IsSpraying = true;
            _aimSendIn = AimSendSeconds;
            _ticks.Forget(Time.time);
            if (_jet == null && tip != null)
            {
                _jet = MakeJet(tip);
            }
            _jet?.Run();
            Fired?.Invoke(new AbilityEvent(JetStarted, from, direction));
        }

        private void Stop()
        {
            if (!IsSpraying)
            {
                return;
            }
            IsSpraying = false;
            _inStream.Clear();
            _jet?.Stop();
            Fired?.Invoke(new AbilityEvent(JetStopped, transform.position, Vector3.zero));
        }

        /// <summary>One frame of the jet: where it lands, who is in it, and what it does to them.</summary>
        private void Spray(Vector3 from, Vector3 direction, float deltaTime)
        {
            Stream rules = Rules;
            bool lands = Follow(from, direction, out Vector3 landing);
            _jet?.Aim(from, direction, transform, deltaTime);
            if (lands)
            {
                OnLanding(landing, deltaTime);
            }

            // A spell: Spell Power makes each tick hurt more (2% a point), and the caster's Armor Penetration goes with it.
            float spellPower = PlayerVitals.SpellPowerOf(_vitals);
            float penetration = _vitals != null ? _vitals.Stats.Effect(StatId.ArmorPenetration) : 0.0f;
            float tick = CombatTuning.DamageFor(rules.DamagePerTick, spellPower);

            for (int i = 0; i < _inStream.Count; i++)
            {
                IDamageable target = _inStream[i];
                if (_ticks.Due(target, Time.time, rules.TickSeconds))
                {
                    using (DamageContext.WithoutBlood())   // a liquid does not cut
                    using (DamageContext.MadeOf(Element))
                    {
                        DamageContext.Strike(target, tick, from, 0.0f, DamageKind.Magic, penetration, _centres[i], gameObject);
                    }
                }
                OnBody(target, _bodies[i], _flows[i]);
            }
        }

        /// <summary>
        /// The stream this frame, thrown from <paramref name="from"/> along <paramref name="direction"/>: whether its arc lands and where,
        /// and everyone alive within its width of that arc up to there into <see cref="InStream"/> (each once, with its body, the middle of
        /// the part of it in the stream, and the way the liquid is flowing there).
        /// </summary>
        private bool Follow(Vector3 from, Vector3 direction, out Vector3 landing)
        {
            Stream rules = Rules;
            _inStream.Clear();
            _bodies.Clear();
            _centres.Clear();
            _flows.Clear();
            int last = LiquidArc.Trace(from, direction, rules.Speed, rules.GravityShare, rules.FlightSeconds, rules.Bunch, transform, _arc, _flow,
                out bool lands, out _, out _, out _);
            landing = _arc[last];
            for (int i = 0; i < last; i++)
            {
                int count = CityX.Core.Overlaps.Capsule(_arc[i], _arc[i + 1], rules.Radius, ref Overlaps, ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < count; j++)
                {
                    Take(Overlaps[j], _arc[i], _flow[i]);
                }
            }
            return lands;
        }

        /// <summary>
        /// Whoever <paramref name="collider"/> is part of is in the stream, which flows along <paramref name="flow"/> there, if they can be
        /// hurt, are alive, are not the caster, are not in it already and are not on the other side of a wall it runs along or lands on.
        /// <paramref name="from"/>: the start of the piece of it that is there.
        /// </summary>
        private void Take(Collider collider, Vector3 from, Vector3 flow)
        {
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || _inStream.Contains(target) || !(target is Component body) || body.transform.IsChildOf(transform)
                || BlowPath.IsWalledFromBurst(from, collider, transform))
            {
                return;
            }
            _inStream.Add(target);
            _bodies.Add(body);
            _centres.Add(collider.bounds.center);
            _flows.Add(flow.sqrMagnitude > 1e-6f ? flow.normalized : Vector3.forward);
        }

        // --- what other players see ---

        private void Update()
        {
            if (_remoteLeft <= 0.0f)
            {
                return;
            }
            _remoteLeft -= Time.deltaTime;
            _locomotion?.HoldStaffOut();
            if (_remoteLeft <= 0.0f)
            {
                _remoteJet?.Stop();
            }
        }

        /// <summary>Another player's jet, on this copy of their staff: running and pointing where they point it, their staff held out, stopping with theirs.</summary>
        public void PlayRemote(AbilityEvent evt)
        {
            switch (evt.Kind)
            {
                case JetStarted:
                case JetAimed:
                    if (evt.Direction.sqrMagnitude < 0.0001f)
                    {
                        return;
                    }
                    Transform tip = StaffItem.TipOf(_locomotion);
                    if (_remoteJet == null && tip != null)
                    {
                        _remoteJet = MakeJet(tip);
                    }
                    if (_remoteJet == null)
                    {
                        return;
                    }
                    _remoteJet.Run();
                    Vector3 from = tip != null ? StaffItem.ShotFrom(this, tip) : evt.Origin;
                    Vector3 direction = evt.Direction.normalized;
                    _remoteJet.Aim(from, direction, transform, AimSendSeconds);
                    _remoteLeft = RemoteGraceSeconds;
                    if (ShowsOnBodies)
                    {
                        Follow(from, direction, out _);
                        foreach (IDamageable target in _inStream)
                        {
                            ShownOnBody(target);
                        }
                    }
                    break;
                case JetStopped:
                    _remoteLeft = 0.0f;
                    _remoteJet?.Stop();
                    _inStream.Clear();
                    break;
            }
        }
    }
}
