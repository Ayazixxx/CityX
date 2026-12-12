using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A STAFF THAT SPRAYS A LIQUID WHILE ITS CLICK IS HELD (docs/STAFFS.md): what the water staff's caster and the lava staff's share. Held, a
    /// jet from the staff's head along the crosshair (<see cref="LiquidJet"/>): whoever is in its stream takes a tick of the liquid's damage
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
        /// A liquid's stream as the rules see it, what it costs and what it does: a line of a width and an angle out to a reach (a hose,
        /// the water's), or, <see cref="IsLobbed"/>, the arc of a thing thrown (<see cref="LiquidArc"/>, the lava's) with a width round it.
        /// </summary>
        protected readonly struct Stream
        {
            public readonly float Range, Radius, ConeDegrees, DamagePerTick, TickSeconds, ManaPerSecond;

            /// <summary>A lobbed liquid's arc: how fast it leaves the staff, its fall as a share of gravity, how long it is followed, how its steps are bunched.</summary>
            public readonly float Speed, GravityShare, FlightSeconds, Bunch;

            public bool IsLobbed => FlightSeconds > 0.0f;

            public Stream(float range, float radius, float coneDegrees, float damagePerTick, float tickSeconds, float manaPerSecond)
                : this(range, radius, coneDegrees, damagePerTick, tickSeconds, manaPerSecond, 0.0f, 0.0f, 0.0f, 1.0f)
            {
            }

            private Stream(float range, float radius, float coneDegrees, float damagePerTick, float tickSeconds, float manaPerSecond,
                float speed, float gravityShare, float flightSeconds, float bunch)
            {
                Range = range;
                Radius = radius;
                ConeDegrees = coneDegrees;
                DamagePerTick = damagePerTick;
                TickSeconds = tickSeconds;
                ManaPerSecond = manaPerSecond;
                Speed = speed;
                GravityShare = gravityShare;
                FlightSeconds = flightSeconds;
                Bunch = bunch;
            }

            /// <summary>A liquid that is thrown: who is in it and where it lands go by its arc, as it is drawn.</summary>
            public static Stream Lobbed(float speed, float gravityShare, float flightSeconds, float bunch, float radius, float damagePerTick,
                float tickSeconds, float manaPerSecond)
            {
                return new Stream(0.0f, radius, 0.0f, damagePerTick, tickSeconds, manaPerSecond, speed, gravityShare, flightSeconds, bunch);
            }
        }

        public abstract string AbilityId { get; }

        public event System.Action<AbilityEvent> Fired;

        private readonly StreamTicks _ticks = new StreamTicks();
        private StreamFeed _feed;
        private readonly List<IDamageable> _inStream = new List<IDamageable>();
        private readonly List<Component> _bodies = new List<Component>();
        private readonly List<Vector3> _centres = new List<Vector3>();
        private static RaycastHit[] HitBuffer = new RaycastHit[16];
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

        /// <summary>The liquid's jet, drawn on <paramref name="tip"/> (the staff's head).</summary>
        protected abstract LiquidJet MakeJet(Transform tip);

        /// <summary>The jet is on <paramref name="target"/> this frame (this machine's own jet): what the liquid does to it besides its damage.</summary>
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
            Vector3 from = tip != null ? tip.position : transform.position + Vector3.up * 1.8f;
            Vector3 direction = PlayerInputReader.CrosshairDirection(from, eye, look, transform);
            if (spraying && !IsSpraying)
            {
                StartTheStream(tip, from, direction);
            }
            else if (!spraying && IsSpraying)
            {
                Stop();
            }
            if (!IsSpraying)
            {
                return;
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
                    {
                        DamageContext.Strike(target, tick, from, 0.0f, DamageKind.Magic, penetration, _centres[i], gameObject);
                    }
                }
                OnBody(target, _bodies[i], direction);
            }
        }

        /// <summary>
        /// The stream this frame, from <paramref name="from"/> along <paramref name="direction"/>: whether it lands within its reach and
        /// where, and everyone alive in it up to there into <see cref="InStream"/> (each once, with its body and the middle of the part of
        /// it in the stream). A hose's goes straight; a lobbed liquid's goes by its arc.
        /// </summary>
        private bool Follow(Vector3 from, Vector3 direction, out Vector3 landing)
        {
            Stream rules = Rules;
            _inStream.Clear();
            _bodies.Clear();
            _centres.Clear();
            if (!rules.IsLobbed)
            {
                bool lands = Landing(from, direction, out landing);
                float reach = lands ? Vector3.Distance(from, landing) + rules.Radius : rules.Range;
                Vector3 end = from + direction * Mathf.Min(reach, rules.Range);
                int count = CityX.Core.Overlaps.Capsule(from, end, rules.Radius, ref Overlaps, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Vector3 centre = Overlaps[i].bounds.center;
                    if (WaterJetRules.InStream(from, direction, centre, rules.Range, rules.Radius, rules.ConeDegrees) && Vector3.Distance(from, centre) <= reach)
                    {
                        Take(Overlaps[i]);
                    }
                }
                return lands;
            }
            int last = LiquidArc.Trace(from, direction, rules.Speed, rules.GravityShare, rules.FlightSeconds, rules.Bunch, transform, _arc, _flow,
                out bool landsOnItsArc, out _, out _, out _);
            landing = _arc[last];
            for (int i = 0; i < last; i++)
            {
                int count = CityX.Core.Overlaps.Capsule(_arc[i], _arc[i + 1], rules.Radius, ref Overlaps, ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < count; j++)
                {
                    Take(Overlaps[j]);
                }
            }
            return landsOnItsArc;
        }

        /// <summary>Whoever <paramref name="collider"/> is part of is in the stream, if they can be hurt, are alive, are not the caster and are not in it already.</summary>
        private void Take(Collider collider)
        {
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || _inStream.Contains(target) || !(target is Component body) || body.transform.IsChildOf(transform))
            {
                return;
            }
            _inStream.Add(target);
            _bodies.Add(body);
            _centres.Add(collider.bounds.center);
        }

        /// <summary>Where the jet first meets the world (not this body, not a trigger), within its reach.</summary>
        private bool Landing(Vector3 from, Vector3 direction, out Vector3 point)
        {
            float range = Rules.Range;
            int count = CityX.Core.Casts.Ray(from, direction, ref HitBuffer, range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            point = from + direction * range;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform) || hit.distance >= best)
                {
                    continue;
                }
                best = hit.distance;
                point = hit.point;
                found = true;
            }
            return found;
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
                    Vector3 from = tip != null ? tip.position : evt.Origin;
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
