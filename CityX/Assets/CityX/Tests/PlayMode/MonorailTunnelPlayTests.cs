using System.Collections;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE MONORAIL'S TUNNEL THROUGH A BUILDING, AS IT IS BUILT (World.MonorailTunnels, CityMeshBuilder; docs/LAYERED_CITY_PLAN.md,
    /// "Through the buildings we have"), in the city that is played (the tests' city of short blocks has none): from before one of
    /// its mouths to past the other nothing stands where a car goes; the walls it goes through are solid beside its mouths and over
    /// them; it has a floor under the beams and a wall between it and the building's rooms.
    /// </summary>
    public sealed class MonorailTunnelPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private CityScale _scaleBefore;

        [SetUp]
        public void SetUp()
        {
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;
        }

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            CityScale.Active = _scaleBefore;
            yield return null;
        }

        private CityStreamer Streamer(int radiusChunks, out Transform viewer)
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = radiusChunks;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var viewerObject = new GameObject("Viewer");
            _made.Add(viewerObject);
            viewer = viewerObject.transform;
            streamer.Viewer = viewer;
            go.SetActive(true);
            return streamer;
        }

        /// <summary>The first thing of the city a ray meets (a train coming through at that moment is not the city).</summary>
        private static bool City(Vector3 from, Vector3 direction, out RaycastHit nearest, float reach)
        {
            nearest = default;
            bool any = false;
            foreach (RaycastHit hit in Physics.RaycastAll(from, direction, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root.name != "Monorail trains" && (!any || hit.distance < nearest.distance))
                {
                    nearest = hit;
                    any = true;
                }
            }
            return any;
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator NothingStandsInACarsWayThroughABuildingAndTheWallsRoundItsMouthsAreSolid()
        {
            CityStreamer streamer = Streamer(3, out Transform viewer);
            PlanWorld plan = streamer.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            MonorailLine line = monorail.Lines[0];
            Assert.IsNotNull(line.Inside, "the game's line goes through no building");

            // The first building the line goes through, and where along the line it is in it.
            int id = -1;
            double first = 0.0, last = 0.0;
            for (double s = 0.0; s <= line.Length; s += 1.0)
            {
                line.At(s, out Vec2 p, out _, out double top);
                int here = line.IsInside(s) ? plan.BuildingAtHeight(p.X, top + 2.0, p.Y) : -1;
                if (id < 0 && here >= 0 && plan.Buildings[here].Tunnel.Has)
                {
                    id = here;
                    first = s;
                }
                if (id >= 0 && here == id)
                {
                    last = s;
                }
                if (id >= 0 && here != id && s > last + 3.0)
                {
                    break;
                }
            }
            Assert.GreaterOrEqual(id, 0, "no building of the game's city has the line through it");
            BuildingSite site = plan.Buildings[id];
            BuildingTunnel tunnel = MonorailTunnels.Of(site);
            string where = $"building {id} ({site.Params.Width:F0} x {site.Params.Depth:F0} x {site.Params.Height:F0}), in it from {first:F0} to {last:F0} m along the line";

            line.At((first + last) * 0.5, out Vec2 middle, out Vec2 way, out double middleTop);
            var centre = new Vector3((float)middle.X, (float)middleTop, (float)middle.Y);
            viewer.position = centre;
            streamer.StreamAround(centre, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();
            Vector3 At(Vec2 p, double y) => new Vector3((float)p.X, (float)y, (float)p.Y);
            Vector3 forward = At(way, 0.0);
            Quaternion along = Quaternion.LookRotation(forward, Vector3.up);

            // A car's body over each beam, from before the first mouth to past the last: nothing of the city in it. (A car is 3.6 m
            // wide and its roof 5.05 m over the beams' top; its skirts hang beside the beam, which this leaves out.)
            for (double s = first - 12.0; s <= last + 12.0; s += 1.5)
            {
                line.At(s, out Vec2 p, out Vec2 dir, out double top);
                for (int beam = -1; beam <= 1; beam += 2)
                {
                    Vec2 over = p + dir.Perp * (beam * line.Out(s));
                    string inTheWay = null;
                    foreach (Collider found in Physics.OverlapBox(At(over, top + 2.9), new Vector3(1.7f, 2.0f, 0.7f), along, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (found.transform.root.name != "Monorail trains")
                        {
                            inTheWay = found.name;
                        }
                    }
                    Assert.IsNull(inTheWay, where + $": something stands where a car goes, {s:F0} m along the line on beam {beam}");
                }
            }

            // The wall it goes in by: solid beside the mouth (on the side the building goes on) and over it.
            float storey = BuildingInterior.StoreyHeight(site.Params.Height);
            float mouthMiddleY = site.BaseHeight + (tunnel.FloorY + tunnel.CeilingY) * 0.5f;
            foreach (WindowGrid.Wall wall in new[] { tunnel.WallA, tunnel.WallB })
            {
                Footbridges.WallFrame(site, wall, out Vector2 start, out Vector2 alongWall, out Vector2 outward, out float length);
                Vector3 OnWall(float fromCentre, float y, float outOf)
                {
                    Vector2 local = start + alongWall * (fromCentre + length * 0.5f) + outward * outOf;
                    site.LocalToWorld(local.x, local.y, out double x, out double z);
                    return new Vector3((float)x, y, (float)z);
                }
                // (Whichever side of the mouth has more wall.)
                float beside = -tunnel.From > tunnel.To ? tunnel.To + 2.5f : tunnel.From - 2.5f;
                Vector3 into = OnWall(beside, mouthMiddleY, 0.0f) - OnWall(beside, mouthMiddleY, 4.0f);
                Assert.IsTrue(City(OnWall(beside, mouthMiddleY, 4.0f), into.normalized, out RaycastHit hit, 6.0f),
                    where + $": no wall beside the tunnel's mouth in its {wall} wall");
                Assert.AreEqual(4.0f, hit.distance, 0.6f, where + $": the wall beside the mouth in its {wall} wall is not where the wall is");
                float overTheMouth = site.BaseHeight + tunnel.CeilingY + storey * 0.5f, middleOfTheMouth = (tunnel.From + tunnel.To) * 0.5f;
                Assert.IsTrue(City(OnWall(middleOfTheMouth, overTheMouth, 4.0f), into.normalized, out hit, 6.0f),
                    where + $": no wall over the tunnel's mouth in its {wall} wall");
                Assert.AreEqual(4.0f, hit.distance, 0.6f, where + $": the wall over the mouth in its {wall} wall is not where the wall is");
                // And the mouth itself is open: a ray into it from outside goes on into the tunnel.
                bool shut = City(OnWall(middleOfTheMouth, mouthMiddleY + 2.0f, 4.0f), into.normalized, out hit, 8.0f);
                Assert.IsFalse(shut, where + $": the tunnel's mouth in its {wall} wall is shut ({(shut ? hit.collider.name : "")} {(shut ? hit.distance : 0.0f):F1} m in)");
            }

            // In the tunnel: a floor under the beams, and a wall between it and the rooms where it is not the building's own outer wall.
            line.At((first + last) * 0.5, out Vec2 mid, out Vec2 midWay, out double midTop);
            // (Beside a beam, inside the cars' width: between the beam and the tunnel's side.)
            Assert.IsTrue(City(At(mid + midWay.Perp * (line.Out((first + last) * 0.5) + 1.3), midTop + 1.0), Vector3.down, out RaycastHit floor, 12.0f),
                where + ": no floor in the tunnel");
            Assert.AreEqual(site.BaseHeight + tunnel.FloorY, floor.point.y, 0.3f, where + ": the tunnel's floor is not its first storey's");
            site.WorldToLocal(mid.X, mid.Y, out double lx, out double lz);
            float halfAcross = (tunnel.AlongX ? site.Params.Depth : site.Params.Width) * 0.5f;
            foreach ((float side, float toward) in new[] { (tunnel.From, -1.0f), (tunnel.To, 1.0f) })
            {
                if (Mathf.Abs(side) > halfAcross - 0.4f)
                {
                    continue;   // the building's own outer wall, with its windows
                }
                Vector2 local = tunnel.AlongX ? new Vector2((float)lx, (tunnel.From + tunnel.To) * 0.5f) : new Vector2((tunnel.From + tunnel.To) * 0.5f, (float)lz);
                Vector2 acrossLocal = tunnel.AlongX ? new Vector2(0.0f, toward) : new Vector2(toward, 0.0f);
                site.LocalToWorld(local.x, local.y, out double fx, out double fz);
                site.LocalToWorld(local.x + acrossLocal.x, local.y + acrossLocal.y, out double tx, out double tz);
                var from = new Vector3((float)fx, mouthMiddleY, (float)fz);
                var dir = new Vector3((float)(tx - fx), 0.0f, (float)(tz - fz));
                float expected = Mathf.Abs(side - (tunnel.From + tunnel.To) * 0.5f);
                Assert.IsTrue(City(from, dir.normalized, out RaycastHit lining, expected + 2.0f),
                    where + ": nothing between the tunnel and the building's rooms");
                Assert.AreEqual(expected, lining.distance, 0.3f, where + ": the tunnel's lining is not at its side");
            }
        }
    }
}
