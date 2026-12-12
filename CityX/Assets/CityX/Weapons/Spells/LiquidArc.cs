using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE PATH OF A SPRAYED LIQUID (docs/STAFFS.md): a thing thrown. It leaves the nozzle at its speed along the aim and falls by its share
    /// of gravity, so aimed up it rises and comes down again, and it ends where it first meets the world. Followed in equal steps of time.
    /// The jet that is drawn (<see cref="LiquidJet"/>) and, for a liquid that is lobbed, who it hits and where it lands
    /// (<see cref="LiquidJetCaster"/>) go by the same path: what is seen is what burns.
    /// </summary>
    public static class LiquidArc
    {
        private static RaycastHit[] HitBuffer = new RaycastHit[16];

        /// <summary>
        /// Where the liquid is <paramref name="seconds"/> after it left <paramref name="from"/> at <paramref name="velocity"/>, falling by
        /// <paramref name="gravity"/> (metres a second, each second), and how it is moving there.
        /// </summary>
        public static Vector3 At(Vector3 from, Vector3 velocity, float gravity, float seconds, out Vector3 flow)
        {
            flow = velocity + Vector3.down * (gravity * seconds);
            return from + velocity * seconds + Vector3.down * (0.5f * gravity * seconds * seconds);
        }

        /// <summary>
        /// Follows the path for <paramref name="seconds"/> in as many steps as <paramref name="points"/> has room for, until it meets the
        /// world (nothing of <paramref name="self"/>, no trigger). The steps are equal in time, or with <paramref name="bunch"/> over 1
        /// shorter near the nozzle (<see cref="TimeShare"/>). Fills <paramref name="points"/> and <paramref name="flows"/> (every one
        /// past the end is the end) and gives the number of the last: where it landed, if <paramref name="lands"/>, on
        /// <paramref name="landedOn"/>, a surface facing <paramref name="normal"/>, <paramref name="flight"/> seconds from the nozzle.
        /// </summary>
        public static int Trace(Vector3 from, Vector3 direction, float speed, float gravityShare, float seconds, float bunch, Transform self,
            Vector3[] points, Vector3[] flows, out bool lands, out Vector3 normal, out Collider landedOn, out float flight)
        {
            int steps = points.Length - 1;
            Vector3 velocity = direction.normalized * speed;
            float gravity = Physics.gravity.magnitude * gravityShare;
            lands = false;
            normal = Vector3.up;
            landedOn = null;
            flight = seconds;
            points[0] = from;
            flows[0] = velocity;
            for (int i = 1; i <= steps; i++)
            {
                float before = seconds * TimeShare(i - 1, steps, bunch), now = seconds * TimeShare(i, steps, bunch);
                points[i] = At(from, velocity, gravity, now, out flows[i]);
                if (!Hits(points[i - 1], points[i], self, out Vector3 point, out normal, out landedOn))
                {
                    continue;
                }
                float step = Vector3.Distance(points[i - 1], points[i]);
                flight = Mathf.Lerp(before, now, step > 1e-5f ? Vector3.Distance(points[i - 1], point) / step : 0.0f);
                lands = true;
                for (int j = i; j <= steps; j++)
                {
                    points[j] = point;
                    flows[j] = flows[i];
                }
                return i;
            }
            return steps;
        }

        /// <summary>
        /// The share of the whole flight's time at which step <paramref name="step"/> of <paramref name="steps"/> stands: even with a
        /// <paramref name="bunch"/> of 1, and the more of them near the nozzle the higher it is (2: a quarter of the steps cover the first
        /// sixteenth of the time), for a liquid whose core is short and needs its rings close.
        /// </summary>
        public static float TimeShare(int step, int steps, float bunch)
        {
            float share = step / (float)steps;
            return bunch > 1.0f ? Mathf.Pow(share, bunch) : share;
        }

        /// <summary>The first thing between <paramref name="a"/> and <paramref name="b"/> that is not <paramref name="self"/>'s or a trigger.</summary>
        private static bool Hits(Vector3 a, Vector3 b, Transform self, out Vector3 point, out Vector3 normal, out Collider what)
        {
            Vector3 step = b - a;
            float length = step.magnitude;
            point = b;
            normal = Vector3.up;
            what = null;
            if (length < 1e-4f)
            {
                return false;
            }
            int count = CityX.Core.Casts.Ray(a, step / length, ref HitBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (hit.collider == null || (self != null && hit.collider.transform.IsChildOf(self)) || hit.distance >= best)
                {
                    continue;
                }
                best = hit.distance;
                point = hit.point;
                normal = hit.normal;
                what = hit.collider;
            }
            return what != null;
        }
    }
}
