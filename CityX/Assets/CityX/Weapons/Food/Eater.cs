using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// EATING, ON THE BODY (docs/SPECIES.md "Eating", docs/MULTIPLAYER_STATE.md): what is in the hand goes away, the thing comes out of the pocket, is held to
    /// this face's own mouth wherever that is (PlayerLocomotion.BringToMouth), and goes in three bites, one full-body clip made in Blender
    /// (CityX/SourceArt/Eat/eat.py); standing, the clip is the whole body's, moving, the legs walk on. The heal begins at the first bite (the owner's body
    /// only), and the hand has back what it held. Each species eats its own (<see cref="SpeciesTraits"/>, <see cref="Edibles"/>). Other players are told what
    /// is being eaten; their copy of the body eats the same, healing no one.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class Eater : MonoBehaviour, IReplicatedAbility, IHeldDrink
    {
        public const string Id = "eat";

        /// <summary>The events (<see cref="AbilityEvent.Kind"/>): a thing begun (which one, <see cref="AbilityEvent.N"/>: its place in Edibles), and left off in the middle.</summary>
        public const int Began = 0, LeftOff = 1;

        private const string MotionPath = "Eat/EatMotion", Clip = "eat";

        /// <summary>The whole of it, and the moments the thing is in the hand, seconds in: keep them and <see cref="ClipLengths"/> in step with eat.py's keys.</summary>
        public const float Seconds = 2.3f;
        public const float TakenSeconds = 0.13f;

        /// <summary>When each bite goes through, and how long the head then takes to tear it off; the last is all that is left, pushed in.</summary>
        private static readonly float[] Bites = { FirstBiteSeconds, SecondBiteSeconds, GoneSeconds };
        private const float TearSeconds = 0.12f, PushedInSeconds = 1.44f;

        public const float FirstBiteSeconds = 0.64f, SecondBiteSeconds = 1.12f, GoneSeconds = 1.50f;

        /// <summary>How long the clip's own thing is whole and after each bite, metres, and where its held end is in the hand's frame (eat_build.py's EAT_HOLD).</summary>
        private static readonly float[] ClipLengths = { 0.42f, 0.30f, 0.19f };
        private static readonly Vector3 ClipHeldEnd = new Vector3(0.10f, -0.075f, -0.09f);

        /// <summary>The arm goes to this face's mouth as the clip raises the thing, and back to the clip as it comes down.</summary>
        private const float ReachFrom = 0.25f, ReachDone = 0.44f, LeavesFrom = 1.54f, LeavesDone = 1.75f;

        /// <summary>The jaw: opened so long before a bite, shut on it, kept shut so long; chewing between and for a while after, so many times a second and so wide.</summary>
        private const float OpensBefore = 0.22f, ShutsBefore = 0.05f, ShutFor = 0.11f, ChewedSeconds = 2.1f, ChewsPerSecond = 4.2f, ChewsOpen = 0.45f;

        private const float BiteVolume = 0.8f, ChewVolume = 0.45f;

        /// <summary>How much of what was in a full bottle spills down the chin at the first bite (BloodBurst's strength: its least).</summary>
        private const float SplashStrength = 0.3f;

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        private PlayerLocomotion _locomotion;
        private StandingClip _clip;
        private Inventory _inventory;
        private PlayerInputReader _input;
        private PlayerVitals _vitals;
        private FaceMouth _face;
        private Transform _head;
        private Vector3 _mouth;

        private EatenThing _thing;
        private Transform _hand;
        private Edible _edible;
        private GameObject _prefab;
        private bool _harmless, _stowed;
        private float _elapsed;
        private int _bitten, _chews;

        /// <summary>Something is being eaten.</summary>
        public bool Eating { get; private set; }

        /// <summary>How far into it, seconds (tests).</summary>
        public float Elapsed => _elapsed;

        private void Awake()
        {
            _locomotion = GetComponent<PlayerLocomotion>();
            _inventory = GetComponent<Inventory>();
            _input = GetComponent<PlayerInputReader>();
            _vitals = GetComponent<PlayerVitals>();
            _clip = new StandingClip(_locomotion, MotionPath);
            var animator = GetComponentInChildren<Animator>();
            _hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        }

        private void OnDisable()
        {
            End();
            _clip.LetGo();
        }

        private bool Dead => _vitals == null || _vitals.IsDead;

        /// <summary>Whether <paramref name="itemId"/> is something this body's species is healed by eating.</summary>
        public bool CanEat(string itemId) => Edibles.TryGet(itemId, out Edible edible) && SpeciesTraits.IsHealedBy(SpeciesBody.Of(gameObject), edible.Nourishes);

        /// <summary>Whether this body's species is healed by anything there is to eat.</summary>
        public bool EatsAnything
        {
            get
            {
                for (int i = 0; i < Edibles.Count; i++)
                {
                    if (CanEat(Edibles.At(i).ItemId))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Eats one <paramref name="itemId"/> out of the bag, or the one in the hand. False if it cannot: not its food, none there, dead, or its mouth full.</summary>
        public bool Eat(string itemId)
        {
            if (Eating || Dead || !CanEat(itemId) || !Has(itemId) || (TryGetComponent(out Drinker drinker) && drinker.Drinking))
            {
                return false;
            }
            int which = Edibles.IndexOf(itemId);
            _stowed |= _inventory.PutAwayInHand(gameObject);
            if (_input != null)
            {
                _input.EquippedDrink = this;   // nothing is swung, shot or blocked with it in the hand
            }
            Begin(which, false);
            Fired?.Invoke(new AbilityEvent(Began, transform.position, Vector3.zero, n: which));
            return true;
        }

        private bool Has(string itemId) =>
            _inventory != null && (_inventory.CountInStorage(itemId) > 0 || _inventory.EquippedItemId(_inventory.ActiveWeaponSlot) == itemId);

        /// <summary>One is gone from the bag, or the one that was in the hand. It stays there until the first bite, so nothing is lost by stopping before it.</summary>
        private void UseUp(string itemId)
        {
            if (!_inventory.RemoveFromStorage(itemId, 1, out _))
            {
                _inventory.ClearEquipSlotWithoutReturning(_inventory.ActiveWeaponSlot);
            }
        }

        public void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind == LeftOff)
            {
                End();
            }
            else if (evt.Kind == Began && evt.N >= 0 && evt.N < Edibles.Count)
            {
                End();
                Begin(evt.N, true);
            }
        }

        private void Begin(int which, bool harmless)
        {
            _edible = Edibles.At(which);
            _harmless = harmless;
            _elapsed = 0.0f;
            _bitten = _chews = 0;
            _prefab = _inventory != null ? _inventory.PrefabForItem(_edible.LooksLike) : null;
            _face = FaceMouth.On(gameObject);
            _mouth = FaceMouth.OpeningOn(gameObject);
            MeshRenderer head = BodySurface.Head(transform);
            _head = head != null ? head.transform : null;
            _clip.Begin();
            Eating = true;
            enabled = true;
        }

        /// <summary>Left off before it is all gone.</summary>
        private void Stop()
        {
            End();
            Fired?.Invoke(new AbilityEvent(LeftOff, transform.position, Vector3.zero));
        }

        private void End()
        {
            if (!Eating)
            {
                return;
            }
            Eating = false;
            if (_thing != null)
            {
                Destroy(_thing.gameObject);
            }
            if (_face != null)
            {
                _face.Chews = null;
            }
            if (_input != null && ReferenceEquals(_input.EquippedDrink, this))
            {
                _input.EquippedDrink = null;
            }
            (_thing, _face) = (null, null);
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances by <paramref name="deltaTime"/>: the thing, the mouth and the body's pose. Public so a test can step it.</summary>
        public void Step(float deltaTime)
        {
            if (Eating && !_harmless && (Dead || _inventory.EquippedInstance(_inventory.ActiveWeaponSlot) != null || (_bitten == 0 && !Has(_edible.ItemId))))
            {
                Stop();   // dead, something else has been taken in the hand, or it has been dropped out of the bag
            }
            if (!Eating)
            {
                if (_stowed && !Dead)
                {
                    _stowed = false;
                    _inventory.TakeBackInHand(gameObject);
                }
                enabled = _clip.EaseOff(deltaTime) || _stowed;
                return;
            }
            _elapsed += deltaTime;
            if (_thing == null && _prefab != null && _bitten == 0 && _elapsed >= TakenSeconds && _hand != null)
            {
                _thing = EatenThing.In(_hand, _prefab);
            }
            while (_bitten < Bites.Length && _elapsed >= Bites[_bitten])
            {
                Bite();
            }
            BringToMouth();
            MoveJaw();
            if (_elapsed >= Seconds)
            {
                End();
                return;
            }
            _clip.Play(Clip, _elapsed, deltaTime);
        }

        private void Bite()
        {
            _bitten++;
            if (_thing != null)
            {
                if (_bitten < Bites.Length)
                {
                    _thing.Bite(ShareLeft(_bitten));
                }
                else
                {
                    Destroy(_thing.gameObject);
                    _thing = null;
                }
            }
            if (_head != null)
            {
                AudioSource.PlayClipAtPoint(CrunchSound.Bite, _head.position, BiteVolume);
            }
            if (_bitten > 1)
            {
                return;
            }
            if (_edible.LooksLike != _edible.ItemId && _head != null && _inventory != null
                && _inventory.PrefabForItem(_edible.ItemId) is GameObject full && full.TryGetComponent(out HeldDrink drink))
            {
                BloodBurst.Splash(_head.TransformPoint(_mouth), _head.forward + 2.0f * Vector3.down, SplashStrength, drink.Liquid);
            }
            if (!_harmless)
            {
                UseUp(_edible.ItemId);
                _vitals.AddHealShareOverTime(_edible.Heal, Edibles.HealSeconds);
            }
        }

        /// <summary>How much of what stands out of the fist is left after <paramref name="bites"/>, as of the clip's own thing.</summary>
        public static float ShareLeft(int bites) => (ClipLengths[bites] - EatenThing.FistTo) / (ClipLengths[0] - EatenThing.FistTo);

        /// <summary>
        /// Where it is to be bitten through next goes to this face's mouth as the clip takes the same place on its own thing to the mouth it was made for; after
        /// the last bite, its end.
        /// </summary>
        private void BringToMouth()
        {
            float reach = Mathf.Min(Mathf.InverseLerp(ReachFrom, ReachDone, _elapsed), 1.0f - Mathf.InverseLerp(LeavesFrom, LeavesDone, _elapsed));
            if (reach <= 0.0f || _head == null || _hand == null || _locomotion == null)
            {
                return;
            }
            float torn = 1.0f - Mathf.Pow(1.0f - Mathf.InverseLerp(FirstBiteSeconds, FirstBiteSeconds + TearSeconds, _elapsed), 3.0f);
            float clipLength = Mathf.Lerp(ClipLengths[1], ClipLengths[2], torn);
            Vector3 clipEnd = ClipHeldEnd + Vector3.forward * clipLength;
            if (_thing != null)
            {
                // The last of it goes in until as much is left out as of the clip's, the rest of a long thing inside the head.
                float end = Mathf.Lerp(_thing.LengthLeft(ShareLeft(1)), _thing.LengthLeft(ShareLeft(2)), torn);
                end = Mathf.Lerp(end, clipLength, Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(SecondBiteSeconds + TearSeconds, PushedInSeconds, _elapsed)));
                _locomotion.BringToMouth(_thing.transform, EatenThing.Up(end), clipEnd, _head, _mouth, Mathf.SmoothStep(0.0f, 1.0f, reach));
            }
            else if (_bitten == Bites.Length)
            {
                _locomotion.BringToMouth(_hand, clipEnd, clipEnd, _head, _mouth, Mathf.SmoothStep(0.0f, 1.0f, reach));
            }
        }

        private void MoveJaw()
        {
            float? open = null;
            for (int i = 0; i < Bites.Length; i++)
            {
                float since = _elapsed - Bites[i];
                if (since >= -OpensBefore)
                {
                    open = since < -ShutsBefore ? 1.0f : since < ShutFor ? 0.0f : Chewing(since - ShutFor);
                }
            }
            if (_face != null)
            {
                _face.Chews = _elapsed < ChewedSeconds ? open : null;
            }
        }

        private float Chewing(float seconds)
        {
            int chew = _bitten * 100 + (int)(seconds * ChewsPerSecond);
            if (chew != _chews && _elapsed < ChewedSeconds)
            {
                _chews = chew;
                AudioSource.PlayClipAtPoint(CrunchSound.Chew, _head != null ? _head.position : transform.position, ChewVolume);
            }
            return ChewsOpen * (0.5f - 0.5f * Mathf.Cos(seconds * ChewsPerSecond * 2.0f * Mathf.PI));
        }

        // ---- in the hand it stands where a drink does: a click does nothing more with it (IHeldDrink) ----

        bool IHeldDrink.Drink() => false;

        bool IHeldDrink.CanThrow => false;

        void IHeldDrink.Throw(GameObject player, Vector3 origin, Vector3 direction)
        {
        }
    }
}
