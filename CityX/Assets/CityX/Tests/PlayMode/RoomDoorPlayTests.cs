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
    /// The doors between rooms in the running game (RoomDoorInteractor, RoomDoorSwings; docs/BUILDING_TYPES.md, step 3): a shut one
    /// stands in its doorway, E or walking into it swings it open and the way is clear, and it shuts again.
    /// </summary>
    public sealed class RoomDoorPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private CityWorld _worldBefore;

        [SetUp]
        public void SetUp()
        {
            _worldBefore = CurrentWorld.Instance;
            RoomDoorState.Shared.Clear();
        }

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            RoomDoorState.Shared.Clear();
            CurrentWorld.Instance = _worldBefore;
            yield return null;
        }

        [UnityTest]
        public IEnumerator AShutDoorStandsInItsDoorwayAndSwingsOpenAndShut()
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
            CurrentWorld.Instance = world;

            // A flat's front door off a corridor, left shut.
            BuildingSite site = default;
            InteriorPlan plan = null;
            RoomDoor door = default;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 40))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior == null || interior.FloorCount < 3)
                {
                    continue;
                }
                int at = RoomDoors.Of(candidate, 1).FindIndex(d => d.Front && d.ShutAtFirst && interior.Floor(1).Rooms[d.From].Type == RoomType.Corridor);
                if (at >= 0)
                {
                    site = candidate;
                    plan = interior;
                    door = RoomDoors.Of(candidate, 1)[at];
                    break;
                }
            }
            Assert.IsNotNull(plan, "no flat with a shut front door near the spawn");
            float floorY = site.BaseHeight + plan.Storey;
            PlannedSpan span = door.Span;
            // A point of the building's frame: so far along the doorway's wall, so far into the room the door opens into.
            Vector3 At(float along, float into, float above)
            {
                float across = span.At + door.Swing * into;
                Vector2 p = span.AlongX ? new Vector2(along, across) : new Vector2(across, along);
                site.LocalToWorld(p.x, p.y, out double x, out double z);
                return new Vector3((float)x, floorY + above, (float)z);
            }
            float middle = (span.From + span.To) * 0.5f;
            viewer.transform.position = At(middle, -1.5f, 1.5f);
            streamer.StreamAround(viewer.transform.position, int.MaxValue);
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);
            storeys.BuildAround(viewer.transform.position);
            Physics.SyncTransforms();
            RoomDoorSwings swings = RoomDoorSwings.Of(streamer);
            var interactor = streamer.GetComponent<RoomDoorInteractor>();
            Assert.IsNotNull(interactor, "the city has nothing to open a room's door with");

            // Shut: a ray from the corridor through the doorway stops at the leaf.
            Vector3 from = At(middle, -1.2f, 1.0f), through = (At(middle, 1.2f, 1.0f) - from).normalized;
            Assert.IsTrue(Physics.Raycast(from, through, out RaycastHit hit, 2.4f, ~0, QueryTriggerInteraction.Ignore), "nothing stands in a shut door's doorway");
            Assert.That(hit.distance, Is.EqualTo(1.2f - RoomDoors.LeafThickness * 0.5f).Within(0.05f), "the shut door is not in its doorway");

            // The hand finds it from the corridor, looking at its handle; and walking at it bumps it.
            Vector3 feet = At(middle, -1.2f, 0.05f), eye = feet + Vector3.up * 2.2f;
            Vector3 handle = RoomDoorInteractor.Handle(site, 1, door, false);
            Assert.IsTrue(RoomDoorInteractor.TryFind(world, feet, eye, (handle - eye).normalized, out _, out int floor, out RoomDoor found, out _), "no door under the hand");
            Assert.AreEqual(1, floor);
            Assert.AreEqual(door.Index, found.Index, "another door than the one looked at");
            Vector3 walking = (At(middle, 1.0f, 0.05f) - feet).normalized * 4.0f;
            Assert.IsFalse(RoomDoorInteractor.TryBump(world, At(middle, -3.0f, 0.05f), walking, out _, out _, out _), "bumped from three metres off");
            Assert.IsTrue(RoomDoorInteractor.TryBump(world, At(middle, -0.7f, 0.05f), walking, out _, out _, out RoomDoor bumped), "walking into a shut door does not open it");
            Assert.IsFalse(RoomDoorInteractor.TryBump(world, At(middle, -1.4f, 0.05f), walking, out _, out _, out _), "a walker's door opens too early");
            Assert.IsTrue(RoomDoorInteractor.TryBump(world, At(middle, -1.4f, 0.05f), walking * 2.0f, out _, out _, out _), "a runner's door opens too late to be out of the way");
            Assert.AreEqual(door.Index, bumped.Index);
            Assert.IsFalse(RoomDoorInteractor.TryBump(world, At(middle, -0.7f, 0.05f), -walking, out _, out _, out _), "walking away from a door opened it");

            // Opened: the storey stands as it did till its walls are made again without the door, off the main thread; in that same frame the leaf
            // is there instead, the doorway clear.
            MeshFilter walls = GameObject.Find($"Storey 1 of building {site.Id}").GetComponent<MeshFilter>();
            Mesh before = walls.sharedMesh;
            interactor.Use(site, 1, door, true);
            Assert.IsTrue(RoomDoors.IsOpen(site, 1, door));
            Assert.AreEqual(1, swings.Swinging, "an opened door does not swing");
            Assert.AreSame(before, walls.sharedMesh, "the storey's walls were made again on the spot: a stopped frame on a big floor");
            for (float by = Time.realtimeSinceStartup + 10.0f; Time.realtimeSinceStartup < by && walls.sharedMesh == before;)
            {
                Assert.IsNull(GameObject.Find("Swinging door"), "the door is there twice");
                yield return null;
            }
            Assert.IsNotNull(GameObject.Find("Swinging door"), "the walls were made again without the door and nothing stands for it");
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(from, through, 1.3f, ~0, QueryTriggerInteraction.Ignore), "a swinging door still blocks its doorway");
            float until = Time.time + 3.0f;
            while (Time.time < until && swings.Swinging > 0)
            {
                yield return null;
            }
            Assert.AreEqual(0, swings.Swinging, "the door never finished swinging");
            yield return null;
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(from, through, 1.9f, ~0, QueryTriggerInteraction.Ignore), "something stands in an open door's doorway");
            // Along the wall inside the room, from the far jamb toward the hinge: the open leaf.
            float hinge = door.Hinge, far = door.HingeLow ? span.To - 0.1f : span.From + 0.1f;
            Vector3 beside = At(far, door.Width * 0.5f, 1.0f), toHinge = (At(hinge, door.Width * 0.5f, 1.0f) - beside).normalized;
            Assert.IsTrue(Physics.Raycast(beside, toHinge, out hit, span.Length + 0.3f, ~0, QueryTriggerInteraction.Ignore), "an open door has no leaf standing in the room");
            Assert.That(hit.distance, Is.EqualTo(Mathf.Abs(hinge - far) - RoomDoors.LeafThickness * 0.5f).Within(0.06f), "the open leaf is not at its hinge");
            Assert.IsFalse(RoomDoorInteractor.TryBump(world, At(middle, -0.7f, 0.05f), walking, out _, out _, out _), "an open door was bumped");

            // Not shut on somebody standing in it.
            Assert.IsTrue(RoomDoorInteractor.InTheDoorway(site, 1, door, At(middle, 0.1f, 0.05f)));
            Assert.IsFalse(RoomDoorInteractor.InTheDoorway(site, 1, door, At(middle, 1.0f, 0.05f)), "a step inside the room is in the doorway");
            Assert.IsFalse(RoomDoorInteractor.InTheDoorway(site, 1, door, At(middle, 0.1f, 0.05f + plan.Storey)), "the storey above is in the doorway");
#if UNITY_EDITOR
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                At(middle, 0.0f, 0.05f), Quaternion.identity);
            _made.Add(body);
            interactor.Use(site, 1, door, false);
            Assert.IsTrue(RoomDoors.IsOpen(site, 1, door), "the door was shut on the body in it");
            Object.DestroyImmediate(body);
#endif

            // And shut again.
            interactor.Use(site, 1, door, false);
            Assert.IsFalse(RoomDoors.IsOpen(site, 1, door));
            until = Time.time + 3.0f;
            while (Time.time < until && swings.Swinging > 0)
            {
                yield return null;
            }
            yield return null;
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(from, through, out hit, 2.4f, ~0, QueryTriggerInteraction.Ignore), "a door shut again leaves its doorway open");
            Assert.That(hit.distance, Is.EqualTo(1.2f - RoomDoors.LeafThickness * 0.5f).Within(0.05f));
        }
    }
}
