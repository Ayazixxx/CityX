using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// An ability that is on for some seconds and then has to wait (the cyclops's glowing eye, the lizard's camouflage, the robot's laser eyes): cast on the owner's machine, told
    /// to the others with how long it has left, and over with its time, early, or with its caster's death. Every few seconds it is told again, so a
    /// player who has just joined, or come near, sees it too.
    /// </summary>
    public abstract class TimedAbility : MonoBehaviour, IReplicatedAbility, IKeyedAbility
    {
        /// <summary>The events other players are sent (<see cref="AbilityEvent.Kind"/>): Started (A, seconds it has left; told again while it lasts), Ended.</summary>
        public const int Started = 0, Ended = 1;

        private const float ToldEvery = 3.0f;

        string IReplicatedAbility.AbilityId => Id;

        public abstract string Id { get; }

        public virtual bool FacesTheCrosshair => false;

        /// <summary>How long it lasts, and from the cast until it can be cast again, seconds.</summary>
        protected abstract float Lasts { get; }

        protected abstract float Waits { get; }

        public event System.Action<AbilityEvent> Fired;

        private float _cooldown, _sinceTold;

        protected PlayerVitals Vitals { get; private set; }

        public bool IsActive => Remaining > 0.0f;

        public float Remaining { get; private set; }

        /// <summary>Seconds until it can be cast again.</summary>
        public float CooldownLeft => Mathf.Max(0.0f, _cooldown);

        /// <summary>It is another player's, and only shown here.</summary>
        public bool IsShownOnly { get; private set; }

        private void Awake()
        {
            Bind();
        }

        /// <summary>Public and idempotent, for tests where Awake never runs.</summary>
        public virtual void Bind()
        {
            Vitals = GetComponent<PlayerVitals>();
        }

        void IKeyedAbility.Key(bool pressed, bool held)
        {
            if (pressed)
            {
                TryCast();
            }
        }

        private bool IsDead => Vitals != null && Vitals.IsDead;

        /// <summary>Casts it. False while it is on or waiting, or the caster is dead.</summary>
        public bool TryCast()
        {
            if (IsActive || _cooldown > 0.0f || IsDead)
            {
                return false;
            }
            _cooldown = Waits * PlayerVitals.CooldownFactorOf(Vitals);
            IsShownOnly = false;
            Remaining = Lasts;
            Tell();
            OnStarted();
            return true;
        }

        /// <summary>Over, now.</summary>
        public void End()
        {
            if (!IsActive)
            {
                return;
            }
            Remaining = 0.0f;
            if (!IsShownOnly)
            {
                Send(new AbilityEvent(Ended, transform.position, Vector3.zero));
            }
            OnEnded();
        }

        public virtual void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind == Ended)
            {
                End();
            }
            else if (evt.Kind == Started && !float.IsNaN(evt.A))
            {
                bool wasOn = IsActive;
                IsShownOnly = true;
                Remaining = Mathf.Clamp(evt.A, 0.1f, Lasts);
                if (!wasOn)
                {
                    OnStarted();
                }
            }
        }

        private void Tell()
        {
            _sinceTold = 0.0f;
            Send(new AbilityEvent(Started, transform.position, Vector3.zero, Remaining));
        }

        protected void Send(AbilityEvent evt) => Fired?.Invoke(evt);

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Counts it and its wait down; public so a test can step it without frames.</summary>
        public void Tick(float deltaTime)
        {
            _cooldown -= deltaTime;
            if (!IsActive)
            {
                return;
            }
            if (Remaining <= deltaTime || (!IsShownOnly && IsDead))
            {
                End();
                return;
            }
            Remaining -= deltaTime;
            _sinceTold += deltaTime;
            if (!IsShownOnly && _sinceTold >= ToldEvery)
            {
                Tell();
            }
            WhileOn(deltaTime);
        }

        protected virtual void OnDisable()
        {
            End();
        }

        protected abstract void OnStarted();

        protected abstract void OnEnded();

        protected virtual void WhileOn(float deltaTime)
        {
        }
    }
}
