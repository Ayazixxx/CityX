using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A BODY'S GRENADES AS OTHER PLAYERS SEE THEM (docs/GRENADE.md, docs/MULTIPLAYER_STATE.md): on the player body, the grenade thrown (where
    /// from and how fast: their copy of it flies the same way) and where it went off (their copy goes off there, showing the explosion and
    /// hurting no one: the thrower's machine dealt the blast, and it reaches their bodies through their copies, as every blow does).
    /// </summary>
    public sealed class GrenadeThrower : MonoBehaviour, IReplicatedAbility
    {
        public const string Id = "grenade";

        /// <summary>
        /// The events (<see cref="AbilityEvent.Kind"/>): Thrown (Origin the hand, Direction its way, A its speed, N twice its number, one more for Semtex),
        /// and Exploded (Origin where, N its number).
        /// </summary>
        public const int Thrown = 0;

        public const int Exploded = 1;

        string IReplicatedAbility.AbilityId => Id;

        public event System.Action<AbilityEvent> Fired;

        [Tooltip("What another player's thrown grenade is shown as here. Set by PlayerAbilityWiring.")]
        public GameObject ThrownPrefab;

        [Tooltip("What another player's thrown Semtex is shown as here. Set by PlayerAbilityWiring.")]
        public GameObject StickyPrefab;

        /// <summary>A body's grenades are numbered, over and over: several may burn at once, and each is told where it went off itself.</summary>
        private const int Numbers = 32;

        private readonly ThrownGrenade[] _copies = new ThrownGrenade[Numbers];
        private int _next;

        /// <summary>Whether an explosion's look and sound are made yet: the first body to come in makes them, while the game loads.</summary>
        public static bool ExplosionReady { get; private set; }

        private void Awake()
        {
            if (!ExplosionReady)
            {
                ExplosionReady = true;
                Explosion.Prewarm();
            }
        }

        /// <summary>This body throws a grenade: it flies, and other players are told.</summary>
        public ThrownGrenade Throw(GameObject prefab, Vector3 from, Vector3 velocity)
        {
            ThrownGrenade grenade = ThrownGrenade.Spawn(prefab, from, velocity, gameObject, false);
            if (grenade == null)
            {
                return null;
            }
            int number = _next;
            _next = (_next + 1) % Numbers;
            grenade.Exploded += at => Fired?.Invoke(new AbilityEvent(Exploded, at, Vector3.zero, 0.0f, 0.0f, number));
            // The velocity travels as its way and its speed (an event's direction is no longer than 1.5).
            Fired?.Invoke(new AbilityEvent(Thrown, from, velocity.normalized, velocity.magnitude, 0.0f, number * 2 + (grenade.Sticky ? 1 : 0)));
            return grenade;
        }

        /// <summary>Another player's grenade, on this copy of them: thrown the same way, gone off where theirs did.</summary>
        public void PlayRemote(AbilityEvent evt)
        {
            switch (evt.Kind)
            {
                case Thrown:
                    if (float.IsNaN(evt.A) || evt.A <= 0.0f)
                    {
                        return;
                    }
                    Vector3 velocity = evt.Direction.normalized * Mathf.Min(evt.A, GrenadeRules.ThrowSpeed * 2.0f);
                    bool sticky = (evt.N & 1) != 0 && StickyPrefab != null;
                    _copies[(evt.N >> 1) & (Numbers - 1)] = ThrownGrenade.Spawn(sticky ? StickyPrefab : ThrownPrefab, evt.Origin, velocity, gameObject, true);
                    break;
                case Exploded:
                    int number = evt.N & (Numbers - 1);
                    ThrownGrenade copy = _copies[number];
                    _copies[number] = null;
                    if (copy != null)
                    {
                        copy.GoOff(evt.Origin);
                    }
                    else if (copy is null || !copy.HasExploded)   // (one that went off by itself, the word being late, has been shown; a destroyed one still knows)
                    {
                        Explosion.Show(evt.Origin);
                    }
                    break;
            }
        }
    }
}
