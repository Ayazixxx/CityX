using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// The showers (owner, 2026-12-10: "make both walk in shower types and bathtub with curtain shower types. both with running water you
    /// can press e to turn on"): both kinds stand in the city's bathrooms; each is drawn with its rose where its water falls from and
    /// room under it for a 2.6 m body, a way into the walk-in a body's width and more; and which showers run is one state for
    /// everybody, forgotten with the world.
    /// </summary>
    public sealed class ShowerTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));

        [TearDown]
        public void TearDown()
        {
            RunningWater.Clear();
        }

        private static MeshBuffer Drawn(Kind kind)
        {
            var mesh = new MeshBuffer();
            FurnitureKit.Add(mesh, new OldGuysHouse.Furniture(kind, Vector3.zero, 0.0f, Color.white));
            return mesh;
        }

        /// <summary>Whether any face of a mesh reaches into a box.</summary>
        private static bool AnythingIn(MeshBuffer mesh, Vector3 min, Vector3 max)
        {
            var box = new Bounds();
            box.SetMinMax(min, max);
            List<Vector3> v = mesh.Vertices;
            for (int i = 0; i + 2 < mesh.Triangles.Count; i += 3)
            {
                var face = new Bounds(v[mesh.Triangles[i]], Vector3.zero);
                face.Encapsulate(v[mesh.Triangles[i + 1]]);
                face.Encapsulate(v[mesh.Triangles[i + 2]]);
                if (face.Intersects(box)) return true;
            }
            return false;
        }

        [Test]
        public void EachShowerHasItsRoseOverRoomForABody()
        {
            foreach (Kind kind in new[] { Kind.Shower, Kind.Bathtub })
            {
                Assert.IsTrue(ShowerFittings.TryGet(kind, out ShowerFitting fitting), $"{kind} has no shower");
                MeshBuffer mesh = Drawn(kind);
                Vector3 rose = fitting.Rose;
                Assert.IsTrue(AnythingIn(mesh, rose + new Vector3(-0.05f, -0.01f, -0.05f), rose + new Vector3(0.05f, 0.03f, 0.05f)), $"{kind}: no rose drawn where its water falls from");
                // Where the body stands: on the tray, or perched between a bath's rims (its footing is a metre wide, the bath's inside less).
                float stands = kind == Kind.Bathtub ? ShowerFittings.BathRim : fitting.Floor;
                Assert.Greater(rose.y, stands + BodyRig.StandingHeight + 0.1f, $"{kind}: the rose is in a standing body's head");
                Assert.IsFalse(AnythingIn(mesh, new Vector3(rose.x - 0.3f, fitting.Floor + 0.03f, rose.z - 0.28f), new Vector3(rose.x + 0.3f, rose.y - 0.02f, rose.z + 0.28f)),
                    $"{kind}: something stands where the water falls");
                Assert.IsTrue(AnythingIn(mesh, new Vector3(rose.x - 0.05f, fitting.Floor - 0.05f, rose.z - 0.05f), new Vector3(rose.x + 0.05f, fitting.Floor + 0.001f, rose.z + 0.05f)),
                    $"{kind}: no floor where the water lands");
            }
            Assert.IsFalse(ShowerFittings.TryGet(Kind.Basin, out _));
        }

        [Test]
        public void AWalkInShowerHasAWayInABodysWidthAndTheBathARimToStepOver()
        {
            MeshBuffer shower = Drawn(Kind.Shower);
            float front = ShowerFittings.ShowerDepth, radius = 0.5f;   // the body's controller is a metre across
            bool wayIn = false;
            for (float x = -ShowerFittings.ShowerHalfWidth + radius; x <= ShowerFittings.ShowerHalfWidth - radius + 1e-3f && !wayIn; x += 0.05f)
            {
                wayIn = !AnythingIn(shower, new Vector3(x - radius, 0.35f, front - 0.2f), new Vector3(x + radius, BodyRig.StandingHeight + 0.15f, front + 0.2f));
            }
            Assert.IsTrue(wayIn, "nowhere along a walk-in shower's front does a body fit through");
            Assert.IsTrue(AnythingIn(shower, new Vector3(-ShowerFittings.ShowerHalfWidth, 1.0f, front - 0.1f), new Vector3(-0.5f, 1.2f, front + 0.1f)), "no glass across the rest of its front");
            Assert.LessOrEqual(ShowerFittings.BathRim, BodyRig.StandingHeight * StepUpProbe.MaxRiseFraction, "a bath's rim is too high to step over");
        }

        [Test]
        public void BothKindsStandInTheCitysBathrooms()
        {
            int bathrooms = 0, baths = 0, showers = 0, both = 0;
            int seen = 0;
            for (int id = 0; id < World.BuildingCount && bathrooms < 600; id++)
            {
                BuildingSite site = World.Building(id);
                InteriorPlan plan = site.Exists ? InteriorPlan.For(site) : null;
                if (plan == null || seen++ % 9 != 0) continue;
                var homes = new List<HomeRoom>();
                HomeRoom.OnStorey(site, Mathf.Min(1, plan.FloorCount - 1), homes);
                foreach (HomeRoom home in homes)
                {
                    if (home.Rooms == null) continue;
                    foreach (RoomShell room in home.Rooms)
                    {
                        if (room.Type != RoomType.Bathroom) continue;
                        List<PlacedFurniture> found = RoomFurnishing.In(room, plan);
                        bool bath = found.Exists(piece => piece.What.Kind == Kind.Bathtub), shower = found.Exists(piece => piece.What.Kind == Kind.Shower);
                        bathrooms++;
                        if (bath) baths++;
                        if (shower) showers++;
                        if (bath && shower) both++;
                    }
                }
            }
            Debug.Log($"[Showers] {bathrooms} bathrooms: {baths} with a bath, {showers} with a walk-in shower");
            Assert.Greater(bathrooms, 100, "need bathrooms to look at");
            Assert.AreEqual(0, both, "a bathroom with a bath and a shower too");
            Assert.Greater(baths, bathrooms * 0.2f, "hardly a bath with a curtain");
            Assert.Greater(showers, bathrooms * 0.2f, "hardly a walk-in shower");
            Assert.Greater(baths + showers, bathrooms * 0.7f, "bathrooms with nothing to wash in");
        }

        [Test]
        public void AShowerRunsForEverybodyUntilItIsTurnedOffOrTheWorldForgotten()
        {
            var tap = new TapKey(new RoomKey(12, 3, InteriorPlan.FirstRoomNumber + 2), 1);
            var other = new TapKey(tap.Room, 2);
            var heard = new List<(TapKey, bool)>();
            System.Action<TapKey, bool> listen = (key, on) => heard.Add((key, on));
            var relay = new Relay();
            RunningWater.Changed += listen;
            RunningWater.Relay = relay;
            try
            {
                RunningWater.Turn(tap);
                Assert.IsTrue(RunningWater.IsOn(tap));
                Assert.IsFalse(RunningWater.IsOn(other), "the next piece of the room runs too");
                Assert.AreEqual((tap, true), heard[0]);
                Assert.AreEqual((tap, true), relay.Sent[0], "a turn here was not told to the session");
                RunningWater.Set(tap, true);
                Assert.AreEqual(1, heard.Count, "told twice of what did not change");
                RunningWater.Set(other, true);   // heard from another machine: not sent back
                Assert.AreEqual(1, relay.Sent.Count);
                CollectionAssert.AreEquivalent(new[] { tap, other }, RunningWater.AllOn());
                RunningWater.Turn(tap);
                Assert.IsFalse(RunningWater.IsOn(tap));
                WorldMemory.Forget();
                Assert.IsFalse(RunningWater.IsOn(other), "a new world begins with a shower running");
                Assert.AreEqual((other, false), heard[heard.Count - 1]);
            }
            finally
            {
                RunningWater.Changed -= listen;
                RunningWater.Relay = null;
            }
        }

        [Test]
        public void TheServerTakesOnlyATapThatCanExist()
        {
            var good = new ShowerTapMessage { Building = 3, Floor = 2, Room = InteriorPlan.FirstRoomNumber, Piece = 4, On = true };
            Assert.IsTrue(RunningWaterNetwork.Acceptable(good));
            good.Piece = -1;
            Assert.IsFalse(RunningWaterNetwork.Acceptable(good), "a piece before the first");
            good.Piece = RunningWaterNetwork.MaxPiece + 1;
            Assert.IsFalse(RunningWaterNetwork.Acceptable(good));
            good.Piece = 0;
            good.Building = -5;
            Assert.IsFalse(RunningWaterNetwork.Acceptable(good), "a building that is none");
        }

        private sealed class Relay : IRunningWaterRelay
        {
            public readonly List<(TapKey, bool)> Sent = new List<(TapKey, bool)>();

            public void Send(TapKey key, bool on) => Sent.Add((key, on));
        }
    }
}
