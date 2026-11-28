using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A SWING LOCKS ONTO WHOEVER IS RIGHT THERE (owner, 2026-11-28: "make it so melee locks onto an opponent when there is one close by (really
    /// closeby like within distance from the swing so theres no accidental lock ons), even when tab isnt pressed. make it so it locks onto the closest
    /// target to you ... so if you run at someone and start swinging. you dont just start swinging passed them and moving passed where they are stood.
    /// kind of like gta's melee combat lock on system"). The nearest living body (anything that can be hurt) whose nearest point is within the
    /// swing's reach of the striker, and not walled off from it, nor on its side (its own summons). The camera is left alone: only the swing and
    /// the body turn to it.
    /// </summary>
    public static class MeleeLock
    {
        /// <summary>How far a body's arm puts the weapon out from its middle, as a share of its height (2.6 m: 0.9 m).</summary>
        public const float ArmShare = 0.35f;

        /// <summary>A body this much further than the weapon reaches is still taken (it steps in as it swings), metres on a body of the usual size.</summary>
        public const float Margin = 0.3f;

        /// <summary>A swing held on a body stops carrying the striker toward it this near, middle to middle, metres on a body of the usual size.</summary>
        public const float StandOffMetres = 1.6f;

        /// <summary>How far a swing with a weapon <paramref name="weaponMetres"/> long locks on, for a striker <paramref name="height"/> tall.</summary>
        public static float Reach(float weaponMetres, float height) => height * ArmShare + weaponMetres + Margin * height / BodyRig.StandingHeight;

        /// <summary>The nearest living body within <paramref name="reach"/> of <paramref name="striker"/>'s middle at <paramref name="origin"/>; null for none.</summary>
        public static Transform Nearest(GameObject striker, Vector3 origin, float reach, LayerMask layers)
        {
            Transform best = null;
            float nearest = reach;
            foreach (Collider collider in Physics.OverlapSphere(origin, reach, layers, QueryTriggerInteraction.Ignore))
            {
                var target = collider.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !(target is Component body) || body.transform.IsChildOf(striker.transform)
                    || Opponents.SameSide(striker, target) || target is UniqueNpc)   // (a story character, the old guy, is nobody to fight)
                {
                    continue;
                }
                Vector3 at = collider.ClosestPoint(origin);
                Vector3 flat = at - origin;
                flat.y = 0.0f;
                float distance = flat.magnitude;
                if (distance < nearest && !BlowPath.IsWalled(origin, at, striker.transform))
                {
                    nearest = distance;
                    best = body.transform;
                }
            }
            return best;
        }

        /// <summary>Whether <paramref name="body"/> is still there and alive to hold a swing on.</summary>
        public static bool Alive(Transform body) => body != null && body.GetComponent<IDamageable>() is IDamageable target && target.IsAlive;

        /// <summary>The yaw from <paramref name="from"/> to <paramref name="target"/>, degrees.</summary>
        public static float YawTo(Vector3 from, Transform target)
        {
            Vector3 toward = target.position - from;
            return Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
        }
    }
}
