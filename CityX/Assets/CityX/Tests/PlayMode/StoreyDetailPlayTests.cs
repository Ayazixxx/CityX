using System.Collections;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The rooms of a block of flats in the running game (StoreyDetailStreamer; docs/BUILDING_TYPES.md, step 3): the storeys level with the
    /// viewer get their walls, solid ones with doorways a body goes through, and the storeys left behind lose them again.
    /// </summary>
    public sealed class StoreyDetailPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheStoreysLevelWithTheViewerHaveTheirWallsAndTheOnesLeftBehindLoseThem()
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = 2;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var viewer = new GameObject("Viewer");
            _made.Add(viewer);
            streamer.Viewer = viewer.transform;
            go.SetActive(true);
            CityWorld world = streamer.World;

            BuildingSite site = default;
            InteriorPlan plan = null;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 30))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior != null && interior.FloorCount >= 7)
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(plan, "no block of flats of seven storeys near the spawn");
            StoreyDetailStreamer storeys = go.GetComponent<StoreyDetailStreamer>();
            Assert.IsNotNull(storeys, "the city's streamer made no storey streamer");

            // In a corridor of the first floor up.
            FloorPlan floor = plan.Floor(1);
            PlannedRoom corridor = floor.Rooms.Find(room => room.Type == RoomType.Corridor);
            Vector3 At(Vector2 p, int storey, float above) =>
                TestSites.At(site, site.CentreX + p.x, site.BaseHeight + storey * plan.Storey + above, site.CentreZ + p.y);
            viewer.transform.position = At(corridor.Area.center, 1, 1.5f);
            streamer.StreamAround(viewer.transform.position, int.MaxValue);
            // (By the clock, not by frames: the storeys wanted are worked out four times a second, and a test's frames are a fraction of a millisecond.)
            float until = Time.realtimeSinceStartup + 10.0f;
            while (Time.realtimeSinceStartup < until && !(storeys.IsBuilt(site.Id, 0) && storeys.IsBuilt(site.Id, 1) && storeys.IsBuilt(site.Id, 2)))
            {
                yield return null;
            }
            Assert.IsTrue(storeys.IsBuilt(site.Id, 0) && storeys.IsBuilt(site.Id, 1) && storeys.IsBuilt(site.Id, 2), "the storeys level with the viewer have no walls");
            Assert.IsFalse(storeys.IsBuilt(site.Id, 4), "a storey three floors up has its walls built");

            // What they cost to make, all at once (the game makes one a frame).
            int count = storeys.BuiltCount;
            storeys.Clear();
            yield return null;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            storeys.BuildAround(viewer.transform.position);
            clock.Stop();
            Debug.Log($"[StoreyDetail] {storeys.BuiltCount} storeys round the viewer made in {clock.Elapsed.TotalMilliseconds:0.0} ms, "
                + $"{clock.Elapsed.TotalMilliseconds / Mathf.Max(1, storeys.BuiltCount):0.00} ms each");
            Assert.AreEqual(count, storeys.BuiltCount, "made at once, other storeys than made a frame at a time");
            Physics.SyncTransforms();

            // A wall of the corridor stops a ray; a doorway in it lets one through.
            bool alongX = corridor.Area.width >= corridor.Area.height;
            float line = alongX ? corridor.Area.yMax : corridor.Area.xMax;
            PlannedSpan wall = floor.Walls.Find(span => span.AlongX == alongX && Mathf.Abs(span.At - line) < 0.01f && span.Length > 1.0f);
            int liftDoor = floor.LiftDoor;
            PlannedSpan door = floor.Doors.Find(span => span.AlongX == alongX && Mathf.Abs(span.At - line) < 0.01f
                && (liftDoor < 0 || span.From != floor.Doors[liftDoor].From || span.At != floor.Doors[liftDoor].At));   // (the lift's is shut)
            Assert.Greater(wall.Length, 0.0f, "setup: the corridor has no wall along that side");
            Assert.Greater(door.Length, 0.0f, "setup: the corridor has no doorway along that side");
            Vector2 Along(PlannedSpan span, float across) => alongX
                ? new Vector2((span.From + span.To) * 0.5f, across)
                : new Vector2(across, (span.From + span.To) * 0.5f);
            float middle = alongX ? corridor.Area.center.y : corridor.Area.center.x;
            float reach = line - middle + 1.5f;
            Vector3 toward = (At(Along(wall, line), 1, 1.2f) - At(Along(wall, middle), 1, 1.2f)).normalized;
            Assert.IsTrue(Physics.Raycast(At(Along(wall, middle), 1, 1.2f), toward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore),
                "nothing stops a ray at the corridor's wall");
            Assert.That(hit.distance, Is.EqualTo(line - middle - FloorPlan.WallThickness * 0.5f).Within(0.05f), "the corridor's wall is not where the plan has it");
            Assert.IsFalse(Physics.Raycast(At(Along(door, middle), 1, 1.2f), toward, reach, ~0, QueryTriggerInteraction.Ignore),
                "something stands in a doorway of the corridor");
            // Over the doorway, its lintel.
            Assert.IsTrue(Physics.Raycast(At(Along(door, middle), 1, FloorPlan.DoorHeight + 0.4f), toward, reach, ~0, QueryTriggerInteraction.Ignore),
                "no lintel over a doorway of the corridor");

            // Up to the fifth floor: its walls come, the ground floor's go.
            viewer.transform.position = At(corridor.Area.center, 5, 1.5f);
            until = Time.realtimeSinceStartup + 10.0f;
            while (Time.realtimeSinceStartup < until && !(storeys.IsBuilt(site.Id, 5) && !storeys.IsBuilt(site.Id, 0)))
            {
                yield return null;
            }
            Assert.IsTrue(storeys.IsBuilt(site.Id, 5), "the storey the viewer climbed to has no walls");
            Assert.IsFalse(storeys.IsBuilt(site.Id, 0), "the ground floor's walls are kept five floors down");
            Assert.IsFalse(storeys.IsBuilt(site.Id, 2), "the second floor's walls are kept three floors down");
        }
    }
}
