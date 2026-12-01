using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The sky hub built and stood on (SkyHubBuilder, docs/SKY_HUB.md): the island alone, no stair to it (owner, 2026-11-30). A body set down in
    /// its middle stands on it, the wall round its edge keeps a walking body on, the rock has no holes, and every piece collides. The real body
    /// and an island built on its own, so the city's streaming is not part of it.
    /// </summary>
    public sealed class SkyHubPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        /// <summary>A hub over open flat ground at the origin.</summary>
        private static readonly SkyHubPlan Plan = new SkyHubPlan(0.0, 0.0, 0.0);

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
        }

        private SkyHubSite Hub()
        {
            var site = new GameObject("SkyHubSite").AddComponent<SkyHubSite>();
            _made.Add(site.gameObject);
            site.Structure = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            site.PlaceOn(Plan);
            return site;
        }

        private GameObject Body(Vector3 at, Vector3 facing)
        {
#if UNITY_EDITOR
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.LookRotation(facing));
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            return body;
#else
            return null;
#endif
        }

        /// <summary>Where the tutorial's ending sets the player down: the middle of the island, a little over its floor.</summary>
        [UnityTest]
        public IEnumerator ABodySetDownInTheMiddleStandsOnTheIsland()
        {
            Hub();
            Physics.SyncTransforms();
            GameObject body = Body(new Vector3(0.0f, (float)Plan.IslandTop + 0.5f, 0.0f), Vector3.forward);
            var locomotion = body.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < 2.0f; t += Step)
            {
                locomotion.Tick(new LocomotionInput { Move = Vector2.zero }, Step);
                yield return null;
            }
            Assert.AreEqual((float)Plan.IslandTop, body.transform.position.y, 0.3f, "the body is not standing on the island's floor");
            Assert.IsTrue(locomotion.IsGrounded, "the body is not on the ground");
        }

        [UnityTest]
        public IEnumerator TheWallRoundTheIslandKeepsAWalkingBodyOn()
        {
            Hub();
            Physics.SyncTransforms();
            foreach (float yaw in new[] { 0.0f, 90.0f, 180.0f, 270.0f })
            {
                Vector3 outward = Quaternion.Euler(0.0f, yaw, 0.0f) * Vector3.forward;
                GameObject body = Body(outward * ((float)SkyHubPlan.IslandRadius - 12.0f) + Vector3.up * ((float)Plan.IslandTop + 0.2f), outward);
                var walker = body.GetComponent<PlayerLocomotion>();
                for (float t = 0.0f; t < 4.0f; t += Step)
                {
                    walker.Tick(new LocomotionInput { Move = Vector2.up, YawDegrees = yaw }, Step);
                    yield return null;
                }
                Vector3 p = body.transform.position;
                Assert.Less(new Vector2(p.x, p.z).magnitude, SkyHubPlan.IslandRadius, $"the wall let a body walking toward {yaw} degrees off the island");
                Assert.Greater(p.y, (float)Plan.IslandTop - 0.5f, "the body fell");
            }
        }

        /// <summary>The rock under the island has no holes: its faces look outward (one wound the wrong way lets the sky through; it was seen from the street).</summary>
        [UnityTest]
        public IEnumerator TheRocksFacesLookOutward()
        {
            SkyHubSite site = Hub();
            Physics.SyncTransforms();
            Mesh rock = null;
            foreach (MeshFilter filter in site.Built.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "Rock") rock = filter.sharedMesh;
            }
            Assert.IsNotNull(rock, "no rock");
            Vector3[] v = rock.vertices;
            int[] t = rock.triangles;
            int against = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 facing = Vector3.Cross(b - a, c - a);
                Vector3 middle = (a + b + c) / 3.0f;
                // Seen from outside and below, a drawn face looks out and down from the axis.
                Vector3 outward = new Vector3(middle.x, 0.0f, middle.z);
                if (Vector3.Dot(facing, outward + Vector3.down * outward.magnitude) <= 0.0f) against++;
            }
            Assert.Less(against, t.Length / 3 / 20, $"{against} of the rock's {t.Length / 3} faces look into it: the sky shows through there");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryPieceCollidesAndThereIsNoStair()
        {
            SkyHubSite site = Hub();
            MeshRenderer[] parts = site.Built.GetComponentsInChildren<MeshRenderer>();
            int triangles = 0;
            foreach (MeshRenderer part in parts)
            {
                Assert.IsNotNull(part.GetComponent<MeshCollider>(), $"{part.name} has no collider: a body would fall through it");
                Assert.IsFalse(part.name.StartsWith("Stair") || part.name == "Landing", $"{part.name}: the hub has no stair for now");
                Bounds bounds = part.bounds;
                Assert.Greater(bounds.min.y, (float)Plan.IslandTop - SkyHubBuilder.RockDepth - 1.0f, $"{part.name} reaches down toward the city");
                triangles += part.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            }
            Assert.AreEqual(2, parts.Length, "the island is its top and its rock");
            Assert.Less(triangles, 5000, "the island has grown past what it costs to draw now");
            yield return null;
        }
    }
}
