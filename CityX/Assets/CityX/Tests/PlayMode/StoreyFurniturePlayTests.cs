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
    /// The furniture of a block in the running game, for somebody looking in from the street (StoreyFurnitureView; owner, 2026-12-11:
    /// "instead of furniture just appearing in a room that was seemingly empty before breaking the window and entering"): it is drawn
    /// before any piece a player uses is made, a room's own pieces take its place as they are stood, and it comes back as they go.
    /// </summary>
    public sealed class StoreyFurniturePlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        /// <summary>A block this long has rooms at one end that are far from somebody standing at the other, metres.</summary>
        private const float LongBlock = 50.0f;

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            RoomDoorState.Shared.Clear();
            TakenFurniture.Shared.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FromTheStreetAStoreysFurnitureIsDrawnAndARoomsOwnPiecesTakeItsPlaceAsTheyAreStood()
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

            // A long block, and the furnished flat nearest an end of its first floor up: the other end's rooms are far from it.
            BuildingSite site = default;
            HomeRoom flat = null;
            var homes = new List<HomeRoom>();
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 60))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior == null || interior.FloorCount < 3 || Mathf.Max(candidate.Params.Width, candidate.Params.Depth) < LongBlock)
                {
                    continue;
                }
                homes.Clear();
                HomeRoom.OnStorey(candidate, 1, homes);
                foreach (HomeRoom home in homes)
                {
                    if (home.Claimable && FoundFurniture.In(home).Count >= 6 && (flat == null || home.Inside.center.magnitude > flat.Inside.center.magnitude))
                    {
                        flat = home;
                    }
                }
                if (flat != null)
                {
                    site = candidate;
                    break;
                }
            }
            Assert.IsNotNull(flat, "no furnished flat in a long block near the spawn");

            // Across the street from it, on the ground.
            Vector3 street = TestSites.At(site, site.CentreX, site.BaseHeight + 1.5f, site.CentreZ + site.Params.Depth * 0.5f + 20.0f);
            viewer.transform.position = street;
            streamer.StreamAround(street, int.MaxValue);
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);
            storeys.BuildAround(street);
            StoreyFurnitureView far = go.GetComponent<StoreyFurnitureView>();
            Assert.IsNotNull(far, "the city's streamer made nothing to draw furniture from afar");
            far.BuildAround(street);
            StoreyFurniture found = StoreyFurniture.Of(site, 1);
            int all = found.All.Length / 3;
            Assert.Greater(all, 0);
            Assert.AreEqual(all, far.TrianglesDrawn(site.Id, 1), "the first floor's furniture is not all drawn from across the street");
            Assert.AreEqual(0, Object.FindObjectsByType<HomeThing>(FindObjectsSortMode.None).Length, "pieces a player uses stand with nobody near");

            // The storeys two up from the viewer and more have none, and a block too far off has none.
            Assert.AreEqual(0, far.TrianglesDrawn(site.Id, 3), "furniture is drawn three storeys over the viewer");

            // Somebody walks into the flat: its own pieces are stood, and what is drawn from afar leaves the rooms that have theirs out.
            var view = go.AddComponent<HomeFurnitureView>();
            view.Streamer = streamer;
            RoomShell room = flat.Rooms[0];
            Vector3 feet = flat.ToWorld(room.Inside.center) + Vector3.up * 0.05f;
            viewer.transform.position = feet + Vector3.up * 1.5f;
            storeys.BuildAround(viewer.transform.position);
            view.Look(world, feet);
            far.BuildAround(viewer.transform.position);
            Assert.IsTrue(view.Shows(flat.Key), "the flat the viewer stands in has no pieces of its own");
            int Standing(StoreyFurniture storey)
            {
                int triangles = 0;
                for (int p = 0; p < storey.Count; p++)
                {
                    if (view.Shows(storey.Room[p])) triangles += (storey.Start[p + 1] - storey.Start[p]) / 3;
                }
                return triangles;
            }
            Assert.Greater(Standing(found), 0);
            Assert.AreEqual(all - Standing(found), far.TrianglesDrawn(site.Id, 1), "a room whose own pieces stand is still drawn from afar, or one that has none is not");

            // On the floor above, where only the rooms right overhead have theirs, somebody else carries a piece off: it alone goes.
            StoreyFurniture above = StoreyFurniture.Of(site, 2);
            int taken = -1;
            for (int p = 0; p < above.Count && taken < 0; p++)
            {
                if (!view.Shows(above.Room[p])) taken = p;
            }
            Assert.GreaterOrEqual(taken, 0, "every room of the floor above has its own pieces: none is left to take from");
            int drawnAbove = above.All.Length / 3 - Standing(above);
            Assert.AreEqual(drawnAbove, far.TrianglesDrawn(site.Id, 2));
            TakenFurniture.Shared.Take(above.Room[taken], above.Number[taken]);
            yield return null;
            int gone = (above.Start[taken + 1] - above.Start[taken]) / 3;
            Assert.AreEqual(drawnAbove - gone, far.TrianglesDrawn(site.Id, 2), "a piece that was taken is still drawn from afar");
            TakenFurniture.Shared.Clear();

            // Back out to the street: the flat's own pieces go, and it is drawn from afar again within the frame.
            viewer.transform.position = street;
            view.Look(world, street);
            Assert.IsFalse(view.Shows(flat.Key));
            yield return null;
            Assert.AreEqual(all, far.TrianglesDrawn(site.Id, 1), "a room whose own pieces went is left bare");

            // And as the game runs: dropped and worked out again off the main thread, it all comes back.
            far.Clear();
            Assert.AreEqual(0, far.TrianglesDrawn(site.Id, 1));
            float until = Time.realtimeSinceStartup + 10.0f;
            while (Time.realtimeSinceStartup < until && (far.Busy || far.TrianglesDrawn(site.Id, 1) != all))
            {
                yield return null;
            }
            Assert.AreEqual(all, far.TrianglesDrawn(site.Id, 1), "the furniture did not come back as the game ran");
        }
    }
}
