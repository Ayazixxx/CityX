using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Which way a shot went, as the shooter's machine traced it: from where (the shooter's camera, or an enemy's eye) and along which line,
    /// with its spread already in, and whether the gun was aimed (a shotgun's pattern is tighter aimed). Another player's copy traces the same
    /// line and draws the tracer from its own muzzle to where that line ends, so the shot goes the same way on every screen.
    /// </summary>
    public struct GunShotPath
    {
        /// <summary>The left-hand gun of a pair (docs/DUAL_PISTOLS.md).</summary>
        public bool LeftHand;

        /// <summary>False for a shot heard only by name (GunReload.FireName): it is drawn down the copy's barrel.</summary>
        public bool Known;

        public Vector3 From;

        public Vector3 Direction;

        public bool Aiming;

        /// <summary>The most a shot's start may lie from the shooter's body (the camera stands about 5 m behind; a giant's further).</summary>
        public const float MaxFromBodyMetres = 40.0f;

        public static GunShotPath Along(bool leftHand, Vector3 from, Vector3 direction, bool aiming) => new GunShotPath
        {
            LeftHand = leftHand,
            Known = true,
            From = from,
            Direction = direction.normalized,
            Aiming = aiming,
        };

        /// <summary>A path heard from the wire is one to draw: finite, a real direction, starting near the body that shot it.</summary>
        public static bool Sane(Vector3 from, Vector3 direction, Vector3 body)
        {
            return WireChecks.Finite(from) && WireChecks.Finite(direction) && direction.sqrMagnitude > 0.25f && direction.sqrMagnitude < 4.0f
                && (from - body).sqrMagnitude <= MaxFromBodyMetres * MaxFromBodyMetres;
        }
    }
}
