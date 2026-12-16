using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE BOW (owner, 2026-10-28, and 2026-12-06: "make it feel like hanzo from overwatch or like red dead bows"; docs/ARCHERY.md): carried on
    /// the back, and taken into the left hand with an arrow on its string the moment it is wanted. Right-click aims it (the gun's aim
    /// camera; PlayerInputReader treats it as a gun), left-click held draws it, aimed or not (<see cref="ArcheryRules.FullDrawSeconds"/> to full, all of it the pull), and letting go looses the arrow: a
    /// real thing that flies to what the crosshair is on, faster, further and harder the fuller the draw (<see cref="ArrowFlight"/>,
    /// <see cref="ArrowProjectile"/>), the hit confirmed when it lands. A tap is a weak lob. The archer then fetches the next arrow to the
    /// string by himself (<see cref="ArcheryRules.RenockSeconds"/>); a click held through that starts the next draw the moment it is there.
    /// Letting go of the aim with the click still held lets the string down with no shot (Red Dead's). Arrows are not counted (yet). The
    /// body poses itself (PlayerLocomotion.Bow.cs), so the gun's own arm pose stays off (<see cref="IDrawnWeapon"/>). The string follows the
    /// string hand and twangs back on the loose; the arrow rides the hand from the quiver to the string; here and on other players' copies,
    /// which see the draw and the arrow through <see cref="Archery"/> on the body.
    ///
    /// THE SLINGSHOT is this too (docs/SLINGSHOT.md; owner, 2026-10-30: "make it work similarly to the bow and arrow where you hold to draw and
    /// shoot at full power, make the draw quicker than the bow and just make it shoot a little pebble"), as the crossbow is a gun with its own
    /// profile: <see cref="Kind"/> picks the numbers, the hold and the sounds (<see cref="DrawnProfile"/>). Its "arrow" is a pebble, its string
    /// the bands from the prongs' tips through the pouch, and a pebble is fetched into the pouch after each shot before the next draw.
    /// </summary>
    public sealed class BowWeapon : MonoBehaviour, IEquippableItem, IEquippableGun, IDrawnWeapon, ICosmeticMountable, ICosmeticKeepsRunning
    {
        [Tooltip("The bow, or the slingshot (docs/SLINGSHOT.md): drawn and loosed alike, its numbers and its hold its own (DrawnProfile).")]
        [SerializeField] private DrawnKind _kind;

        public DrawnKind Kind
        {
            get => _kind;
            set => _kind = value;
        }

        public DrawnProfile Profile => DrawnProfile.For(_kind);

        public string ItemId => Profile.ItemId;

        [Tooltip("The arrow (or pebble) loosed (ArrowProjectile on it), and the one shown in the hand and on the string while drawing (a child of the bow).")]
        public GameObject ArrowPrefab;

        public Transform NockedArrow;

        [Tooltip("The string, drawn from the top tip through the nock to the bottom tip every frame.")]
        public LineRenderer String;

        public Transform TopTip;

        public Transform BottomTip;

        /// <summary>Where the bow's string rests, in its frame: behind the grip, on the line between the tips of its one curve.</summary>
        public static readonly Vector3 StringRest = new Vector3(0.0f, 0.0f, -PlayerLocomotion.BowNockBehind);

        /// <summary>How far the bow on the back is slanted from upright, degrees: its top limb over the left shoulder, its bottom by the right hip.</summary>
        public const float BackSlantDegrees = 30.0f;

        /// <summary>The middle of the string of the bow on the back, from the spine bone: on the spine a little above it, clear of the back and a coat on it, metres.</summary>
        public static readonly Vector3 BackStringMiddle = new Vector3(0.0f, 0.05f, -0.34f);

        /// <summary>
        /// A BOW RIDES THE BACK until it is wanted (owner, 2026-12-06: "make it so the bow is on his back and he grabs it when you hold right
        /// click or hold click, or just press click"): flat against it and slanted, the belly of its curve toward the left hip, so its grip
        /// lies behind the left of the waist where the left hand reaches it (PlayerLocomotion.Bow.cs). A bow's +z, which a
        /// <see cref="BackCarry"/> runs along the back, is the way it shoots (its belly); its +y, the carry's face, runs up its limbs.
        /// </summary>
        public static BackCarry OnTheBack
        {
            get
            {
                float slant = BackSlantDegrees * Mathf.Deg2Rad;
                var limbs = new Vector3(-Mathf.Sin(slant), Mathf.Cos(slant), 0.0f);
                var belly = new Vector3(-Mathf.Cos(slant), -Mathf.Sin(slant), 0.0f);
                return new BackCarry(BackStringMiddle + belly * PlayerLocomotion.BowNockBehind, belly, limbs);
            }
        }

        [Tooltip("Where the string (a slingshot's pouch) rests, in the weapon's frame.")]
        public Vector3 RestPoint = StringRest;

        /// <summary>
        /// Lowered (not aimed), a slingshot sits still in the left hand, so its Transform can be tuned live in the editor (owner, 2026-11-16: "i
        /// want to adjust the hold on the slingshot ... just when idle"); a bow rides the back (<see cref="OnTheBack"/>).
        /// </summary>
        public bool LoweredInHand => _kind == DrawnKind.Slingshot;

        /// <summary>The string's twang after a loose: this far forward and back at first, this many times a second, gone in this long.</summary>
        public const float TwangMetres = 0.05f;

        public const float TwangHz = 22.0f;

        public const float TwangSeconds = 0.2f;

        /// <summary>A slingshot's pouch hangs slack until the draw, and is in the hand by this share of the pull.</summary>
        public const float PouchInHandByPull = 0.25f;

        /// <summary>After a loose a bow stays up this long, aimed or not: the hand comes off the string and fetches the next arrow in view, seconds.</summary>
        public const float AfterLooseSeconds = 0.55f;

        /// <summary>
        /// A drawn bow whose aim (right-click) is let go while the click is still held is let down with no shot after this long, seconds: Red
        /// Dead's way out of a draw. Sooner than that it is both buttons let go together, and the shot goes.
        /// </summary>
        public const float LetDownSeconds = 0.25f;

        /// <summary>The camera's kick as a full draw is loosed, degrees up and of shake (less for less of a draw): the string's thump, not a gun's recoil.</summary>
        public const float LooseKickDegrees = 0.45f;

        public const float LooseShakeDegrees = 0.3f;

        public event System.Action<GunShot> ShotResolved;

        private PlayerLocomotion _locomotion;
        private Archery _archery;
        private AudioSource _creak;
        private bool _drawing;
        private bool _up;
        private float _draw;
        private float _sendIn;
        private float _twangLeft;
        private float _reload;
        private float _afterLoose;
        private bool _aimedThisDraw;
        private float _aimGoneFor;
        private bool _letDownTillReleased;
        private bool _toldFull;
        private bool _clickWaits;
        private Vector3 _aim = Vector3.forward;

        public bool IsAutomatic => false;

        public bool IsReloading => false;

        /// <summary>How far drawn, 0..1 (the raw draw, before the least draw a loose has).</summary>
        public float DrawShare => _drawing ? _draw : 0.0f;

        public bool IsDrawing => _drawing;

        public bool Raised => _up;

        // --- in the hand ---

        public void OnEquip(GameObject player, ItemInstanceData instanceData)
        {
            Hold(player);
            var input = player.GetComponent<PlayerInputReader>();
            if (input != null)
            {
                input.EquippedGun = this;
            }
            var feel = player.GetComponent<GunFeel>();
            if (feel == null)
            {
                feel = player.AddComponent<GunFeel>();
            }
            feel.Attach(this);
            _archery = player.GetComponent<Archery>();
        }

        public void LetDown()
        {
            _clickWaits = false;
            if (_drawing)
            {
                _drawing = false;
                _draw = 0.0f;
                StopCreak();
            }
            if (_up)
            {
                _up = false;
                _archery?.TellLowered();
            }
        }

        public void OnUnequip(GameObject player)
        {
            LetDown();
            var input = player != null ? player.GetComponent<PlayerInputReader>() : null;
            if (input != null && ReferenceEquals(input.EquippedGun, this))
            {
                input.EquippedGun = null;
            }
            Release();
            Destroy(gameObject);
        }

        public void MountCosmetic(GameObject body)
        {
            Hold(body);
        }

        public void UnmountCosmetic(GameObject body)
        {
            Release();
        }

        public void SetCosmeticActive(bool active)
        {
        }

        public ItemInstanceData GetInstanceData() => ItemInstanceData.None;

        /// <summary>
        /// Onto the body where it is kept while down -- a slingshot in the left hand, a bow on the back -- and the body told it has it (it
        /// takes it up to the aim and puts it back from there: PlayerLocomotion.Bow.cs).
        /// </summary>
        private void Hold(GameObject body)
        {
            var animator = body != null ? body.GetComponentInChildren<Animator>() : null;
            Transform hand = animator != null && animator.avatar != null ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            bool sling = LoweredInHand;
            if (hand != null && sling)
            {
                transform.SetParent(hand, false);
                transform.localPosition = SlingshotRules.LoweredHoldPosition;
                transform.localRotation = Quaternion.Euler(SlingshotRules.LoweredHoldEuler);
                transform.localScale = Vector3.one * SlingshotRules.HeldScale;
                if (NockedArrow != null)
                {
                    NockedArrow.localScale = Vector3.one / SlingshotRules.HeldScale;   // the pebble in the pouch the size of the one loosed
                }
            }
            else if (hand != null)
            {
                OnTheBack.Hang(transform, body);
            }
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }
            _locomotion = body != null ? body.GetComponent<PlayerLocomotion>() : null;
            _locomotion?.SetBow(transform, Profile.Style, onTheBack: !sling && hand != null);
        }

        private void Release()
        {
            _locomotion?.ClearBow(transform);
        }

        private void OnDestroy()
        {
            Release();
        }

        // --- the draw and the loose (IDrawnWeapon) ---

        public void Draw(bool held, Vector3 origin, Vector3 direction, bool aiming, GameObject wielder, float deltaTime)
        {
            if (direction.sqrMagnitude > 1e-6f)
            {
                _aim = direction.normalized;
            }
            _reload = Mathf.Max(0.0f, _reload - deltaTime);
            _afterLoose = Mathf.Max(0.0f, _afterLoose - deltaTime);
            // A draw that was let down waits for the click to be let go before the next can start.
            _letDownTillReleased &= held;
            held &= !_letDownTillReleased;
            // A bow still on the back, or on its way off it, is taken first: a click meanwhile, even one let go again, is remembered.
            bool taken = _locomotion == null || _locomotion.BowTaken;
            bool clicked = _clickWaits && taken;
            _clickWaits = !_drawing && !taken && (_clickWaits || held);
            // A draw starts only once the next shot is in hand (the next arrow on the string, a pebble in the pouch); held till then, it starts then.
            if (!_drawing && taken && _reload <= 0.0f && (held || clicked))
            {
                _drawing = true;
                _draw = 0.0f;
                _sendIn = 0.0f;
                _aimedThisDraw = false;
                _aimGoneFor = 0.0f;
                _toldFull = false;
                StartCreak();
            }
            if (held && _drawing)
            {
                _draw = Mathf.Min(1.0f, _draw + deltaTime / Profile.FullDrawSeconds);
                if (_draw >= 1.0f && !_toldFull)
                {
                    _toldFull = true;
                    StopCreak();   // nothing more gives: the creak ends on the knock of the bow come to full
                    PlayHere(ArcherySounds.Taut, 0.45f);
                }
                _aimedThisDraw |= aiming;
                _aimGoneFor = _aimedThisDraw && !aiming ? _aimGoneFor + deltaTime : 0.0f;
                if (_aimGoneFor >= LetDownSeconds)
                {
                    _drawing = false;
                    _draw = 0.0f;
                    _letDownTillReleased = true;
                    StopCreak();
                }
            }
            else if (!held && _drawing)
            {
                Loose(origin, _aim, aiming, wielder);
                _reload = Profile.ReloadSeconds;
                _afterLoose = _kind == DrawnKind.Bow ? AfterLooseSeconds : 0.0f;
                _drawing = false;
                _draw = 0.0f;
                StopCreak();
            }

            bool up = aiming || _drawing || _afterLoose > 0.0f || _clickWaits;
            if (up)
            {
                _locomotion?.HoldBow(_aim, DrawShare);
                _sendIn -= deltaTime;
                if (_sendIn <= 0.0f)
                {
                    _sendIn = Archery.DrawSendSeconds;
                    _archery?.TellDrawing(_aim, DrawShare);
                }
            }
            else if (_up)
            {
                _archery?.TellLowered();
            }
            _up = up;
        }

        /// <summary>
        /// The shot goes from the nock: an arrow flies to what the crosshair is on and is heard of when it lands; a pebble's hit is decided
        /// at once from the camera, as a gun's. The twang, the flick and the camera's thump; the HUD told (GunFeel).
        /// </summary>
        private void Loose(Vector3 origin, Vector3 direction, bool aiming, GameObject wielder)
        {
            DrawnProfile profile = Profile;
            float draw = profile.Clamp(_draw);
            PlayerVitals shooter = wielder != null ? wielder.GetComponent<PlayerVitals>() : null;
            int firearmDamage = shooter != null ? shooter.FirearmPower : 0;
            float penetration = shooter != null ? shooter.Stats.Effect(StatId.ArmorPenetration) : 0.0f;
            float damage = CombatTuning.DamageFor(profile.DamageFor(draw), firearmDamage);
            Vector3 nock = _locomotion != null ? _locomotion.BowNock : transform.position;
            Collider[] own = wielder != null ? wielder.GetComponentsInChildren<Collider>() : null;
            // The Fire Enhancement: an arrow burns (a pebble has no shaft to burn along: it leaves the enhancement waiting).
            bool burning = _kind == DrawnKind.Bow && FireEnhancementAbility.TakeShot(wielder);
            float flat = profile.FlatRangeFor(draw);
            bool hit = false;
            Vector3 point;
            if (profile.TrueFlight)
            {
                float? seen = ArrowProjectile.SeenAlong(origin, direction, nock, Vector3.Dot(nock - origin, direction) + flat, own);
                point = ArrowFlight.Mark(origin, direction, nock, flat, seen);
                Vector3 velocity = ArrowFlight.Through(nock, point, profile.SpeedFor(draw));
                ArrowProjectile arrow = ArrowProjectile.Fly(ArrowPrefab, nock, velocity, damage, penetration, wielder, own, cosmetic: false, burning,
                    fullDraw: draw >= 1.0f);
                if (arrow != null)
                {
                    arrow.Landed += landing => Landed(landing, aiming);
                }
                direction = velocity.normalized;
            }
            else
            {
                ArrowProjectile.Loose(ArrowPrefab, origin, nock, direction, flat, profile.SpeedFor(draw), damage, penetration, wielder, own,
                    cosmetic: false, out hit, out point, burning, liftToCrosshair: true);
            }
            PlayHere(ArcherySounds.LooseOf(_kind), 0.8f, nock);
            _locomotion?.LooseBow();
            Twang();
            _archery?.TellLoosed(nock, direction, draw, burning, _kind);
            float kick = _kind == DrawnKind.Bow ? Mathf.Lerp(0.2f, 1.0f, draw) : 0.0f;
            ShotResolved?.Invoke(new GunShot
            {
                Fired = true,
                HitSomething = hit,
                HitDamageable = hit && HitSomeone(point),
                Point = point,
                Aiming = aiming,
                RecoilPitchDegrees = LooseKickDegrees * kick,
                ShakeDegrees = LooseShakeDegrees * kick,
            });
        }

        /// <summary>An arrow loosed from this bow has landed: the hit confirmed now, as a gun's is at the shot.</summary>
        private void Landed(ArrowProjectile.Landing landing, bool aiming)
        {
            if (this == null)
            {
                return;   // the bow was put away while its arrow flew
            }
            ShotResolved?.Invoke(new GunShot
            {
                Arrived = true,
                HitSomething = true,
                HitDamageable = landing.InSomeone,
                Killed = landing.Killed,
                Headshot = landing.Head,
                Point = landing.Point,
                Aiming = aiming,
            });
        }

        private void PlayHere(AudioClip clip, float volume, Vector3? at = null)
        {
            if (Application.isPlaying)
            {
                AudioSource.PlayClipAtPoint(clip, at ?? transform.position, volume);
            }
        }

        /// <summary>The string springs back and shivers (after a loose, here or on a copy).</summary>
        public void Twang()
        {
            _twangLeft = TwangSeconds;
        }

        private static bool HitSomeone(Vector3 point)
        {
            foreach (Collider c in Physics.OverlapSphere(point, 0.15f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<IDamageable>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        // --- IEquippableGun, for the HUD and the aim (the reader never calls Fire on a drawn weapon) ---

        public bool Fire(Vector3 origin, Vector3 direction, bool aiming, GameObject wielder) => false;

        public void TryReload()
        {
        }

        public string GetAmmoText() => _drawing ? $"DRAW {Mathf.RoundToInt(_draw * 100.0f)}%" : Profile.AmmoName;

        public bool IsBarrelBlocked(Vector3 origin, Vector3 direction, GameObject wielder) => false;

        public void AimTrace(Vector3 origin, Vector3 direction, GameObject wielder, out Vector3 point, out bool barrelBlocked)
        {
            barrelBlocked = false;
            point = origin + direction * Profile.FullFlatRange;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, Profile.FullFlatRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (wielder != null && hit.collider.transform.IsChildOf(wielder.transform))
                {
                    continue;
                }
                if ((hit.point - origin).sqrMagnitude < (point - origin).sqrMagnitude)
                {
                    point = hit.point;
                }
            }
        }

        // --- the string and the arrow in the hand, here and on copies ---

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            _twangLeft = Mathf.Max(0.0f, _twangLeft - deltaTime);
            bool up = _locomotion != null && _locomotion.BowRaise > 0.5f;
            float pull = up && _locomotion != null ? _locomotion.BowPull : 0.0f;
            bool slingshot = Profile.Style.Slingshot;
            // A pebble is in the pouch once it is fetched; an arrow is in the hand from the quiver on, the bow's own word for it (a copy's too).
            bool inHand = up && _locomotion != null && _locomotion.BowArrowInHand && (!slingshot || _reload <= 0.0f);
            Vector3 hand = _locomotion != null ? transform.InverseTransformPoint(_locomotion.BowNock) : RestPoint;

            Vector3 nock = RestPoint;
            if (pull > 0.01f)
            {
                nock = slingshot ? Vector3.Lerp(RestPoint, hand, Mathf.SmoothStep(0.0f, 1.0f, pull / PouchInHandByPull)) : hand;
            }
            else if (_twangLeft > 0.0f)
            {
                float t = TwangSeconds - _twangLeft;
                nock += Vector3.forward * (TwangMetres * Mathf.Sin(2.0f * Mathf.PI * TwangHz * t) * (_twangLeft / TwangSeconds));
            }
            if (String != null && TopTip != null && BottomTip != null)
            {
                String.positionCount = 3;
                String.useWorldSpace = false;
                String.SetPosition(0, TopTip.localPosition);
                String.SetPosition(1, nock);
                String.SetPosition(2, BottomTip.localPosition);
            }
            if (NockedArrow != null)
            {
                if (NockedArrow.gameObject.activeSelf != inHand)
                {
                    NockedArrow.gameObject.SetActive(inHand);
                }
                if (inHand)
                {
                    NockedArrow.localPosition = slingshot ? nock : hand;
                    // An arrow points from the hand that holds its nock to where it rests on the bow, above the grip: along the bow on the
                    // string, and turning onto it as it is brought from the quiver.
                    Vector3 toRest = new Vector3(0.0f, Profile.Style.NockAbove, 0.0f) - hand;
                    NockedArrow.localRotation = slingshot || toRest.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(toRest, Vector3.up);
                }
            }
        }

        private void StartCreak()
        {
            if (!Application.isPlaying)
            {
                return;
            }
            if (_creak == null)
            {
                _creak = gameObject.AddComponent<AudioSource>();
                _creak.clip = ArcherySounds.Creak;
                _creak.spatialBlend = 1.0f;
                _creak.volume = 0.5f;
            }
            _creak.Play();
        }

        private void StopCreak()
        {
            if (_creak != null && _creak.isPlaying)
            {
                _creak.Stop();
            }
        }
    }
}
