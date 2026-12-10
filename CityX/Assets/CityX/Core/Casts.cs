using UnityEngine;

namespace CityX.Core
{
    /// <summary>
    /// EVERYTHING A LINE OR A SWEEP THROUGH THE WORLD MEETS, HOWEVER MUCH THAT IS: <see cref="Overlaps"/>' rule for the casts. Unity's
    /// NonAlloc casts fill a list of a fixed length in no order and say nothing of what did not fit, so the nearest thing, or the one
    /// wall among a crowd's limbs, may be among what was left out: a line a metre long through bodies pressed together crosses dozens
    /// of their parts, and a swordsman's blade went through a wall behind them (SwordsmenAtAWallPlayTests, 2026-12-10). A full list is
    /// asked for again with room for twice as much. The arguments are Unity's own, in Unity's order, the list by ref.
    /// </summary>
    public static class Casts
    {
        public static int Ray(Vector3 origin, Vector3 direction, ref RaycastHit[] found, float distance, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.RaycastNonAlloc(origin, direction, found, distance, layers, triggers)) == found.Length)
            {
                found = new RaycastHit[found.Length * 2];
            }
            return count;
        }

        public static int Sphere(Vector3 origin, float radius, Vector3 direction, ref RaycastHit[] found, float distance, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.SphereCastNonAlloc(origin, radius, direction, found, distance, layers, triggers)) == found.Length)
            {
                found = new RaycastHit[found.Length * 2];
            }
            return count;
        }

        public static int Capsule(Vector3 from, Vector3 to, float radius, Vector3 direction, ref RaycastHit[] found, float distance, int layers = ~0,
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.CapsuleCastNonAlloc(from, to, radius, direction, found, distance, layers, triggers)) == found.Length)
            {
                found = new RaycastHit[found.Length * 2];
            }
            return count;
        }

        public static int Box(Vector3 centre, Vector3 halfExtents, Vector3 direction, ref RaycastHit[] found, Quaternion turned, float distance,
            int layers = ~0, QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore)
        {
            int count;
            while ((count = Physics.BoxCastNonAlloc(centre, halfExtents, direction, found, turned, distance, layers, triggers)) == found.Length)
            {
                found = new RaycastHit[found.Length * 2];
            }
            return count;
        }
    }
}
