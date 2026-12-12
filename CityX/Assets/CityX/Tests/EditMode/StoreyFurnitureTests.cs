using System.Collections.Generic;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A storey's furniture as it is drawn for an eye outside its rooms (StoreyFurniture; owner, 2026-12-11: "instead of furniture just
    /// appearing in a room that was seemingly empty before breaking the window and entering"): every piece found on the storey, each where
    /// the piece a player uses stands and the size it is, and a piece or a room left out by leaving its own triangles out.
    /// </summary>
    public sealed class StoreyFurnitureTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        /// <summary>How far a piece drawn from afar may be from where the one a player uses stands, metres.</summary>
        private const float Apart = 0.01f;

        /// <summary>The box round each kind of piece as a player's stands shut, worked out once.</summary>
        private static readonly Dictionary<string, Bounds> Boxes = new Dictionary<string, Bounds>();

        [Test]
        public void AStoreysFurnitureIsEveryPieceFoundOnItWhereItStandsAndTheSizeItIs()
        {
            int storeys = 0, pieces = 0, vertices = 0, triangles = 0, most = 0;
            var watch = new System.Diagnostics.Stopwatch();
            var homes = new List<HomeRoom>();
            foreach (BuildingSite site in TestSites.NearSpawn(World, 8))
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior == null || interior.FloorCount < 2)
                {
                    continue;
                }
                watch.Start();
                StoreyFurniture far = StoreyFurniture.Of(site, 1);
                watch.Stop();
                homes.Clear();
                HomeRoom.OnStorey(site, 1, homes);
                int p = 0;
                foreach (HomeRoom home in homes)
                {
                    List<PlacedFurniture> found = FoundFurniture.In(home);
                    for (int i = 0; i < found.Count; i++, p++)
                    {
                        Assert.Less(p, far.Count, "a piece found on the storey is not drawn");
                        Assert.AreEqual(home.Key, far.Room[p]);
                        Assert.AreEqual(i, far.Number[p]);
                        Bounds drawn = BoundsOf(far, p), stands = Standing(home, found[i]);
                        Assert.Less(Vector3.Distance(drawn.min, stands.min), Apart, $"a {found[i].What.Kind} is not drawn where it stands");
                        Assert.Less(Vector3.Distance(drawn.max, stands.max), Apart, $"a {found[i].What.Kind} is not drawn the size it is");
                    }
                }
                Assert.AreEqual(p, far.Count, "more is drawn than was found");
                Assert.AreEqual(far.All.Length, far.Start[far.Count]);
                storeys++;
                pieces += far.Count;
                vertices += far.Vertices.Length;
                triangles += far.All.Length / 3;
                most = Mathf.Max(most, far.All.Length / 3);
            }
            Assert.Greater(storeys, 10, "few storeys looked at");
            Assert.Greater(pieces, storeys * 20, "the storeys are all but bare");
            Debug.Log($"CityX storey furniture: {storeys} storeys, {pieces / storeys} pieces, {vertices / storeys} vertices and {triangles / storeys} triangles "
                + $"a storey (the most {most} triangles); {watch.Elapsed.TotalMilliseconds / storeys:0.0} ms a storey to work out.");
        }

        [Test]
        public void ABuildingWithNoFloorPlanHasItsCornerRoomsPieces()
        {
            int rooms = 0, pieces = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(World, 8))
            {
                if (!HomeRoom.HasCornerRooms(site))
                {
                    continue;
                }
                for (int floor = 0; floor < 2; floor++)
                {
                    HomeRoom room = HomeRoom.Of(site, floor);
                    StoreyFurniture far = StoreyFurniture.Of(site, floor);
                    if (room == null)
                    {
                        Assert.AreEqual(0, far.Count, "furniture is drawn on a floor with no room");
                        continue;
                    }
                    List<PlacedFurniture> found = FoundFurniture.In(room);
                    Assert.AreEqual(found.Count, far.Count);
                    for (int i = 0; i < found.Count; i++)
                    {
                        Bounds drawn = BoundsOf(far, i), stands = Standing(room, found[i]);
                        Assert.Less(Vector3.Distance(drawn.min, stands.min), Apart, $"a {found[i].What.Kind} is not drawn where it stands");
                        Assert.Less(Vector3.Distance(drawn.max, stands.max), Apart, $"a {found[i].What.Kind} is not drawn the size it is");
                    }
                    rooms++;
                    pieces += found.Count;
                }
            }
            Assert.Greater(rooms, 10, "few corner rooms looked at");
            Assert.Greater(pieces, rooms, "the corner rooms are all but bare");
        }

        [Test]
        public void APieceThatWasTakenAndARoomWhosePiecesStandAreLeftOutAndNothingElse()
        {
            StoreyFurniture far = null;
            foreach (BuildingSite site in TestSites.NearSpawn(World, 8))
            {
                InteriorPlan interior = InteriorPlan.For(site);
                if (interior != null && interior.FloorCount >= 2)
                {
                    far = StoreyFurniture.Of(site, 1);
                    if (far.Count > 40 && !far.Room[0].Equals(far.Room[far.Count - 1]))
                    {
                        break;
                    }
                }
            }
            Assert.IsNotNull(far, "no furnished storey near the spawn");
            var into = new int[far.All.Length];

            Assert.AreEqual(far.All.Length, far.Triangles(room => false, (room, number) => false, into), "something is left out with nothing hidden");
            CollectionAssert.AreEqual(far.All, into);
            Assert.AreEqual(0, far.Triangles(room => true, (room, number) => false, into), "something is drawn with every room hidden");

            // One room's pieces stand: its run goes, the rest is drawn as it was, in order.
            RoomKey stands = far.Room[far.Count / 2];
            int roomsRun = 0;
            var expected = new List<int>();
            for (int p = 0; p < far.Count; p++)
            {
                int length = far.Start[p + 1] - far.Start[p];
                if (far.Room[p].Equals(stands)) roomsRun += length;
                else expected.AddRange(new System.ArraySegment<int>(far.All, far.Start[p], length));
            }
            Assert.Greater(roomsRun, 0);
            int written = far.Triangles(room => room.Equals(stands), (room, number) => false, into);
            Assert.AreEqual(far.All.Length - roomsRun, written);
            CollectionAssert.AreEqual(expected, new System.ArraySegment<int>(into, 0, written));

            // One piece was taken: only its triangles go.
            int taken = far.Count - 1;
            written = far.Triangles(room => false, (room, number) => room.Equals(far.Room[taken]) && number == far.Number[taken], into);
            Assert.AreEqual(far.Start[taken], written, "the last piece's triangles, and only they, should be gone");
        }

        /// <summary>The box round piece <paramref name="p"/> as it is drawn, in the building's frame.</summary>
        private static Bounds BoundsOf(StoreyFurniture far, int p)
        {
            var bounds = new Bounds(far.Vertices[far.All[far.Start[p]]], Vector3.zero);
            for (int i = far.Start[p]; i < far.Start[p + 1]; i++)
            {
                bounds.Encapsulate(far.Vertices[far.All[i]]);
            }
            return bounds;
        }

        /// <summary>The box round a piece a player uses as it stands shut (FurnitureModel), in the building's frame.</summary>
        private static Bounds Standing(HomeRoom room, PlacedFurniture piece)
        {
            if (!Boxes.TryGetValue(piece.What.ItemId, out Bounds own))
            {
                Boxes[piece.What.ItemId] = own = FurnitureModel.BoundsOf(piece.What);
            }
            Quaternion turn = Quaternion.Euler(0.0f, piece.Yaw, 0.0f);
            var at = new Vector3(piece.At.x, room.FloorY + piece.What.MountHeight, piece.At.y);
            var bounds = new Bounds(at + turn * own.min, Vector3.zero);
            for (int corner = 1; corner < 8; corner++)
            {
                var point = new Vector3((corner & 1) != 0 ? own.max.x : own.min.x, (corner & 2) != 0 ? own.max.y : own.min.y, (corner & 4) != 0 ? own.max.z : own.min.z);
                bounds.Encapsulate(at + turn * point);
            }
            return bounds;
        }
    }
}
