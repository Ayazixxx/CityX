using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a chain of bones hung from one of the body's own needs, whatever hangs on it (a cape's hanging part, a lizard person's tail): where
    /// its bones sit at rest, their bind poses, and the spring that swings it. Pure, so it is tested without a scene.
    /// </summary>
    public static class HangingChain
    {
        /// <summary>
        /// Each chain bone's place in its parent's space at rest (the first's in the anchor bone's, each next one's in the one before's), turned
        /// as the anchor is: <paramref name="anchorBind"/> is the anchor's bind pose (body space to its own).
        /// </summary>
        public static Vector3[] LocalPositions(Vector3[] chainPoints, Matrix4x4 anchorBind)
        {
            var local = new Vector3[chainPoints.Length];
            Vector3 parent = Vector3.zero;
            for (int k = 0; k < chainPoints.Length; k++)
            {
                Vector3 inAnchor = anchorBind.MultiplyPoint3x4(chainPoints[k]);
                local[k] = inAnchor - parent;
                parent = inAnchor;
            }
            return local;
        }

        /// <summary>Each chain bone's bind pose: the anchor's, moved to the bone (the bones lie turned as the anchor does at rest).</summary>
        public static Matrix4x4[] Bindposes(Vector3[] chainPoints, Matrix4x4 anchorBind)
        {
            var binds = new Matrix4x4[chainPoints.Length];
            for (int k = 0; k < chainPoints.Length; k++)
            {
                binds[k] = Matrix4x4.Translate(-anchorBind.MultiplyPoint3x4(chainPoints[k])) * anchorBind;
            }
            return binds;
        }

        /// <summary>
        /// A damped spring, one step (semi-implicit, steady at a frame of a twentieth of a second): <paramref name="frequency"/> is its own
        /// swings a second, <paramref name="damping"/> how much it is held back (1: no overshoot).
        /// </summary>
        public static void Spring(ref float value, ref float rate, float target, float frequency, float damping, float dt)
        {
            float w = 2.0f * Mathf.PI * frequency;
            rate += (w * w * (target - value) - 2.0f * damping * w * rate) * dt;
            value += rate * dt;
        }
    }
}
