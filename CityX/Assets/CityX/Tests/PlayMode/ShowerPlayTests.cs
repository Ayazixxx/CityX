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
    /// A shower's water (owner, 2026-12-10: "both with running water you can press e to turn on"): E on a shower of the city turns it on
    /// for everybody who has it in view (World.RunningWater), its water falls from the rose to the floor, and E turns it off; a shower
    /// come upon already running is running; the tutorial house's is this machine's own.
    /// </summary>
    public sealed class ShowerPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            RunningWater.Clear();
            yield return null;
        }

        /// <summary>A shower of the city as HomeFurnitureView stands it: the thing E works on, and its water.</summary>
        private HomeThing Shower(OldGuysHouse.FurnitureKind kind, Vector3 at, RoomKey room, int piece, out ShowerSpray spray)
        {
            var shower = new GameObject(kind.ToString());
            shower.transform.position = at;
            _made.Add(shower);
            var thing = shower.AddComponent<HomeThing>();
            thing.Room = room;
            thing.Piece = piece;
            thing.ItemId = HomeFurniture.IdOf(kind);
            Assert.IsTrue(ShowerFittings.TryGet(kind, out ShowerFitting fitting));
            spray = ShowerSpray.On(shower, fitting, thing.Tap);
            return thing;
        }

        [UnityTest]
        public IEnumerator EOnAShowerRunsItsWaterForEverybodyAndEAgainStopsIt()
        {
            var room = new RoomKey(7, 2, InteriorPlan.FirstRoomNumber);
            foreach (OldGuysHouse.FurnitureKind kind in new[] { OldGuysHouse.FurnitureKind.Shower, OldGuysHouse.FurnitureKind.Bathtub })
            {
                int piece = (int)kind;
                HomeThing thing = Shower(kind, new Vector3(piece * 4.0f, 0.0f, 0.0f), room, piece, out ShowerSpray spray);
                // The same shower as another machine shows it.
                Shower(kind, new Vector3(piece * 4.0f, 0.0f, 30.0f), room, piece, out ShowerSpray theirs);
                var player = new GameObject("Player");
                _made.Add(player);
                yield return null;
                StringAssert.Contains("Turn on the water", thing.Keys);
                Assert.IsFalse(spray.Running);

                thing.Use(player);
                Assert.IsTrue(RunningWater.IsOn(thing.Tap), $"{kind}: E did not turn the water on");
                Assert.IsTrue(spray.Running && theirs.Running, $"{kind}: the water does not run where the shower is shown");
                StringAssert.Contains("Turn off the water", thing.Keys);
                var water = spray.GetComponentsInChildren<ParticleSystem>();
                Assert.AreEqual(2, water.Length, $"{kind}: the falling water and its splash");
                for (float waited = 0.0f; waited < 1.5f; waited += Time.deltaTime) yield return null;
                ShowerFittings.TryGet(kind, out ShowerFitting fitting);
                foreach (ParticleSystem drops in water)
                {
                    Assert.IsTrue(drops.isPlaying, $"{kind}: {drops.name} does not play");
                    Assert.Greater(drops.particleCount, 10, $"{kind}: {drops.name} has hardly a drop");
                }
                // The falling water is between the rose and the floor, under the rose.
                var particles = new ParticleSystem.Particle[water[0].particleCount];
                int count = water[0].GetParticles(particles);
                Vector3 rose = thing.transform.TransformPoint(fitting.Rose);
                float lowest = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = particles[i].position;
                    Assert.LessOrEqual(at.y, rose.y + 0.05f, $"{kind}: water over the rose");
                    Assert.Less(new Vector2(at.x - rose.x, at.z - rose.z).magnitude, fitting.Spread + 0.25f, $"{kind}: water far from under the rose");
                    lowest = Mathf.Min(lowest, at.y);
                }
                Assert.Less(lowest, fitting.Floor + 0.6f, $"{kind}: the water does not reach the floor");
                Assert.Greater(lowest, fitting.Floor - 0.5f, $"{kind}: the water falls through the floor");
                Assert.IsNotNull(spray.GetComponent<AudioSource>().clip, $"{kind}: the water is silent");

                thing.Use(player);
                Assert.IsFalse(RunningWater.IsOn(thing.Tap), $"{kind}: E did not turn the water off");
                Assert.IsFalse(spray.Running || theirs.Running, $"{kind}: the water still runs");
                Assert.IsFalse(water[0].isEmitting, $"{kind}: the rose still gives water");
            }
        }

        [UnityTest]
        public IEnumerator AShowerComeUponRunningIsRunning()
        {
            var tap = new TapKey(new RoomKey(9, 1, InteriorPlan.FirstRoomNumber + 1), 3);
            RunningWater.Set(tap, true);   // turned on while nobody here had it in view
            HomeThing thing = Shower(OldGuysHouse.FurnitureKind.Shower, Vector3.zero, tap.Room, tap.Piece, out ShowerSpray spray);
            yield return null;
            Assert.IsTrue(spray.Running, "a shower left running is dry when one gets there");
            StringAssert.Contains("Turn off the water", thing.Keys);
        }

        [UnityTest]
        public IEnumerator TheTutorialHousesShowerIsThisMachinesOwn()
        {
            var bath = new GameObject("Bath");
            _made.Add(bath);
            ShowerFittings.TryGet(OldGuysHouse.FurnitureKind.Bathtub, out ShowerFitting fitting);
            ShowerTap tap = ShowerTap.On(bath, fitting, "Bathtub");
            yield return null;
            Assert.AreEqual("[E] Turn on the water", tap.Keys);
            tap.Use(bath);
            Assert.IsTrue(tap.Running);
            Assert.AreEqual("[E] Turn off the water", tap.Keys);
            Assert.AreEqual(0, RunningWater.AllOn().Count, "the tutorial house's water was told to the city");
            tap.Use(bath);
            Assert.IsFalse(tap.Running);
        }
    }
}
