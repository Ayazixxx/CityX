using CityX.Character;
using CityX.View;
using CityX.World;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A HOBO IN THE STREET (docs/HOBO.md; owner, 2026-12-02): calm, he walks the pavements and waits for the lights (StreetStroll); gunfire sends him
    /// running, unless he is one of the few; another hobo attacked near him, he stands and watches, or now and then joins in (HoboNerves); hostile or
    /// running, he is not to be talked to. Run by the machine that runs him: the others see his body move as it does there, and are told by name that he
    /// was hurt and whether he can be talked to (PlayerAnimationDriver).
    /// </summary>
    public sealed partial class SwordsmanBrain
    {
        [Tooltip("Walks the pavements when calm, and takes trouble in the street as a hobo does (docs/HOBO.md).")]
        public bool StreetFolk;

        /// <summary>The ground has to be within this of the plan's for him to be in the street, not on a roof or under it, metres.</summary>
        public const float StreetHeightMetres = 1.5f;

        /// <summary>How often a way out is looked for again, seconds, and how far, metres.</summary>
        public const float WayOutSeconds = 1.2f, WayOutMetres = 9.0f;

        private StreetStroll _stroll;
        private readonly NpcSteering _steering = new NpcSteering();
        private NpcPersona _persona;

        /// <summary>Put down to fight (WaitingEnemies: the intruder in Old Guy's house): none of this is for him.</summary>
        private bool _claimed;

        private Vector3 _danger;
        private Transform _dangerFrom;
        private float _runsFrom, _runsUntil = -1.0f, _nextWayOut, _wayOut;
        private GameObject _watched;
        private float _watchesUntil = -1.0f;
        private bool _toldBusy;
        private float _sinceBusyTold;

        /// <summary>Running from gunfire (from the startle on).</summary>
        public bool IsFleeing => _runsUntil > Time.time;

        /// <summary>Standing to watch another hobo's fight.</summary>
        public bool IsWatching => _watchesUntil > Time.time && _watched != null;

        /// <summary>What he is about in the street (for the tests); null before he has a street to walk.</summary>
        public StreetStroll Stroll => _stroll;

        private int Nature => _persona != null && _persona.Settled ? _persona.Seed : GetInstanceID();

        private float SteeredYaw => _facingSet ? _facingYaw : transform.eulerAngles.y;

        private void ListenToTheStreet(bool on)
        {
            StreetNews.ShotHeard -= OnGunshot;
            StreetNews.HoboHurt -= OnHoboHurt;
            if (!on || !StreetFolk)
            {
                return;
            }
            if (_persona == null) _persona = GetComponent<NpcPersona>();
            _steering.ConfigureFrom(GetComponent<CharacterController>());
            StreetNews.ShotHeard += OnGunshot;
            StreetNews.HoboHurt += OnHoboHurt;
        }

        /// <summary>His own business comes first: dead, in a fight, put down to fight, or run by another machine.</summary>
        private bool TakesNoNotice => _vitals == null || _vitals.IsDead || _claimed || _provoked || _pinned || Opponents.Alive(_target) || EnemySession.IsCopy(gameObject);

        private void OnGunshot(Vector3 from, GameObject shooter)
        {
            if (shooter != gameObject && !TakesNoNotice && !HoboNerves.IsBold(Nature)
                && Vector3.Distance(from, transform.position) <= HoboNerves.HearsMetres)
            {
                Flee(from, shooter);
            }
        }

        private void OnHoboHurt(GameObject hobo, GameObject attacker, bool byGun)
        {
            if (hobo == gameObject || attacker == gameObject || attacker == null || TakesNoNotice || !attacker.TryGetComponent(out IOpponent _))
            {
                return;
            }
            float away = Vector3.Distance(hobo.transform.position, transform.position);
            if (byGun)
            {
                if (away <= HoboNerves.SeesAnotherShotMetres && HoboNerves.IsBold(Nature))
                {
                    OnProvoked(attacker.transform);
                }
                return;   // (the rest are running from the shot itself)
            }
            if (IsFleeing || away > HoboNerves.SeesAFightMetres)
            {
                return;
            }
            // Rolled once a fight, not at every blow of it.
            if (!(IsWatching && _watched == hobo) && Random.value < HoboNerves.JoinsInShare)
            {
                _watchesUntil = -1.0f;
                OnProvoked(attacker.transform);
                return;
            }
            _watched = hobo;
            _watchesUntil = Time.time + HoboNerves.WatchSeconds;
        }

        /// <summary>Hurt: the street is told, and shot he mostly runs. True when he does, and the fight is not to follow.</summary>
        private bool RunsFromTheWound()
        {
            if (!StreetFolk || EnemySession.IsCopy(gameObject))
            {
                return false;
            }
            DamageKind kind = DamageContext.Kind;
            if (kind == DamageKind.Magic && IsFleeing)
            {
                return true;   // burning as he runs does not turn him round
            }
            bool byGun = kind == DamageKind.Bullet;
            GameObject attacker = _vitals.LastStruckBy;
            _driver?.AnnounceState(byGun ? PlayerAnimationDriver.HoboShotName : PlayerAnimationDriver.HoboStruckName);
            StreetNews.TellHoboHurt(gameObject, attacker, byGun);
            _watchesUntil = -1.0f;
            if (!byGun || _claimed || _pinned || HoboNerves.FightsWhenShot(Nature))
            {
                _runsUntil = -1.0f;
                return false;
            }
            _provoked = false;
            _grudge = false;
            SetTarget(null);
            StopThrowing();
            Flee(_vitals.LastBlowFrom, attacker);
            return true;
        }

        private void Flee(Vector3 from, GameObject shooter)
        {
            _danger = from;
            _dangerFrom = shooter != null ? shooter.transform : null;
            _watchesUntil = -1.0f;
            if (!IsFleeing)
            {
                _runsFrom = Time.time + Random.Range(HoboNerves.StartleSecondsMin, HoboNerves.StartleSecondsMax);
                _nextWayOut = 0.0f;
            }
            _runsUntil = Time.time + Random.Range(HoboNerves.RunSecondsMin, HoboNerves.RunSecondsMax);
        }

        /// <summary>This frame of a run or a stare, or false when he is about neither.</summary>
        private bool MindsTheTrouble(float deltaTime, out NpcWander.Step step, out bool runs)
        {
            step = default;
            runs = IsFleeing && Time.time >= _runsFrom;
            if (runs)
            {
                step.YawDegrees = FleeYaw(deltaTime);
                step.Move = 1.0f;
            }
            else if (IsFleeing)
            {
                step.YawDegrees = SteeredYaw;   // the startle
            }
            else if (IsWatching)
            {
                Watch(deltaTime, ref step);
            }
            else
            {
                return false;
            }
            _facingYaw = step.YawDegrees;
            _facingSet = true;
            _stroll?.Reset();
            _wander?.Reset();
            return true;
        }

        /// <summary>The way he runs this frame, degrees: the most open away from the shooter, round what is in it.</summary>
        private float FleeYaw(float deltaTime)
        {
            bool ground = NpcWanderProbe.SenseWalker(transform, SteeredYaw).GroundAhead;
            if (Time.time >= _nextWayOut || !ground)
            {
                _nextWayOut = Time.time + WayOutSeconds;
                _wayOut = HoboNerves.WayOut(transform.position, _dangerFrom != null ? _dangerFrom.position : _danger, Openness);
            }
            Vector3 steered = _steering.Steer(transform, Quaternion.Euler(0.0f, _wayOut, 0.0f) * Vector3.forward, deltaTime);
            return Facing(Mathf.Atan2(steered.x, steered.z) * Mathf.Rad2Deg, deltaTime);
        }

        /// <summary>How open a way is, 0 to 1; -1 where there is a drop a stride ahead.</summary>
        private float Openness(Vector3 way)
        {
            Vector3 chest = transform.position + Vector3.up * NpcWanderProbe.WalkerChestMetres;
            if (!Physics.Raycast(chest + way * 2.0f, Vector3.down, NpcWanderProbe.WalkerChestMetres + 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return -1.0f;
            }
            return Physics.SphereCast(chest, NpcWanderProbe.WalkerRadius, way, out RaycastHit hit, WayOutMetres, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.distance / WayOutMetres : 1.0f;
        }

        /// <summary>
        /// He stares at the fight: a body turns only as it moves, so he shuffles round to it, then stands; one that comes right up to him he steps away from.
        /// </summary>
        private void Watch(float deltaTime, ref NpcWander.Step step)
        {
            Vector3 fight = _watched.transform.position;
            float toFight = YawTo(fight);
            Vector3 apart = transform.position - fight;
            apart.y = 0.0f;
            if (apart.magnitude < HoboNerves.WatchRoomMetres)
            {
                Vector3 steered = _steering.Steer(transform, apart.normalized, deltaTime);
                step.YawDegrees = Facing(Mathf.Atan2(steered.x, steered.z) * Mathf.Rad2Deg, deltaTime);
                step.Move = NpcWanderProbe.SenseWalker(transform, step.YawDegrees).GroundAhead ? NpcWander.StrollShare : 0.0f;
                return;
            }
            step.YawDegrees = Facing(toFight, deltaTime);
            step.Move = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, toFight)) <= FacesListenerDegrees ? 0.0f : NpcWander.ShuffleShare;
        }

        /// <summary>A walk down the street, this frame's step of it. False where there is no street for him (indoors, a roof, no city): he wanders.</summary>
        private bool WalksTheStreet(float deltaTime, out NpcWander.Step step)
        {
            step = default;
            CityWorld city = StreetFolk && !_claimed ? CurrentWorld.Instance : null;
            if (city == null)
            {
                return false;
            }
            Vector3 at = transform.position;
            if (_stroll == null || _stroll.Now == StreetStroll.Stage.Lost)
            {
                if (Mathf.Abs(at.y - (float)city.Plan.GroundHeight(at.x, at.z)) > StreetHeightMetres || city.Plan.BuildingAt(at.x, at.z) >= 0)
                {
                    return false;
                }
                _stroll ??= new StreetStroll(city.Plan, Nature);
            }
            float from = SteeredYaw;
            bool ground = NpcWanderProbe.SenseWalker(transform, from).GroundAhead;
            if (!_stroll.Tick(new Vector2(at.x, at.z), ground, SignalClock.Seconds, SignalLampDriver.Flashing, deltaTime))
            {
                return false;
            }
            var toGoal = new Vector3(_stroll.Goal.x - at.x, 0.0f, _stroll.Goal.y - at.z);
            if (!_stroll.Walks)
            {
                // At a kerb he shuffles round to the far side, then stands; standing about, he stays as he is.
                float goalYaw = Mathf.Atan2(toGoal.x, toGoal.z) * Mathf.Rad2Deg;
                bool turns = _stroll.Now == StreetStroll.Stage.Waiting && Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, goalYaw)) > FacesListenerDegrees * 2.0f;
                step.YawDegrees = turns ? Mathf.MoveTowardsAngle(from, goalYaw, NpcWander.TurnDegreesPerSecond * deltaTime) : from;
                step.Move = turns ? NpcWander.ShuffleShare : 0.0f;
            }
            else
            {
                Vector2 aim = _stroll.Aim(new Vector2(at.x, at.z));
                Vector3 steered = _steering.Steer(transform, new Vector3(aim.x - at.x, 0.0f, aim.y - at.z).normalized, deltaTime);
                float yaw = Mathf.Atan2(steered.x, steered.z) * Mathf.Rad2Deg;
                step.YawDegrees = Mathf.MoveTowardsAngle(from, yaw, NpcWander.TurnDegreesPerSecond * deltaTime);
                step.Move = Mathf.Abs(Mathf.DeltaAngle(step.YawDegrees, yaw)) < 80.0f ? NpcWander.StrollShare : NpcWander.ShuffleShare;
            }
            _facingYaw = step.YawDegrees;
            _facingSet = true;
            return true;
        }

        /// <summary>
        /// Hostile, or running for his life, he is not to be talked to (owner, 2026-12-02: "make it so you cant press e and open dialogue once a hobo turns
        /// hostile"): said here and, as it changes and every few seconds while so, to every other machine's copy of him.
        /// </summary>
        private void TickMood(float deltaTime)
        {
            if (_talk == null)
            {
                return;
            }
            bool busy = _provoked || Opponents.Alive(_target) || IsFleeing;
            _talk.Busy = busy;
            _sinceBusyTold += deltaTime;
            if (busy != _toldBusy || (busy && _sinceBusyTold >= DrawnRepeatSeconds))
            {
                _toldBusy = busy;
                _sinceBusyTold = 0.0f;
                _driver?.AnnounceState(busy ? PlayerAnimationDriver.TalkOverName : PlayerAnimationDriver.TalkAgainName);
            }
        }

        private void OnRemoteTalkMood(bool busy)
        {
            if (_talk != null) _talk.Busy = busy;
        }

        private void OnRemoteHoboHurt(bool byGun) => StreetNews.TellHoboHurt(gameObject, null, byGun);
    }
}
