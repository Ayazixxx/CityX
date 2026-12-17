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
    /// A balcony door moves from shut to open and back (BalconyDoorSlides; owner, 2026-12-15: "make the sliding glass doors actually slide open
    /// instead of just appearing open instantly"), in a city whose chunks are built in the background as the game's are: its panel is never in the
    /// chunk and beside it at once, never missing, and ends exactly where the chunk draws it.
    /// </summary>
    public sealed class BalconyDoorSlidePlayTests
    {
        private const int Seed = CitySeed.Default;
        private readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void SetUp() => BalconyDoorState.Shared.Clear();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.DestroyImmediate(go);
            _made.Clear();
            BalconyDoorState.Shared.Clear();
        }

        private static bool FindDoor(CityWorld world, BalconyDoorKind kind, out BuildingSite site, out BalconyDoor door)
        {
            var doors = new List<BalconyDoor>();
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 40))
            {
                if (candidate.Contacts != null && candidate.Contacts.Length > 0) continue;
                BalconyDoors.For(candidate, WindowPlan.For(world, candidate), doors);
                int at = doors.FindIndex(d => d.Opens && d.Kind == kind);
                if (at >= 0)
                {
                    site = candidate;
                    door = doors[at];
                    return true;
                }
            }
            site = default;
            door = default;
            return false;
        }

        private CityStreamer City(Vector3 around, Vector3 look)
        {
            var eyes = new GameObject("Eyes") { tag = "MainCamera" };
            _made.Add(eyes);
            eyes.AddComponent<Camera>();
            eyes.AddComponent<AudioListener>();
            eyes.transform.SetPositionAndRotation(around, Quaternion.LookRotation(look));
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = Seed;
            streamer.RadiusChunks = 2;
            streamer.GeneratorThreads = 2;   // in the background, as the game does
            streamer.SpawnPreStreamBudget = 0;
            streamer.Viewer = eyes.transform;
            go.SetActive(true);
            streamer.StreamAround(around, int.MaxValue);
            Physics.SyncTransforms();
            return streamer;
        }

        /// <summary>Every corner of the stand-in is a corner of the building as it is drawn with the door the way it now is.</summary>
        private static void AssertIsWhereTheBuildingDrawsIt(CityWorld world, BuildingSite site, Transform standIn, string what)
        {
            var origin = new Vector3(site.OwnerChunkX * CityLayout.ChunkSize, 0, site.OwnerChunkY * CityLayout.ChunkSize);
            MeshBuffer walls = new MeshBuffer(), glass = new MeshBuffer();
            CityMeshBuilder.BuildSite(world, site, origin, walls, new MeshBuffer(), new MeshBuffer(), glass, new MeshBuffer(), null, null, new MeshBuffer(), false);
            var corners = new HashSet<Vector3Int>();
            Vector3Int Cell(Vector3 p) => Vector3Int.RoundToInt(p * 100.0f);
            foreach (Vector3 v in walls.Vertices) corners.Add(Cell(v));
            foreach (Vector3 v in glass.Vertices) corners.Add(Cell(v));
            int checkedCorners = 0;
            foreach (MeshFilter part in standIn.GetComponentsInChildren<MeshFilter>())
            {
                foreach (Vector3 v in part.sharedMesh.vertices)
                {
                    Vector3Int at = Cell(part.transform.TransformPoint(v) - origin);
                    bool found = false;
                    for (int i = 0; i < 27 && !found; i++)
                    {
                        found = corners.Contains(at + new Vector3Int(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1));
                    }
                    Assert.IsTrue(found, $"{what}: a corner of the {part.name} at {part.transform.TransformPoint(v)} is nowhere the building has one: it would jump as it is built in");
                    checkedCorners++;
                }
            }
            Assert.Greater(checkedCorners, 20, $"{what}: the stand-in has nothing in it");
        }

        [UnityTest]
        public IEnumerator ADoorMovesFromShutToOpenAndBackWithoutAGap([Values(BalconyDoorKind.Sliding, BalconyDoorKind.Double, BalconyDoorKind.Single)] BalconyDoorKind kind)
        {
            var world = new CityWorld(Seed);
            Assert.IsTrue(FindDoor(world, kind, out BuildingSite site, out BalconyDoor door), $"no {kind} door near the spawn that opens");
            var near = new BalconyDoorInteractor.Near(site, door);
            BalconyDoors.Passage(site, door, out float from, out float to);
            Vector3 way = near.Corner + near.Along * Mathf.Lerp(from, to, 0.35f) + Vector3.up * 1.3f;
            CityStreamer city = City(way + near.Outward * 1.2f, -near.Outward);
            BalconyDoorSlides slides = BalconyDoorSlides.Of(city);
            for (float until = Time.realtimeSinceStartup + 15.0f; Time.realtimeSinceStartup < until && city.IsStreaming;) yield return null;

            bool Closed() => Physics.Raycast(way + near.Outward * 0.5f, -near.Outward, 0.5f + BuildingInterior.WallThickness + 0.1f, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsTrue(Closed(), "setup: the shut door is no obstacle");

            foreach (bool open in new[] { true, false })
            {
                string what = $"{kind}, {(open ? "opening" : "shutting")}";
                BalconyDoorState.Shared.Use(site.Id, door.Unit, door.Row, open);
                float started = Time.realtimeSinceStartup, seenAfter = -1.0f, last = open ? 0.0f : 1.0f;
                int steps = 0;
                bool ended = false;
                for (float until = Time.realtimeSinceStartup + 15.0f; Time.realtimeSinceStartup < until && slides.Count > 0;)
                {
                    yield return null;
                    Transform standIn = slides.StandInOf(site.Id, door.Unit, door.Row, out float share);
                    if (standIn == null)
                    {
                        if (seenAfter < 0.0f) Assert.AreEqual(open, Closed(), $"{what}: before it moves, the chunk does not have it where it was");
                        continue;
                    }
                    if (seenAfter < 0.0f) seenAfter = Time.realtimeSinceStartup - started;
                    Assert.IsFalse(Closed(), $"{what}: the chunk still has the panel while it is on its way");
                    Assert.IsTrue(open ? share >= last : share <= last, $"{what}: it went back on itself");
                    if (!Mathf.Approximately(share, last)) steps++;
                    last = share;
                    if (!ended && Mathf.Approximately(share, open ? 1.0f : 0.0f) && steps > 2)
                    {
                        ended = true;
                        AssertIsWhereTheBuildingDrawsIt(world, site, standIn, what);
                    }
                }
                Debug.Log($"CityX balcony door: {what}: on its way {seenAfter * 1000.0f:F0} ms after E, {steps} steps");
                Assert.AreEqual(0, slides.Count, $"{what}: it was never built back in");
                Assert.Greater(steps, 10, $"{what}: it did not move, it jumped");
                Assert.IsTrue(ended, $"{what}: it never got there");
                Assert.AreEqual(!open, Closed(), $"{what}: the chunk does not have it where it went");
            }
        }

        [UnityTest]
        public IEnumerator ADoorTurnedBackOnItsWayGoesBackFromWhereItIs()
        {
            var world = new CityWorld(Seed);
            Assert.IsTrue(FindDoor(world, BalconyDoorKind.Sliding, out BuildingSite site, out BalconyDoor door));
            var near = new BalconyDoorInteractor.Near(site, door);
            CityStreamer city = City(near.Handle + near.Outward * 1.2f, -near.Outward);
            BalconyDoorSlides slides = BalconyDoorSlides.Of(city);
            for (float until = Time.realtimeSinceStartup + 15.0f; Time.realtimeSinceStartup < until && city.IsStreaming;) yield return null;

            BalconyDoorState.Shared.Use(site.Id, door.Unit, door.Row, true);
            float share = 0.0f;
            for (float until = Time.realtimeSinceStartup + 15.0f; Time.realtimeSinceStartup < until && share < 0.4f;)
            {
                yield return null;
                slides.StandInOf(site.Id, door.Unit, door.Row, out share);
            }
            Assert.Less(share, 1.0f, "setup: it was already there");
            BalconyDoorState.Shared.Use(site.Id, door.Unit, door.Row, false);
            slides.StandInOf(site.Id, door.Unit, door.Row, out float turned);
            Assert.AreEqual(share, turned, 0.05f, "turned back, it jumped");
            for (float until = Time.realtimeSinceStartup + 15.0f; Time.realtimeSinceStartup < until && slides.Count > 0;) yield return null;
            Assert.AreEqual(0, slides.Count, "it was never built back in");
            Assert.IsFalse(BalconyDoorState.Shared.IsOpen(site.Id, door.Unit, door.Row, out bool moving));
            Assert.IsFalse(moving, "it is still marked as moving: its panel would be missing from the building");
        }

        [UnityTest]
        public IEnumerator ADoorFarFromTheEyeIsSimplyOpen()
        {
            var world = new CityWorld(Seed);
            Assert.IsTrue(FindDoor(world, BalconyDoorKind.Sliding, out BuildingSite site, out BalconyDoor door));
            var near = new BalconyDoorInteractor.Near(site, door);
            CityStreamer city = City(near.Handle + Vector3.up * (BalconyDoorSlides.SeenMetres + 5.0f), -near.Outward);
            BalconyDoorState.Shared.Use(site.Id, door.Unit, door.Row, true);
            Assert.IsTrue(BalconyDoorState.Shared.IsOpen(site.Id, door.Unit, door.Row, out bool moving));
            Assert.IsFalse(moving);
            Assert.AreEqual(0, BalconyDoorSlides.Of(city).Count);
            yield return null;
        }

        /// <summary>A door used while its block is on its way from the distant version to the full one, which has read it already, is drawn the new way all the same.</summary>
        [UnityTest]
        public IEnumerator ADoorOpenedAsItsBlockComesUpToFullDetailStandsOpen()
        {
            var world = new CityWorld(Seed);
            Assert.IsTrue(FindDoor(world, BalconyDoorKind.Sliding, out BuildingSite site, out BalconyDoor door));
            var near = new BalconyDoorInteractor.Near(site, door);
            BalconyDoors.Passage(site, door, out float from, out float to);
            Vector3 way = near.Corner + near.Along * Mathf.Lerp(from, to, 0.35f) + Vector3.up * 1.3f;
            var chunk = new Vector2Int(site.OwnerChunkX, site.OwnerChunkY);
            var viewer = new GameObject("Viewer");
            _made.Add(viewer);
            viewer.transform.position = way + Vector3.right * (CityLayout.ChunkSize * 3.0f);
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var city = go.AddComponent<CityStreamer>();
            city.WorldSeed = Seed;
            city.RadiusChunks = 4;
            city.FullDetailRadiusChunks = 1;
            city.DetailHysteresisChunks = 1;
            city.GeneratorThreads = 1;   // one chunk at a time, the viewer's own first
            city.SpawnPreStreamBudget = 0;
            city.Viewer = viewer.transform;
            go.SetActive(true);
            city.StreamAround(viewer.transform.position, int.MaxValue);
            for (float until = Time.realtimeSinceStartup + 30.0f; Time.realtimeSinceStartup < until && city.IsStreaming;) yield return null;
            Assert.IsTrue(city.IsChunkFar(chunk), "setup: the door's block is not the distant version");

            int made = city.ChunksGenerated;
            viewer.transform.position = way + near.Outward * 1.2f;
            for (float until = Time.realtimeSinceStartup + 30.0f; Time.realtimeSinceStartup < until && city.ChunksGenerated == made;) yield return null;
            Assert.IsTrue(city.IsChunkFar(chunk), "setup: the full version is on screen already");
            BalconyDoorState.Shared.Use(site.Id, door.Unit, door.Row, true);

            for (float until = Time.realtimeSinceStartup + 60.0f; Time.realtimeSinceStartup < until && (city.IsStreaming || city.WindowRefreshPending || city.IsChunkFar(chunk));)
            {
                yield return null;
            }
            Assert.IsFalse(city.IsChunkFar(chunk), "the block never came up to full detail");
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(way + near.Outward * 0.5f, -near.Outward, 0.5f + BuildingInterior.WallThickness + 0.1f, ~0, QueryTriggerInteraction.Ignore),
                "the opened door stands shut");
        }
    }
}
