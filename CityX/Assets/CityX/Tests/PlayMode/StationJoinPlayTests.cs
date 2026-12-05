using System.Collections;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A STATION'S JOIN IS WALKED (World.StationJoins; docs/LAYERED_CITY_PLAN.md, "A station joined to the building beside it"): the
    /// game's own player, in the game's scene, walks by the keyboard from the platform out through its opened outside onto the join's
    /// landing, along the flight to the landing before the building's doorway, and through the opened door onto the storey's floor.
    /// The shut door is a wall; the join is railed where it is open to the drop.
    /// </summary>
    public sealed class StationJoinPlayTests : ScenePlayerFixture
    {
        private readonly List<(int Building, int Unit, int Row)> _opened = new List<(int, int, int)>();

        protected override void AfterTheScene()
        {
            foreach ((int building, int unit, int row) in _opened)
            {
                BalconyDoorState.Shared.Set(building, unit, row, false);
            }
            _opened.Clear();
        }

#if UNITY_EDITOR
        /// <summary>Walks (W held, the camera turned to the point) to a point of the world; whether it got within a step of it, level, in so many frames.</summary>
        private IEnumerator WalkTo(Vector3 point, int frames, System.Action<bool> reached)
        {
            bool there = false;
            Press(Keys.wKey);
            for (int f = 0; f < frames && !there; f++)
            {
                Vector3 to = point - Player.transform.position;
                there = new Vector2(to.x, to.z).magnitude < 0.5f && Mathf.Abs(to.y) < 1.0f;
                LookAlong(to);
                yield return Frames(1);
            }
            Release(Keys.wKey);
            yield return Frames(8);
            reached(there);
        }
#endif

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheGamesPlayerWalksFromAPlatformAlongItsJoinAndThroughTheDoorIntoTheBuilding()
        {
#if UNITY_EDITOR
            yield return LoadThePlayersScene();
            PlanWorld plan = City.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            // A join with a flight in it, the first of the line's.
            StationJoin join = null;
            foreach (MonorailStation station in monorail.Stations)
            {
                for (int side = 0; side < 2 && join == null; side++)
                {
                    StationJoin candidate = StationJoins.For(plan, station.Id, side);
                    join = candidate != null && candidate.Risers > 0 ? candidate : null;
                }
            }
            Assert.IsNotNull(join, "no station of the city has a join with steps in it");
            StationShape shape = monorail.ShapeOf(plan, join.Station);
            BuildingSite site = City.World.Building(join.Site);
            double sign = join.Platform == 0 ? 1.0 : -1.0, middle = (join.Inner + join.Outer) * 0.5;
            int row = join.Floor * BuildingInterior.StoreyHeightRows;
            string where = $"station {join.Station}, platform {join.Platform}, building {join.Site}, {join.Risers} steps {(join.FloorY > join.PlatformY ? "up" : "down")} to its floor {join.Floor}";
            Vector3 At(double along, double outOf, double y)
            {
                Vec2 p = shape.At(along, sign * outOf);
                return new Vector3((float)p.X, (float)y, (float)p.Y);
            }

            double platformMiddle = (join.PlatformFrom + join.PlatformTo) * 0.5, doorMiddle = (join.DoorFrom + join.DoorTo) * 0.5;
            Put(At(platformMiddle, shape.Outer - 1.6, join.PlatformY + 0.3));
            City.StreamAround(Player.transform.position, 900);
            yield return Frames(90);
            Assert.IsTrue(Locomotion.IsGrounded, where + ": setup: the body is not on the platform");
            Assert.AreEqual((float)join.PlatformY, Player.transform.position.y, 0.2f, where + ": setup: the body is not on the platform");

            // Out through the platform's outside onto the join's landing: nothing shuts the way, and the landing is level with the platform.
            bool reached = false;
            yield return WalkTo(At(platformMiddle, middle, join.PlatformY), 240, got => reached = got);
            Assert.IsTrue(reached, where + $": the body did not get from the platform onto the join's landing; it is at {Player.transform.position}");
            Assert.AreEqual((float)join.PlatformY, Player.transform.position.y, 0.2f, where + ": the join's landing is not level with the platform");

            // Along the flight to the landing before the doorway, at the storey's floor.
            int limp = 0;
            yield return WalkTo(At(doorMiddle, middle, join.FloorY), 600, got => reached = got);
            limp += IsLimp ? 1 : 0;
            Assert.IsTrue(reached, where + $": the body did not get along the flight to the door's landing; it is at {Player.transform.position}");
            Assert.AreEqual((float)join.FloorY, Player.transform.position.y, 0.2f, where + ": the door's landing is not at the storey's floor");
            Assert.IsTrue(Locomotion.IsGrounded, where);

            // The shut door is a wall; opened, the way is through it onto the storey's floor.
            Vector3 inside = At(doorMiddle, join.Outer + 1.6, join.FloorY);
            yield return WalkTo(inside, 90, got => reached = got);
            Assert.IsFalse(reached, where + ": the body walked through the join's shut door");
            Assert.Less(plan.BuildingAt(Player.transform.position.x, Player.transform.position.z), 0, where + ": the body is in the building with its door shut");
            BalconyDoorState.Shared.Set(site.Id, StationJoins.DoorUnit, row, true);
            _opened.Add((site.Id, StationJoins.DoorUnit, row));
            yield return Frames(120);
            yield return WalkTo(At(doorMiddle, middle, join.FloorY), 240, got => reached = got);
            yield return WalkTo(inside, 300, got => reached = got);
            Assert.IsTrue(reached, where + $": the body did not get through the opened door into the building; it is at {Player.transform.position}");
            Assert.AreEqual(site.Id, plan.BuildingAt(Player.transform.position.x, Player.transform.position.z), where + ": through the door the body is not in the building");
            Assert.AreEqual((float)join.FloorY, Player.transform.position.y, 0.25f, where + ": through the door the body is not on the storey's floor");
            Assert.IsTrue(Locomotion.IsGrounded, where);
            Assert.AreEqual(0, limp, where + ": the body lay limp on the way");

            // The join is railed where it is open to the drop: along the door's landing on the side away from the wall.
            Vector3 rail = At(doorMiddle, join.Inner + 0.06, join.FloorY + 0.6);
            Assert.IsTrue(Physics.CheckSphere(rail, 0.15f, ~0, QueryTriggerInteraction.Ignore), where + ": the door's landing is open over the drop");
#else
            yield break;
#endif
        }
    }
}
