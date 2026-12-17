using System;
using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// WHAT IS HEARD AND SEEN IN THE STREET (docs/HOBO.md): every gun fired on this machine or by another player's copy here, and every hobo shot or
    /// struck, wherever he is run, so an NPC run by any machine takes notice of what any player does. A crossbow is quiet and is not told.
    /// </summary>
    public static class StreetNews
    {
        /// <summary>A gunshot from here, by this body (null if not known).</summary>
        public static event Action<Vector3, GameObject> ShotHeard;

        /// <summary>A hobo was hurt: him, who did it (null if not known), and whether with a gun.</summary>
        public static event Action<GameObject, GameObject, bool> HoboHurt;

        /// <summary>A shot this long ago is what a hobo shot on another machine was shot with, seconds; and a striker there stands within this of him, metres.</summary>
        public const float RecentSeconds = 1.5f, StrikerMetres = 6.0f;

        private static GameObject _lastShooter;
        private static float _lastShotAt = float.MinValue;

        public static void TellShot(Vector3 from, GameObject shooter)
        {
            _lastShooter = shooter;
            _lastShotAt = Time.time;
            ShotHeard?.Invoke(from, shooter);
        }

        /// <summary>A hobo hurt. Where it is not known who did it (<paramref name="attacker"/> null), whoever just fired, or the player nearest him, did.</summary>
        public static void TellHoboHurt(GameObject hobo, GameObject attacker, bool byGun)
        {
            if (attacker == null)
            {
                attacker = byGun
                    ? (Time.time - _lastShotAt <= RecentSeconds ? _lastShooter : null)
                    : Opponents.NearestAlive(hobo.transform.position, StrikerMetres) is Component nearest ? nearest.gameObject : null;
            }
            HoboHurt?.Invoke(hobo, attacker, byGun);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            ShotHeard = null;
            HoboHurt = null;
            _lastShooter = null;
            _lastShotAt = float.MinValue;
        }
    }
}
