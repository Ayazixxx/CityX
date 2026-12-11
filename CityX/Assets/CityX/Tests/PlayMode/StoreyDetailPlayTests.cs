using System.Collections;
using System.Collections.Generic;
using CityX.Character;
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
            RoomDoorState.Shared.Clear();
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

            // Every storey wanted round the viewer is built by now, one at a time off the main thread: none is wanted or on its way
            // (over a second, which is four looks).
            for (float quietFrom = Time.realtimeSinceStartup; Time.realtimeSinceStartup < quietFrom + 1.0f && Time.realtimeSinceStartup < until + 20.0f;)
            {
                yield return null;
                if (storeys.Busy) quietFrom = Time.realtimeSinceStartup;
            }

            // (The corridor's doorways are tried below: their doors stand open for it, however they were left.)
            foreach (RoomDoor leaf in RoomDoors.Of(site, 1))
            {
                RoomDoorState.Shared.Set(site.Id, 1, leaf.Index, leaf.ShutAtFirst);
            }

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
            // (Along whichever side of the corridor has both beside it: one side can be the block's own front, or all doorways.)
            bool alongX = corridor.Area.width >= corridor.Area.height;
            float from = alongX ? corridor.Area.xMin : corridor.Area.yMin, to = alongX ? corridor.Area.xMax : corridor.Area.yMax;
            int liftDoor = floor.LiftDoor;
            float line = 0.0f;
            PlannedSpan wall = default, door = default;
            foreach (float side in new[] { alongX ? corridor.Area.yMax : corridor.Area.xMax, alongX ? corridor.Area.yMin : corridor.Area.xMin })
            {
                bool Beside(PlannedSpan span) => span.AlongX == alongX && Mathf.Abs(span.At - side) < 0.01f
                    && (span.From + span.To) * 0.5f > from && (span.From + span.To) * 0.5f < to;
                line = side;
                wall = floor.Walls.Find(span => Beside(span) && span.Length > 1.0f);
                door = floor.Doors.Find(span => Beside(span)
                    && (liftDoor < 0 || span.From != floor.Doors[liftDoor].From || span.At != floor.Doors[liftDoor].At));   // (the lift's is shut)
                if (wall.Length > 0.0f && door.Length > 0.0f) break;
            }
            Assert.Greater(wall.Length, 0.0f, "setup: the corridor has no wall along either side");
            Assert.Greater(door.Length, 0.0f, "setup: the corridor has no doorway along that side");
            Vector2 Along(PlannedSpan span, float across) => alongX
                ? new Vector2((span.From + span.To) * 0.5f, across)
                : new Vector2(across, (span.From + span.To) * 0.5f);
            float middle = alongX ? corridor.Area.center.y : corridor.Area.center.x;
            float toWall = Mathf.Abs(line - middle), reach = toWall + 1.5f;
            Vector3 toward = (At(Along(wall, line), 1, 1.2f) - At(Along(wall, middle), 1, 1.2f)).normalized;
            Assert.IsTrue(Physics.Raycast(At(Along(wall, middle), 1, 1.2f), toward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore),
                "nothing stops a ray at the corridor's wall");
            Assert.That(hit.distance, Is.EqualTo(toWall - FloorPlan.WallThickness * 0.5f).Within(0.05f), "the corridor's wall is not where the plan has it");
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

        [UnityTest]
        public IEnumerator ARoomOfAPoweredBlockLightsAtItsSwitchAndItsFurnitureStandsInIt()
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

            // A block with a flat on its first floor that has a kitchen run with cupboards over it and a bed.
            BuildingSite site = default;
            InteriorPlan plan = null;
            HomeRoom flat = null;
            var homes = new List<HomeRoom>();
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 60))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior == null || interior.FloorCount < 3)
                {
                    continue;
                }
                homes.Clear();
                HomeRoom.OnStorey(candidate, 1, homes);
                flat = homes.Find(home => home.Claimable && FoundFurniture.In(home).Exists(piece => piece.What.Hung)
                    && FoundFurniture.In(home).Exists(piece => piece.What.IsBed));
                if (flat != null)
                {
                    site = candidate;
                    plan = interior;
                    break;
                }
            }
            Assert.IsNotNull(flat, "no flat with a bed and a wall cupboard near the spawn");
            PowerGrid.Restore(site.Id);
            RoomShell living = flat.Rooms.Find(room => room.Type == RoomType.LivingRoom);
            Vector3 feet = flat.ToWorld(living.Inside.center) + Vector3.up * 0.05f;
            viewer.transform.position = feet + Vector3.up * 1.5f;
            streamer.StreamAround(viewer.transform.position, int.MaxValue);
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);
            storeys.BuildAround(viewer.transform.position);
            yield return null;

            // Its lights: every room of the storey with a fitting is there to be lit; the living room lights at its switch.
            var key = new RoomKey(site.Id, 1, InteriorPlan.RoomNumber(living.Index));
            ChunkRoomLights lights = null;
            RoomLightGroup room = null;
            foreach (ChunkRoomLights candidate in Object.FindObjectsByType<ChunkRoomLights>(FindObjectsSortMode.None))
            {
                foreach (RoomLightGroup group in candidate.Rooms)
                {
                    if (group.Key.Equals(key))
                    {
                        lights = candidate;
                        room = group;
                    }
                }
            }
            Assert.IsNotNull(room, "the living room of a powered block has no lights to switch on");
            Assert.AreEqual(RoomLighting.PlansFor(site, 1).Count, lights.Rooms.Count, "the storey's lit rooms");
            Assert.IsFalse(room.IsLit);

            RoomLightPlan lightPlan = RoomLighting.PlansFor(site, 1).Find(p => p.Key.Equals(key));
            Vector3 at = LightSwitchInteractor.SwitchPoint(site, lightPlan);
            // Standing a step into the room from the switch, looking at it.
            Vector3 stand = flat.ToWorld(new Vector2(lightPlan.Switch.x + lightPlan.SwitchFacing.x, lightPlan.Switch.z + lightPlan.SwitchFacing.z));
            Vector3 eye = stand + Vector3.up * 2.2f;
            var near = new List<(BuildingSite Site, RoomLightPlan Plan)>();
            LightSwitchInteractor.Near(world, stand, near);
            Assert.Greater(near.Count, 0, "no switch found by the door");
            RoomLightPlan found = near[0].Plan;
            Assert.AreEqual(key, found.Key, "another room's switch is the nearest");
            RoomLights.Flip(found.Key);
            RoomLightDirector.Direct(eye);
            Assert.IsTrue(room.IsLit);
            Assert.IsTrue(room.LightsOn, "the switch is on and the room is still dark");
            Assert.AreEqual(1, lights.RoomsDrawn);
            foreach (Light lamp in room.Lamps)
            {
                Assert.IsTrue(living.Contains(flat.ToLocal(lamp.transform.position)), "a lamp of the living room hangs outside it");
            }
            RoomLights.Flip(found.Key);
            RoomLightDirector.Direct(eye);
            Assert.IsFalse(room.LightsOn);

            // Its furniture: the flat's pieces stand where they were found, the wall cupboard as high as it hangs.
            var view = go.AddComponent<HomeFurnitureView>();
            view.Streamer = streamer;
            view.Look(world, feet);
            Assert.Contains(flat.Key, new List<RoomKey>(view.Shown), "the flat the viewer stands in is not furnished");
            List<PlacedFurniture> pieces = FoundFurniture.In(flat);
            var things = new List<HomeThing>();
            foreach (HomeThing thing in go.GetComponentsInChildren<HomeThing>())
            {
                if (thing.Room.Equals(flat.Key)) things.Add(thing);
            }
            Assert.AreEqual(pieces.Count, things.Count, "the flat's pieces");
            foreach (HomeThing thing in things)
            {
                PlacedFurniture piece = pieces[thing.Piece];
                Assert.AreEqual(piece.What.ItemId, thing.ItemId);
                Vector3 where = flat.ToWorld(piece);
                Assert.Less(Vector3.Distance(where, thing.transform.position), 0.01f, $"a {piece.What.Kind} is not where it was found");
                Assert.AreEqual(flat.FloorY + piece.What.MountHeight, thing.transform.position.y, 0.01f, $"a {piece.What.Kind}'s height");
            }
            // Only what is near is furnished: far fewer rooms than the storey has.
            homes.Clear();
            HomeRoom.OnStorey(site, 1, homes);
            Assert.LessOrEqual(view.Shown.Count, homes.Count + 12, "more than this storey and its neighbours' nearest are furnished");
            foreach (RoomKey shown in view.Shown)
            {
                Assert.AreEqual(site.Id, shown.Building);
                Assert.LessOrEqual(Mathf.Abs(shown.Floor - 1), 1, "furniture two storeys off");
            }

            PowerGrid.Reset();
            RoomLights.Clear();
        }
    }
}
