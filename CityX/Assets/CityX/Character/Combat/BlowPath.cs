using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a blow does not go through. A fist, a blade and a spell's burst find who is in reach by a volume, which knows nothing of what stands
    /// in it: a body on the other side of a wall, a closed door or a parked car is in reach of it all the same.
    /// </summary>
    public static class BlowPath
    {
        /// <summary>The last of the way to the target is not looked at, metres: its own surface is where the way ends.</summary>
        public const float EndSkinMetres = 0.05f;

        /// <summary>How high a standing body's chest is above its feet, metres: where a blow is looked at from, and to.</summary>
        public const float ChestMetres = 1.6f;

        /// <summary>
        /// Whether something solid stands between <paramref name="from"/> (the chest of the body striking) and <paramref name="to"/> (the
        /// point on the body struck). Bodies do not count, nor do loose things (BloodSplats.Surface's rule), nor anything of
        /// <paramref name="attacker"/>'s own.
        /// </summary>
        public static bool IsWalled(Vector3 from, Vector3 to, Transform attacker)
        {
            Vector3 way = to - from;
            float distance = way.magnitude;
            return distance > EndSkinMetres && BloodSplats.Surface(from, way / distance, distance - EndSkinMetres, attacker, out _);
        }

        /// <summary>
        /// Whether a burst at <paramref name="from"/> is walled off from <paramref name="body"/>: from the nearest of it and from its middle, so
        /// a kerb or a rise in the ground that hides only its feet shelters nobody.
        /// </summary>
        public static bool IsWalledFromBurst(Vector3 from, Collider body, Transform attacker) =>
            IsWalled(from, body.ClosestPoint(from), attacker) && IsWalled(from, body.bounds.center, attacker);

        /// <summary>How far before a wall a shot starts whose hand or staff reaches through it, metres.</summary>
        private const float ClearOfAWallMetres = 0.2f;

        /// <summary>
        /// Where a shot or a throw leaving <paramref name="hand"/> starts: an arm or a staff held out at a wall has its end on the wall's far side,
        /// and what leaves it starts on the near one, on the way there from <paramref name="chest"/>.
        /// </summary>
        public static Vector3 OnThisSideOfAWall(Vector3 chest, Vector3 hand, Transform shooter)
        {
            Vector3 way = hand - chest;
            float reach = way.magnitude;
            return reach > 0.01f && BloodSplats.Surface(chest, way / reach, reach, shooter, out RaycastHit wall)
                ? chest + way * (Mathf.Max(0.0f, wall.distance - ClearOfAWallMetres) / reach)
                : hand;
        }
    }
}
