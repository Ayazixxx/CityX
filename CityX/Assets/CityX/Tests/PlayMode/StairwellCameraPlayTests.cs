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
    /// The camera in a building's stairwell (owner, 2026-12-11: "the camera goes through walls when in a stairwell"): the real body and camera
    /// stand on the stairs of real buildings in a streamed city, looked round from every side, and nothing lies between the body and the camera,
    /// whichever way its faces turn.
    /// </summary>
    public sealed class StairwellCameraPlayTests
    {
        private const int Seed = CitySeed.Default;
        private const int Buildings = 6;
        private const int Yaws = 8;
        private static readonly float[] Pitches = { ThirdPersonCamera.DefaultPitch, 60.0f, -25.0f };
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            Physics.queriesHitBackfaces = false;
        }

        [UnityTest]
        public IEnumerator OnAStairwellsStepsTheCameraNeverLooksThroughAWall()
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            var world = new CityWorld(Seed);
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = Seed;
            streamer.RadiusChunks = 2;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            go.SetActive(true);

            GameObject player = null;
            ThirdPersonCamera follow = null;
            var failures = new List<string>();
            int looked = 0, buildings = 0, pulledIn = 0, unplaced = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(world, 40))
            {
                if (buildings >= Buildings) break;
                BuildingStairs.Layout layout = BuildingStairs.PlanFor(site);
                if (layout.Floors == null || layout.Floors.Length < 2 || layout.Floors[1] == null) continue;
                buildings++;
                for (int floor = 0; floor < 2; floor++)
                {
                StairPlan stair = layout.Floors[floor];
                if (stair == null) continue;
                float floorY = site.BaseHeight + floor * layout.Storey;
                Vector2[] route = stair.Route();
                Vector3 At(Vector2 local, float y)
                {
                    site.LocalToWorld(local.x, local.y, out double wx, out double wz);
                    return new Vector3((float)wx, y, (float)wz);
                }
                streamer.StreamAround(At(route[0], floorY), int.MaxValue);
                Physics.SyncTransforms();
                for (int f = 0; f < 10; f++) yield return null;
                if (player == null)
                {
                    player = IndoorCameraPlayTests.Body(_made, At(route[0], site.BaseHeight + 1.0f));
                    follow = IndoorCameraPlayTests.Rig(_made, player, 0.0f);
                }
                var controller = player.GetComponent<CharacterController>();
                for (int p = 1; p <= stair.Treads.Length; p += 2)
                {
                    float y = floorY + stair.Tops[p - 1];
                    Rect tread = stair.Treads[p - 1];
                    Vector2 inset = new Vector2(Mathf.Max(0.0f, tread.width * 0.5f - 0.55f), Mathf.Max(0.0f, tread.height * 0.5f - 0.55f));
                    foreach (Vector2 spot in new[] { tread.center, tread.center + inset, tread.center - inset })
                    {
                    controller.enabled = false;
                    player.transform.position = At(spot, y + 0.05f);
                    Physics.SyncTransforms();
                    // Where a body could not stand (the tread's height read from the plan is not the one built: a car park's decks), nothing is asked.
                    Vector3 feet = player.transform.position;
                    float height = player.GetComponent<PlayerLocomotion>().StandingHeight;
                    bool inSomething = false;
                    foreach (Collider other in Physics.OverlapCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * (height - 0.5f), 0.45f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        inSomething |= !other.transform.IsChildOf(player.transform);
                    }
                    if (inSomething)
                    {
                        unplaced++;
                        continue;
                    }
                    controller.enabled = true;
                    foreach (float pitch in Pitches)
                    for (int k = 0; k < Yaws; k++)
                    {
                        follow.Yaw = k * 360.0f / Yaws;
                        follow.Pitch = pitch;
                        for (int f = 0; f < 3; f++) yield return null;
                        Vector3 pivot = player.transform.position + Vector3.up * (player.GetComponent<PlayerLocomotion>().StandingHeight * follow.PivotHeightFraction);
                        Vector3 camera = follow.transform.position;
                        Physics.queriesHitBackfaces = true;
                        bool blocked = Physics.Linecast(pivot, camera, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player.transform);
                        if (!blocked && Physics.Linecast(camera, pivot, out RaycastHit back, ~0, QueryTriggerInteraction.Ignore) && !back.transform.IsChildOf(player.transform))
                        {
                            blocked = true;
                            hit = back;
                        }
                        Physics.queriesHitBackfaces = false;
                        looked++;
                        float arm = Vector3.Distance(pivot, camera);
                        if (arm < follow.Distance - 0.5f) pulledIn++;
                        if (blocked)
                        {
                            bool facing = Vector3.Dot(hit.normal, camera - pivot) < 0.0f;
                            failures.Add($"building {site.Id} ({BuildingTypes.For(site)}, {stair.Kind}{(stair.Enclosed ? " core" : "")}) floor {floor} step {p}/{stair.Treads.Length} yaw {follow.Yaw:0} pitch {pitch:0}: {hit.collider.name} ({hit.collider.GetType().Name}, " +
                                $"{(facing ? "front" : "back")} face) {Vector3.Distance(pivot, hit.point):0.00} m from the pivot, camera {Vector3.Distance(pivot, camera):0.00} m out");
                        }
                    }
                    }
                }
                }
            }
            Debug.Log($"CityX stairwell camera: {buildings} buildings, {looked} looks, {failures.Count} through a wall; {pulledIn} pulled in by one; {unplaced} spots where no body stands\n" + string.Join("\n", failures));
            Assert.Greater(buildings, 0, "no building with a stair near the spawn");
            Assert.Greater(pulledIn, looked / 2, "the stairwells' walls were not there to pull the camera in");
            Assert.IsEmpty(failures, $"{failures.Count} of {looked} looks went through a wall");
#else
            yield break;
#endif
        }
    }
}
