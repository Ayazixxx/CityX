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

        /// <summary>
        /// How far along the line each bullet (each pellet, in the pattern's order) went before it stopped on the shooter's screen, metres from
        /// <see cref="From"/>; null when not known. A copy ends its tracers there instead of tracing for itself (owner, 2026-11-27: bullet trails
        /// "synced up in the same spots in multiplayer"): traced again on another screen, a shot that hit a player went on through where that
        /// player's copy was not, and ended on the wall behind.
        /// </summary>
        public float[] Lengths;

        /// <summary>The most bullets one shot's lengths are heard for (a shotgun's pattern has fewer).</summary>
        public const int MostLengths = 32;

        /// <summary>The most a shot's start may lie from the shooter's body (the camera stands about 5 m behind; a giant's further).</summary>
        public const float MaxFromBodyMetres = 40.0f;

        public static GunShotPath Along(bool leftHand, Vector3 from, Vector3 direction, bool aiming, float[] lengths = null) => new GunShotPath
        {
            LeftHand = leftHand,
            Known = true,
            From = from,
            Direction = direction.normalized,
            Aiming = aiming,
            Lengths = lengths,
        };

        /// <summary>Where the given bullet's tracer ends along <paramref name="along"/>, when the shooter said; at most <paramref name="range"/> away.</summary>
        public bool TryEnd(int bullet, Vector3 along, float range, out Vector3 end)
        {
            bool known = Lengths != null && bullet < Lengths.Length;
            end = known ? From + along * Mathf.Clamp(Lengths[bullet], 0.0f, range) : From;
            return known;
        }

        /// <summary>Lengths heard from the wire are ones to use: none, or a few finite ones (garbled ones are dropped, and the copy traces).</summary>
        public static float[] SaneLengths(float[] lengths)
        {
            if (lengths == null || lengths.Length == 0 || lengths.Length > MostLengths)
            {
                return null;
            }
            foreach (float length in lengths)
            {
                if (float.IsNaN(length) || float.IsInfinity(length) || length < 0.0f)
                {
                    return null;
                }
            }
            return lengths;
        }

        /// <summary>A path heard from the wire is one to draw: finite, a real direction, starting near the body that shot it.</summary>
        public static bool Sane(Vector3 from, Vector3 direction, Vector3 body)
        {
            return WireChecks.Finite(from) && WireChecks.Finite(direction) && direction.sqrMagnitude > 0.25f && direction.sqrMagnitude < 4.0f
                && (from - body).sqrMagnitude <= MaxFromBodyMetres * MaxFromBodyMetres;
        }
    }
}
