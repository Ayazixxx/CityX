using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The players' bodies an enemy can go for: this machine's own player, and in a session every other player's copy here too (an enemy is
    /// run by one machine and fights everyone near it; a hit on a copy goes to its owner, NetworkedDamage). A player's body is the one with an
    /// input reader -- switched on for this machine's own, switched off on a copy, which a network identity marks. An enemy built on the
    /// player's body has no reader, and a test's body with its reader switched off and no network is no one's.
    ///
    /// Each reader joins as it wakes and leaves as it goes (PlayerInputReader): looked for in the whole scene, it was a third of a millisecond each
    /// time, for every enemy, about once a second, and enemies that came into the world together all looked on the same frame.
    /// </summary>
    public static class PlayerBodies
    {
        /// <summary>How many searches have run (for tests: an enemy asks about once a second, not every frame).</summary>
        public static int Searches { get; private set; }

        private static readonly List<PlayerInputReader> Readers = new List<PlayerInputReader>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetEveryone()
        {
            Readers.Clear();
        }

        public static void Join(PlayerInputReader reader)
        {
            if (!Readers.Contains(reader))
            {
                Readers.Add(reader);
            }
        }

        public static void Leave(PlayerInputReader reader)
        {
            Readers.Remove(reader);
        }

        /// <summary>Every player's reader here, woken and not destroyed (LocalPlayerBody looks through them for this machine's own too). To be read, not kept or changed.</summary>
        public static List<PlayerInputReader> Everyone()
        {
            if (!Application.isPlaying)
            {
                Readers.Clear();   // nothing wakes in the editor at rest (its own tests): looked for, as ever
                Readers.AddRange(Object.FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None));
            }
            return Readers;
        }

        /// <summary>
        /// Whether any player's body (<paramref name="copiesOnly"/>: any other player's) is within <paramref name="reach"/> metres of <paramref name="from"/>.
        /// </summary>
        public static bool AnyWithin(Vector3 from, float reach, bool copiesOnly = false)
        {
            foreach (PlayerInputReader reader in Everyone())
            {
                if (reader != null && !(copiesOnly && reader.enabled) && (reader.transform.position - from).sqrMagnitude <= reach * reach && IsPlayer(reader))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether any living player's body, this machine's own or a copy, has its feet where <paramref name="there"/> says.</summary>
        public static bool AnyAliveAt(System.Predicate<Vector3> there)
        {
            foreach (PlayerInputReader reader in Everyone())
            {
                if (reader != null && there(reader.transform.position) && IsPlayer(reader)
                    && !(reader.TryGetComponent(out PlayerVitals vitals) && !vitals.IsAlive))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The nearest living player's body within <paramref name="reach"/> metres of <paramref name="from"/> that is not hidden from there, or null; with
        /// <paramref name="only"/>, the nearest it says yes to.
        /// </summary>
        public static PlayerVitals NearestAlive(Vector3 from, float reach, System.Predicate<IOpponent> only = null)
        {
            Searches++;
            PlayerVitals best = null;
            float nearest = reach;
            foreach (PlayerInputReader reader in Everyone())
            {
                if (reader == null || !IsPlayer(reader))
                {
                    continue;
                }
                var vitals = reader.GetComponent<PlayerVitals>();
                if (vitals == null || !vitals.IsAlive || vitals.IsHiddenFrom(from))
                {
                    continue;
                }
                float distance = Vector3.Distance(from, vitals.transform.position);
                if (distance < nearest && (only == null || only(vitals)))
                {
                    nearest = distance;
                    best = vitals;
                }
            }
            return best;
        }

        /// <summary>This machine's own player's body (the one whose input reader is on), or null.</summary>
        public static PlayerVitals Local()
        {
            foreach (PlayerInputReader reader in Everyone())
            {
                if (reader != null && reader.isActiveAndEnabled && reader.TryGetComponent(out PlayerVitals vitals))
                {
                    return vitals;
                }
            }
            return null;
        }

        /// <summary>Whether <paramref name="body"/> is a player's, this machine's own or another player's copy.</summary>
        public static bool IsPlayer(GameObject body)
        {
            var reader = body != null ? body.GetComponent<PlayerInputReader>() : null;
            return reader != null && IsPlayer(reader);
        }

        /// <summary>Whether <paramref name="body"/> is another player's copy here: a player's body in a session that this machine does not play.</summary>
        public static bool IsCopy(GameObject body)
        {
            var reader = body != null ? body.GetComponent<PlayerInputReader>() : null;
            return reader != null && !reader.enabled && IsPlayer(reader);
        }

        private static bool IsPlayer(PlayerInputReader reader)
        {
            if (!reader.gameObject.activeInHierarchy)
            {
                return false;
            }
            if (reader.enabled)
            {
                return true;
            }
            var identity = reader.GetComponent<NetworkedPlayerIdentity>();
            return identity != null && identity.NetworkObject != null && identity.IsSpawned;
        }
    }
}
