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
    /// A light switch in a real building with its inside walls built (owner, 2026-12-11: "they should not be flickable through walls"):
    /// the real body looking at the switch of the room it stands in has it named and flips it with E's own call; standing in the next room,
    /// behind the wall the plate is on and looking straight at where it is, it has nothing of that room's.
    /// </summary>
    public sealed class LightSwitchPlayTests
    {
        private const int Seed = CitySeed.Default;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            RoomLights.Clear();
        }

        [UnityTest]
        public IEnumerator ASwitchIsNamedAndFlippedFromItsOwnRoomAndNotThroughTheWallBehindIt()
        {
#if UNITY_EDITOR
            var world = new CityWorld(Seed);
            // A room whose switch has another room right behind the wall it is on.
            BuildingSite site = default;
            RoomLightPlan room = null;
            Vector2 behind = default;
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 24))
            {
                InteriorPlan interior = InteriorPlan.For(candidate);
                if (interior == null || interior.FloorCount < 2) continue;
                List<RoomLightPlan> plans = RoomLighting.PlansFor(candidate, 1);
                foreach (RoomLightPlan plan in plans)
                {
                    Vector2 back = new Vector2(plan.Switch.x, plan.Switch.z) - new Vector2(plan.SwitchFacing.x, plan.SwitchFacing.z) * 1.3f;
                    Vector2 front = new Vector2(plan.Switch.x, plan.Switch.z) + new Vector2(plan.SwitchFacing.x, plan.SwitchFacing.z) * 1.3f;
                    bool roomBehind = plans.Exists(other => other != plan && Inset(other.Area, 0.7f).Contains(back));
                    if (roomBehind && Inset(plan.Area, 0.7f).Contains(front))
                    {
                        site = candidate;
                        room = plan;
                        behind = back;
                    }
                }
                if (room != null) break;
            }
            Assert.IsNotNull(room, "no room near the spawn with another behind its switch's wall");

            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = Seed;
            streamer.RadiusChunks = 1;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var storeys = go.AddComponent<StoreyDetailStreamer>();
            storeys.enabled = false;
            var switches = go.AddComponent<LightSwitchInteractor>();
            switches.enabled = false;
            go.SetActive(true);
            Vector3 plate = LightSwitchInteractor.SwitchPoint(site, room);
            Vector3 facing = LightSwitchInteractor.Facing(site, room);
            float floorY = plate.y - RoomLighting.SwitchHeight;
            streamer.StreamAround(plate, int.MaxValue);
            storeys.BuildAround(plate);
            Physics.SyncTransforms();
            yield return null;

            Vector3 inside = new Vector3(plate.x, floorY, plate.z) + facing * 1.3f;
            GameObject player = IndoorCameraPlayTests.Body(_made, inside);
            var eye = new GameObject("Eye") { tag = "MainCamera" };
            _made.Add(eye);
            eye.AddComponent<Camera>();
            yield return null;

            // In its own room, looking at it.
            Place(player, eye, inside, plate);
            switches.Stand(inside);
            Physics.SyncTransforms();
            var named = HoverTarget.Best(player.transform, out _) as LightSwitchTarget;
            Assert.IsNotNull(named, "looking at the switch from its own room, nothing is named");
            Assert.AreEqual(room.Key, named.Room, "another room's switch is named");
            Assert.AreEqual("[E] On", named.Keys);
            named.Use(player);
            Assert.IsTrue(RoomLights.IsOn(room.Key), "E did not switch the room on");
            Assert.AreEqual("[E] Off", named.Keys);

            // Looking away from it: not named.
            Place(player, eye, inside, inside + facing * 5.0f + Vector3.up * 2.0f);
            Assert.IsFalse(HoverTarget.Best(player.transform, out _) is LightSwitchTarget away && away.Room.Equals(room.Key), "named with its back to it");

            // In the room behind its wall, looking straight at where it is.
            Vector3 other = new Vector3(0.0f, floorY, 0.0f);
            site.LocalToWorld(behind.x, behind.y, out double bx, out double bz);
            other.x = (float)bx;
            other.z = (float)bz;
            Place(player, eye, other, plate);
            switches.Stand(other);
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Linecast(eye.transform.position, plate, ~0, QueryTriggerInteraction.Ignore), "there is no wall between the two rooms here");
            var through = HoverTarget.Best(player.transform, out _) as LightSwitchTarget;
            Assert.IsFalse(through != null && through.Room.Equals(room.Key), "the switch is named through the wall it is on");
#else
            yield break;
#endif
        }

        private static Rect Inset(Rect area, float by) => Rect.MinMaxRect(area.xMin + by, area.yMin + by, area.xMax - by, area.yMax - by);

        private static void Place(GameObject player, GameObject eye, Vector3 feet, Vector3 lookAt)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = feet;
            controller.enabled = true;
            Vector3 from = feet + Vector3.up * 2.2f;
            eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from, Vector3.up));
        }
    }
}
