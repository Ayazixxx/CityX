using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The pattern in the open spaces' paving and their bigger pieces (docs/OPEN_SPACE.md section 13; owner, 2026-12-10, with pictures of
    /// a tiled boulevard with trees in long beds, a square of block tables under sails and a pocket park of lawns with red chairs and
    /// curved benches): which block gets which pattern; that its joints and its lawns are laid IN the paving, at the paving's own height
    /// (laid over it they sank under it where the ground curved: the pocket park's lawn had a pale hole); and that the new pieces stand in
    /// the city.
    /// </summary>
    public sealed class OpenPavingTests
    {
        private const int Seed = CitySeed.Default;
        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));
        private static PlanWorld Plan => World.Plan;

        [Test]
        public void ASquareIsSlabsAPromenadeIsBandedAndAParkIsPlain()
        {
            int squares = 0, plain = 0;
            foreach (int index in Plan.Data.PlazaBlocks)
            {
                OpenSpaceLayout layout = OpenSpace.LayoutFor(Plan, index);
                if (layout == null) continue;
                OpenPaving paving = OpenSpace.PavingOf(Plan, index);
                switch (layout.Role)
                {
                    case OpenSpaceRole.Plaza:
                        Assert.AreEqual(OpenSpace.SquareSlab, paving.AlongEvery, $"block {index}: a square's slabs");
                        Assert.AreEqual(OpenSpace.SquareSlab, paving.AcrossEvery, $"block {index}: a square's slabs are square");
                        Assert.AreEqual(1.0, paving.Along.Length, 1e-9, $"block {index}: laid by no direction");
                        squares++;
                        break;
                    case OpenSpaceRole.QuietCourt:
                        Assert.AreEqual(OpenSpace.CourtSlab, paving.AlongEvery, $"block {index}: a court's slabs");
                        break;
                    case OpenSpaceRole.Promenade:
                        Assert.IsTrue(paving.AlongEvery > 0.0 && paving.AcrossEvery == 0.0, $"block {index}: a promenade is banded across its walk only");
                        break;
                    default:
                        Assert.IsFalse(paving.Patterned, $"block {index}: a {layout.Role} with a pattern in its paving");
                        plain++;
                        break;
                }
            }
            Assert.Greater(squares, 3, "need squares to check");
            Assert.Greater(plain, 3, "need plain blocks to check");
        }

        /// <summary>A block of a role near the middle of the test city, and the chunk its middle is in.</summary>
        private static bool Find(System.Func<OpenSpaceLayout, bool> wanted, out int index, out OpenSpaceLayout layout)
        {
            foreach (int i in Plan.Data.PlazaBlocks)
            {
                layout = OpenSpace.LayoutFor(Plan, i);
                if (layout != null && Plan.Data.Blocks[i].Paved && wanted(layout))
                {
                    index = i;
                    return true;
                }
            }
            index = -1;
            layout = null;
            return false;
        }

        /// <summary>The paving buffer of the chunk a point is in, and its origin.</summary>
        private static MeshBuffer PavingAt(Vec2 p, out Vector3 origin)
        {
            int cx = PlanWorld.ChunkOf(p.X), cy = PlanWorld.ChunkOf(p.Y);
            origin = new Vector3(cx * (float)PlanWorld.ChunkSize, 0.0f, cy * (float)PlanWorld.ChunkSize);
            var pavement = new MeshBuffer();
            CitySurfaceBuilder.Build(World, cx, cy, origin, new MeshBuffer(), pavement, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), false);
            return pavement;
        }

        /// <summary>How many of a buffer's upward triangles a test takes, each with every corner at the paving's own height.</summary>
        private static int CountAtThePavingsHeight(MeshBuffer pavement, Vector3 origin, System.Func<Vec2, Color32, int, bool> takes, string what)
        {
            int count = 0;
            List<Vector3> verts = pavement.Vertices;
            for (int i = 0; i + 2 < pavement.Triangles.Count; i += 3)
            {
                int ia = pavement.Triangles[i], ib = pavement.Triangles[i + 1], ic = pavement.Triangles[i + 2];
                Vector3 middle = (verts[ia] + verts[ib] + verts[ic]) / 3.0f;
                SurfaceLook.Unpack(pavement.Colors[ia], out Color32 tint, out int slice, out _);
                if (!takes(new Vec2(middle.x + origin.x, middle.z + origin.z), tint, slice)) continue;
                count++;
                foreach (int k in new[] { ia, ib, ic })
                {
                    // (A hair in from the corner: on the very edge of a block cut level, the ground is the terrace's on one side and the
                    // pavement's on the other.)
                    Vector3 corner = Vector3.Lerp(verts[k], middle, 0.02f);
                    double expected = Plan.GroundHeight(corner.x + origin.x, corner.z + origin.z) + CitySurfaceBuilder.RoadLift + CitySurfaceBuilder.KerbHeight;
                    Assert.AreEqual(expected, verts[k].y + origin.y, 0.005, $"{what} is not at the paving's height: it lies over it, or under");
                }
            }
            return count;
        }

        [Test]
        public void ASquaresJointsAreLaidInItsPavingAtThePavingsHeight()
        {
            Assert.IsTrue(Find(l => l.Role == OpenSpaceRole.Plaza, out int index, out _), "no square to check");
            PlanBlock block = Plan.Data.Blocks[index];
            Vec2 middle = PlanMath.Centroid(block.Inner);
            MeshBuffer pavement = PavingAt(middle, out Vector3 origin);
            // The joints: dark slabs (the paving's slice, far darker than any paving) inside the block's kerb.
            int joints = CountAtThePavingsHeight(pavement, origin,
                (p, tint, slice) => slice == SurfaceLook.Paving && tint.r < 130 && PlanMath.PointInPolygon(p, block.Inner), $"block {index}: a joint");
            Assert.Greater(joints, 20, $"block {index}: a square with no joints in its paving");
        }

        [Test]
        public void ALawnIsLaidInThePavingAtThePavingsHeight()
        {
            Assert.IsTrue(Find(l => l.Lawns.Count > 0, out int index, out OpenSpaceLayout layout), "no block with a lawn to check");
            Vec2[] lawn = layout.Lawns[0];
            MeshBuffer pavement = PavingAt(PlanMath.Centroid(lawn), out Vector3 origin);
            int grass = CountAtThePavingsHeight(pavement, origin, (p, tint, slice) => slice == SurfaceLook.Earth && PlanMath.PointInPolygon(p, lawn), $"block {index}: the lawn");
            Assert.Greater(grass, 4, $"block {index}: no grass laid in the lawn's outline");
            // And no paving left in its place: nothing of the paving's or the setts' slice lies inside the lawn at the paving's height (the
            // terrain under the block, a kerb's height lower, is another matter).
            int under = 0;
            List<Vector3> verts = pavement.Vertices;
            for (int i = 0; i + 2 < pavement.Triangles.Count; i += 3)
            {
                int ia = pavement.Triangles[i];
                Vector3 middle = (verts[ia] + verts[pavement.Triangles[i + 1]] + verts[pavement.Triangles[i + 2]]) / 3.0f;
                var p = new Vec2(middle.x + origin.x, middle.z + origin.z);
                SurfaceLook.Unpack(pavement.Colors[ia], out _, out int slice, out _);
                double paving = Plan.GroundHeight(p.X, p.Y) + CitySurfaceBuilder.RoadLift + CitySurfaceBuilder.KerbHeight;
                if ((slice == SurfaceLook.Paving || slice == SurfaceLook.Setts) && Inset(lawn, p, 0.3) && System.Math.Abs(middle.y + origin.y - paving) < 0.08) under++;
            }
            Assert.AreEqual(0, under, $"block {index}: the paving is still laid where the lawn is");
        }

        /// <summary>Whether a point is inside an outline and at least so far from every side of it.</summary>
        private static bool Inset(Vec2[] outline, Vec2 p, double by)
        {
            if (!PlanMath.PointInPolygon(p, outline)) return false;
            for (int i = 0; i < outline.Length; i++)
            {
                if (PlanMath.DistanceToSegment(p, outline[i], outline[(i + 1) % outline.Length], out _) < by) return false;
            }
            return true;
        }

        [Test]
        public void TheBiggerPiecesStandInTheCity()
        {
            var counts = new Dictionary<OpenProp, int>();
            void Count(IEnumerable<OpenPiece> pieces)
            {
                foreach (OpenPiece piece in pieces)
                {
                    counts[piece.Kind] = (counts.TryGetValue(piece.Kind, out int n) ? n : 0) + 1;
                }
            }
            foreach (int index in Plan.Data.PlazaBlocks)
            {
                OpenSpaceLayout layout = OpenSpace.LayoutFor(Plan, index);
                if (layout != null) Count(layout.Pieces);
            }
            int beds = 0;
            foreach (EdgeGeometry g in Plan.Geometry.Edges)
            {
                if (g == null || !PedestrianStreets.Is(Plan, g.Edge)) continue;
                foreach (OpenPiece piece in PedestrianStreets.Furniture(Plan, g))
                {
                    if (piece.Kind != OpenProp.TreeBed) continue;
                    beds++;
                    // A walk's width of street is left either side of the bed.
                    double off = System.Math.Abs(Vec2.Dot(piece.At - g.A, g.Dir.Perp));
                    Assert.LessOrEqual(off + piece.HalfZ, g.HalfWidth - PedestrianStreets.WalkWidth + 1e-6, $"street {g.Edge.Id}: a bed with no walk beside it");
                }
            }
            int Of(OpenProp kind) => counts.TryGetValue(kind, out int n) ? n : 0;
            Debug.Log($"[OpenPaving] beds on pedestrian streets {beds}; in the blocks: tree beds {Of(OpenProp.TreeBed)}, block tables {Of(OpenProp.BlockTable)}, " +
                $"lounge chairs {Of(OpenProp.LoungeChair)}, curved benches {Of(OpenProp.ArcBench)}");
            Assert.Greater(beds, 5, "no long beds of trees down the pedestrian streets");
            Assert.Greater(Of(OpenProp.LoungeChair), 5, "no lounge chairs in the parks");
            Assert.Greater(Of(OpenProp.ArcBench), 2, "no curved benches by the lawns");
        }
    }
}
