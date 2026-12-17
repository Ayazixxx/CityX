using CityX.Core;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Damage between players. Every hit (a punch, a swing, a bullet, a fireball, a flame, a poison cloud) is worked out on the ATTACKER'S machine
    /// against whatever bodies exist there; another player's body there is only a COPY, and a copy's health is meaningless. So when the thing hit is
    /// a copy, the hit is forwarded: attacker -> server -> the body's owner, whose real <see cref="PlayerVitals"/> takes it (block, parry, poise,
    /// stun, health, hit reaction and all, exactly as a hit on their own body does). The owner also tells everyone their health a few times a
    /// second, so a copy that has died stops being a target and anything reading a copy's health sees the real number.
    ///
    /// THE SERVER DOES NOT TRUST THE RELAY. It checks the hit is a sane number, that the sender is not the victim, that the sender's own body is near
    /// the victim (a projectile can come from far: <see cref="MaxRelayMetres"/>), and that the sender is not firing hits faster than any weapon could.
    ///
    /// THE VERDICT COMES BACK (2026-10-13, for PvP feel): the attacker is told "landed" at once (a hit-stop must not wait for a round trip), and when
    /// the victim's own vitals decide otherwise -- parried, soaked by a held guard, rolled through -- that answer is sent back to the attacker's
    /// machine (<see cref="Verdict"/>), where the attacker's combat takes it: a parried swing leaves the attacker staggered just as it does offline.
    /// The DEFENDER decides what happened to them (the research's rule: favour the defender's view of a dodge or a parry).
    ///
    /// THE NUMBER WAITS FOR THE DEFENDER (2026-11-27; owner: "blocking bullets didnt work in multiplayer"): the attacker's screen showed the
    /// damage it swung at once, so a bullet the defender's guard turned aside still showed its number there. Now every forwarded hit is
    /// answered with what it took, after the defender's guard, armour and all, and the attacker's number shows that (<see cref="AwaitAnswer"/>).
    /// The hit-stop and the "landed" a swing is told still come at once.
    ///
    /// WHO STRUCK IT goes with it: the server knows the sender, so the defender's machine puts the blow down to that player's body there
    /// (DamageContext.FromBody): an enemy turns on them, and a bullet their guard turns aside may fly back at them (BulletRicochet).
    ///
    /// ENEMIES TOO (2026-10-27): a networked enemy's body (NetworkedEnemy) is relayed the same way, to the machine that runs it; when a relayed
    /// hit kills one, the player whose hit it was is paid its XP on their own machine (EnemyNetwork.CreditKill).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkedDamage : NetworkBehaviour, IRemoteDamageRelay, IAnswersForItsOwner
    {
        /// <summary>
        /// The most one forwarded hit of a level-1 body may do; a stronger one's may do more (HitLimits). A real one is under this (a grenade does
        /// 110, and Bloodrage and a backstab raise a sword's); a forged huge one is cut down to it.
        /// </summary>
        public const float MaxHitDamage = 320.0f;

        /// <summary>The farthest the attacker's body may be from the victim's, in metres: as far as another player is seen at all (and a little, the two moving), since a rifle reaches further.</summary>
        public const float MaxRelayMetres = NetworkedPlayerIdentity.ViewRadius + 25.0f;

        /// <summary>The most hits one attacker may send per second (flames and poison tick often; nothing real exceeds this).</summary>
        public const int MaxHitsPerSecond = 40;

        /// <summary>How often the owner shares their health, in seconds.</summary>
        public const float HealthIntervalSeconds = 0.25f;

        /// <summary>The most poise damage a forwarded hit may claim.</summary>
        public const float MaxPoiseDamage = 200.0f;

        private PlayerVitals _vitals;
        private float _sinceHealth;
        private float _lastSentHealth = -1.0f;
        private float _lastSentMaxHealth = -1.0f;
        private bool _lastSentBleeding;
        private int _nextHitId;

        // Server-side rate limit, per sender.
        private readonly SenderRate _rate = new SenderRate(MaxHitsPerSecond);

        /// <summary>Raised on the ATTACKER's machine (on this, the victim's copy) with a hit's id and what the victim's own body did with it, when that was not simply "landed".</summary>
        public event System.Action<int, HitResponse> Verdict;

        /// <summary>The id the last forwarded hit was sent with, so the attacker can match a verdict to its swing.</summary>
        public int LastRelayedHitId { get; private set; }

        /// <summary>True when the last <see cref="TryRelayHit"/> actually sent a hit on (false on the owner's own body, or when nothing was sent).</summary>
        public bool LastRelayWasSent { get; private set; }

        private void Awake()
        {
            _vitals = GetComponent<PlayerVitals>();
            if (_vitals != null)
            {
                _vitals.Relay = this;
            }
        }

        /// <summary>How long a hit's number waits for its answer before it is given up, seconds (the answer was lost, or the defender left).</summary>
        public const float AnswerWaitSeconds = 3.0f;

        private readonly System.Collections.Generic.Dictionary<int, (DamageDealt hit, float sentAt)> _awaiting =
            new System.Collections.Generic.Dictionary<int, (DamageDealt, float)>();

        private readonly System.Collections.Generic.List<int> _stale = new System.Collections.Generic.List<int>();

        /// <summary>How many forwarded hits' numbers are waiting for their answers (for tests).</summary>
        public int AwaitingAnswers => _awaiting.Count;

        /// <summary>True when this body is another player's copy on this machine.</summary>
        private bool IsCopy => NetworkObject != null && IsSpawned && !IsOwner;

        public bool TryRelayHit(float amount, Vector3 fromPosition, float hitstunSeconds, float poiseDamage)
        {
            LastRelayWasSent = false;
            if (!IsCopy)
            {
                return false;
            }
            if (_vitals != null && _vitals.IsDead && !Dismemberer.TakesCorpseHits(_vitals))
            {
                return true;   // a corpse with nothing left to take off is not hit again, and nothing is sent
            }
            LastRelayedHitId = ++_nextHitId;
            LastRelayWasSent = true;
            DamageContext.SentToOwner(this);
            Vector3? contact = DamageContext.ContactPoint;
            SendHitToServer(amount, fromPosition, hitstunSeconds, poiseDamage, LastRelayedHitId, (int)DamageContext.Kind, DamageContext.Penetration, DamageContext.BreaksGuard,
                Flags(DamageContext.Edged, DamageContext.Bloodless, contact.HasValue, DamageContext.Chill, DamageContext.HeavyBlow, DamageContext.Crushing,
                    DamageContext.FromBeyond, DamageContext.Element, DamageContext.Bleed),
                contact ?? Vector3.zero);
            return true;
        }

        /// <summary>The number of the hit just sent waits for its answer (DamageContext.Strike, as the hit is struck).</summary>
        public void AwaitAnswer(DamageDealt pending)
        {
            DropStaleAnswers();
            _awaiting[LastRelayedHitId] = (pending, Time.unscaledTime);
        }

        private void DropStaleAnswers()
        {
            _stale.Clear();
            foreach (var waiting in _awaiting)
            {
                if (Time.unscaledTime - waiting.Value.sentAt > AnswerWaitSeconds)
                {
                    _stale.Add(waiting.Key);
                }
            }
            foreach (int id in _stale)
            {
                _awaiting.Remove(id);
            }
        }

        public bool TryRelayPoison(float amount)
        {
            if (!IsCopy)
            {
                return false;
            }
            if (_vitals != null && _vitals.IsDead)
            {
                return true;
            }
            SendPoisonToServer(amount);
            return true;
        }

        /// <summary>The most one forwarded heal of a level-1 body may restore (a beam's tick is a few); a stronger one's may more (HitLimits).</summary>
        public const float MaxHeal = 40.0f;

        public bool TryRelayHeal(float amount)
        {
            if (!IsCopy)
            {
                return false;
            }
            if (_vitals == null || _vitals.IsDead || amount <= 0.0f)
            {
                return true;   // nothing to heal, and nothing is sent
            }
            SendHealToServer(amount);
            return true;
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendHealToServer(float amount, NetworkConnection sender = null)
        {
            if (!Allowed(sender, amount))
            {
                return;
            }
            if (Owner.IsValid)
            {
                ApplyHealOnOwner(Owner, HitLimits.Held(amount, MaxHeal, sender));
            }
        }

        [TargetRpc]
        private void ApplyHealOnOwner(NetworkConnection target, float amount)
        {
            if (_vitals != null)
            {
                _vitals.Heal(Mathf.Max(0.0f, amount));
            }
        }

        /// <summary>The fastest a forwarded knockdown may throw a body, metres per second.</summary>
        public const float MaxKnockdownSpeed = 30.0f;

        public bool TryRelayKnockdown(Vector3 velocity)
        {
            if (!IsCopy)
            {
                return false;
            }
            if (_vitals != null && _vitals.IsDead)
            {
                return true;
            }
            SendKnockdownToServer(velocity);
            return true;
        }

        /// <summary>A knockdown's throw as the owner takes it: finite, and no faster than <see cref="MaxKnockdownSpeed"/>.</summary>
        public static Vector3 SaneKnockdown(Vector3 velocity)
        {
            return WireChecks.Finite(velocity) ? Vector3.ClampMagnitude(velocity, MaxKnockdownSpeed) : Vector3.zero;
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendKnockdownToServer(Vector3 velocity, NetworkConnection sender = null)
        {
            if (!Allowed(sender, 1.0f) || !WireChecks.Finite(velocity))
            {
                return;
            }
            if (Owner.IsValid)
            {
                ApplyKnockdownOnOwner(Owner, SaneKnockdown(velocity));
            }
        }

        /// <summary>
        /// How soon after a forwarded hit a forwarded knockdown counts as that hit's: the attacker sends the hit and then its knockdown, and the
        /// knockdown stands only if the hit landed here.
        /// </summary>
        public const float KnockdownFollowsHitSeconds = 0.5f;

        private float _lastHitAt = float.NegativeInfinity;
        private HitResponse _lastHitResponse = HitResponse.Landed;

        /// <summary>
        /// Whether a knockdown arriving now is thrown: not if it follows a hit this body blocked (or parried), guarded or dashed through, as on one
        /// machine (the attacker's copy assumed the hit landed when it asked for the knockdown).
        /// </summary>
        public static bool KnockdownStands(HitResponse lastHit, float sinceLastHit) =>
            sinceLastHit > KnockdownFollowsHitSeconds || lastHit == HitResponse.Landed;

        [TargetRpc]
        private void ApplyKnockdownOnOwner(NetworkConnection target, Vector3 velocity)
        {
            if (_vitals != null && KnockdownStands(_lastHitResponse, Time.time - _lastHitAt))
            {
                _vitals.KnockDown(SaneKnockdown(velocity));
            }
        }

        /// <summary>The farthest, longest and highest a forwarded pull may draw a body: metres, seconds, metres a second.</summary>
        public const float MaxPullMetres = 4.0f, MaxPullSeconds = 1.0f, MaxPullLift = 12.0f;

        public bool TryRelayPull(Vector3 direction, float metres, float seconds, float lift)
        {
            if (!IsCopy)
            {
                return false;
            }
            if (_vitals != null && _vitals.IsDead)
            {
                return true;
            }
            SendPullToServer(direction, metres, seconds, lift);
            return true;
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendPullToServer(Vector3 direction, float metres, float seconds, float lift, NetworkConnection sender = null)
        {
            if (!Allowed(sender, 1.0f) || !WireChecks.Finite(direction) || !WireChecks.Finite(new Vector3(metres, seconds, lift)))
            {
                return;
            }
            if (Owner.IsValid)
            {
                ApplyPullOnOwner(Owner, direction, metres, seconds, lift);
            }
        }

        [TargetRpc]
        private void ApplyPullOnOwner(NetworkConnection target, Vector3 direction, float metres, float seconds, float lift)
        {
            if (_vitals != null && WireChecks.Finite(direction))
            {
                _vitals.Pull(direction, Mathf.Clamp(metres, 0.0f, MaxPullMetres), Mathf.Clamp(seconds, 0.05f, MaxPullSeconds), Mathf.Clamp(lift, 0.0f, MaxPullLift));
            }
        }

        /// <summary>The farthest a forwarded hit's contact point may be from the body it struck, metres; one further is dropped (the wound goes on the near side).</summary>
        public const float MaxContactMetres = 6.0f;

        private const int EdgedFlag = 1;
        private const int BloodlessFlag = 2;
        private const int ContactFlag = 4;
        private const int ChillFlag = 8;
        private const int HeavyBlowFlag = 16;
        private const int CrushingFlag = 32;
        private const int FromBeyondFlag = 64;

        /// <summary>A frost blow's chill rides above the flags in eighths of a full chill (four bits: 1 to 8).</summary>
        private const int ChillEighthsShift = 8;
        private const int ChillEighthsMask = 15;

        /// <summary>What the blow is made of (BlowElement) rides above the chill.</summary>
        private const int ElementShift = 12;
        private const int ElementMask = 3;

        /// <summary>How much health a second it goes on drawing (DamageContext.Bleed) rides above that, in quarters (five bits: up to 7.75).</summary>
        private const int BleedShift = 14;
        private const int BleedMask = 31;
        private const float BleedSteps = 4.0f;

        /// <summary>
        /// What a forwarded hit says about itself beyond its numbers: struck with an edge, drawing no blood, whether it says where it landed,
        /// how much it chills (a frost blow, DamageContext.Chill, in eighths: a spray's tick, a Glacier Spike's half, docs/FROST.md), whether it
        /// lands as a heavy blow (DamageContext.HeavyBlow), whether it has a hammer's weight (DamageContext.Crushing: armour stops less of it,
        /// docs/ARMOUR.md), whether it comes from beyond the body (DamageContext.FromBeyond: round a guard), what it is made of
        /// (DamageContext.Element: water and electricity do more to a robot, docs/SPECIES.md), and how it bleeds (DamageContext.Bleed: a lizard's claws).
        /// </summary>
        public static int Flags(bool edged, bool bloodless, bool hasContact, float chill = 0.0f, bool heavyBlow = false, bool crushing = false,
            bool fromBeyond = false, BlowElement element = BlowElement.None, float bleed = 0.0f)
        {
            int eighths = chill > 0.0f ? Mathf.Clamp(Mathf.RoundToInt(chill * 8.0f), 1, 8) : 0;
            return (edged ? EdgedFlag : 0) | (bloodless ? BloodlessFlag : 0) | (hasContact ? ContactFlag : 0) | (eighths > 0 ? ChillFlag : 0)
                | (heavyBlow ? HeavyBlowFlag : 0) | (crushing ? CrushingFlag : 0) | (fromBeyond ? FromBeyondFlag : 0) | (eighths << ChillEighthsShift)
                | ((int)element << ElementShift) | (Mathf.Clamp(Mathf.RoundToInt(bleed * BleedSteps), 0, BleedMask) << BleedShift);
        }

        /// <summary>How much health a second a forwarded hit goes on drawing, from its <paramref name="flags"/>.</summary>
        public static float BleedOf(int flags) => ((flags >> BleedShift) & BleedMask) / BleedSteps;

        /// <summary>What a forwarded hit is made of, from its <paramref name="flags"/>: nothing in particular for a number nobody knows.</summary>
        public static BlowElement ElementOf(int flags)
        {
            var element = (BlowElement)((flags >> ElementShift) & ElementMask);
            return element == BlowElement.Water || element == BlowElement.Electricity ? element : BlowElement.None;
        }

        /// <summary>How much a forwarded hit chills, 0 to 1, from its <paramref name="flags"/>.</summary>
        public static float ChillOf(int flags)
        {
            if ((flags & ChillFlag) == 0)
            {
                return 0.0f;
            }
            int eighths = (flags >> ChillEighthsShift) & ChillEighthsMask;
            return Mathf.Clamp(eighths, 1, 8) / 8.0f;
        }

        /// <summary>A forwarded hit's contact point as the owner takes it: only one that is finite and on (near) the body it struck.</summary>
        public static Vector3? SaneContact(int flags, Vector3 contact, Vector3 body)
        {
            if ((flags & ContactFlag) == 0 || !WireChecks.Finite(contact) || Vector3.Distance(contact, body) > MaxContactMetres)
            {
                return null;
            }
            return contact;
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendHitToServer(float amount, Vector3 fromPosition, float hitstunSeconds, float poiseDamage, int hitId, int kind, float penetration,
            bool breaksGuard, int flags, Vector3 contact, NetworkConnection sender = null)
        {
            if (!Allowed(sender, amount) || !WireChecks.Finite(fromPosition) || float.IsNaN(hitstunSeconds) || float.IsNaN(poiseDamage) || float.IsNaN(penetration))
            {
                return;
            }
            if (Owner.IsValid)
            {
                ApplyHitOnOwner(Owner, HitLimits.Held(amount, MaxHitDamage, sender), fromPosition, Mathf.Clamp(hitstunSeconds, 0.0f, 3.0f),
                    Mathf.Clamp(poiseDamage, -1.0f, MaxPoiseDamage), hitId, sender.ClientId, Mathf.Clamp(kind, 0, (int)DamageKind.Magic), ArmourRules.Sane(penetration), breaksGuard,
                    flags, WireChecks.Finite(contact) ? contact : Vector3.zero);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void SendPoisonToServer(float amount, NetworkConnection sender = null)
        {
            if (!Allowed(sender, amount))
            {
                return;
            }
            if (Owner.IsValid)
            {
                ApplyPoisonOnOwner(Owner, HitLimits.Held(amount, MaxHitDamage, sender), sender.ClientId);
            }
        }

        [TargetRpc]
        private void ApplyHitOnOwner(NetworkConnection target, float amount, Vector3 fromPosition, float hitstunSeconds, float poiseDamage, int hitId, int attackerClientId,
            int kind, float penetration, bool breaksGuard, int flags, Vector3 contact)
        {
            bool wasAlive = _vitals != null && _vitals.IsAlive;
            float taken = 0.0f;
            void Took(float applied) => taken += applied;
            if (_vitals != null)
            {
                _vitals.Damaged += Took;
            }
            HitResponse response;
            using (DamageContext.FromBody(PlayerBodyOf(attackerClientId)))
            {
                response = ApplyHitHere(amount, fromPosition, hitstunSeconds, poiseDamage, (DamageKind)kind, penetration, breaksGuard,
                (flags & EdgedFlag) != 0, (flags & BloodlessFlag) != 0, SaneContact(flags, contact, transform.position), ChillOf(flags), (flags & HeavyBlowFlag) != 0,
                (flags & CrushingFlag) != 0, (flags & FromBeyondFlag) != 0, ElementOf(flags), BleedOf(flags));
            }
            if (_vitals != null)
            {
                _vitals.Damaged -= Took;
            }
            _lastHitAt = Time.time;
            _lastHitResponse = response;
            if (wasAlive)
            {
                CreditKill(attackerClientId);
            }
            SendVerdictToServer(attackerClientId, hitId, (int)response, taken);   // what it did and what it took: the attacker's number waits for it
        }

        [TargetRpc]
        private void ApplyPoisonOnOwner(NetworkConnection target, float amount, int attackerClientId)
        {
            if (_vitals == null || _vitals.IsDead)
            {
                return;
            }
            using (DamageContext.FromBody(PlayerBodyOf(attackerClientId)))
            {
                DamageContext.Poison(_vitals, amount, transform.position, null);
            }
            CreditKill(attackerClientId);
        }

        /// <summary>An enemy this machine runs is dead of what another player forwarded: that player is paid, on their own machine.</summary>
        private void CreditKill(int attackerClientId)
        {
            if (_vitals.IsDead && _vitals.XpRewardOnDeath > 0)
            {
                EnemyNetwork.CreditKill(NetworkManager, attackerClientId, _vitals.XpRewardOnDeath);
            }
        }

        /// <summary>
        /// Applies a forwarded hit to THIS body as if it had been struck here: its kind, the attacker's armour penetration, whether it was struck
        /// with an edge or drew no blood, and where it landed came with it, so this body's own armour, magic resistance and block chance answer
        /// it (2026-10-14) and a killing blow takes it apart as it would have here (docs/DISMEMBERMENT.md). Public so a test can drive it
        /// without a network.
        /// </summary>
        public HitResponse ApplyHitHere(float amount, Vector3 fromPosition, float hitstunSeconds, float poiseDamage = -1.0f,
            DamageKind kind = DamageKind.Physical, float penetration = 0.0f, bool breaksGuard = false, bool edged = false, bool bloodless = false,
            Vector3? contact = null, float chill = 0.0f, bool heavyBlow = false, bool crushing = false, bool fromBeyond = false,
            BlowElement element = BlowElement.None, float bleed = 0.0f)
        {
            if (_vitals == null)
            {
                return HitResponse.Ignored;
            }
            if (poiseDamage >= 0.0f)
            {
                _vitals.TakePoise(poiseDamage);
            }
            using (DamageContext.GuardBreaking(breaksGuard))
            using (DamageContext.Cutting(edged))
            using (new DamageContext.BloodlessScope(bloodless))
            using (DamageContext.Chilling(Mathf.Clamp01(chill)))
            using (DamageContext.LandingHeavily(heavyBlow))
            using (DamageContext.WithWeight(crushing))
            using (DamageContext.ComingFromBeyond(fromBeyond))
            using (DamageContext.MadeOf(element))
            using (DamageContext.OpeningWounds(bleed))
            {
                return DamageContext.Strike(_vitals, amount, fromPosition, hitstunSeconds, kind, penetration, contact);
            }
        }

        // ---- the verdict back to the attacker ----

        [ServerRpc(RequireOwnership = true)]
        private void SendVerdictToServer(int attackerClientId, int hitId, int response, float taken)
        {
            if (ServerManager != null && ServerManager.Clients.TryGetValue(attackerClientId, out NetworkConnection attacker) && attacker != null && attacker.IsValid)
            {
                DeliverVerdict(attacker, hitId, response, Mathf.Clamp(float.IsNaN(taken) ? 0.0f : taken, 0.0f, HitLimits.Absurd));
            }
        }

        [TargetRpc]
        private void DeliverVerdict(NetworkConnection target, int hitId, int response, float taken)
        {
            ReceiveVerdict(hitId, response, taken);
        }

        /// <summary>The body the player with <paramref name="clientId"/> plays, on this machine (their copy here); null if it is not here.</summary>
        public GameObject PlayerBodyOf(int clientId)
        {
            if (NetworkManager == null)
            {
                return null;
            }
            foreach (NetworkObject spawned in NetworkManager.ClientManager.Objects.Spawned.Values)
            {
                if (spawned != null && spawned.OwnerId == clientId && PlayerBodies.IsPlayer(spawned.gameObject))
                {
                    return spawned.gameObject;
                }
            }
            return null;
        }


        /// <summary>A verdict as it arrives on the attacker's machine. Public so a test can deliver one without a network.</summary>
        public void ReceiveVerdict(int hitId, int response, float taken = 0.0f)
        {
            if (response < (int)HitResponse.Ignored || response > (int)HitResponse.Guarded)
            {
                return;
            }
            if (_awaiting.TryGetValue(hitId, out var waiting))
            {
                _awaiting.Remove(hitId);
                if (response == (int)HitResponse.Landed)
                {
                    DamageDealt.Answered(waiting.hit, taken);
                }
            }
            if (response != (int)HitResponse.Landed)
            {
                Verdict?.Invoke(hitId, (HitResponse)response);   // the attacker assumed "landed": only a different answer changes anything there
            }
        }

        /// <summary>The server's checks on a forwarded hit. Public static pieces are tested directly.</summary>
        private bool Allowed(NetworkConnection sender, float amount)
        {
            if (sender == null || !sender.IsValid || sender == Owner)
            {
                return false;   // not from a client, or the victim hitting themselves by the relay
            }
            if (!Acceptable(amount))
            {
                return false;
            }
            if (!_rate.Allow(sender.ClientId, Time.unscaledTime))
            {
                return false;
            }
            return AttackerNear(sender, transform.position);
        }

        /// <summary>Whether a body the attacker owns (theirs, or an enemy they run) is within <see cref="MaxRelayMetres"/> of the victim.</summary>
        public static bool AttackerNear(NetworkConnection sender, Vector3 victim)
        {
            foreach (NetworkObject owned in sender.Objects)
            {
                if (owned != null && Vector3.Distance(owned.transform.position, victim) <= MaxRelayMetres)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A forwarded hit must be a real, positive number: an absurd one is refused, one that is only too big for its sender cut down (HitLimits).</summary>
        public static bool Acceptable(float amount)
        {
            return amount > 0.0f && amount <= HitLimits.Absurd;
        }

        // ---- the owner shares their health, and whether they bleed ---------------------------------------------------------------------------------------------------

        private void Update()
        {
            if (_vitals == null || NetworkObject == null || !IsSpawned || !IsOwner)
            {
                return;
            }
            _sinceHealth += Time.deltaTime;
            if (_sinceHealth < HealthIntervalSeconds)
            {
                return;
            }
            _sinceHealth = 0.0f;
            float health = _vitals.Health;
            float maxHealth = _vitals.MaxHealth;
            bool bleeding = Bleeding.IsOn(gameObject);
            if (Mathf.Approximately(health, _lastSentHealth) && Mathf.Approximately(maxHealth, _lastSentMaxHealth) && bleeding == _lastSentBleeding)
            {
                return;
            }
            _lastSentHealth = health;
            _lastSentMaxHealth = maxHealth;
            _lastSentBleeding = bleeding;
            SendHealthToServer(health, maxHealth, bleeding);
        }

        [ServerRpc(RequireOwnership = true)]
        private void SendHealthToServer(float health, float maxHealth, bool bleeding)
        {
            if (float.IsNaN(health) || float.IsInfinity(health) || float.IsNaN(maxHealth) || float.IsInfinity(maxHealth) || maxHealth <= 0.0f)
            {
                return;
            }
            BroadcastHealth(health, maxHealth, bleeding);
        }

        [ObserversRpc(ExcludeOwner = true, BufferLast = true)]
        private void BroadcastHealth(float health, float maxHealth, bool bleeding)
        {
            if (_vitals != null)
            {
                if (health <= 0.0f && TryGetComponent(out NetworkedBodyMotion motion))
                {
                    motion.ShowRest();   // a swing still waiting to be shown must not be swung by a corpse
                }
                _vitals.SetHealthFromNetwork(health, maxHealth);
                Bleeding.Show(_vitals, bleeding);
            }
        }
    }
}
