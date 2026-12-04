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
    /// The game's adverts as pictures (AdvertArt; owner, 2026-12-04: the PHIZZ "TASTE THE PHIZZ" advert on the monorail's cars and on
    /// billboards): the picture is among the game's resources, and a roof billboard that carries it has it hung on its own face, in
    /// front of its paint, upright and facing the street; glowing by night only where the board is floodlit and has power.
    /// </summary>
    public sealed class AdvertPicturePlayTests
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
            PowerGrid.Reset();
            yield return null;
        }

        [Test]
        public void ThePhizzAdvertIsAmongTheGamesResourcesInABillboardsShape()
        {
            Texture2D picture = AdvertArt.Picture(RoofBillboards.Phizz);
            Assert.IsNotNull(picture, "the PHIZZ advert is not among the game's resources (run CityX/SourceArt/Phizz/phizz_taste_advert.ps1)");
            Assert.AreEqual(RoofBillboards.PosterAspect, picture.width / (float)picture.height, 0.02f, "the picture is not the shape the boards hang it in");
            Assert.IsNotNull(AdvertArt.Material(RoofBillboards.Phizz, false), "no material to hang it with");
            Assert.AreNotSame(AdvertArt.Material(RoofBillboards.Phizz, false), AdvertArt.Material(RoofBillboards.Phizz, true), "a floodlit board's picture is hung with the unlit one's material");
        }

        [UnityTest]
        public IEnumerator ABoardThatCarriesAPictureHasItHungOnItsFace()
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
            var posters = go.GetComponent<BillboardPosters>();
            Assert.IsNotNull(posters, "the city's boards have no pictures");
            posters.enabled = false;   // the test says where the viewer is and whether it is night

            // A floodlit board with a picture, on a building that had no power: given it, its picture glows by night.
            BuildingSite site = default;
            RoofBillboard board = default;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 80))
            {
                RoofBillboard b = RoofBillboards.For(candidate);
                if (b.Poster != 0 && b.Floodlit && !PowerGrid.HasPowerFromTheStart(candidate))
                {
                    site = candidate;
                    board = b;
                    break;
                }
            }
            Assert.IsTrue(board.Exists, "no floodlit board with a picture near the spawn");
            float roof = site.BaseHeight + site.Params.Height;
            Vector3 middle = TestSites.At(site, site.CentreX, roof, site.CentreZ);
            viewer.transform.position = middle;
            streamer.StreamAround(middle, int.MaxValue);
            yield return null;
            Physics.SyncTransforms();

            posters.Look(middle, false);
            GameObject frame = posters.PanelOf(site.Id);
            Assert.IsNotNull(frame, "a board that carries a picture has none hung on it");
            Transform picture = frame.transform.GetChild(0);
            Vector3 outward = CityMeshBuilder.WallNormal(site, WindowGrid.Wall.North);
            Assert.Greater(Vector3.Dot(-picture.forward, outward), 0.99f, "the picture does not face the street");
            Assert.Less(Vector3.Angle(picture.up, Vector3.up), 1.0f, "the picture is not upright");
            Assert.LessOrEqual(picture.lossyScale.x, board.Width - 0.2f, "the picture is wider than its board");
            Assert.LessOrEqual(picture.lossyScale.y, board.Height - 0.2f, "the picture is taller than its board");
            Assert.AreEqual(RoofBillboards.PosterAspect, picture.lossyScale.x / picture.lossyScale.y, 0.01f, "the picture is stretched");
            Assert.That(picture.position.y, Is.InRange(roof + board.Lift, roof + board.Lift + board.Height), "the picture is not at its board's height");
            // On the board itself: from the street side the board's face is just behind it.
            Assert.IsTrue(Physics.Raycast(picture.position + outward * 2.0f, -outward, out RaycastHit hit, 4.0f, ~0, QueryTriggerInteraction.Ignore), "no board behind the picture");
            Assert.That(hit.distance, Is.InRange(2.0f, 2.2f), "the picture does not hang on its board's face");

            MeshRenderer renderer = picture.GetComponent<MeshRenderer>();
            Assert.AreSame(AdvertArt.Material(board.Poster, false), renderer.sharedMaterial, "by day the picture glows");
            posters.Look(middle, true);
            Assert.AreSame(AdvertArt.Material(board.Poster, false), renderer.sharedMaterial, "by night the picture of a board with no power glows");
            PowerGrid.Restore(site.Id);
            posters.Look(middle, false);
            posters.Look(middle, true);
            Assert.AreSame(AdvertArt.Material(board.Poster, true), renderer.sharedMaterial, "by night a floodlit board's picture is dark on a building with power");

            posters.Look(middle + Vector3.right * (2.0f * BillboardPosters.DropChunks * (float)CityX.World.Plan.PlanWorld.ChunkSize), false);
            Assert.IsNull(posters.PanelOf(site.Id), "a board far behind keeps its picture");
        }
    }
}
