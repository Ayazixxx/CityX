using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// AN ARROW, A BOLT OR A PEBBLE (docs/ARCHERY.md). A BOW'S ARROW is a real thing from the string on (<see cref="Fly"/>): it flies at the
    /// speed its draw gave it and falls all the way (<see cref="ArcheryRules.Gravity"/>), swept each frame, hurting whatever it lands in when it
    /// gets there and sticking in it; whoever loosed it hears of the landing (<see cref="Landed"/>). A CROSSBOW'S BOLT and a slingshot's pebble
    /// are a gun's shot first: the hit over the flat range is instant (decided by whoever loosed it), and this is what is SEEN -- the shot
    /// crossing its flat range at <see cref="ArcheryRules.VisibleSpeed"/> to where the hitscan ended, sticking there if it met something; and
    /// where it met nothing, carrying on from there as the same real falling thing. Stuck, it stays a while (longer in the world than in
    /// someone) and then is gone. A cosmetic one (another player's arrow, the flat part of a bolt) hurts nothing. A BURNING one (the Fire Enhancement, docs/FIRE_ENHANCEMENT.md) flies with flames along its shaft, sets alight
    /// what it hurts, lights gasoline where it lands, and burns on a few seconds stuck. A slingshot's PEBBLE (<see cref="Blunt"/>,
    /// docs/SLINGSHOT.md) flies the same, slower, draws no blood, and drops off what it hits to bounce and roll a moment instead of sticking.
    /// </summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        /// <summary>A burning arrow's flames: how far down the shaft from its head, metres, how strong, and how long they last once it sticks.</summary>
        public const float BurningShaftMetres = 0.35f;

        public const float BurningStrength = 0.7f;
        public const float BurningStuckSeconds = 4.0f;

        public enum Phase
        {
            /// <summary>Crossing the flat range to where the hitscan ended.</summary>
            Flat,
            /// <summary>Past the flat range: a real projectile, falling.</summary>
            Falling,
            Stuck,
            /// <summary>A pebble off what it hit: loose, bouncing and rolling, gone after a while.</summary>
            Dropped,
        }

        [Tooltip("From its origin (the nock end) to its head along +Z, metres: an arrow's length, a pebble's width.")]
        public float Length = ArcheryRules.ArrowLength;

        [Tooltip("How fast it is seen to cross its flat range, m/s.")]
        public float VisibleSpeed = ArcheryRules.VisibleSpeed;

        [Tooltip("A slingshot's pebble (docs/SLINGSHOT.md): it draws no blood, and drops off what it hits instead of sticking in it.")]
        public bool Blunt;

        /// <summary>How long a dropped pebble lies, seconds.</summary>
        public const float DroppedSeconds = SlingshotRules.LieSeconds;

        private static PhysicsMaterial _bounce;

        public Phase CurrentPhase { get; private set; }

        public bool Cosmetic { get; private set; }

        /// <summary>It flies burning (the Fire Enhancement).</summary>
        public bool Burning { get; private set; }

        /// <summary>What it is stuck in, or null.</summary>
        public Transform StuckTo { get; private set; }

        public float StuckSecondsRemaining { get; private set; }

        private Vector3 _flatEnd;
        private Collider _flatHit;
        private Vector3 _direction;
        private Vector3 _fallDirection;
        private float _fallSpeed;
        private float _damage;
        private float _penetration;

        /// <summary>Loosed at full draw: to the head it breaks a guard, the archer's way through one (2026-12-16).</summary>
        private bool _fullDraw;
        private GameObject _striker;
        private Collider[] _ignore;
        private Vector3 _velocity;
        private float _age;
        private float _stuckFor;
        private bool _fromTheString;
        private TrailRenderer _trail;

        /// <summary>What an arrow landed in.</summary>
        public struct Landing
        {
            public Vector3 Point;

            /// <summary>It landed in something that takes damage (a body, not a wall).</summary>
            public bool InSomeone;

            /// <summary>...and that killed it.</summary>
            public bool Killed;

            /// <summary>It went in at the head (Headshot).</summary>
            public bool Head;
        }

        /// <summary>A flying arrow has landed (not a cosmetic one, and not a shot whose hit was decided at the loose).</summary>
        public event System.Action<Landing> Landed;
        private static RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>
        /// Looses an arrow: a hitscan from <paramref name="traceFrom"/> (the camera, as a gun's: what the crosshair is on is hit) along
        /// <paramref name="direction"/> over <paramref name="flatRange"/> -- the first thing it meets that is not the archer's own takes
        /// <paramref name="damage"/>, a physical blow with a short stagger, unless <paramref name="cosmetic"/> -- then the arrow shown flying there
        /// from <paramref name="shownFrom"/> (the bow's nock), and on past the flat range falling at <paramref name="fallSpeed"/> if it met nothing.
        /// Says whether and where it hit, for the bow's own feedback. <paramref name="burning"/>: it burns (the Fire Enhancement).
        /// <paramref name="liftToCrosshair"/>: tilted up to come down on what the line is on past the flat range (<see cref="ShotLift"/>).
        /// </summary>
        public static ArrowProjectile Loose(GameObject prefab, Vector3 traceFrom, Vector3 shownFrom, Vector3 direction, float flatRange, float fallSpeed,
            float damage, float penetration, GameObject striker, Collider[] ignore, bool cosmetic, out bool hitSomething, out Vector3 hitPoint,
            bool burning = false, bool liftToCrosshair = false)
        {
            direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward;
            float past = Mathf.Min(flatRange, AimLine.PastTheBody(traceFrom, direction, striker != null ? striker.transform : null));
            traceFrom += direction * past;
            flatRange -= past;
            // A pebble: what the line is on past the flat range is lobbed onto (ShotLift).
            if (liftToCrosshair && Sweep(traceFrom, direction, ShotLift.LookReach, ignore, out RaycastHit beyond) && beyond.distance > flatRange
                && ShotLift.Solve(traceFrom, direction, flatRange, fallSpeed, beyond.point, out Vector3 lifted))
            {
                direction = lifted;
            }
            hitSomething = Sweep(traceFrom, direction, flatRange, ignore, out RaycastHit hit);
            hitPoint = hitSomething ? hit.point : traceFrom + direction * flatRange;
            if (hitSomething && !cosmetic)
            {
                var shot = prefab != null ? prefab.GetComponent<ArrowProjectile>() : null;
                Strike(hit.collider, damage, traceFrom, penetration, striker, hit.point, burning, shot != null && shot.Blunt, false, out _, out _, out _);
            }
            Vector3 seen = hitPoint - shownFrom;
            ArrowProjectile shown = Show(prefab, shownFrom, hitPoint, hitSomething ? hit.collider : null,
                seen.sqrMagnitude > 1e-4f ? seen.normalized : direction, fallSpeed, damage, penetration, striker, ignore, cosmetic, burning);
            if (liftToCrosshair && shown != null)
            {
                // Past the flat range it falls on along the line it was aimed down: a tap's flat range ends only a few metres past the hand, and
                // from the hand through there it veered off to the side of the crosshair.
                shown._fallDirection = direction;
            }
            return shown;
        }

        /// <summary>
        /// A bow's arrow, loosed from the string at <paramref name="from"/> (its nock end) with <paramref name="velocity"/>: a real thing all the
        /// way, falling, hurting what it lands in (unless <paramref name="cosmetic"/>: another player's, whose own machine decides its hit).
        /// </summary>
        public static ArrowProjectile Fly(GameObject prefab, Vector3 from, Vector3 velocity, float damage, float penetration, GameObject striker,
            Collider[] ignore, bool cosmetic, bool burning = false, bool fullDraw = false)
        {
            Vector3 direction = velocity.sqrMagnitude > 1e-6f ? velocity.normalized : Vector3.forward;
            ArrowProjectile arrow = Show(prefab, from, from, null, direction, velocity.magnitude, damage, penetration, striker, ignore, cosmetic, burning);
            if (arrow != null)
            {
                arrow.CurrentPhase = Phase.Falling;
                arrow._velocity = velocity;
                arrow._fromTheString = true;
                arrow._fullDraw = fullDraw;
            }
            return arrow;
        }

        /// <summary>
        /// How far down the line from <paramref name="eye"/> along <paramref name="look"/> the first thing is that an arrow from
        /// <paramref name="nock"/> could be shot at: ahead of the bow (the camera stands behind the archer, and what is between them is not
        /// aimed at), not the archer's own, within <paramref name="reach"/>. Null: nothing.
        /// </summary>
        public static float? SeenAlong(Vector3 eye, Vector3 look, Vector3 nock, float reach, Collider[] ignore)
        {
            float ahead = Vector3.Dot(nock - eye, look) + AheadOfTheBow;
            int count = CityX.Core.Casts.Ray(eye, look, ref Hits, reach, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit[] hits = Hits;
            if (count >= hits.Length)
            {
                hits = Physics.RaycastAll(eye, look, reach, ~0, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            float? nearest = null;
            for (int i = 0; i < count; i++)
            {
                float distance = hits[i].distance;
                if (distance < ahead || (nearest.HasValue && distance >= nearest.Value) || (ignore != null && System.Array.IndexOf(ignore, hits[i].collider) >= 0))
                {
                    continue;
                }
                nearest = distance;
            }
            return nearest;
        }

        /// <summary>What the crosshair is on has to be at least this far ahead of the bow to be aimed at, metres.</summary>
        public const float AheadOfTheBow = 0.5f;

        /// <summary>
        /// The arrow as seen, after the hitscan was decided elsewhere (the crossbow's gun code): flying from <paramref name="from"/> to
        /// <paramref name="flatEnd"/>, sticking in <paramref name="flatHit"/> there (null: it met nothing, and falls on from there).
        /// </summary>
        public static ArrowProjectile Show(GameObject prefab, Vector3 from, Vector3 flatEnd, Collider flatHit, Vector3 direction, float fallSpeed,
            float damage, float penetration, GameObject striker, Collider[] ignore, bool cosmetic, bool burning = false)
        {
            if (prefab == null)
            {
                return null;
            }
            direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : (flatEnd - from).normalized;
            GameObject instance = Instantiate(prefab, from, Quaternion.LookRotation(direction));
            var arrow = instance.GetComponent<ArrowProjectile>();
            if (arrow == null)
            {
                arrow = instance.AddComponent<ArrowProjectile>();
            }
            arrow._flatEnd = flatEnd;
            arrow._flatHit = flatHit;
            arrow._direction = direction;
            arrow._fallDirection = direction;
            arrow._fallSpeed = fallSpeed;
            arrow._damage = damage;
            arrow._penetration = ArmourRules.Sane(penetration);
            arrow._striker = striker;
            arrow._ignore = ignore;
            arrow.Cosmetic = cosmetic;
            arrow.Burning = burning;
            arrow.CurrentPhase = Phase.Flat;
            arrow._trail = instance.GetComponentInChildren<TrailRenderer>();
            foreach (Collider c in instance.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }
            return arrow;
        }

        private void Update()
        {
            Tick(Mathf.Min(Time.deltaTime, 0.05f));
        }

        public void Tick(float deltaTime)
        {
            switch (CurrentPhase)
            {
                case Phase.Flat:
                    FlyFlat(deltaTime);
                    break;
                case Phase.Falling:
                    Fall(deltaTime);
                    break;
                default:
                    Age(deltaTime);
                    break;
            }
            if (Burning && (CurrentPhase != Phase.Stuck || _stuckFor < BurningStuckSeconds))
            {
                FireScene.BurnAlong(Head, Head - transform.forward * BurningShaftMetres, BurningStrength, 1.0f, deltaTime);
            }
        }

        /// <summary>The arrow's head (its origin is its nock end; the model runs up +Z).</summary>
        private Vector3 Head => transform.position + transform.forward * Length;

        /// <summary>Across the flat range at the visible speed: when its head gets there it sticks where the hitscan hit, or starts to fall.</summary>
        private void FlyFlat(float deltaTime)
        {
            float left = Vector3.Distance(Head, _flatEnd);
            float step = VisibleSpeed * deltaTime;
            if (step < left)
            {
                transform.position += _direction * step;
                return;
            }
            transform.position = _flatEnd - _direction * Length;
            if (_flatHit != null)
            {
                Stick(_flatEnd, _direction, _flatHit);
                return;
            }
            CurrentPhase = Phase.Falling;
            _velocity = _fallDirection * _fallSpeed;
            _age = 0.0f;
        }

        /// <summary>A real projectile: gravity, the nose along the velocity, a sweep each frame; it hurts what it lands in (unless cosmetic).</summary>
        private void Fall(float deltaTime)
        {
            _age += deltaTime;
            if (_age > ArcheryRules.FallSeconds)
            {
                Destroy(gameObject);
                return;
            }
            _velocity += Vector3.down * (ArcheryRules.Gravity * deltaTime);
            Vector3 direction = _velocity.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
            // Swept from its head on; in its first frame off the string from its nock, so nothing the arrow lay across on the bow is skipped.
            bool first = _fromTheString && _age <= deltaTime;
            Vector3 from = first ? transform.position : Head;
            float distance = _velocity.magnitude * deltaTime;
            if (Sweep(from, direction, distance + (first ? Length : 0.0f), _ignore, out RaycastHit hit))
            {
                var landing = new Landing { Point = hit.point };
                if (!Cosmetic)
                {
                    Strike(hit.collider, _damage, from, _penetration, _striker, hit.point, Burning, Blunt, _fullDraw, out landing.InSomeone, out landing.Killed, out landing.Head);
                }
                Stick(hit.point, direction, hit.collider);
                if (!Cosmetic && _fromTheString)
                {
                    Landed?.Invoke(landing);
                }
                return;
            }
            transform.position += direction * distance;
        }

        private static bool Sweep(Vector3 from, Vector3 direction, float distance, Collider[] ignore, out RaycastHit nearest)
        {
            RaycastHit[] hits = Hits;
            int count = Physics.SphereCastNonAlloc(from, ArcheryRules.Radius, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            if (count >= hits.Length)
            {
                // A sweep that starts inside the archer overlaps every collider of their body at once (a ragdoll's limbs, the controller): more
                // than the buffer holds, and the one hit that matters, far down the line, can be the one dropped. Ask for all of them.
                hits = Physics.SphereCastAll(from, ArcheryRules.Radius, direction, distance, ~0, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            nearest = default;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.isTrigger || hits[i].distance >= best || (ignore != null && System.Array.IndexOf(ignore, c) >= 0))
                {
                    continue;
                }
                best = hits[i].distance;
                nearest = hits[i];
                found = true;
            }
            if (found && best <= 0.0f)
            {
                nearest.point = from;   // touching it from the start: Unity says the world's origin for where
                nearest.normal = -direction;
            }
            return found;
        }

        /// <summary>
        /// The blow: physical (armour stops a share, a guard can turn it), a short stagger, Firearm Damage already in <paramref name="damage"/>;
        /// <paramref name="burning"/>, its fire after it; <paramref name="blunt"/> (a pebble), no blood. Says whether it was someone, and whether
        /// that killed them.
        /// </summary>
        private static void Strike(Collider what, float damage, Vector3 from, float penetration, GameObject striker, Vector3 point, bool burning,
            bool blunt, bool fullDraw, out bool someone, out bool killed, out bool head)
        {
            someone = false;
            killed = false;
            head = false;
            IDamageable target = what.GetComponentInParent<IDamageable>();
            if (target == null || (!target.IsAlive && !Dismemberer.TakesCorpseHits(target)))   // a corpse can still be taken apart (docs/DISMEMBERMENT.md)
            {
                return;
            }
            someone = target.IsAlive;
            head = !blunt && Headshot.Is(target, from, point - from);
            using (new DamageContext.BloodlessScope(blunt || DamageContext.Bloodless))
            using (DamageContext.Critically(head))
            using (DamageContext.GuardBreaking(head && fullDraw))
            {
                DamageContext.Strike(target, damage * (head ? Headshot.Multiplier : 1.0f), from, CombatTuning.HitstunSeconds * 0.5f, DamageKind.Physical, penetration, point, striker);
            }
            killed = someone && !target.IsAlive;
            if (burning)
            {
                FireEnhancementAbility.Burn(target, point, striker);
            }
        }

        /// <summary>Head in past the surface, pointing the way it came, riding whatever it hit (a pebble drops off it instead).</summary>
        private void Stick(Vector3 point, Vector3 direction, Collider what)
        {
            bool character = what.GetComponentInParent<IDamageable>() != null;
            if (Blunt)
            {
                Drop(point, direction, character);
                return;
            }
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position = point + direction * (ArcheryRules.EmbedMetres - Length);
            transform.SetParent(what.transform, true);
            StuckTo = what.transform;
            CurrentPhase = Phase.Stuck;
            StuckSecondsRemaining = character ? ArcheryRules.CharacterStickSeconds : ArcheryRules.WorldStickSeconds;
            if (_trail != null)
            {
                _trail.emitting = false;
            }
            ArcherySounds.PlayImpact(point, character);
            if (Burning && !Cosmetic)
            {
                FireScene.Ignite(point, CityX.World.FireRules.SparkIgniteRadius, true, _striker);   // lights gasoline where it lands
            }
        }

        /// <summary>
        /// A pebble off what it hit: a small loose stone, knocked back off it and falling, bouncing and rolling on (the physics' own, its
        /// shooter's body left out), gone after <see cref="DroppedSeconds"/>.
        /// </summary>
        private void Drop(Vector3 point, Vector3 direction, bool character)
        {
            transform.position = point - direction * Length;
            CurrentPhase = Phase.Dropped;
            StuckSecondsRemaining = DroppedSeconds;
            if (_trail != null)
            {
                _trail.emitting = false;
            }
            var body = gameObject.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            body.linearVelocity = -direction * 2.5f + Vector3.up * 1.5f;
            body.angularVelocity = Random.insideUnitSphere * 20.0f;
            if (_bounce == null)
            {
                _bounce = new PhysicsMaterial("Pebble") { bounciness = 0.4f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.6f };
            }
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                c.enabled = true;
                c.sharedMaterial = _bounce;
                if (_ignore == null)
                {
                    continue;
                }
                foreach (Collider own in _ignore)
                {
                    if (own != null)
                    {
                        Physics.IgnoreCollision(c, own);
                    }
                }
            }
            ArcherySounds.PlayImpact(point, character, blunt: true);
        }

        private void Age(float deltaTime)
        {
            _stuckFor += deltaTime;
            StuckSecondsRemaining -= deltaTime;
            if (StuckSecondsRemaining <= 0.0f || (StuckTo == null && CurrentPhase != Phase.Dropped))
            {
                Destroy(gameObject);
            }
        }
    }
}
