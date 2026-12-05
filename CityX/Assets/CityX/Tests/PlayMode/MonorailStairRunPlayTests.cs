using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A STATION'S STAIRS ARE RUN, UP AND DOWN (StationShape; docs/LAYERED_CITY_PLAN.md). Owner, 2026-12-04: "make sure the staircases
    /// are all traversable, some of those outdoor ones that lead up to the monorail are way too small and you cant run up and down them
    /// properly". The game's own player, by the keyboard, sprints from the ground past a stair's foot up to the platform and back
    /// down again: at a runner's pace, on its feet the whole way, never sent climbing or vaulting a rail, never off the stair.
    /// </summary>
    public sealed class MonorailStairRunPlayTests : ScenePlayerFixture
    {
        /// <summary>The whole way up or down is run no slower than this, metres of the stair a second, turns and all.</summary>
        private const float LeastPace = 3.5f;

        /// <summary>A point of the way is reached within this of it, on the level; the runner is never further than the second from the way.</summary>
        private const float Reached = 0.7f, OffTheWay = 2.2f;

#if UNITY_EDITOR
        /// <summary>The way down a stair, from its head on the platform to its foot: the middle of each flight's and landing's two ends.</summary>
        private static List<Vector3> WayDown(List<StationStair> stair)
        {
            var way = new List<Vector3>();
            foreach (StationStair part in stair)
            {
                way.Add(new Vector3((float)part.From.X, (float)part.FromY, (float)part.From.Y));
                way.Add(new Vector3((float)part.To.X, (float)part.ToY, (float)part.To.Y));
            }
            return way;
        }

        private static float Length(List<Vector3> way)
        {
            float length = 0.0f;
            for (int i = 1; i < way.Count; i++) length += Vector3.Distance(way[i - 1], way[i]);
            return length;
        }

        private static float FromTheWay(List<Vector3> way, Vector3 p)
        {
            float least = float.MaxValue;
            for (int i = 1; i < way.Count; i++)
            {
                Vector3 a = way[i - 1], b = way[i], along = b - a;
                float t = along.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude) : 0.0f;
                Vector3 off = p - (a + along * t);
                least = Mathf.Min(least, new Vector2(off.x, off.z).magnitude + Mathf.Max(0.0f, Mathf.Abs(off.y) - 1.5f));
            }
            return least;
        }

        /// <summary>Sprints along a way, point after point (Shift and W held, the camera turned to the next point), and says what became of it.</summary>
        private IEnumerator Run(List<Vector3> way, string what)
        {
            var climbing = Player.GetComponent<PlayerClimbing>();
            var vaulting = Player.GetComponent<PlayerVaulting>();
            float length = Length(way) + Vector3.Distance(Player.transform.position, way[0]);
            int most = Mathf.CeilToInt((length / LeastPace + 4.0f) / Frame), frames = 0, limp = 0, climbed = 0, vaulted = 0, next = 0;
            float furthest = 0.0f;
            // (The way run begins where the runner stands.)
            var whole = new List<Vector3>(way);
            whole.Insert(0, Player.transform.position);
            Press(Keys.wKey);
            yield return Frames(1);
            Press(Keys.leftShiftKey);
            while (next < way.Count && frames < most)
            {
                Vector3 to = way[next] - Player.transform.position;
                if (new Vector2(to.x, to.z).magnitude < Reached && Mathf.Abs(to.y) < 1.5f)
                {
                    next++;
                    continue;
                }
                LookAlong(to);
                yield return Frames(1);
                frames++;
                limp += IsLimp ? 1 : 0;
                climbed += climbing != null && (climbing.IsClimbing || climbing.IsToppingOut) ? 1 : 0;
                vaulted += vaulting != null && vaulting.IsVaulting ? 1 : 0;
                furthest = Mathf.Max(furthest, FromTheWay(whole, Player.transform.position));
            }
            Release(Keys.leftShiftKey);
            yield return Frames(1);
            Release(Keys.wKey);
            yield return Frames(20);
            float seconds = frames * Frame;
            Debug.Log($"CityX station stair run, {what}: {length:F1} m in {seconds:F1} s ({length / Mathf.Max(0.01f, seconds):F1} m/s), {way.Count} points, "
                + $"limp {limp}, climbing {climbed}, vaulting {vaulted} frames, never further than {furthest:F2} m from the way");
            Assert.AreEqual(way.Count, next, $"{what}: the run stopped {Vector3.Distance(Player.transform.position, way[Mathf.Min(next, way.Count - 1)]):F1} m short of point {next} of "
                + $"{way.Count} after {seconds:F1} s (at {Player.transform.position}, the point {way[Mathf.Min(next, way.Count - 1)]})");
            Assert.AreEqual(0, limp, $"{what}: frames the runner lay limp");
            Assert.AreEqual(0, climbed, $"{what}: frames the runner was climbing (a stair is run, not climbed)");
            Assert.AreEqual(0, vaulted, $"{what}: frames the runner was vaulting (over a rail, off the stair)");
            Assert.Less(furthest, OffTheWay, $"{what}: the runner left the stair");
        }
#endif

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheGamesPlayerSprintsUpBothStairsOfAStationToItsPlatformsAndBackDown()
        {
#if UNITY_EDITOR
            yield return LoadThePlayersScene();
            PlanWorld plan = City.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            // A station of an ordinary height, not at an end of the line.
            MonorailStation station = null;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                if (!candidate.End && (station == null || candidate.Top - candidate.Ground < station.Top - station.Ground))
                {
                    station = candidate;
                }
            }
            Assert.IsNotNull(station, "the city has no station between its line's ends");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            var middle = new Vector3((float)station.P.X, (float)station.Ground + 1.0f, (float)station.P.Y);
            City.StreamAround(middle, 900);
            yield return null;
            yield return null;

            for (int side = 0; side < 2; side++)
            {
                List<Vector3> down = WayDown(shape.Stairs[side]);
                Assert.Greater(down.Count, 3, "a platform with no stair");
                var up = new List<Vector3>(down);
                up.Reverse();
                // From the ground a few metres past the stair's foot, on along its last flight.
                Vector3 foot = down[down.Count - 1], last = (foot - down[down.Count - 2]).normalized;
                last.y = 0.0f;
                Put(foot + last.normalized * 4.0f + Vector3.up * 0.3f);
                Player.transform.rotation = Quaternion.LookRotation(-last.normalized, Vector3.up);
                LookAlong(-last);
                yield return Frames(40);
                Assert.IsTrue(Locomotion.IsGrounded, $"side {side}: setup: the runner is not on the ground past the stair's foot");

                // Up to the platform, and a few metres on along it.
                Vector3 head = down[0], onto = (down[0] - down[1]).normalized;
                up.Add(head + onto * 5.0f);
                yield return Run(up, $"station {station.Id}, side {side}, up {shape.Flights[side]} flights of {shape.Risers[side]} steps");
                Assert.AreEqual((float)shape.PlatformTop, Player.transform.position.y, 0.25f, $"side {side}: the runner is not on the platform");

                // And back down, to the ground past its foot.
                down.Add(foot + last.normalized * 4.0f);
                yield return Run(down, $"station {station.Id}, side {side}, down");
                Assert.AreEqual((float)plan.GroundHeight(foot.x, foot.z), Player.transform.position.y, 0.6f, $"side {side}: the runner is not on the ground at the stair's foot");
            }
#else
            yield break;
#endif
        }
    }
}
