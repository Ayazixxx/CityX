using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// The places to sit (owner, 2026-12-10: "make it so you can press E to sit on chairs/couches/seats"): each one named is the front
    /// edge of a seat as it is drawn, indoors (FurnitureSeats against FurnitureKit) and out (SeatSites, noted by what draws the benches
    /// and chairs into the chunks, grown and turned as they were): the seat's top is just behind it, and nothing of the seat before it
    /// where the sitter's shins hang (a body sat further back had its legs through the seat's front).
    /// </summary>
    public sealed class SeatTests
    {
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(CitySeed.Default));
        private static PlanWorld Plan => World.Plan;

        /// <summary>A seat's top is looked for this far behind its front edge, and its end this far before it, metres.</summary>
        private const float Behind = 0.06f, Before = 0.12f;

        /// <summary>The highest face of a mesh over (x, z) that is no higher than <paramref name="below"/>; NaN with none.</summary>
        private static float TopUnder(MeshBuffer mesh, float x, float z, float below)
        {
            float top = float.NaN;
            List<Vector3> v = mesh.Vertices;
            for (int i = 0; i + 2 < mesh.Triangles.Count; i += 3)
            {
                Vector3 a = v[mesh.Triangles[i]], b = v[mesh.Triangles[i + 1]], c = v[mesh.Triangles[i + 2]];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-9f) continue;   // seen edge on from above
                float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, wc = 1.0f - wa - wb;
                if (wa < 0.0f || wb < 0.0f || wc < 0.0f) continue;
                float y = wa * a.y + wb * b.y + wc * c.y;
                if (y <= below && (float.IsNaN(top) || y > top)) top = y;
            }
            return top;
        }

        [Test]
        public void EveryPlaceOnTheFurnitureIsOnTopOfItsSeat()
        {
            foreach (Kind kind in new[] { Kind.Sofa, Kind.Armchair, Kind.Chair, Kind.Toilet })
            {
                var mesh = new MeshBuffer();
                FurnitureKit.Add(mesh, new OldGuysHouse.Furniture(kind, Vector3.zero, 0.0f, Color.gray));
                IReadOnlyList<SeatPlace> places = FurnitureSeats.Of(kind);
                Assert.Greater(places.Count, 0, $"{kind}: nowhere to sit on it");
                foreach (SeatPlace place in places)
                {
                    Assert.AreEqual(0.0f, place.Yaw, "the probes below take the piece's own front");
                    float top = TopUnder(mesh, place.At.x, place.At.z - Behind, place.At.y + 0.3f);
                    Assert.AreEqual(place.At.y, top, 0.02f, $"{kind}: the place at {place.At} is not the edge of the seat drawn there");
                    float before = TopUnder(mesh, place.At.x, place.At.z + Before, place.At.y + 0.3f);
                    Assert.IsTrue(float.IsNaN(before) || before < place.At.y - 0.25f, $"{kind}: the seat goes on before the place at {place.At} (to {before}): shins would hang in it");
                }
            }
            Assert.IsFalse(FurnitureSeats.IsSeat(Kind.Bed), "a bed is claimed with E, not sat on");
            Assert.AreEqual(0, FurnitureSeats.Of(Kind.Wardrobe).Count);
        }

        /// <summary>Builds the chunk a point is in, as the game does near the player, and gives its structures and where it stands.</summary>
        private static MeshBuffer BuildChunkAt(Vec2 p, out Vector3 origin)
        {
            int cx = (int)System.Math.Floor(p.X / PlanWorld.ChunkSize), cy = (int)System.Math.Floor(p.Y / PlanWorld.ChunkSize);
            origin = new Vector3((float)(cx * PlanWorld.ChunkSize), 0.0f, (float)(cy * PlanWorld.ChunkSize));
            var structures = new MeshBuffer();
            CityMeshBuilder.BuildChunk(World, cx, cy, origin, new MeshBuffer(), new MeshBuffer(), structures, new MeshBuffer(), new MeshBuffer());
            return structures;
        }

        [Test]
        public void EverySeatAChunkNotesIsOnTopOfSomethingItDrew()
        {
            SeatSites.Clear();
            var seen = new Dictionary<string, int>();
            var built = new HashSet<(int, int)>();
            var near = new List<SeatSite>();
            int checkedSeats = 0;
            void Check(Vec2 at)
            {
                var key = ((int)System.Math.Floor(at.X / PlanWorld.ChunkSize), (int)System.Math.Floor(at.Y / PlanWorld.ChunkSize));
                if (built.Count >= 14 || !built.Add(key)) return;
                MeshBuffer structures = BuildChunkAt(at, out Vector3 origin);
                near.Clear();
                var middle = new Vector3((float)((key.Item1 + 0.5) * PlanWorld.ChunkSize), 0.0f, (float)((key.Item2 + 0.5) * PlanWorld.ChunkSize));
                SeatSites.Near(new Vector3(middle.x, (float)Plan.GroundHeight(middle.x, middle.z), middle.z), (float)PlanWorld.ChunkSize, near);
                foreach (SeatSite site in near)
                {
                    Vector3 local = site.At - origin;
                    if (local.x < 0.0f || local.z < 0.0f || local.x > PlanWorld.ChunkSize || local.z > PlanWorld.ChunkSize) continue;   // a neighbour's, built before
                    Assert.AreEqual(1.0f, site.Facing.magnitude, 1e-3f, $"a {site.Name}'s facing is no direction");
                    Vector3 behind = local - site.Facing * Behind;
                    float top = TopUnder(structures, behind.x, behind.z, local.y + 0.3f);
                    Assert.AreEqual(local.y, top, 0.03f, $"a {site.Name} noted at {site.At} is not the edge of a seat the chunk drew there");
                    seen[site.Name] = (seen.TryGetValue(site.Name, out int n) ? n : 0) + 1;
                    checkedSeats++;
                }
            }
            foreach (int index in Plan.Data.PlazaBlocks)
            {
                OpenSpaceLayout layout = OpenSpace.LayoutFor(Plan, index);
                if (layout == null) continue;
                foreach (OpenPiece piece in layout.Pieces)
                {
                    if (piece.Kind == OpenProp.Bench || piece.Kind == OpenProp.UmbrellaTable || piece.Kind == OpenProp.LoungeChair || piece.Kind == OpenProp.SeatBlock
                        || piece.Kind == OpenProp.PicnicTable || piece.Kind == OpenProp.TreeBed || piece.Kind == OpenProp.ArcBench || piece.Kind == OpenProp.BlockTable)
                    {
                        Check(piece.At);
                        break;
                    }
                }
            }
            Debug.Log($"[Seats] {checkedSeats} seats in {built.Count} chunks: {string.Join(", ", seen)}");
            Assert.Greater(checkedSeats, 40, "hardly a seat noted in chunks full of them");
            Assert.IsTrue(seen.ContainsKey(SeatSites.Bench), "no bench noted");
            Assert.IsTrue(seen.ContainsKey(SeatSites.Chair), "no chair noted");
            SeatSites.Clear();
        }

        [Test]
        public void TheDistantVersionOfAChunkNotesNone()
        {
            SeatSites.Clear();
            foreach (int index in Plan.Data.PlazaBlocks)
            {
                OpenSpaceLayout layout = OpenSpace.LayoutFor(Plan, index);
                if (layout == null || !layout.Pieces.Exists(piece => piece.Kind == OpenProp.Bench)) continue;
                Vec2 at = layout.Pieces.Find(piece => piece.Kind == OpenProp.Bench).At;
                var here = new Vector3((float)at.X, (float)Plan.GroundHeight(at.X, at.Y), (float)at.Y);
                var near = new List<SeatSite>();
                BuildChunkAt(at, out _);
                SeatSites.Near(here, 3.0f, near);
                Assert.Greater(near.Count, 0, "the bench's chunk noted no seat by it");
                int cx = (int)System.Math.Floor(at.X / PlanWorld.ChunkSize), cy = (int)System.Math.Floor(at.Y / PlanWorld.ChunkSize);
                CityMeshBuilder.BuildChunk(World, cx, cy, new Vector3((float)(cx * PlanWorld.ChunkSize), 0.0f, (float)(cy * PlanWorld.ChunkSize)),
                    new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), far: true);
                near.Clear();
                SeatSites.Near(here, 3.0f, near);
                Assert.AreEqual(0, near.Count, "a chunk seen from afar still has seats to sit on");
                SeatSites.Clear();
                return;
            }
            Assert.Fail("no bench in an open space of this city");
        }
    }
}
