using System;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHERE A LIMP BODY IS. Limp (thrown down, dead, on the rope), its root stands still where it went limp and only the bones go on
    /// (docs/GRAPPLE_RAGDOLL.md). Whoever draws, follows or aims at a body asks here, and gets its torso while it is limp.
    /// </summary>
    public sealed partial class Ragdoll
    {
        /// <summary>The body is about to be thrown about: what held it (a wall, a ladder, a vault) lets go. The Animator still has it.</summary>
        public event Action WentLimp;

        /// <summary>The torso of <paramref name="body"/> while it is limp, here or on its owner's machine; false on its feet, or with no ragdoll.</summary>
        public static bool TryLimpTorso(Component body, out Vector3 torso)
        {
            if (body != null && body.TryGetComponent(out Ragdoll ragdoll) && (ragdoll.IsLimp || ragdoll.IsMirrored) && ragdoll.Torso != null)
            {
                torso = ragdoll.Torso.transform.position;
                return true;
            }
            torso = default;
            return false;
        }

        /// <summary>Where <paramref name="body"/> is: its root, or its torso while it is limp.</summary>
        public static Vector3 PlaceOf(Transform body) => TryLimpTorso(body, out Vector3 torso) ? torso : body.position;

        /// <summary>
        /// Made whole again where it lies: the root is brought from where the body was hit to the ground under its torso, as getting up does.
        /// Left where it was, a body shot off a roof came back to life in the air up there and fell again.
        /// </summary>
        private void OnRevived()
        {
            if (_limp && !IsStandingUp && !IsRecovering && Torso != null)
            {
                Vector3 lies = Torso.transform.position;
                float ground = GroundBelow(lies);
                if (lies.y - ground < GroundReach)   // (further down than that there is none: it stays where it has fallen to)
                {
                    lies.y = ground;
                }
                SetKinematic(true);
                transform.SetPositionAndRotation(lies, Quaternion.Euler(0.0f, transform.eulerAngles.y, 0.0f));
                Physics.SyncTransforms();
            }
            Deactivate();
        }
    }
}
