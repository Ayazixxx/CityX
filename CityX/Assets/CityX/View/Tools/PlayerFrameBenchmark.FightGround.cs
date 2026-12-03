#if CITYX_BENCH
using System.Collections.Generic;
using UnityEngine;

namespace CityX.View
{
    // Where the benchmark's fight stands (PlayerFrameBenchmark.Fights): open, level street near the spawn, the pairs in rows away from one fixed
    // camera that has every one of them in view. Found by rays at the city as it is built, so it needs no street of any one seed.
    public sealed partial class PlayerFrameBenchmark
    {
        /// <summary>The fixed camera: how high over the ground it stands, and how far down it looks.</summary>
        private const float FightEyeHeight = 4.0f, FightLookDownDegrees = 10.0f;

        /// <summary>The first row of pairs this far from the camera; the rows, and the pairs in a row, this far apart, metres.</summary>
        private const float FightFirstRow = 9.0f, FightSpacing = 5.5f;

        private const int FightMostRows = 14;

        /// <summary>Places tried for the camera: rings round the spawn this far apart, metres, and the ways it may look.</summary>
        private const float FightRingStep = 15.0f;

        private const int FightRings = 4, FightWays = 16;

        private sealed class FightGround
        {
            /// <summary>The middle of each pair's ground, nearest the camera first.</summary>
            public readonly List<Vector3> Pairs = new List<Vector3>();

            /// <summary>The ground under the camera: the player waits here, out of the picture.</summary>
            public Vector3 Stand;

            public Vector3 Ahead;

            public Vector3 Eye => Stand + Vector3.up * FightEyeHeight;

            public Quaternion Look => Quaternion.LookRotation(Ahead) * Quaternion.Euler(FightLookDownDegrees, 0.0f, 0.0f);

            /// <summary>Where pair <paramref name="index"/> stands; more pairs than fit share the ground, half a spacing beside.</summary>
            public Vector3 PairAt(int index)
            {
                Vector3 at = Pairs[index % Pairs.Count];
                return at + Vector3.Cross(Vector3.up, Ahead) * (index / Pairs.Count * FightSpacing * 0.5f);
            }
        }

        /// <summary>
        /// The nearest place to <paramref name="from"/> a camera sees <paramref name="pairs"/> pairs' room from, else the one that sees most; null
        /// for none at all.
        /// </summary>
        private static FightGround FindFightGround(Vector3 from, int pairs, Camera camera)
        {
            float acrossPerMetre = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect;
            FightGround best = null;
            for (int ring = 0; ring < FightRings; ring++)
            {
                for (int round = 0; round < (ring == 0 ? 1 : 8); round++)
                {
                    Vector3 near = from + Quaternion.Euler(0.0f, round * 45.0f, 0.0f) * Vector3.forward * (ring * FightRingStep);
                    if (!OpenGround(near, from.y, 3.0f, 0.5f, out Vector3 stand))
                    {
                        continue;
                    }
                    for (int way = 0; way < FightWays; way++)
                    {
                        Vector3 ahead = Quaternion.Euler(0.0f, way * 360.0f / FightWays, 0.0f) * Vector3.forward;
                        FightGround found = LayOut(stand, ahead, pairs, acrossPerMetre);
                        if (best == null || found.Pairs.Count > best.Pairs.Count)
                        {
                            best = found;
                        }
                    }
                    if (best != null && best.Pairs.Count >= pairs)
                    {
                        return best;
                    }
                }
            }
            return best != null && best.Pairs.Count > 0 ? best : null;
        }

        /// <summary>Row by row away from the camera, the middle of each row first: every pair it sees standing on open ground.</summary>
        private static FightGround LayOut(Vector3 stand, Vector3 ahead, int pairs, float acrossPerMetre)
        {
            var ground = new FightGround { Stand = stand, Ahead = ahead };
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            for (int row = 0; row < FightMostRows && ground.Pairs.Count < pairs; row++)
            {
                float away = FightFirstRow + row * FightSpacing;
                int side = Mathf.FloorToInt((away * acrossPerMetre - 1.2f) / FightSpacing);   // as many each side as the camera has in view
                for (int i = 0; i <= side * 2 && ground.Pairs.Count < pairs; i++)
                {
                    float across = ((i + 1) / 2) * (i % 2 == 0 ? -1.0f : 1.0f) * FightSpacing;
                    if (OpenGround(stand + ahead * away + right * across, stand.y, 0.6f + away * 0.12f, 1.6f, out Vector3 at) &&
                        !Physics.Linecast(ground.Eye, at + Vector3.up * 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        ground.Pairs.Add(at);
                    }
                }
            }
            return ground;
        }

        /// <summary>
        /// The near-level ground at <paramref name="at"/>, within <paramref name="tolerance"/> of <paramref name="height"/>, with nothing standing
        /// within <paramref name="room"/> metres each way.
        /// </summary>
        private static bool OpenGround(Vector3 at, float height, float tolerance, float room, out Vector3 ground)
        {
            ground = at;
            var from = new Vector3(at.x, height + tolerance + 3.0f, at.z);
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 2.0f * tolerance + 4.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.normal.y < 0.97f || hit.rigidbody != null || Mathf.Abs(hit.point.y - height) > tolerance)
            {
                return false;
            }
            ground = hit.point;
            return !Physics.CheckBox(ground + Vector3.up * 1.6f, new Vector3(room, 1.1f, room), Quaternion.identity, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }
    }
}
#endif
