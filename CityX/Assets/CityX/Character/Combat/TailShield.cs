using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE LIZARD'S TAIL AS A SHIELD (owner, 2026-12-14: "they can be shooting an ak47 and if they hold ctrl the tail comes in front", "they would have to
    /// crouch i guess thats the idea"; docs/SPECIES.md): crouched, it is brought round before the body (TailSway, TailCoil) and takes whatever comes at the
    /// front, both hands free. It takes so much, then gives out, goes back behind, and cannot be raised again for a while. The machine that decides the body's
    /// hits keeps count and tells the others; that the body is crouched they know already.
    /// </summary>
    public sealed class TailShield : MonoBehaviour, IBarrier, IReplicatedAbility
    {
        public const string Id = "tail-shield";

        /// <summary>The events (<see cref="AbilityEvent.Kind"/>): it took a blow (A: what is left of it, a share), and it gave out.</summary>
        public const int Struck = 0, GaveOut = 1;

        // How much it takes before it gives out, a share of the body's health so that it keeps its worth at any level, how long until it can be raised again, and how
        // soon after the last blow and how fast it is whole again. All mine: the owner has said only that it breaks and has a cooldown.
        public const float HealthShare = 0.6f, GaveOutSeconds = 8.0f, MendsAfterSeconds = 3.0f, MendSeconds = 8.0f;

        /// <summary>How long it takes to come round, and how far round it must be to stop anything.</summary>
        public const float RaiseSeconds = 0.25f, CoversFrom = 0.7f;

        private const float StruckVolume = 0.7f, GaveOutVolume = 1.0f;

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        private PlayerVitals _vitals;
        private PlayerLocomotion _locomotion;
        private Ragdoll _ragdoll;
        private TailSway _tail;
        private float _left = 1.0f, _sinceStruck, _outFor;

        /// <summary>How far round it is, 0 behind to 1 before the body.</summary>
        public float Raised { get; private set; }

        /// <summary>How much of it is left, a share of what it takes whole.</summary>
        public float Left => _left;

        /// <summary>It has given out, and cannot be raised yet.</summary>
        public bool IsOut => _outFor > 0.0f;

        private void Awake()
        {
            Bind();
            BecameSpecies(SpeciesBody.Of(gameObject));
        }

        /// <summary>Public and idempotent, for tests where Awake never runs.</summary>
        public void Bind()
        {
            _vitals = GetComponent<PlayerVitals>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _ragdoll = GetComponent<Ragdoll>();
        }

        /// <summary>The body has become <paramref name="species"/> (SpeciesBody.Wear): asleep on one whose tail is no shield.</summary>
        public void BecameSpecies(string species)
        {
            bool has = SpeciesTraits.ShieldsWithItsTail(species);
            (_tail, _left, _outFor, Raised) = (null, 1.0f, 0.0f, 0.0f);
            if (_vitals != null && (has || ReferenceEquals(_vitals.Tail, this)))
            {
                _vitals.Tail = has ? this : null;
            }
            enabled = has;
        }

        private bool Wanted => _locomotion != null && _locomotion.IsCrouching && !IsOut && (_vitals == null || !_vitals.IsDead) && (_ragdoll == null || !_ragdoll.IsLimp);

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances by <paramref name="deltaTime"/>: the tail coming round or going back, and mending. Public so a test can step it.</summary>
        public void Step(float deltaTime)
        {
            _outFor = Mathf.Max(0.0f, _outFor - deltaTime);
            _sinceStruck += deltaTime;
            if (!IsOut && _sinceStruck > MendsAfterSeconds)
            {
                _left = Mathf.Min(1.0f, _left + deltaTime / MendSeconds);
            }
            Raised = Mathf.MoveTowards(Raised, Wanted ? 1.0f : 0.0f, deltaTime / RaiseSeconds);
            if (_tail == null && Raised > 0.0f)
            {
                SpeciesBody worn = SpeciesBody.On(gameObject);
                _tail = worn != null && worn.Parts != null ? worn.Parts.GetComponent<TailSway>() : null;
            }
            if (_tail != null)
            {
                _tail.Shield(Mathf.SmoothStep(0.0f, 1.0f, Raised), _left);
            }
        }

        // --- what comes at it (IBarrier: asked by PlayerVitals; on another player's copy only whether it covers, the blow going to its owner) ---

        public bool Covers(Vector3 fromPosition) => Raised >= CoversFrom && !IsOut && IsAhead(transform, fromPosition);

        /// <summary>Whether <paramref name="from"/> is on the side of <paramref name="body"/> a guard covers. Something right on top of it is ahead of nothing.</summary>
        public static bool IsAhead(Transform body, Vector3 from)
        {
            Vector3 toward = from - body.position;
            toward.y = 0.0f;
            return toward.sqrMagnitude > 1e-4f && Vector3.Angle(body.forward, toward) <= PlayerVitals.GuardCoverDegrees;
        }

        public void Absorb(float amount, Vector3 fromPosition)
        {
            float whole = HealthShare * (_vitals != null ? _vitals.MaxHealth : PlayerVitals.BaseMaxHealth);
            _left = Mathf.Max(0.0f, _left - Mathf.Max(0.0f, amount) / whole);
            bool gone = _left <= 0.0f;
            Take(_left, gone);
            Fired?.Invoke(new AbilityEvent(gone ? GaveOut : Struck, transform.position, Vector3.zero, _left));
        }

        public void PlayRemote(AbilityEvent evt)
        {
            Take(evt.Kind == GaveOut || float.IsNaN(evt.A) ? 0.0f : Mathf.Clamp01(evt.A), evt.Kind == GaveOut);
        }

        /// <summary>A blow on it, as every machine shows it: knocked in and heard, and when it has given out, back behind the body.</summary>
        private void Take(float left, bool gone)
        {
            _left = left;
            _sinceStruck = 0.0f;
            if (_tail != null)
            {
                _tail.Knock();
            }
            if (gone)
            {
                _outFor = GaveOutSeconds;
                _left = 1.0f;   // whole again by the time it can be raised
            }
            AudioSource.PlayClipAtPoint(gone ? TailSound.GaveOut : TailSound.Struck, transform.position + Vector3.up, gone ? GaveOutVolume : StruckVolume);
        }
    }
}
