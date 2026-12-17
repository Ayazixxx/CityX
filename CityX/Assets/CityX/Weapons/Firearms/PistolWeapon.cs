using CityX.Character;
using CityX.Items;
using CityX.World;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// EVERY FIREARM: a pick-up-able gun whose numbers, shape and moving parts are its <see cref="FirearmProfile"/>. The Glock and the AK-47 are
    /// this component with different profiles on their prefabs (named PistolWeapon because it began as the only gun: pistol.gd's port).
    ///
    /// NOT AN IEquippableWeapon -- that interface is the melee/throw contract MeleeAttacker and the bottle/grapple hook share, and a gun has
    /// neither a swing nor a throw. PlayerInputReader checks EquippedGun directly.
    ///
    /// THE SHOT is hitscan along the crosshair (every bullet lands exactly where the crosshair is: the owner's ask), resolved by Monday Night
    /// Combat's three traces so a barrel behind a wall cannot shoot through it. THE FEEL (2026-10-14, the third-person-shooter research in
    /// docs/THIRD_PERSON_PISTOL.md): a learnable camera kick per shot from the profile's pattern (an AK's spray climbs and wanders), the gun
    /// shoved back and tipped up, the slide or bolt cycling, the trigger pulled by the trigger finger, a spent case flying out of the port.
    /// THE RELOAD is a motion made in Blender (CityX/SourceArt/Glock, /AK47) and played by name on the body (GunReloadDriver), so other players
    /// see it: the magazine drops (and lies on the floor), a fresh one is fetched and seated -- the ammo is in at the click -- and an empty gun
    /// has its action racked. Firing once the ammo is in cuts the rest of the motion short, as in Call of Duty's reload cancel.
    ///
    /// A SHOTGUN (docs/SHOTGUN.md) is the same component with more in its profile: several pellets a shot in a fixed pattern (PelletPattern),
    /// each thinned by distance, landing on a body as one blow; an action worked by hand after the shot, the support hand riding it; and a tube
    /// loaded a shell at a time, in pieces the gun strings together (GunReload's shell stages), which a shot breaks off.
    /// </summary>
    // AFTER PlayerLocomotion (order 0): the kick and the moving parts are put on the gun once the arms have been solved -- see LateUpdate.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(SphereCollider))]
    public sealed partial class PistolWeapon : MonoBehaviour, IEquippableItem, IEquippableGun, IFiresAtARate, ICosmeticMountable, IHandGripStyle, IOffHandItem
    {
        [Tooltip("What this gun is: its numbers, its hold, its points and parts. The builders set the Glock's or the AK-47's.")]
        public FirearmProfile Profile = FirearmProfile.Glock();

        public string ItemId => Profile != null ? Profile.ItemId : ItemRegistry.Pistol;

        // ---- the Glock's numbers, for the code and tests that predate the profile (FirearmProfile.Glock() has the same) ----
        public const int MagazineSize = 15;
        public const int StartingReserveAmmo = 45;
        public const float Damage = 20.0f;
        public const float Range = 60.0f;
        public const float FireRatePerSecond = 5.5f;
        public const float FireCooldownSeconds = 1.0f / FireRatePerSecond;

        /// <summary>The longest a reload is allowed when no motion times it (a bare test gun): the Glock's tactical one.</summary>
        public const float ReloadSeconds = 1.5f;

        /// <summary>
        /// No random spread, hip or aimed. Requested: "i want you to do bullets the same as csgo... make every shot hit exact where you
        /// clicked in the middle of your screen." The recoil moves the VIEW (the crosshair with it), never the bullet off the crosshair.
        /// </summary>
        public const float HipFireSpreadDegrees = 0.0f;

        public const float AdsSpreadDegrees = 0.0f;

        /// <summary>
        /// CS:GO'S INACCURACY (2026-10-14, so the Accuracy stat has something to work on): degrees of cone at a full sprint, in the air, and
        /// for every shot of a held trigger after the first (up to a limit). Standing or creeping, a first shot stays exact.
        /// </summary>
        public const float RunningSpreadDegrees = 2.5f;
        public const float AirborneSpreadDegrees = 4.0f;
        public const float SpraySpreadPerShotDegrees = 0.4f;
        public const float MaxSpraySpreadDegrees = 3.0f;

        /// <summary>Below this speed (metres a second) the body counts as still: creeping does not spread a shot.</summary>
        public const float StillSpeed = 1.0f;

        /// <summary>Aiming down the sights halves the cone.</summary>
        public const float AimedSpreadFraction = 0.5f;

        /// <summary>The cone a shot lands in, in degrees: the movement, the air and the held trigger, halved aiming, less Accuracy's share.</summary>
        public static float SpreadDegrees(float speed, float sprintSpeed, bool grounded, int shotInBurst, bool aiming, float accuracy)
        {
            float moving = sprintSpeed > StillSpeed ? Mathf.Clamp01((speed - StillSpeed) / (sprintSpeed - StillSpeed)) * RunningSpreadDegrees : 0.0f;
            float air = grounded ? 0.0f : AirborneSpreadDegrees;
            float spray = Mathf.Min(MaxSpraySpreadDegrees, Mathf.Max(0, shotInBurst) * SpraySpreadPerShotDegrees);
            float cone = (aiming ? AdsSpreadDegrees : HipFireSpreadDegrees) + moving + air + spray;
            if (aiming)
            {
                cone *= AimedSpreadFraction;
            }
            return cone * Mathf.Clamp01(1.0f - accuracy);
        }

        private float SpreadFor(GameObject wielder, bool aiming, int shotInBurst)
        {
            PlayerLocomotion locomotion = wielder != null ? wielder.GetComponent<PlayerLocomotion>() : null;
            PlayerVitals vitals = wielder != null ? wielder.GetComponent<PlayerVitals>() : null;
            float speed = locomotion != null ? locomotion.CurrentSpeed : 0.0f;
            float sprint = locomotion != null ? locomotion.SprintSpeed : 7.5f;
            bool grounded = locomotion == null || locomotion.IsGrounded;
            float accuracy = vitals != null ? vitals.Stats.Effect(StatId.Accuracy) : 0.0f;
            return SpreadDegrees(speed, sprint, grounded, shotInBurst, aiming, accuracy);
        }

        /// <summary>
        /// How far each shot's own pitch is randomised, as a fraction either side of the profile's pitch: overlapping plays of the identical
        /// waveform a few frames apart comb-filter into a stutter; a few percent decorrelates them without being heard as a pitch change.
        /// </summary>
        public const float ShotPitchJitter = 0.04f;

        public const float InteractRange = 2.5f;
        public const float LookDotThreshold = 0.82f; // cos(35 degrees)

        /// <summary>Below this the muzzle is effectively AT the target; no barrel trace (it would only find noise).</summary>
        public const float MinBarrelTraceMetres = 0.25f;

        /// <summary>Stop the barrel trace this short of the aim point, so it never reports the target's own surface as a blocker.</summary>
        public const float BarrelTraceMargin = 0.05f;

        /// <summary>A click on an empty gun with nothing to reload: how long before the next click registers.</summary>
        public const float DryClickCooldownSeconds = 0.25f;

        /// <summary>A burning round (the Fire Enhancement) flares where it meets anything: this tall, this many seconds' worth of flames at once.</summary>
        public const float BurningFlareMetres = 0.3f;

        public const float BurningFlareSeconds = 0.25f;

        /// <summary>How long the trigger finger stays pulled after a shot, seconds.</summary>
        public const float TriggerPullSeconds = 0.07f;

        /// <summary>
        /// The OLD pistol's hold (the Beretta model, on its side and scaled 2.5x), kept because the grappling hook borrows it
        /// (GrapplingHookItem.GripHandPosition). The guns themselves are held by their profile (FirearmProfile.HoldPosition/HoldRotation).
        /// </summary>
        public static readonly Vector3 GripHandPosition = new Vector3(0.02f, -0.05f, 0.10f);

        public static readonly Vector3 GripHandRotationEuler = new Vector3(-5.0f, 90.0f, 180.0f);

        /// <summary>Where the Glock's free palm holds, in its own frame (the support hand's marker starts here).</summary>
        public static readonly Vector3 DefaultSupportGripLocal = FirearmProfile.Glock().SupportHandLocal;

        // ---- the built parts (PistolBuilder / AK47Builder) ----
        [Tooltip("Carries the model's parts.")]
        public Transform VisualRoot;

        [Tooltip("The slide or the bolt: slides back on every shot, is racked in an empty reload.")]
        public Transform ActionPart;

        public Transform MagazinePart;

        public Transform TriggerPart;

        public GameObject MuzzleFlashObject;

        [Tooltip("A crossbow (docs/ARCHERY.md): its shot is this arrow, seen flying to where the hitscan ended and sticking there, or falling on past the range (FirearmProfile.ArrowFallSpeed), instead of a tracer.")]
        public GameObject ArrowPrefab;
        public Light MuzzleLight;
        public ParticleSystem MuzzleSparks;
        public AudioSource ShotPlayer;

        [Tooltip("Plays the reload's own sounds: the magazine out, in, the action racked (FirearmEffects).")]
        public AudioSource ReloadPlayer;

        /// <summary>
        /// Extra voices, all sharing ShotPlayer's own clip, cycled round-robin: AudioSource.pitch belongs to the SOURCE, so re-pitching one
        /// shared source for a new shot warped every shot still ringing on it (the reported "glitchy, choppy" gunshots).
        /// </summary>
        public AudioSource[] ShotPlayerPool;

        private int _shotPoolIndex;

        public LayerMask TargetLayers = ~0;

        // ---- live-tunable feel (/gun), on the profile ----
        private float _recoilScale = 1.0f;

        /// <summary>How much faster the kick settles after the last shot: Recoil Control's (1 with none).</summary>
        private float _settleFaster = 1.0f;

        /// <summary>The first shot's camera kick, degrees; setting it scales the whole pattern.</summary>
        public float RecoilPitchDegrees
        {
            get => Profile.RecoilFor(0).y * _recoilScale;
            set => _recoilScale = value / Mathf.Max(0.01f, Profile.RecoilFor(0).y);
        }

        public float AdsRecoilMultiplier { get => Profile.AdsRecoilMultiplier; set => Profile.AdsRecoilMultiplier = value; }
        public float ShakeDegrees { get => Profile.ShakeDegrees; set => Profile.ShakeDegrees = value; }
        public float KickBackMetres { get => Profile.KickBackMetres; set => Profile.KickBackMetres = value; }
        public float KickUpDegrees { get => Profile.KickUpDegrees; set => Profile.KickUpDegrees = value; }
        public float KickRecoverPerSecond { get => Profile.KickRecoverPerSecond; set => Profile.KickRecoverPerSecond = value; }

        // ---- the hold, live-tunable with /pistol ----
        private bool _gripInitialised;
        private Vector3 _liveGripPosition;
        private Vector3 _liveGripRotation;
        private float _liveGripScale = 1.0f;

        public Vector3 LiveGripPosition => _liveGripPosition;
        public Vector3 LiveGripRotation => _liveGripRotation;
        public float LiveGripScale => _liveGripScale;

        public void SetLiveGripPosition(Vector3 value) => _liveGripPosition = value;
        public void SetLiveGripRotation(Vector3 value) => _liveGripRotation = value;
        public void SetLiveGripScale(float value) => _liveGripScale = value;

        // ---- state ----
        public int MagazineAmmo { get; private set; } = MagazineSize;
        public int ReserveAmmo { get; private set; } = StartingReserveAmmo;
        public bool IsReloading { get; private set; }

        /// <summary>How far through a timed reload, 0..1 (a reload a baked motion drives keeps its own clock: 0 here). The crossbow's spanning is keyed to it.</summary>
        public float ReloadProgress => IsReloading && !_reloadByMotion && _reloadDuration > 0.0f ? Mathf.Clamp01(1.0f - _reloadTimeRemaining / _reloadDuration) : 0.0f;

        public bool IsAutomatic => Profile != null && Profile.Automatic;

        /// <summary>The reload in progress is the empty-gun one (the action racked at the end).</summary>
        public bool IsEmptyReload => _reloadEmpty;

        /// <summary>The fresh magazine is in (the reload's "seat"): a shot now cuts the rest of the motion short.</summary>
        public bool ReloadAmmoIn => _reloadAmmoIn;

        public event System.Action<GunShot> ShotResolved;

        private float _kick;
        private float _fireCooldownRemaining;
        private float _reloadTimeRemaining;
        private float _reloadDuration;
        private bool _reloadEmpty;
        private bool _reloadAmmoIn;
        private bool _reloadReadyToFire;
        private bool _reloadByMotion;
        private bool _reloadRecording;   // the reload in progress plays the gun's own recording (FirearmProfile.ReloadSound), not the clicks

        /// <summary>Which piece of a shell-by-shell reload is going (docs/SHOTGUN.md).</summary>
        private enum ShellStage { None, Start, Shell, End }

        private ShellStage _shellStage;
        private float _muzzleFlashRemaining;

        /// <summary>How long a shot's flash is lit, and how far its light reaches: the walls of a dark room jump out with each shot.</summary>
        public const float MuzzleFlashSeconds = 0.05f;
        private const float MuzzleLightMetres = 8.0f;

        private bool _equipped;
        private readonly GroundPickup _pickup = new GroundPickup();
        private SphereCollider _pickupTrigger;
        private int _burstIndex;
        private float _sinceShot = 999.0f;

        private GameObject _wielder;
        private PlayerLocomotion _locomotion;
        private PlayerAnimationDriver _animationDriver;
        private GunReloadDriver _reloader;
        private GameObject _cosmeticBody;
        private GunReloadDriver _cosmeticReloader;

        private Vector3 _actionRest;
        private Quaternion _triggerRest = Quaternion.identity;
        private Vector3 _magazineRest;
        private Quaternion _magazineRestRotation = Quaternion.identity;
        private bool _partsRestKnown;

        public bool HasNearbyPlayer => _pickup.Player != null;

        private void Awake()
        {
            _pickupTrigger = GetComponent<SphereCollider>();
            if (MuzzleFlashObject != null)
            {
                MuzzleFlashObject.SetActive(false);
            }
            if (MuzzleLight != null)
            {
                MuzzleLight.range = MuzzleLightMetres;
            }
            if (Profile == null)
            {
                Profile = FirearmProfile.Glock();
            }
            if (Profile.IsLaser && MuzzleLight != null)
            {
                MuzzleLight.color = Profile.LaserColour;
            }
            MagazineAmmo = Profile.MagazineSize;
            ReserveAmmo = Profile.StartingReserveAmmo;
            InitialiseGrip();
            RememberPartRests();
        }

        private void InitialiseGrip()
        {
            if (_gripInitialised)
            {
                return;
            }
            _gripInitialised = true;
            _liveGripPosition = Profile.HoldPosition;
            _liveGripRotation = Profile.HoldRotation.eulerAngles;
            _liveGripScale = Profile.HoldScale;
        }

        private void RememberPartRests()
        {
            if (_partsRestKnown)
            {
                return;
            }
            _partsRestKnown = true;
            if (ActionPart != null) _actionRest = ActionPart.localPosition;
            if (TriggerPart != null) _triggerRest = TriggerPart.localRotation;
            if (MagazinePart != null)
            {
                _magazineRest = MagazinePart.localPosition;
                _magazineRestRotation = MagazinePart.localRotation;
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            // Ready part of the way through a frame, the part left over goes to that frame's shot: rounded up to whole frames, an automatic gun
            // fired slower the lower the frame rate, and Fire Rate changed little.
            _fireCooldownRemaining = _fireCooldownRemaining > 0.0f ? _fireCooldownRemaining - deltaTime : 0.0f;
            _sinceShot += deltaTime;
            if (_sinceShot > Profile.RecoilResetSeconds)
            {
                _burstIndex = 0;
            }
            // A pump's forend carries the hand on it: moved here, before the arms are solved, to where LateUpdate will put the forend.
            if (Profile.SupportHandOnAction && _leftHandGrip != null && !PartsHeldByMotion)
            {
                _leftHandGrip.localPosition = SupportGripLocal + Vector3.back * (Profile.ActionTravel * Profile.ActionBackAt(_sinceShot));
            }
            if (_kick > 0.0f)
            {
                _kick = Mathf.Max(0.0f, _kick - _kick * (1.0f - Mathf.Exp(-Profile.KickRecoverPerSecond * _settleFaster * deltaTime)) - 0.0005f);
            }

            if (IsReloading)
            {
                TickReload(deltaTime);
            }

            if (_muzzleFlashRemaining > 0.0f)
            {
                _muzzleFlashRemaining -= deltaTime;
                if (_muzzleFlashRemaining <= 0.0f && MuzzleFlashObject != null)
                {
                    MuzzleFlashObject.SetActive(false);
                }
            }

            if (_equipped)
            {
                UpdateHeldPose();
                return;
            }
            if (_pickup.Player != null)
            {
                TryPickup(_pickup.Player, InteractKey.Tapped);
            }
        }

        /// <summary>The held grip pose; while a reload has no motion to play (a bare rig), the old procedural dip stands in for it.</summary>
        private void UpdateHeldPose()
        {
            transform.localPosition = HeldPosition;
            transform.localRotation = HeldRotation;
            transform.localScale = Vector3.one * _liveGripScale;

            if (IsReloading && !_reloadByMotion && _reloadDuration > 0.0f)
            {
                float progress = Mathf.Clamp01(1.0f - _reloadTimeRemaining / _reloadDuration);
                float dip = Mathf.Sin(progress * Mathf.PI);
                transform.localPosition += new Vector3(0.0f, -0.06f, 0.02f) * dip;
                transform.localEulerAngles += new Vector3(28.0f, 0.0f, 0.0f) * dip;
            }
            // NOT the kick: that goes on in LateUpdate, after the arms are solved.
        }

        /// <summary>
        /// THE KICK AND THE MOVING PARTS ARE APPLIED LAST, after PlayerLocomotion has solved the arms against the UNKICKED gun: the arm's
        /// barrel correction would otherwise see the kick as an aiming error and snap the arm to cancel it (the old "arms spazz out when
        /// shooting"). The slide or bolt and the trigger are moved here too, unless a reload's motion is holding them.
        /// </summary>
        private void LateUpdate()
        {
            if (_equipped)
            {
                ApplyKick();
                ApplyMovingParts();
            }
        }

        /// <summary>The spent case out of the port (a crossbow has none), falling to <paramref name="body"/>'s floor.</summary>
        private void EjectCasing(GameObject body)
        {
            if (Profile.CasingLength > 0.0f)
            {
                FirearmEffects.EjectCasing(transform.TransformPoint(Profile.EjectionPortLocal), transform.rotation,
                    transform.TransformDirection(Profile.EjectionDirectionLocal), Profile.CasingLength, Profile.CasingRadius, body, Profile.Pellets > 1);
            }
        }

        /// <summary>The case leaves with the shot, or, from a hand-worked action, when it has been pulled back.</summary>
        private void EjectAfterShot(GameObject body)
        {
            if (Profile.EjectDelaySeconds > 0.0f)
            {
                // On FirearmEffects' clock, not this gun's: another player's copy of a gun has its scripts switched off.
                FirearmEffects.Later(Profile.EjectDelaySeconds, () =>
                {
                    if (this != null)
                    {
                        PlayRack();   // the pump, as its case flies
                        EjectCasing(body);
                    }
                });
            }
            else
            {
                EjectCasing(body);
            }
        }

        private void ApplyKick()
        {
            if (_kick <= 0.0f || MuzzleFlashObject == null || transform.parent == null)
            {
                return;
            }
            Vector3 barrel = MuzzleFlashObject.transform.forward;
            Vector3 back = -barrel * (Profile.KickBackMetres * _kick);
            transform.localPosition += transform.parent.InverseTransformVector(back);
            Vector3 axis = Vector3.Cross(barrel, Vector3.up);
            if (axis.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.AngleAxis(Profile.KickUpDegrees * _kick, axis.normalized) * transform.rotation;
            }
        }

        /// <summary>A reload's motion is holding the parts (and the hands): the shot's own cycling keeps off them.</summary>
        private bool PartsHeldByMotion => HeldBy(_reloader) || HeldBy(_cosmeticReloader);

        private bool HeldBy(GunReloadDriver reloader) => reloader != null && reloader.Weight > 0.0f && IsOwnMotion(reloader.Motion);

        /// <summary>This gun's reload, or the reload of a pair of them (docs/DUAL_PISTOLS.md).</summary>
        private bool IsOwnMotion(BakedMotion motion) => motion != null && (ReferenceEquals(motion, Motion) || ReferenceEquals(motion, PairMotion));

        /// <summary>
        /// The slide or bolt cycles on every shot -- back fast, home a little slower -- and the trigger is pulled for a moment. Real
        /// pistols' slides run back about their whole travel in a few hundredths of a second: at 60 fps it reads as a blur and a snap.
        /// </summary>
        private void ApplyMovingParts()
        {
            if (PartsHeldByMotion)
            {
                return;
            }
            RememberPartRests();
            float back = Profile.ActionBackAt(_sinceShot);
            if (ActionPart != null)
            {
                ActionPart.localPosition = _actionRest + Vector3.back * (Profile.ActionTravel * back);
            }
            if (TriggerPart != null)
            {
                float pull = _sinceShot < TriggerPullSeconds ? 1.0f : 0.0f;
                TriggerPart.localRotation = _triggerRest * Quaternion.AngleAxis(Profile.TriggerPullDegrees * pull, Vector3.right);
            }
            if (MagazinePart != null && !IsReloading)
            {
                MagazinePart.localPosition = _magazineRest;
                MagazinePart.localRotation = _magazineRestRotation;
                bool shown = !Profile.FiresRocket || MagazineAmmo > 0;   // a launcher's round is there only while it is loaded
                if (MagazinePart.gameObject.activeSelf != shown)
                {
                    MagazinePart.gameObject.SetActive(shown);
                }
            }
        }

        // ---- the fingers (IHandGripStyle: PlayerLocomotion.ApplyFingerGrips asks) ----

        /// <summary>
        /// The trigger finger lies straight along the frame while the gun is carried, rests on the trigger while it is aimed, and is pulled
        /// for a moment on each shot; the thumb lies forward along the frame (the thumbs-forward grip).
        /// </summary>
        public FingerAmounts StrongHandGrip
        {
            get
            {
                bool pulled = _sinceShot < TriggerPullSeconds;
                if (!Profile.IsRifle)
                {
                    return FingerAmounts.PistolStrong(pulled ? 1.0f : 0.0f);   // always through the guard, on the trigger (owner, 2026-11-03)
                }
                bool aiming = _locomotion != null && _locomotion.IsAimingGun;
                return FingerAmounts.RifleStrong(pulled ? 1.0f : (aiming || _sinceShot < 0.4f ? 0.45f : 0.0f));
            }
        }

        public FingerAmounts SupportHandGrip => Profile.CradlesForend ? FingerAmounts.ForendCradle : Profile.IsRifle ? FingerAmounts.RifleSupport : FingerAmounts.PistolSupport;

        // ---- pickup ----

        public bool TryPickup(Transform player, bool ePressed)
        {
            return ePressed && InteractionReach.CanReach(transform.position, player, InteractRange, LookDotThreshold, out _)
                && GroundPickup.Take(player, gameObject, ItemId);
        }

        private void OnTriggerEnter(Collider other) => _pickup.Entered(other);

        private void OnTriggerExit(Collider other) => _pickup.Left(other);

        // ---- equip ----

        /// <summary>The marker the free hand reaches for, a child of the gun. Null while the gun is not held.</summary>
        public Transform LeftHandGrip => _leftHandGrip;

        private Transform _leftHandGrip;

        /// <summary>Where the free palm holds, in the gun's frame: a saved pistol hold if there is one, else the profile's.</summary>
        public Vector3 SupportGripLocal
        {
            get
            {
                WeaponGripSettings settings = WeaponGripSettings.Current;
                return !Profile.IsRifle && settings.PistolTuned ? settings.PistolLeftHand : Profile.SupportHandLocal;
            }
        }

        /// <summary>Puts the left-hand marker where the current hold (saved or derived) says.</summary>
        public void ApplyGrip()
        {
            if (_leftHandGrip != null)
            {
                _leftHandGrip.localPosition = SupportGripLocal;
            }
        }

        /// <summary>This gun's reload motion (loaded once, shared by every body), or null when there is none.</summary>
        public BakedMotion Motion => string.IsNullOrEmpty(Profile.MotionResource) ? null : BakedMotion.Load(Profile.MotionResource);

        public void OnEquip(GameObject player, ItemInstanceData instanceData) => Equip(player, instanceData, false);

        /// <summary>Into the right hand, or (<paramref name="leftHand"/>) the left, as the second of a pair (docs/DUAL_PISTOLS.md).</summary>
        private void Equip(GameObject player, ItemInstanceData instanceData, bool leftHand)
        {
            _leftHand = leftHand;
            InitialiseGrip();
            var animator = player.GetComponentInChildren<Animator>();
            Transform hand = animator != null ? animator.GetBoneTransform(leftHand ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand) : null;
            if (hand != null)
            {
                transform.SetParent(hand, false);
                transform.localPosition = HeldPosition;
                transform.localRotation = HeldRotation;
                transform.localScale = Vector3.one * _liveGripScale;
            }
            RememberPartRests();
            if (instanceData.HasAmmo)
            {
                SetAmmo(instanceData.Magazine, instanceData.Reserve);   // the rounds it was put away with: a gun drawn again is not a gun reloaded
                _fireCooldownRemaining = Mathf.Max(0.0f, instanceData.ReadyAt - Time.time);   // nor is its wait between shots over for being put away
            }

            _equipped = true;
            _wielder = player;
            if (_pickupTrigger != null)
            {
                _pickupTrigger.enabled = false;
            }

            var input = player.GetComponent<PlayerInputReader>();
            if (input != null && leftHand)
            {
                input.EquippedLeftGun = this;
            }
            else if (input != null)
            {
                input.EquippedGun = this;
            }

            // Camera kick, hit-confirm tick, dry click and the reticle's blocked state all hang off this one component, driven by ShotResolved.
            var feel = player.GetComponent<GunFeel>();
            if (feel == null)
            {
                feel = player.AddComponent<GunFeel>();
            }
            if (leftHand)
            {
                feel.AttachLeft(this);
            }
            else
            {
                feel.Attach(this);
            }

            _locomotion = player.GetComponent<PlayerLocomotion>();
            _animationDriver = player.GetComponent<PlayerAnimationDriver>();
            if (_locomotion != null && MuzzleFlashObject != null && !leftHand)
            {
                _locomotion.GunMuzzle = MuzzleFlashObject.transform;   // the arm aims the BARREL, not just the upper arm
            }
            if (_locomotion != null && leftHand)
            {
                HoldInLeftHand(_locomotion);
            }
            else if (_locomotion != null)
            {
                // The free hand reaches for a marker on the gun (draggable in the editor while the game runs: WeaponGripSettings): a pistol's
                // only once it is raised to aim, a rifle's always.
                if (_leftHandGrip == null)
                {
                    _leftHandGrip = GripMarker.Create(transform, "LeftHandGrip", "left hand", new Color(1.0f, 0.55f, 0.1f));
                }
                ApplyGrip();
                HoldOn(_locomotion, Profile.SupportHandOnlyWhenAiming);
            }
            FindPair(player);
            HookReload(player, ref _reloader);
            FirearmEffects.Warm();
            BulletTracer.Warm();
            BulletImpacts.Warm();
            MuzzleFlame.Warm();
        }

        /// <summary>Lends the body this gun's reload motion and parts, and listens for the motion's events (on an owner's body and a copy alike).</summary>
        private void HookReload(GameObject body, ref GunReloadDriver reloader)
        {
            var locomotion = body.GetComponent<PlayerLocomotion>();
            var driver = body.GetComponent<PlayerAnimationDriver>();
            reloader = driver != null ? driver.GunReloader : body.GetComponent<GunReloadDriver>();
            if (locomotion != null)
            {
                locomotion.RegisterBakedProp(PartName(Profile.ActionPartName), ActionPart);
                locomotion.RegisterBakedProp(PartName(Profile.MagazinePartName), MagazinePart);
                locomotion.RegisterBakedProp(PartName(Profile.TriggerPartName), TriggerPart);
            }
            if (reloader != null)
            {
                reloader.SetMotion(_pair != null ? PairMotion : Motion);
                reloader.Marker -= OnReloadMarker;
                reloader.Marker += OnReloadMarker;
                reloader.Finished -= OnReloadFinished;
                reloader.Finished += OnReloadFinished;
                reloader.Started -= OnReloadStarted;
                reloader.Started += OnReloadStarted;
                reloader.SpeedChanged -= SetReloadRecordingSpeed;
                reloader.SpeedChanged += SetReloadRecordingSpeed;
            }
        }

        private void UnhookReload(GameObject body, GunReloadDriver reloader)
        {
            var locomotion = body != null ? body.GetComponent<PlayerLocomotion>() : null;
            if (locomotion != null)
            {
                foreach (string part in new[] { Profile.ActionPartName, Profile.MagazinePartName, Profile.TriggerPartName })
                {
                    Transform mine = part == Profile.ActionPartName ? ActionPart : part == Profile.MagazinePartName ? MagazinePart : TriggerPart;
                    if (locomotion.BakedProp(PartName(part)) == mine)
                    {
                        locomotion.UnregisterBakedProp(PartName(part));
                    }
                }
            }
            if (reloader != null)
            {
                reloader.Marker -= OnReloadMarker;
                reloader.Finished -= OnReloadFinished;
                reloader.Started -= OnReloadStarted;
                reloader.SpeedChanged -= SetReloadRecordingSpeed;
                if (IsOwnMotion(reloader.Motion))
                {
                    // The gun left behind, if a pair is broken, goes back to its own reload.
                    reloader.SetMotion(_pair != null && _pair.InAHand ? _pair.Motion : null);
                }
            }
        }

        public void OnUnequip(GameObject player)
        {
            StopReloadRecording();   // put away mid-reload
            var input = player.GetComponent<PlayerInputReader>();
            if (input != null && ReferenceEquals(input.EquippedGun, this))
            {
                input.EquippedGun = null;
            }
            if (input != null && ReferenceEquals(input.EquippedLeftGun, this))
            {
                input.EquippedLeftGun = null;
            }
            var feel = player.GetComponent<GunFeel>();
            if (feel != null)
            {
                feel.Detach(this);
            }
            var locomotionOnUnequip = player.GetComponent<PlayerLocomotion>();
            if (locomotionOnUnequip != null)
            {
                locomotionOnUnequip.ClearSupportHand(_leftHandGrip);
                locomotionOnUnequip.ClearRifle(transform);
                locomotionOnUnequip.ClearPistol(transform);
                locomotionOnUnequip.ClearLeftPistol(transform);
                if (locomotionOnUnequip.GunMuzzle == (MuzzleFlashObject != null ? MuzzleFlashObject.transform : null))
                {
                    locomotionOnUnequip.GunMuzzle = null;
                }
            }
            UnhookReload(player, _reloader);
            _reloader = null;
            _equipped = false;
            Unpair();
            Destroy(gameObject);
        }

        // ---- on another player's copy: the model in the right hand, its parts lent to the copy's reload, a rifle held two-handed ----
        public void MountCosmetic(GameObject body) => Mount(body, false);

        private void Mount(GameObject body, bool leftHand)
        {
            _leftHand = leftHand;
            InitialiseGrip();
            CosmeticMount.ToBone(transform, body, leftHand ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, HeldPosition,
                HeldRotation.eulerAngles, _liveGripScale);
            RememberPartRests();
            _cosmeticBody = body;
            var locomotion = body.GetComponent<PlayerLocomotion>();
            if (locomotion != null && leftHand)
            {
                HoldInLeftHand(locomotion);
            }
            FindPair(body);
            HookReload(body, ref _cosmeticReloader);
            _cosmeticDriver = body.GetComponent<PlayerAnimationDriver>();
            if (_cosmeticDriver != null)
            {
                _cosmeticDriver.RemoteGunShot -= OnRemoteShot;
                _cosmeticDriver.RemoteGunShot += OnRemoteShot;
            }
            if (locomotion != null && !leftHand)
            {
                if (_leftHandGrip == null)
                {
                    _leftHandGrip = GripMarker.Create(transform, "LeftHandGrip", "left hand", new Color(1.0f, 0.55f, 0.1f));
                }
                ApplyGrip();
                HoldOn(locomotion, !Profile.IsRifle);
            }
        }

        /// <summary>Tells a body how both its hands hold this gun: the free hand on its marker, a rifle by its stock, a pistol placed before the chest.</summary>
        private void HoldOn(PlayerLocomotion locomotion, bool supportOnlyWhenAiming)
        {
            if (Profile.IsRifle)
            {
                locomotion.SetSupportHand(_leftHandGrip, Vector3.zero, onlyWhenAiming: supportOnlyWhenAiming,
                    handRotation: Profile.CradlesForend ? Profile.SupportHandRotation : (Quaternion?)null);
                locomotion.SetRifle(transform, Profile.ButtLocal, Profile.MuzzleLocal, Profile.HoldPosition, Profile.HoldRotation);
            }
            else
            {
                locomotion.SetSupportHand(_leftHandGrip, Vector3.zero, onlyWhenAiming: supportOnlyWhenAiming, handRotation: Profile.SupportHandRotation);
                locomotion.SetPistol(transform, Profile.MuzzleLocal, Profile.HoldPosition, Profile.HoldRotation);
            }
        }


        // ---- a shot on another player's copy (PlayerAnimationDriver.RemoteGunShot) ----

        private PlayerAnimationDriver _cosmeticDriver;
        private int _remoteShotIndex;
        private float _lastRemoteShot = -999.0f;

        /// <summary>Where a shot leaves the gun: its flash, or the profile's muzzle on one with no flash (the crossbow, whose bolt started at the camera).</summary>
        private Vector3 MuzzlePoint => MuzzleFlashObject != null ? MuzzleFlashObject.transform.position : transform.TransformPoint(Profile.MuzzleLocal);

        /// <summary>Whether the n-th round of a burst draws a tracer: the first always, then every TracerEvery-th (Counter-Strike's rifles: every third).</summary>
        public bool ShowsTracer(int shotInBurst) => Profile.TracerEvery <= 1 || shotInBurst % Profile.TracerEvery == 0;

        /// <summary>
        /// A crossbow's bolt (docs/ARCHERY.md): seen flying from the muzzle to where the shot ended and stuck in <paramref name="landedOn"/> there,
        /// or falling on as a real projectile past the range where it met nothing; the string's clack with it. The hit itself was the hitscan's.
        /// </summary>
        private void ShowArrow(Vector3 from, Vector3 end, Collider landedOn, Vector3 direction, GameObject wielder, bool cosmetic, bool burning = false)
        {
            PlayerVitals shooter = wielder != null ? wielder.GetComponent<PlayerVitals>() : null;
            float damage = CombatTuning.DamageFor(Profile.Damage, shooter != null ? shooter.FirearmPower : 0);
            float penetration = shooter != null ? shooter.Stats.Effect(StatId.ArmorPenetration) : 0.0f;
            Collider[] own = wielder != null ? wielder.GetComponentsInChildren<Collider>() : null;
            ArrowProjectile.Show(ArrowPrefab, from, end, landedOn, direction, Profile.ArrowFallSpeed, damage, penetration, wielder, own, cosmetic, burning);
            if (Application.isPlaying)
            {
                AudioSource.PlayClipAtPoint(ArcherySounds.Clack, from, 0.9f);
            }
        }

        /// <summary>
        /// The player this copy belongs to fired: the flash, the crack (in the world, so it is quieter far away), the tracer to whatever the shot
        /// meets, the brass and the slide or bolt -- everything the shooter saw, but no damage (that went its own way). A shot heard with its
        /// path is traced along it, as the shooter's machine traced it, so it goes where it went there; one heard by name only goes down the barrel.
        /// </summary>
        private void OnRemoteShot(GunShotPath path)
        {
            if (_cosmeticBody == null || path.LeftHand != _leftHand)
            {
                return;
            }
            if (_cosmeticReloader != null && _cosmeticReloader.IsPlaying)
            {
                _cosmeticReloader.Cancel();   // the shooter cut their reload short with this shot
            }
            Transform muzzle = MuzzleFlashObject != null ? MuzzleFlashObject.transform : transform;
            if (ArrowPrefab == null)
            {
                StreetNews.TellShot(MuzzlePoint, _cosmeticBody);
            }
            FirearmEffects.Flash(MuzzleFlashObject, MuzzleFlashSeconds);
            MuzzleFlame.Show(MuzzleFlashObject, Profile.FlameMetres, Profile.FlameTint);
            if (MuzzleSparks != null)
            {
                MuzzleSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                MuzzleSparks.Play();
            }
            if (ShotPlayer != null && ShotPlayer.clip != null)
            {
                AudioSource.PlayClipAtPoint(ShotPlayer.clip, MuzzlePoint, 1.0f);
            }
            if (Profile.FiresRocket)
            {
                ShowRocketLeaving();   // the rocket itself flies on this copy through the body's RocketLauncher
                return;
            }
            _remoteShotIndex = Time.time - _lastRemoteShot <= Profile.RecoilResetSeconds ? _remoteShotIndex + 1 : 0;
            _lastRemoteShot = Time.time;
            var locomotion = _cosmeticBody.GetComponent<PlayerLocomotion>();
            Vector3 from = path.Known ? path.From : MuzzlePoint;
            Vector3 along = path.Known ? path.Direction : muzzle.forward;
            bool aiming = path.Known ? path.Aiming : locomotion != null && locomotion.IsAimingGun;
            // Every pellet of a shotgun's fixed pattern (PelletPattern), as the shooter's own screen drew them.
            int pellets = Mathf.Max(1, Profile.Pellets);
            float cone = Profile.ConeDegrees(aiming);
            Vector3 firstEnd = from + along * Profile.Range;
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                Vector3 forward = PelletPattern.Direction(along, PelletPattern.Offset(pellet, pellets, cone));
                Vector3 end = from + forward * Profile.Range;
                Collider landedOn = null;
                ShotTrace trace = default;
                if (path.Known)
                {
                    trace = ResolveTrace(from, forward, _cosmeticBody);   // the shooter's own three traces, from the same start along the same line
                }
                else
                {
                    trace.Hit = TraceIgnoringWielder(from, forward, Profile.Range, _cosmeticBody, out trace.HitInfo);
                }
                if (trace.Hit)
                {
                    RaycastHit hit = trace.HitInfo;
                    // On through the windows the shooter's bullet went through (only looked for: the glass broke on the shooter's machine).
                    bool onSomething = GlassPenetration.Follow(ref hit, forward, Profile.Range - Vector3.Distance(from, hit.point), false,
                        (Vector3 start, float distance, out RaycastHit next) => TraceIgnoringWielder(start, forward, distance, _cosmeticBody, out next),
                        out int panes, out end);
                    landedOn = onSomething ? hit.collider : null;
                    ShowImpact(hit, panes, end, forward);
                }
                if (path.Known && path.TryEnd(pellet, forward, Profile.Range, out Vector3 shootersEnd))
                {
                    end = shootersEnd;   // where it stopped on the shooter's screen (on a player whose copy here stands a little elsewhere)
                }
                if (pellet == 0)
                {
                    firstEnd = end;
                }
                if (ArrowPrefab != null)
                {
                    ShowArrow(MuzzlePoint, end, landedOn, end - MuzzlePoint, _cosmeticBody, true);
                }
                else if (ShowsTracer(_remoteShotIndex))
                {
                    BulletTracer.Spawn(MuzzlePoint, end, muzzle, Profile.LaserLight);
                }
            }
            if (ArrowPrefab == null)
            {
                ShotSounds.PassedBy(MuzzlePoint, firstEnd);
            }
            if (path.Known && locomotion != null)
            {
                // The copy's arm comes up onto where the shot went, as the shooter's does for a shot from the hip.
                locomotion.SetRemoteGunAim(path.From, path.Direction, firstEnd, true);
                locomotion.NotifyGunFired();
            }
            EjectAfterShot(_cosmeticBody);
            RememberPartRests();
            if (Profile.ActionDelaySeconds > 0.0f)
            {
                // The pump, worked a moment after the shot, the support hand riding it.
                FirearmEffects.WorkAction(ActionPart, _actionRest, Profile.SupportHandOnAction ? _leftHandGrip : null, SupportGripLocal, Profile);
            }
            else
            {
                FirearmEffects.Cycle(ActionPart, _actionRest, Profile.ActionTravel, Profile.ActionCycleSeconds);
            }
        }
        public void UnmountCosmetic(GameObject body)
        {
            var locomotion = body != null ? body.GetComponent<PlayerLocomotion>() : null;
            if (locomotion != null)
            {
                locomotion.ClearSupportHand(_leftHandGrip);
                locomotion.ClearRifle(transform);
                locomotion.ClearPistol(transform);
                locomotion.ClearLeftPistol(transform);
            }
            UnhookReload(body, _cosmeticReloader);
            if (_cosmeticDriver != null)
            {
                _cosmeticDriver.RemoteGunShot -= OnRemoteShot;
                _cosmeticDriver = null;
            }
            _cosmeticReloader = null;
            _cosmeticBody = null;
            Unpair();
        }

        public void SetCosmeticActive(bool active)
        {
        }

        public ItemInstanceData GetInstanceData() =>
            new ItemInstanceData { HasAmmo = true, Magazine = MagazineAmmo, Reserve = ReserveAmmo, ReadyAt = Time.time + FireCooldownRemaining };

        // ---- the reload ----

        /// <summary>
        /// Starts a reload: no-op if already reloading, the magazine is full, or there is no reserve. An empty gun gets the EMPTY reload (the
        /// action racked at the end). Played as a motion by name on the body (so other players see it); a body without one (a bare test rig)
        /// runs the old timer with a dip of the gun.
        /// </summary>
        public void TryReload()
        {
            if (_leftHand && _pair != null)
            {
                _pair.TryReload();   // a pair is reloaded together, the right hand's gun leading (docs/DUAL_PISTOLS.md)
                return;
            }
            if (IsReloading || (!TakesRounds && !(_pair != null && _pair.TakesRounds)))
            {
                return;
            }
            _reloadEmpty = MagazineAmmo <= 0 || (_pair != null && _pair.MagazineAmmo <= 0);
            _reloadAmmoIn = false;
            _reloadReadyToFire = false;
            IsReloading = true;
            if (Profile.ShellByShell)
            {
                _reloadReadyToFire = MagazineAmmo > 0;   // with a round in it, a shot breaks the loading off from the first moment
                PlayShellStage(ShellStage.Start);
                return;
            }

            // Reload Speed (2026-10-14): the whole reload -- the motion, its sounds, the timer -- runs this much faster.
            float speed = PlayerVitals.SpeedOf(WielderVitals, StatId.ReloadSpeed);
            string state = GunReload.NameFor(_reloadEmpty);
            if (_reloader != null && _reloader.CanPlay(_reloadEmpty) && _animationDriver != null && _animationDriver.HasState(state))
            {
                _animationDriver.PlayLocalState(state);
                if (!Mathf.Approximately(speed, 1.0f))
                {
                    _animationDriver.SetStateSpeed(state, speed);   // the motion's clock, sent on to other players
                }
                if (_reloader.IsPlaying)
                {
                    _reloadByMotion = true;
                    _reloadDuration = _reloader.Duration;
                    _pair?.FollowReload(_reloadEmpty, true, _reloadDuration);
                    return;
                }
            }
            _reloadByMotion = false;
            _reloadDuration = (_reloadEmpty ? Profile.EmptyReloadSeconds : Profile.ReloadSeconds) / speed;
            _reloadTimeRemaining = _reloadDuration;
            PlayReloadRecording(_reloadEmpty);   // as long as the timer (ReloadSeconds, EmptyReloadSeconds)
            SetReloadRecordingSpeed(speed);
            _pair?.FollowReload(_reloadEmpty, false, _reloadDuration);
        }

        private void TickReload(float deltaTime)
        {
            if (_reloadByMotion)
            {
                // The motion was cut short by something taking the body (a ragdoll, a climb): the magazine is in only if it had seated.
                if (_reloader == null || !_reloader.IsPlaying)
                {
                    StopReloadRecording();
                    EndReload();
                }
                return;
            }
            _reloadTimeRemaining -= deltaTime;
            if (_reloadTimeRemaining <= 0.0f)
            {
                if (Profile.ShellByShell)
                {
                    AdvanceShellReload();
                    return;
                }
                Refill();
                EndReload();
            }
        }

        // ---- a tube loaded a shell at a time (docs/SHOTGUN.md) ----

        /// <summary>The tube has room and there is a shell to put in it.</summary>
        private bool NeedsShell => MagazineAmmo < Profile.MagazineSize && SpareRounds > 0;

        private bool _shellSeated;

        /// <summary>
        /// Starts one piece of the loading, by name on the body (so other players see each piece), or on a timer where no motion plays it.
        /// </summary>
        private void PlayShellStage(ShellStage stage)
        {
            _shellStage = stage;
            _shellSeated = false;
            string state = stage == ShellStage.Start ? GunReload.ShellsStartName
                : stage == ShellStage.Shell ? GunReload.ShellName
                : _reloadEmpty ? GunReload.ShellsEndEmptyName : GunReload.ShellsEndName;
            float speed = PlayerVitals.SpeedOf(WielderVitals, StatId.ReloadSpeed);
            if (_reloader != null && _animationDriver != null && GunReload.TryGetStage(state, out GunReload.Stage piece) && _reloader.CanPlay(piece.Segment))
            {
                _animationDriver.PlayLocalState(state);
                if (!Mathf.Approximately(speed, 1.0f))
                {
                    _animationDriver.SetStateSpeed(state, speed);
                }
                if (_reloader.IsPlaying)
                {
                    _reloadByMotion = true;
                    _reloadDuration = _reloader.Duration;
                    return;
                }
            }
            _reloadByMotion = false;
            float seconds = stage == ShellStage.Start ? Profile.ShellStartSeconds
                : stage == ShellStage.Shell ? Profile.ShellSeconds
                : _reloadEmpty ? Profile.ShellEndEmptySeconds : Profile.ShellEndSeconds;
            _reloadDuration = seconds / speed;
            _reloadTimeRemaining = _reloadDuration;
        }

        /// <summary>A piece of the loading ran to its end: another shell while the tube has room and there are shells, then the hand back to the gun.</summary>
        private void AdvanceShellReload()
        {
            switch (_shellStage)
            {
                case ShellStage.Start:
                    PlayShellStage(NeedsShell ? ShellStage.Shell : ShellStage.End);
                    break;
                case ShellStage.Shell:
                    if (!_shellSeated)
                    {
                        LoadOneShell();   // a timed piece, or a motion without a seat event, still loads its shell
                    }
                    PlayShellStage(NeedsShell ? ShellStage.Shell : ShellStage.End);
                    break;
                default:
                    EndReload();
                    break;
            }
        }

        /// <summary>One shell into the tube: from here a shot breaks the loading off.</summary>
        private void LoadOneShell()
        {
            _shellSeated = true;
            if (NeedsShell)
            {
                MagazineAmmo += DrawSpare(1);
            }
            _reloadAmmoIn = true;
            _reloadReadyToFire = MagazineAmmo > 0;
        }

        /// <summary>The motion's events, raised by the body's GunReloadDriver as their frames pass (here and on other players' copies).</summary>
        private void OnReloadMarker(string marker)
        {
            switch (GunReload.EventKind(marker))
            {
                case GunReload.DropEvent:
                    FirearmEffects.DropMagazine(MagazinePart, transform.TransformDirection(Profile.MagazineOutLocal), _wielder != null ? _wielder : _cosmeticBody);
                    if (!_reloadRecording) PlayReloadSound(FirearmEffects.MagazineOut);
                    break;
                case GunReload.SeatEvent:
                    if (!_reloadRecording && !(Profile.ShellByShell && Profile.ShellSound != null)) PlayReloadSound(FirearmEffects.MagazineIn);
                    if (_equipped && IsReloading && Profile.ShellByShell)
                    {
                        LoadOneShell();
                    }
                    else if (_equipped && IsReloading)
                    {
                        Refill();
                        _reloadAmmoIn = true;
                        _reloadReadyToFire = !_reloadEmpty;
                    }
                    break;
                case GunReload.RackEvent:
                    if (!_reloadRecording) PlayRack();
                    if (_equipped && IsReloading)
                    {
                        _reloadReadyToFire = _reloadAmmoIn;
                    }
                    break;
            }
        }

        private void OnReloadFinished()
        {
            if (_equipped && IsReloading && _reloadByMotion && Profile.ShellByShell)
            {
                AdvanceShellReload();
            }
            else if (_equipped && IsReloading && _reloadByMotion)
            {
                if (!_reloadAmmoIn)
                {
                    Refill();   // a motion without a seat event still reloads
                }
                EndReload();
            }
        }

        /// <summary>
        /// A reload began, here or on another player's copy (GunReloadDriver.Started). A gun with its own recording of a reload (owner, 2026-10-14:
        /// the AK-47's, sped up to the motion's length at its own pitch) plays it from the start, and the motion's events make no clicks of their own.
        /// </summary>
        private void OnReloadStarted(bool empty)
        {
            PlayReloadRecording(empty);
            // A tube's shell going in (docs/SHOTGUN.md): the gun's recording of one shell from the piece's start, its click landing as the thumb
            // seats the shell. Here and on another player's copy alike.
            GunReloadDriver playing = _reloader != null && _reloader.IsPlaying ? _reloader : _cosmeticReloader;
            if (Profile.ShellSound != null && playing != null && playing.Segment == GunReload.ShellSegment)
            {
                PlayOwnRecording(Profile.ShellSound, 0.0f);
            }
        }

        private void PlayReloadRecording(bool empty)
        {
            AudioClip clip = Profile.ReloadSoundFor(empty);
            _reloadRecording = clip != null && ReloadPlayer != null;
            if (!_reloadRecording || !ReloadPlayer.isActiveAndEnabled)
            {
                return;
            }
            ReloadPlayer.Stop();
            ReloadPlayer.clip = clip;
            ReloadPlayer.pitch = 1.0f;
            ReloadPlayer.Play();
        }

        /// <summary>
        /// A faster reload (Reload Speed) plays its recording faster too, so the sounds stay on the motion -- which raises its pitch with it
        /// (+10% speed, a little higher). Here and on other players' copies (GunReloadDriver.SpeedChanged).
        /// </summary>
        private void SetReloadRecordingSpeed(float speed)
        {
            if (_reloadRecording && ReloadPlayer != null && speed > 0.0f)
            {
                ReloadPlayer.pitch = speed;
            }
        }

        /// <summary>The body holding this gun's vitals (its stats), or null when nothing holds it.</summary>
        private PlayerVitals WielderVitals => _wielder != null ? _wielder.GetComponent<PlayerVitals>() : null;

        /// <summary>A reload cut short (a shot once the fresh magazine is in, the body taken by a climb or a fall, the gun put away) stops its recording.</summary>
        private void StopReloadRecording()
        {
            if (_reloadRecording && ReloadPlayer != null)
            {
                ReloadPlayer.Stop();
            }
            _reloadRecording = false;
        }

        /// <summary>
        /// The action reaching the rear (a pump after a shot, the rack of a reload): the gun's own recording of it from where its pull lands
        /// (FirearmProfile.RackSound, RackSoundBackAt), or the synthesised rack.
        /// </summary>
        private void PlayRack()
        {
            if (!PlayOwnRecording(Profile.RackSound, Profile.RackSoundBackAt))
            {
                PlayReloadSound(FirearmEffects.Rack);
            }
        }

        /// <summary>One of the gun's own short recordings (the pump, a shell going in) on its reload voice, from <paramref name="from"/> seconds in; false if it has none.</summary>
        private bool PlayOwnRecording(AudioClip clip, float from)
        {
            if (clip == null || ReloadPlayer == null || !ReloadPlayer.isActiveAndEnabled)
            {
                return false;
            }
            ReloadPlayer.Stop();
            ReloadPlayer.clip = clip;
            ReloadPlayer.pitch = 1.0f;
            ReloadPlayer.time = Mathf.Clamp(from, 0.0f, clip.length - 0.01f);
            ReloadPlayer.Play();
            return true;
        }

        private void PlayReloadSound(AudioClip clip)
        {
            AudioSource source = ReloadPlayer != null ? ReloadPlayer : ShotPlayer;
            if (source != null && clip != null && source.isActiveAndEnabled)
            {
                source.PlayOneShot(clip, 0.8f);
            }
        }

        private void Refill()
        {
            int needed = Profile.MagazineSize - MagazineAmmo;
            MagazineAmmo += DrawSpare(needed);
        }

        /// <summary>The wielder's bag, whose rounds of this gun's ammunition it reloads from; null on another player's copy, a bare rig, or a gun with none.</summary>
        private Inventory WielderBag => _equipped && _wielder != null && !string.IsNullOrEmpty(Profile.AmmoItemId) ? _wielder.GetComponent<Inventory>() : null;

        /// <summary>
        /// Every round this gun can still load: its own spare ones (it came with), then the bag's of its ammunition (owner, 2026-11-21: "pick up into
        /// your inventory and press r to reload into your guns"). What the HUD shows after the slash.
        /// </summary>
        public int SpareRounds
        {
            get
            {
                Inventory bag = WielderBag;
                return ReserveAmmo + (bag != null ? bag.CountInStorage(Profile.AmmoItemId) : 0);
            }
        }

        /// <summary>Takes up to <paramref name="most"/> rounds to load: the gun's own spare ones first, then the bag's. Returns how many.</summary>
        private int DrawSpare(int most)
        {
            int own = Mathf.Min(most, ReserveAmmo);
            ReserveAmmo -= own;
            Inventory bag = own < most ? WielderBag : null;
            return own + (bag != null ? bag.TakeFromStorage(Profile.AmmoItemId, most - own) : 0);
        }

        /// <summary>Sets the rounds in the magazine and in reserve (clamped to what fits): ammo found, a test rig's setup.</summary>
        public void SetAmmo(int magazine, int reserve)
        {
            MagazineAmmo = Mathf.Clamp(magazine, 0, Profile.MagazineSize);
            ReserveAmmo = Mathf.Max(0, reserve);
        }

        private void EndReload()
        {
            IsReloading = false;
            _reloadByMotion = false;
            _reloadReadyToFire = false;
            _shellStage = ShellStage.None;
        }

        /// <summary>Read by the HUD's own ammo counter.</summary>
        public string GetAmmoText()
        {
            return IsReloading && !_reloadAmmoIn && !Profile.ShellByShell ? "RELOADING..." : $"{MagazineAmmo} / {SpareRounds}";
        }

        // ---- the shot ----

        /// <summary>What a shot that ended on something other than a body or glass does to it (BulletImpacts); an arrow sticks in it instead.</summary>
        private void ShowImpact(RaycastHit hit, int panes, Vector3 end, Vector3 direction)
        {
            if (ArrowPrefab == null && GlassPenetration.EndsOnASurface(hit, panes, end) && hit.collider.GetComponentInParent<IDamageable>() == null)
            {
                BulletImpacts.At(hit.point, hit.normal, direction, hit.collider, Profile.LaserLight);
            }
        }

        /// <summary>
        /// Fires along <paramref name="direction"/> from <paramref name="origin"/> (the camera's position and facing: the camera is where the
        /// player aims). Returns false without firing on cooldown, mid-reload (until the fresh magazine is in), or on an empty magazine (a dry
        /// click, which starts a reload when there is reserve: Gears, Fortnite and The Division all do).
        /// </summary>
        public bool Fire(Vector3 origin, Vector3 direction, bool aiming, GameObject wielder)
        {
            if (_fireCooldownRemaining > 0.0f)
            {
                return false;
            }
            if (IsReloading)
            {
                if (!_reloadReadyToFire)
                {
                    return false;
                }
                // The reload cancel: the ammo is in (and racked), so the rest of the motion gives way to the shot.
                if (_reloader != null && _reloader.IsPlaying)
                {
                    _reloader.Cancel();
                }
                StopReloadRecording();
                EndReload();
            }

            if (MagazineAmmo <= 0)
            {
                bool reloading = false;
                if (SpareRounds > 0)
                {
                    TryReload();
                    reloading = IsReloading;
                }
                _fireCooldownRemaining = DryClickCooldownSeconds;
                ShotResolved?.Invoke(new GunShot
                {
                    DryClick = true,
                    AutoReloading = reloading,
                    Aiming = aiming,
                });
                return false;
            }

            // Fire Rate shortens the gap between shots (2026-10-14).
            _fireCooldownRemaining += Profile.FireCooldownSeconds / PlayerVitals.SpeedOf(wielder != null ? wielder.GetComponent<PlayerVitals>() : null, StatId.FireRate);
            MagazineAmmo--;
            bool burning = FireEnhancementAbility.TakeShot(wielder);   // the Fire Enhancement: this round burns what it hits
            int shotInBurst = _sinceShot <= Profile.RecoilResetSeconds ? _burstIndex : 0;
            _burstIndex = shotInBurst + 1;
            _sinceShot = 0.0f;

            if (MuzzleFlashObject != null)
            {
                MuzzleFlashObject.SetActive(true);
            }
            MuzzleFlame.Show(MuzzleFlashObject, Profile.FlameMetres, Profile.FlameTint);
            _muzzleFlashRemaining = MuzzleFlashSeconds;
            if (MuzzleSparks != null)
            {
                // Restart, not just Play(): a burst still in flight from the last shot would swallow this one.
                MuzzleSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                MuzzleSparks.Play();
            }
            if (ArrowPrefab == null)
            {
                StreetNews.TellShot(MuzzlePoint, wielder);
            }
            // PlayOneShot on a pooled voice: an independent, overlapping play per shot (see ShotPlayerPool).
            AudioSource voice = NextShotVoice();
            if (voice != null && voice.clip != null)
            {
                voice.pitch = Profile.ShotPitch * RandomShotPitch();
                voice.PlayOneShot(voice.clip);
            }

            // SPREAD (2026-10-14, for Accuracy): still exact on a standing first shot -- the owner's CS:GO ask -- but, as in CS:GO itself,
            // running, jumping and holding the trigger down open a cone the shots land in. Accuracy narrows it.
            float spreadDegrees = SpreadFor(wielder, aiming, shotInBurst);
            Vector3 spreadDirection = ApplySpread(direction, spreadDegrees);

            // HITSCAN (CS:GO's zero travel time), THE THREE-TRACE SHOT -- see ResolveTrace. A shotgun's shot is several of them, in its fixed
            // pattern round the first (PelletPattern): what they do to one body is added up and lands as ONE blow. A rocket launcher's is none:
            // its round flies (LaunchRocket, below).
            int pellets = Profile.FiresRocket ? 0 : Mathf.Max(1, Profile.Pellets);
            float cone = Profile.ConeDegrees(aiming);
            Vector3 muzzlePosition = MuzzlePoint;
            Transform muzzleTransform = MuzzleFlashObject != null ? MuzzleFlashObject.transform : null;
            bool realHit = false;
            bool barrelBlocked = false;
            Collider arrowStuckIn = null;
            Vector3 shotEnd = origin + spreadDirection * Profile.Range;
            float[] lengths = pellets > 0 ? new float[pellets] : null;   // sent with the shot: every screen ends its tracers where these did
            Blast.Clear();
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                Vector3 pelletDirection = PelletPattern.Direction(spreadDirection, PelletPattern.Offset(pellet, pellets, cone));
                ShotTrace trace = ResolveTrace(origin, pelletDirection, wielder);
                RaycastHit hit = trace.Hit ? trace.HitInfo : default;
                Vector3 pelletEnd = origin + pelletDirection * Profile.Range;
                if (trace.Hit)
                {
                    // A BULLET, not a punch: it makes its own hole in each window and goes on through it (GlassPenetration), a little weaker for each.
                    bool onSomething = GlassPenetration.Follow(ref hit, pelletDirection, Profile.Range - Vector3.Distance(origin, hit.point), true,
                        (Vector3 from, float distance, out RaycastHit next) => TraceIgnoringWielder(from, pelletDirection, distance, wielder, out next),
                        out int panes, out pelletEnd);
                    if (onSomething)
                    {
                        if (pellet == 0)
                        {
                            arrowStuckIn = hit.collider;
                        }
                        var damageable = hit.collider.GetComponentInParent<IDamageable>();
                        if (damageable != null)
                        {
                            AddToBlast(damageable, hit.point, GlassPenetration.DamageShare(panes) * Profile.DamageShareAt(Vector3.Distance(muzzlePosition, hit.point)),
                                pellets == 1 && Headshot.Is(damageable, hit.point - pelletDirection * HeadLookBack, pelletDirection));
                        }
                        if (burning)
                        {
                            FireScene.BurnAlong(hit.point, hit.point + Vector3.up * BurningFlareMetres, 1.0f, 1.0f, BurningFlareSeconds);   // it flares where it meets
                        }
                    }
                    ShowImpact(hit, panes, pelletEnd, pelletDirection);
                    // A shot into gasoline lights it (docs/FIRE.md), wherever it stopped: the city's own streets and walls are not "something" above
                    // (there is nothing on them to hurt), and gasoline lies on them.
                    FireScene.Ignite(pelletEnd, CityX.World.FireRules.SparkIgniteRadius, true, wielder);
                }
                lengths[pellet] = Vector3.Distance(origin, pelletEnd);
                if (pellet == 0)
                {
                    realHit = trace.Hit;
                    barrelBlocked = trace.BarrelBlocked;
                    shotEnd = pelletEnd;
                }
                // THE TRACER IS THE BULLET'S PATH: straight from the muzzle to where it really ended, whatever the mode (the arm points the
                // gun at the same point: PlayerLocomotion.NotifyGunFired and LocomotionInput.GunAimPoint).
                if (ArrowPrefab == null && ShowsTracer(shotInBurst))
                {
                    BulletTracer.Spawn(muzzlePosition, pelletEnd, muzzleTransform, Profile.LaserLight);
                }
            }
            if (Profile.FiresRocket)
            {
                shotEnd = LaunchRocket(origin, spreadDirection, wielder);
            }

            // Firearm Damage makes a shot hurt more (2% a point; it scaled with Strength, the melee stat, until 2026-10-14), and the shooter's
            // Armor Penetration goes with it: a bullet is a blow armour stops and a block can deflect.
            bool hitDamageable = Blast.Count > 0;
            bool killed = false;
            bool headshot = false;
            PlayerVitals shooter = wielder != null ? wielder.GetComponent<PlayerVitals>() : null;
            int firearmDamage = shooter != null ? shooter.FirearmPower : 0;
            float penetration = shooter != null ? shooter.Stats.Effect(StatId.ArmorPenetration) : 0.0f;
            foreach (BlastHit struck in Blast)
            {
                float actualDamage = CombatTuning.DamageFor(Profile.Damage, firearmDamage) * struck.Share * (struck.Head ? Headshot.Multiplier : 1.0f);
                headshot |= struck.Head;
                // No hitstun: a bullet interrupts nothing (pistol.gd's own take_damage passes none either).
                using (DamageContext.Critically(struck.Head))
                {
                    DamageContext.Strike(struck.Body, actualDamage, origin, 0.0f, DamageKind.Bullet, penetration, struck.Point, wielder);
                }
                if (burning)
                {
                    FireEnhancementAbility.Burn(struck.Body, struck.Point, wielder);
                }
                killed |= !struck.Body.IsAlive;
                if (!(struck.Body is PlayerVitals) && !(struck.Body is IBloodless))
                {
                    BloodBurst.Spawn(struck.Point, struck.Point - origin, 0.6f);   // a body with vitals shows its own wound (HitImpactEffects)
                }
            }
            Blast.Clear();

            if (ArrowPrefab != null)
            {
                ShowArrow(muzzlePosition, shotEnd, arrowStuckIn, shotEnd - muzzlePosition, wielder, false, burning);   // a crossbow's bolt, in place of a tracer
            }

            // Other players' copies of this body see and hear the shot (the damage went its own way: NetworkedDamage).
            if (_animationDriver != null && _equipped)
            {
                _animationDriver.AnnounceShot(GunShotPath.Along(_leftHand, origin, spreadDirection, aiming, lengths));
            }

            // The spent case out of the port: with the shot, or as a pump is pulled back.
            if (_equipped)
            {
                EjectAfterShot(wielder);
            }
            if (Profile.ReloadsAfterEveryShot && MagazineAmmo <= 0)
            {
                TryReload();   // a crossbow spans itself the moment it fires (docs/ARCHERY.md)
            }

            // THE KICK. Camera recoil is the camera's job (whoever listens to ShotResolved applies it, from the profile's pattern); the gun's
            // own snap-back is ours. Applied AFTER the shot resolved, so the shot itself is always exactly on the crosshair.
            // Accuracy takes its share off the kick, the camera's climb and shake and how long the climb holds.
            PlayerVitals shooterVitals = wielder != null ? wielder.GetComponent<PlayerVitals>() : null;
            float steadier = shooterVitals != null ? shooterVitals.Stats.Decrease(StatId.Accuracy) : 1.0f;
            _kick = steadier;
            _settleFaster = shooterVitals != null ? shooterVitals.Stats.Increase(StatId.Accuracy) : 1.0f;
            Vector2 recoil = Profile.RecoilFor(shotInBurst) * _recoilScale * (aiming ? Profile.AdsRecoilMultiplier : 1.0f) * steadier;
            ShotResolved?.Invoke(new GunShot
            {
                Fired = true,
                HitSomething = realHit,
                HitDamageable = hitDamageable,
                Headshot = headshot,
                Killed = killed,
                BarrelBlocked = barrelBlocked,
                Point = shotEnd,
                Aiming = aiming,
                RoundsLeft = MagazineAmmo,
                MagazineSize = Profile.MagazineSize,
                JoltMetres = Profile.JoltMetres * steadier,
                RecoilPitchDegrees = recoil.y,
                RecoilYawDegrees = recoil.x,
                RecoilHoldSeconds = Profile.RecoilHoldSeconds * steadier,
                ShakeDegrees = Profile.ShakeDegrees * (aiming ? Profile.AdsRecoilMultiplier : 1.0f) * steadier,
            });
            return true;
        }

        /// <summary>Seconds before the next shot can go (Fire Rate shortens the wait).</summary>
        public float FireCooldownRemaining => Mathf.Max(0.0f, _fireCooldownRemaining);

        /// <summary>What one shot does to one body: where its first pellet landed, and how many pellets' worth of damage (each thinned by distance and glass).</summary>
        private struct BlastHit
        {
            public IDamageable Body;
            public Vector3 Point;
            public float Share;

            /// <summary>Through its head (Headshot).</summary>
            public bool Head;
        }

        private static readonly System.Collections.Generic.List<BlastHit> Blast = new System.Collections.Generic.List<BlastHit>();

        /// <summary>A shot's line is asked about a head from this far before where it landed, metres: in front of the body, past anything that blocked it.</summary>
        private const float HeadLookBack = 1.0f;

        private static void AddToBlast(IDamageable body, Vector3 point, float share, bool head)
        {
            for (int i = 0; i < Blast.Count; i++)
            {
                if (ReferenceEquals(Blast[i].Body, body))
                {
                    BlastHit known = Blast[i];
                    known.Share += share;
                    Blast[i] = known;
                    return;
                }
            }
            Blast.Add(new BlastHit { Body = body, Point = point, Share = share, Head = head });
        }

        private struct ShotTrace
        {
            public bool Hit;
            public RaycastHit HitInfo;
            public bool BarrelBlocked;
        }

        private static readonly RaycastHit[] HitBuffer = new RaycastHit[32];

        /// <summary>
        /// The nearest thing a bullet stops on along a ray, skipping the shooter's own colliders (ragdoll bones included) and anything a shot
        /// ignores; a cracked window's opening trigger counts (it is the only thing a bullet can hit there).
        /// </summary>
        private bool TraceIgnoringWielder(Vector3 origin, Vector3 direction, float distance,
            GameObject wielder, out RaycastHit best)
        {
            best = default;
            if (distance <= 0.0f)
            {
                return false;
            }

            RaycastHit[] hits = HitBuffer;
            int count = Physics.RaycastNonAlloc(origin, direction, hits, distance,
                TargetLayers, QueryTriggerInteraction.Collide);
            if (count >= hits.Length)
            {
                // A full buffer may have dropped the nearest hit: pay for the exact answer.
                hits = Physics.RaycastAll(origin, direction, distance, TargetLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            float bestDistance = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = hits[i];
                if (candidate.collider == null || IsWieldersOwnCollider(candidate.collider, wielder)
                    || IgnoredByShots.Covers(candidate.collider))
                {
                    continue;
                }
                if (candidate.collider.isTrigger && candidate.collider.GetComponent<IShootableTrigger>() == null)
                {
                    continue;   // a pickup sphere, a rain or room volume: not something a bullet stops on
                }
                if (candidate.distance < bestDistance)
                {
                    bestDistance = candidate.distance;
                    best = candidate;
                    found = true;
                }
            }
            // A head is wider than its body's capsule: a shot through the part of it that sticks out lands too.
            if (Headshot.TryTrace(origin, direction, found ? bestDistance : distance, TargetLayers, wielder, out RaycastHit head))
            {
                best = head;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// MONDAY NIGHT COMBAT'S THREE-TRACE SHOT: (1) the CAMERA trace is the shot (the crosshair wins in open ground); (2) a HAND trace from
        /// the body to the muzzle -- scenery there means the barrel is inside a wall, and it takes the bullet; (3) a BARREL trace from the muzzle
        /// to the camera's hit point -- scenery other than the target takes the bullet. With no wielder or no muzzle only (1) runs.
        /// </summary>
        private ShotTrace ResolveTrace(Vector3 origin, Vector3 direction, GameObject wielder)
        {
            var result = new ShotTrace();
            float range = Profile.Range;
            float past = AimLine.PastTheBody(origin, direction, wielder != null ? wielder.transform : null);
            result.Hit = TraceIgnoringWielder(origin + direction * past, direction, range - past, wielder, out RaycastHit camera);
            result.HitInfo = camera;

            if (wielder == null || MuzzleFlashObject == null)
            {
                return result;
            }

            Vector3 muzzle = MuzzleFlashObject.transform.position;
            Vector3 aimPoint = result.Hit ? camera.point : origin + direction * range;

            if (IsHeldThrough(muzzle, wielder, out RaycastHit hand))
            {
                result.Hit = true;
                result.HitInfo = hand;
                result.BarrelBlocked = true;
                return result;
            }

            Vector3 toAim = aimPoint - muzzle;
            float aimDistance = toAim.magnitude;
            if (aimDistance > MinBarrelTraceMetres && Vector3.Dot(toAim, direction) > 0.0f
                && TraceIgnoringWielder(muzzle, toAim / aimDistance, aimDistance - BarrelTraceMargin, wielder,
                    out RaycastHit blocker)
                && !(result.Hit && blocker.collider == camera.collider))
            {
                result.Hit = true;
                result.HitInfo = blocker;
                result.BarrelBlocked = true;
            }
            return result;
        }

        /// <summary>Something stands between <paramref name="wielder"/>'s chest and <paramref name="at"/> (the muzzle, the round in it): the barrel is inside a wall.</summary>
        private bool IsHeldThrough(Vector3 at, GameObject wielder, out RaycastHit first)
        {
            first = default;
            if (wielder == null)
            {
                return false;
            }
            var locomotion = wielder.GetComponent<PlayerLocomotion>();
            float bodyHeight = (locomotion != null ? locomotion.StandingHeight : 1.8f) * 0.6f;
            Vector3 body = wielder.transform.position + Vector3.up * bodyHeight;
            Vector3 way = at - body;
            float distance = way.magnitude;
            return distance > 0.01f && TraceIgnoringWielder(body, way / distance, distance, wielder, out first);
        }

        public bool IsBarrelBlocked(Vector3 origin, Vector3 direction, GameObject wielder)
        {
            return ResolveTrace(origin, direction, wielder).BarrelBlocked;
        }

        /// <summary>
        /// Where a shot fired now would END (the hit point, or a far point on the crosshair ray on a miss) and whether scenery is taking it.
        /// The arm aims the gun at this point, so the barrel points where the bullet and its tracer go.
        /// </summary>
        public void AimTrace(Vector3 origin, Vector3 direction, GameObject wielder,
            out Vector3 point, out bool barrelBlocked)
        {
            ShotTrace trace = ResolveTrace(origin, direction, wielder);
            point = trace.Hit ? trace.HitInfo.point : origin + direction * Profile.Range;
            barrelBlocked = trace.BarrelBlocked;
        }

        /// <summary>
        /// "whenever i hold right click with the pistol the crosshair is on me and just shoots me": checked by identity against the wielder's
        /// hierarchy (the ragdoll has colliders on every bone, on several layers), walking up to PlayerVitals.
        /// </summary>
        private static bool IsWieldersOwnCollider(Collider hitCollider, GameObject wielder)
        {
            if (wielder == null)
            {
                return false;
            }
            PlayerVitals hitOwner = hitCollider.GetComponentInParent<PlayerVitals>();
            if (hitOwner == null)
            {
                return false;
            }
            PlayerVitals wielderVitals = wielder.GetComponent<PlayerVitals>();
            return wielderVitals != null && hitOwner == wielderVitals;
        }

        public static float RandomShotPitch()
        {
            return 1.0f + Random.Range(-ShotPitchJitter, ShotPitchJitter);
        }

        private AudioSource NextShotVoice()
        {
            if (ShotPlayerPool == null || ShotPlayerPool.Length == 0)
            {
                return ShotPlayer;
            }
            _shotPoolIndex = (_shotPoolIndex + 1) % ShotPlayerPool.Length;
            return ShotPlayerPool[_shotPoolIndex];
        }

        /// <summary>Perturbs direction within a cone of half-angle spreadDegrees (pistol.gd's _apply_spread). Zero spread leaves it exact.</summary>
        private static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
        {
            if (spreadDegrees <= 0.0f)
            {
                return direction;
            }
            Vector3 helper = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
            Vector3 right = Vector3.Cross(direction, helper).normalized;
            Vector3 up = Vector3.Cross(right, direction).normalized;
            float yaw = Random.Range(-spreadDegrees, spreadDegrees);
            float pitch = Random.Range(-spreadDegrees, spreadDegrees);
            Vector3 result = Quaternion.AngleAxis(yaw, up) * direction;
            result = Quaternion.AngleAxis(pitch, right) * result;
            return result.normalized;
        }
    }
}
