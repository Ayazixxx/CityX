using System.Runtime.CompilerServices;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A SHOT IN THE HEAD is a critical hit (owner, 2026-10-14: "headshots should be critical hits doing more damage"; of how much, 2026-12-15:
    /// "you figure it out"; docs/FIREARMS.md). A player's bullet, laser or arrow whose line goes through a body's head does
    /// <see cref="Multiplier"/> times its damage and shows gold. Not a shotgun's pellets, and not an enemy's shots: theirs scatter by a roll, and
    /// losing half as much health again to a roll is not a fair fight.
    ///
    /// The head is where it is drawn: a sphere round the head bone, as the body's own mesh and hair have it. A body's capsule is narrower than
    /// its head (0.26 m against 0.35), so a trace against colliders alone let nearly half of what is seen of a head be shot through
    /// (<see cref="TryTrace"/> stops a shot on it).
    /// </summary>
    public static class Headshot
    {
        /// <summary>
        /// Half as much again: it saves a shot or two on an unarmoured body (a Glock's five become four) and never makes one shot of a fight the
        /// owner wants to last. The strongest in shooters (Counter-Strike's four times) are for rounds of one life.
        /// </summary>
        public const float Multiplier = 1.5f;

        /// <summary>How far off a shot's line a body's capsule may be with its head still on the line: what the head has over the capsule, and a lean.</summary>
        private const float LookBesideMetres = 0.3f;

        private static RaycastHit[] _near = new RaycastHit[32];

        private static readonly ConditionalWeakTable<Component, Transform> Heads = new ConditionalWeakTable<Component, Transform>();

        /// <summary>Where a body's head is and how big, if it has one a shot can be told to hit (a body on the game's own rig).</summary>
        public static bool TryHead(IDamageable body, out Vector3 centre, out float radius)
        {
            centre = default;
            radius = 0.0f;
            if (!(body is Component component) || component == null)
            {
                return false;
            }
            if (!Heads.TryGetValue(component, out Transform head))
            {
                head = CityX.Core.TransformSearch.FindDeep(component.transform, "head");
                if (head == null)
                {
                    return false;   // (not kept: a body may get its rig after this)
                }
                Heads.Add(component, head);
            }
            if (head == null)
            {
                Heads.Remove(component);
                return false;
            }
            centre = head.position;
            radius = FusedBodyShape.HeadRadius * Mathf.Abs(head.lossyScale.y);
            return true;
        }

        /// <summary>Whether a shot from <paramref name="from"/> along <paramref name="direction"/> goes through <paramref name="body"/>'s head.</summary>
        public static bool Is(IDamageable body, Vector3 from, Vector3 direction)
        {
            return body != null && body.IsAlive && TryHead(body, out Vector3 centre, out float radius) && Meets(from, direction, centre, radius, out _);
        }

        /// <summary>The distance along a line at which it enters a sphere; false where it passes it by or the sphere is behind.</summary>
        public static bool Meets(Vector3 from, Vector3 direction, Vector3 centre, float radius, out float distance)
        {
            distance = 0.0f;
            if (direction.sqrMagnitude < 1e-8f)
            {
                return false;
            }
            direction.Normalize();
            Vector3 to = centre - from;
            float along = Vector3.Dot(to, direction);
            float beside = to.sqrMagnitude - along * along;
            if (along <= 0.0f || beside > radius * radius)
            {
                return false;
            }
            distance = Mathf.Max(0.0f, along - Mathf.Sqrt(radius * radius - beside));
            return true;
        }

        /// <summary>
        /// The nearest living head on a shot's line within <paramref name="reach"/>, not <paramref name="shooter"/>'s own, as a hit on its body's
        /// collider at the head's surface.
        /// </summary>
        public static bool TryTrace(Vector3 from, Vector3 direction, float reach, LayerMask layers, GameObject shooter, out RaycastHit hit)
        {
            hit = default;
            float nearest = reach;
            bool found = false;
            int count = CityX.Core.Casts.Sphere(from, LookBesideMetres, direction, ref _near, reach, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable body = _near[i].collider.GetComponentInParent<IDamageable>();
                if (body == null || !body.IsAlive || (shooter != null && ((Component)body).transform.IsChildOf(shooter.transform))
                    || !TryHead(body, out Vector3 centre, out float radius) || !Meets(from, direction, centre, radius, out float distance) || distance >= nearest)
                {
                    continue;
                }
                nearest = distance;
                hit = _near[i];
                hit.distance = distance;
                hit.point = from + direction.normalized * distance;
                hit.normal = (hit.point - centre).normalized;
                found = true;
            }
            return found;
        }
    }
}
