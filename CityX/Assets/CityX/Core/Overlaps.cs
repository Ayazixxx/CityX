using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// EVERYTHING A PHYSICS QUERY TOUCHES, HOWEVER MUCH THAT IS. Unity's NonAlloc queries fill a list of a fixed length and say nothing of
    /// what did not fit, and which things fit is no one's choice: with gore lying round a rocket launcher the first 32 things in reach of
    /// its back-blast were all gore, and whoever stood behind was never looked at; a blade swung in a crowd is the same. A full list is
    /// asked for again with room for twice as much, so the caller's list grows to what its place needs and no garbage is made after.
    ///
    /// Each caller keeps its own list (handed in by ref): what it does with a thing found may ask a query of its own.
    /// </summary>
    public static class Overlaps
    {
        /// <summary>The colliders touching a sphere, into <paramref name="found"/> (grown if it must be): how many.</summary>
        public static int Sphere(Vector3 centre, float radius, ref Collider[] found, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(centre, radius, found, layers, triggers)) == found.Length)
            {
                found = new Collider[found.Length * 2];
            }
            return count;
        }

        /// <summary>The colliders touching a capsule, into <paramref name="found"/> (grown if it must be): how many.</summary>
        public static int Capsule(Vector3 from, Vector3 to, float radius, ref Collider[] found, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.OverlapCapsuleNonAlloc(from, to, radius, found, layers, triggers)) == found.Length)
            {
                found = new Collider[found.Length * 2];
            }
            return count;
        }

        /// <summary>The same, with the arguments in Unity's own order (the list before the box's turn).</summary>
        public static int Box(Vector3 centre, Vector3 halfExtents, ref Collider[] found, Quaternion turned, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            return Box(centre, halfExtents, turned, ref found, layers, triggers);
        }

        /// <summary>The colliders touching a box, into <paramref name="found"/> (grown if it must be): how many.</summary>
        public static int Box(Vector3 centre, Vector3 halfExtents, Quaternion turned, ref Collider[] found, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.OverlapBoxNonAlloc(centre, halfExtents, found, turned, layers, triggers)) == found.Length)
            {
                found = new Collider[found.Length * 2];
            }
            return count;
        }
    }
}
