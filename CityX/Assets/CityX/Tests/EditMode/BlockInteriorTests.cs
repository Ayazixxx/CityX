using System;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The inside of a block (LotSubdivider.Interiors, World/Ground/BlockGrounds; owner, 2026-11-30: "there is still a lot of empty space in between
    /// buildings this where alleyways or pedestrians zones or parking lots should be, start incorporating fences as well"): alleys and courts
    /// that can be walked into from a street, nothing built in them, every lot on a street or an alley, the ground round the buildings put to
    /// use, fences that stand on open ground with a way through where there is a gate, and no hole in the ground where a patch was cut out
    /// of the paving.
    /// </summary>
    public sealed class BlockInteriorTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));
        private static PlanWorld Plan => World.Plan;

        private static double RingDistance(IList<Vec2> ring, Vec2 p)
        {
            double best = double.MaxValue;
            for (int i = 0; i < ring.Count; i++)
            {
                best = Math.Min(best, PlanMath.DistanceToSegment(p, ring[i], ring[(i + 1) % ring.Count], out _));
            }
            return best;
        }

        [Test]
        public void TheCityHasAlleysAndCourtsOfEveryUse()
        {
            int alleys = 0, open = 0;
            var roles = new Dictionary<CourtRole, int>();
            foreach (PlanBlock block in Plan.Data.Blocks)
            {
                if (block.Alleys != null)
                {
                    foreach (BlockAlley alley in block.Alleys)
                    {
                        alleys++;
                        if (alley.OpenA || alley.OpenB) open++;
                        Assert.That(alley.Width, Is.InRange(3.0, 14.0), "an alley no body fits down, or as wide as a street");
                        Assert.Greater(alley.Length, 1.0);
                    }
                }
                if (block.Courts == null) continue;
                foreach (BlockCourt court in block.Courts)
                {
                    roles.TryGetValue(court.Role, out int n);
                    roles[court.Role] = n + 1;
                }
            }
            TestContext.WriteLine($"{alleys} alleys ({open} opening onto a street); courts: {string.Join(", ", roles)}");
            Assert.Greater(alleys, 400, "hardly an alley in the city");
            Assert.Greater(open, alleys / 3, "few alleys open onto a street");
            foreach (CourtRole role in Enum.GetValues(typeof(CourtRole)))
            {
                Assert.IsTrue(roles.ContainsKey(role), $"no court is a {role}");
            }
        }

        [Test]
        public void EveryAlleyAndCourtCanBeWalkedIntoFromAStreet()
        {
            int checkedAlleys = 0, checkedCourts = 0;
            foreach (PlanBlock block in Plan.Data.Blocks)
            {
                int alleys = block.Alleys?.Count ?? 0, courts = block.Courts?.Count ?? 0;
                if (alleys + courts == 0) continue;
                // Reached: an alley with an end on the street; then whatever touches something reached, until nothing more is.
                var alleyReached = new bool[alleys];
                var courtReached = new bool[courts];
                for (int i = 0; i < alleys; i++) alleyReached[i] = block.Alleys[i].OpenA || block.Alleys[i].OpenB;
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    for (int i = 0; i < alleys; i++)
                    {
                        BlockAlley a = block.Alleys[i];
                        for (int c = 0; c < courts; c++)
                        {
                            bool touch = RingDistance(block.Courts[c].Poly, a.A) < a.Width || RingDistance(block.Courts[c].Poly, a.B) < a.Width
                                || PlanMath.PointInPolygon(a.A, block.Courts[c].Poly) || PlanMath.PointInPolygon(a.B, block.Courts[c].Poly);
                            if (!touch || alleyReached[i] == courtReached[c]) continue;
                            alleyReached[i] = courtReached[c] = true;
                            grew = true;
                        }
                        for (int k = 0; k < alleys; k++)
                        {
                            if (k == i || alleyReached[i] == alleyReached[k]) continue;
                            BlockAlley b = block.Alleys[k];
                            double reach = (a.Width + b.Width) * 0.5 + 0.5;
                            bool touch = PlanMath.DistanceToSegment(a.A, b.A, b.B, out _) < reach || PlanMath.DistanceToSegment(a.B, b.A, b.B, out _) < reach
                                || PlanMath.DistanceToSegment(b.A, a.A, a.B, out _) < reach || PlanMath.DistanceToSegment(b.B, a.A, a.B, out _) < reach;
                            if (!touch) continue;
                            alleyReached[i] = alleyReached[k] = true;
                            grew = true;
                        }
                    }
                    // A court inside another's lane is reached with it.
                    for (int c = 0; c < courts; c++)
                    {
                        for (int d = 0; d < courts; d++)
                        {
                            if (c == d || courtReached[c] == courtReached[d]) continue;
                            if (!PlanMath.PointInPolygon(PlanMath.Centroid(block.Courts[c].Poly), block.Courts[d].Poly)
                                && !PlanMath.PointInPolygon(PlanMath.Centroid(block.Courts[d].Poly), block.Courts[c].Poly)) continue;
                            courtReached[c] = courtReached[d] = true;
                            grew = true;
                        }
                    }
                }
                for (int i = 0; i < alleys; i++)
                {
                    checkedAlleys++;
                    Assert.IsTrue(alleyReached[i], $"an alley from {block.Alleys[i].A} to {block.Alleys[i].B} cannot be walked into from any street");
                }
                for (int c = 0; c < courts; c++)
                {
                    checkedCourts++;
                    Assert.IsTrue(courtReached[c], $"the {block.Courts[c].Role} court round {PlanMath.Centroid(block.Courts[c].Poly)} cannot be walked into from any street");
                }
            }
            Assert.Greater(checkedAlleys, 400);
            Assert.Greater(checkedCourts, 20);
        }

        [Test]
        public void NothingIsBuiltInAnAlleyOrAnOpenCourt()
        {
            foreach (PlanBlock block in Plan.Data.Blocks)
            {
                if (block.Alleys != null)
                {
                    foreach (BlockAlley alley in block.Alleys)
                    {
                        Vec2 dir = alley.Dir;
                        for (double t = 0.5; t < alley.Length; t += 2.0)
                        {
                            // (Its middle all the way; its sides clear of its ends, where a lot line that crosses it aslant cuts the corner off.)
                            bool ends = t < alley.Width || t > alley.Length - alley.Width;
                            foreach (double across in ends ? new[] { 0.0 } : new[] { -0.3, 0.0, 0.3 })
                            {
                                Vec2 p = alley.A + dir * t + dir.Perp * (across * alley.Width);
                                int site = Plan.BuildingAt(p.X, p.Y);
                                Assert.Less(site, 0, $"building {site} stands in the alley from {alley.A} to {alley.B}, {t:F0} m along");
                            }
                        }
                    }
                }
                if (block.Courts == null) continue;
                foreach (BlockCourt court in block.Courts)
                {
                    if (court.Role == CourtRole.Lane || court.Role == CourtRole.Parking) continue;   // their own buildings, their own car park
                    Vec2 middle = PlanMath.Centroid(court.Poly);
                    foreach (Vec2 corner in court.Poly)
                    {
                        for (double s = 0.1; s < 1.0; s += 0.2)
                        {
                            Vec2 p = middle + (corner - middle) * s;
                            int site = Plan.BuildingAt(p.X, p.Y);
                            Assert.Less(site, 0, $"building {site} stands in the {court.Role} court round {middle}");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryLotIsOnAStreetOrAnAlley()
        {
            int lots = 0, onAlleysOnly = 0;
            foreach (PlanLot lot in Plan.Data.Lots)
            {
                if (lot.Edges == null) continue;   // a mall's block, a court's car park
                lots++;
                bool street = false, alley = false;
                foreach (LotEdge edge in lot.Edges)
                {
                    street |= edge == LotEdge.Street;
                    alley |= edge == LotEdge.Alley;
                }
                Assert.AreEqual(lot.Lot.Length, lot.Edges.Length);
                Assert.IsTrue(street || alley, $"lot {lot.Id} of block {lot.BlockIndex} is cut off from every street and alley");
                Assert.AreNotEqual(LotEdge.Party, lot.Edges[lot.FrontEdge], $"lot {lot.Id}'s front is on neither a street nor an alley");
                if (!street) onAlleysOnly++;
            }
            TestContext.WriteLine($"{lots} lots, {onAlleysOnly} of them reached by an alley alone");
            Assert.Greater(onAlleysOnly, 100, "no lots behind the street's own");
        }

        [Test]
        public void EveryCarParkHasAWayInFromAStreetOrAnAlleyAndItsBaysDoNotOverlap()
        {
            // Owner, 2026-12-01: "make it so parking spots cant overlap with eachother. and make it so they have to have a entrance that connects
            // to a street maybe sometimes an entrance and a exit".
            Plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            int parks = 0, onStreet = 0, onAlley = 0, withExit = 0, bays = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 1500.0) continue;
                List<GroundPatch> patches = BlockGrounds.For(Plan, b);
                var all = new List<Vec2[]>();
                foreach (GroundPatch patch in patches)
                {
                    bool park = patch.Use == GroundUse.Parking && patch.Lot >= 0
                        || patch.Use == GroundUse.Underpass && BlockGrounds.UnderpassKindOf(patch) == BlockGrounds.UnderpassKind.Parking;
                    if (!park)
                    {
                        Assert.IsEmpty(patch.Bays, $"block {b}: bays on a {patch.Use} that is no car park");
                        continue;
                    }
                    parks++;
                    Assert.IsNotEmpty(patch.Entrances, $"block {b}: a car park with no way in");
                    if (patch.Entrances.Count > 1) withExit++;
                    foreach (CarParkEntrance way in patch.Entrances)
                    {
                        Assert.AreEqual(BlockGrounds.DriveWidth, (way.B - way.A).Length, 0.01, "an opening not a drive wide");
                        if (way.OntoStreet)
                        {
                            onStreet++;
                            Assert.That(way.KerbOut, Is.InRange(0.3, BlockGrounds.MostKerbOut));
                            Assert.Less(RingDistance(block.Inner, way.Middle + way.Out * way.KerbOut), 0.05, $"block {b}: a drive that does not reach the kerb");
                            Assert.Less(RingDistance(block.Outer, way.Middle), 0.8, $"block {b}: a drive onto the street from off the lot line");
                        }
                        else
                        {
                            onAlley++;
                            Vec2 beyond = way.Middle + way.Out * 1.0;
                            Assert.IsTrue(patches.Exists(p => (p.Use == GroundUse.Alley || p.Use == GroundUse.Passage || p.Use == GroundUse.Lane) && PlanMath.PointInPolygon(beyond, p.Poly)),
                                $"block {b}: a way in onto neither a street nor an alley");
                        }
                        // The fence is open across it.
                        foreach (FenceRun run in patch.Fences)
                        {
                            Vec2 dir = (run.B - run.A).Normalized;
                            for (double t = 0.0; t <= run.Length; t += 0.3)
                            {
                                Vec2 p = run.A + dir * t;
                                if (run.InGate(t)) continue;
                                double along = Vec2.Dot(p - way.Middle, (way.B - way.A).Normalized), off = Math.Abs(Vec2.Dot(p - way.Middle, way.Out));
                                Assert.IsFalse(Math.Abs(along) < BlockGrounds.DriveWidth * 0.5 - 0.1 && off < 0.5, $"block {b}: a fence across a car park's way in");
                            }
                        }
                    }
                    foreach (Vec2[] bay in patch.Bays)
                    {
                        bays++;
                        foreach (Vec2 corner in bay) Assert.IsTrue(BlockGrounds.Inside(patch.Poly, corner, 0.0), $"block {b}: a bay off its car park");
                        foreach (CarParkEntrance way in patch.Entrances)
                        {
                            Vec2 mid = (bay[0] + bay[2]) * 0.5;
                            double across = Math.Abs(Vec2.Dot(mid - way.Middle, way.Out.Perp)), deep = Vec2.Dot(way.Middle - mid, way.Out);
                            Assert.IsFalse(across < BlockGrounds.DriveWidth * 0.5 && deep > 0.0 && deep < 8.0, $"block {b}: a bay in the drive in");
                        }
                    }
                    all.AddRange(patch.Bays);
                }
                for (int i = 0; i < all.Count; i++)
                {
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        Vec2 mi = (all[i][0] + all[i][2]) * 0.5, mj = (all[j][0] + all[j][2]) * 0.5;
                        if ((mi - mj).Length > 8.0) continue;
                        bool hit = BlockGrounds.Inside(all[i], mj, 0.05) || BlockGrounds.Inside(all[j], mi, 0.05);
                        foreach (Vec2 p in all[j]) hit |= BlockGrounds.Inside(all[i], p, 0.05);
                        foreach (Vec2 p in all[i]) hit |= BlockGrounds.Inside(all[j], p, 0.05);
                        Assert.IsFalse(hit, $"block {b}: two bays overlap at ({mi.X:F1}, {mi.Y:F1})");
                    }
                }
            }
            TestContext.WriteLine($"{parks} car parks: ways in onto a street {onStreet}, onto an alley {onAlley}; {withExit} with a way out too; {bays} bays");
            Assert.Greater(parks, 30, "need a real sample");
            Assert.Greater(onStreet, 10);
            Assert.Greater(onAlley, 5);
            Assert.Greater(withExit, 5, "no car park has a way out as well as a way in");
        }

        [Test]
        public void ACarParksDriveIsLaidAcrossThePavementDownToTheRoad()
        {
            // The pavement and its kerb are cut away under the drive, and the drive slopes from the car park's edge down to the road.
            Plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            var built = new Dictionary<(int, int), (MeshBuffer ground, MeshBuffer pavement, Vector3 origin)>();
            int looked = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count && looked < 12; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 700.0) continue;
                foreach (GroundPatch patch in BlockGrounds.For(Plan, b))
                {
                    foreach (CarParkEntrance way in patch.Entrances)
                    {
                        if (!way.OntoStreet || way.KerbOut < 1.5 || looked >= 12) continue;
                        looked++;
                        Vec2 half = way.Middle + way.Out * (way.KerbOut * 0.5);
                        float ground = (float)Plan.GroundHeight(half.X, half.Y);
                        float drive = ground + CitySurfaceBuilder.RoadLift + CitySurfaceBuilder.KerbHeight * 0.5f;
                        Assert.IsTrue(StairLaneTests.SurfaceNear(World, built, half, drive - 0.04f, drive + 0.04f, false),
                            $"block {b}: no drive half way across the pavement at ({half.X:F1}, {half.Y:F1})");
                        float paving = ground + CitySurfaceBuilder.RoadLift + CitySurfaceBuilder.KerbHeight;
                        Assert.IsFalse(StairLaneTests.SurfaceNear(World, built, half, paving - 0.02f, paving + 0.02f, false),
                            $"block {b}: the pavement still laid over the drive at ({half.X:F1}, {half.Y:F1})");
                    }
                }
            }
            Assert.Greater(looked, 3, "no drive onto a street near the spawn");
        }

        [Test]
        public void NoGroundIsLaidTwiceAtOneHeight()
        {
            // Owner, 2026-12-01, of a camp's floor beside an expressway: "keep glitching into the streets below and its leaving these weird
            // fragments rapidly spazzing". The lane round a block's middle was its whole court, and the lots, yards and camps inside it were
            // laid over it at the same height. Where two patches overlap the smaller is laid and the bigger drawn round it (GroundPatch.Over):
            // every point of a block is drawn by one patch at the most.
            Plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            int sampled = 0, settled = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 1200.0) continue;
                List<GroundPatch> patches = BlockGrounds.For(Plan, b);
                foreach (GroundPatch patch in patches)
                {
                    if (patch.Over.Count > 0) settled++;
                }
                double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
                foreach (Vec2 v in block.Outer)
                {
                    x0 = Math.Min(x0, v.X); z0 = Math.Min(z0, v.Y); x1 = Math.Max(x1, v.X); z1 = Math.Max(z1, v.Y);
                }
                for (double x = x0 + 0.75; x < x1; x += 1.5)
                {
                    for (double z = z0 + 0.75; z < z1; z += 1.5)
                    {
                        var p = new Vec2(x, z);
                        GroundPatch drawn = null;
                        foreach (GroundPatch patch in patches)
                        {
                            if (!PlanMath.PointInPolygon(p, patch.Poly)) continue;
                            bool round = false;
                            foreach (Vec2[] over in patch.Over) round |= PlanMath.PointInPolygon(p, over);
                            if (round) continue;
                            Assert.IsNull(drawn, $"block {b} at ({x:F1}, {z:F1}): a {drawn?.Use} and a {patch.Use} both laid there");
                            drawn = patch;
                            // ... and nothing of a bigger patch stands in a smaller one laid over it.
                        }
                        sampled++;
                    }
                }
                foreach (GroundPatch patch in patches)
                {
                    foreach (OpenPiece piece in patch.Pieces)
                    {
                        foreach (Vec2[] over in patch.Over)
                        {
                            Assert.IsFalse(PlanMath.PointInPolygon(piece.At, over), $"block {b}: a {patch.Use}'s {piece.Kind} stands in a smaller patch laid over it");
                        }
                    }
                }
            }
            TestContext.WriteLine($"{sampled} points of the blocks within 1.2 km of the spawn; {settled} patches drawn round smaller ones laid over them");
            Assert.Greater(sampled, 100000, "need a real sample");
            Assert.Greater(settled, 5, "no patch lies over another: the case this guards is not in the sample");
        }

        [Test]
        public void ABigPieceByAnExpresswayIsLetOutInYardsWithLanesBetween()
        {
            // One piece beside an interchange's loop was 12,600 m2 of bare slabs with a few things round its rim. A piece bigger than
            // BlockGrounds.BigLeftover is a grid of yards, none bigger than a yard is, with the block's paving left as lanes between them.
            int big = 0, yards = 0, fenced = 0, furnished = 0;
            double side = BlockGrounds.CompoundSide + 10.0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Leftovers == null) continue;
                var own = BlockGrounds.For(Plan, b).FindAll(p => p.Use == GroundUse.Underpass);
                foreach (GroundPatch patch in own)
                {
                    Assert.LessOrEqual(PlanMath.SignedArea(patch.Poly), System.Math.Max(BlockGrounds.BigLeftover, side * side) + 1.0,
                        $"block {b}: a yard by the expressway of {PlanMath.SignedArea(patch.Poly):F0} m2: a bare field, not a yard");
                    if (!patch.Compound) continue;
                    yards++;
                    if (patch.Fences.Count > 0) fenced++;
                    if (patch.Pieces.Count > 0 || patch.Paint.Count > 0) furnished++;
                    // Clear of its neighbours by the lane: no other yard's corner within the lane of its middle's side of it.
                    foreach (GroundPatch other in own)
                    {
                        if (ReferenceEquals(other, patch) || !other.Compound) continue;
                        foreach (Vec2 corner in other.Poly)
                        {
                            Assert.IsFalse(BlockGrounds.Inside(patch.Poly, corner, 0.05), $"block {b}: two yards of one piece overlap");
                        }
                    }
                }
                foreach (Vec2[] piece in block.Leftovers)
                {
                    if (PlanMath.SignedArea(piece) <= BlockGrounds.BigLeftover) continue;
                    List<Vec2[]> parts = BlockGrounds.Compounds(piece, 12345U);
                    big++;
                    double covered = 0.0;
                    foreach (Vec2[] part in parts)
                    {
                        Assert.Greater(PlanMath.SignedArea(part), 0.0, "a yard wound the wrong way");
                        covered += PlanMath.SignedArea(part);
                        foreach (Vec2 corner in part)
                        {
                            Assert.IsTrue(BlockGrounds.Inside(piece, corner, -0.05), "a yard's corner outside the piece it was cut from");
                        }
                    }
                    Assert.Greater(parts.Count, 1, $"a piece of {PlanMath.SignedArea(piece):F0} m2 left whole");
                    Assert.Less(covered, PlanMath.SignedArea(piece) * 0.97, "no lanes left between the yards");
                    Assert.Greater(covered, PlanMath.SignedArea(piece) * 0.5, "more lane than yard");
                }
            }
            TestContext.WriteLine($"{big} big pieces by the expressways, let out in {yards} yards: {fenced} fenced, {furnished} with things or bays");
            Assert.Greater(big, 3, "need big pieces to check");
            Assert.Greater(furnished, yards * 0.6, "most yards have something in them");
            Assert.Greater(fenced, yards / 4, "few yards are fenced");
        }

        [Test]
        public void TheGroundRoundTheBuildingsIsPutToUse()
        {
            var uses = new Dictionary<GroundUse, int>();
            int patches = 0, fences = 0, gates = 0, things = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                List<GroundPatch> grounds = BlockGrounds.For(Plan, b);
                Assert.AreSame(grounds, BlockGrounds.For(Plan, b), "a block's ground is worked out afresh each time it is asked for");
                foreach (GroundPatch patch in grounds)
                {
                    patches++;
                    uses.TryGetValue(patch.Use, out int n);
                    uses[patch.Use] = n + 1;
                    Assert.GreaterOrEqual(patch.Poly.Length, 3);
                    Assert.Greater(PlanMath.SignedArea(patch.Poly), 0.0, "a patch wound the wrong way");
                    Vec2 middle = PlanMath.Centroid(patch.Poly);
                    Assert.IsTrue(PlanMath.PointInPolygon(middle, block.Inner), $"a {patch.Use} patch lies outside its block's kerb");
                    foreach (OpenPiece piece in patch.Pieces)
                    {
                        things++;
                        Assert.IsTrue(BlockGrounds.Inside(patch.Poly, piece.At, 0.0), $"a {piece.Kind} stands off its {patch.Use} patch");
                        Assert.Less(Plan.BuildingAt(piece.At.X, piece.At.Y), 0, $"a {piece.Kind} stands inside a building");
                    }
                    foreach (FenceRun run in patch.Fences)
                    {
                        fences++;
                        Assert.Greater(run.Length, 1.0);
                        if (run.GateAt >= 0.0)
                        {
                            gates++;
                            Assert.That(run.GateAt, Is.InRange(FenceRun.GateWidth * 0.5 - 0.01, run.Length - FenceRun.GateWidth * 0.5 + 0.01), "a gate hangs off the end of its fence");
                        }
                        Vec2 dir = (run.B - run.A) / run.Length;
                        for (double t = 0.75; t < run.Length; t += 1.5)
                        {
                            Vec2 p = run.A + dir * t;
                            Assert.Less(Plan.BuildingAt(p.X, p.Y, -0.3), 0, $"a fence runs through a building at {p}");
                        }
                    }
                    foreach ((Vec2 a, Vec2 c) in patch.Paint)
                    {
                        Assert.IsTrue(BlockGrounds.Inside(patch.Poly, a, 0.0) && BlockGrounds.Inside(patch.Poly, c, 0.0), "a bay's line runs off its car park");
                    }
                }
            }
            TestContext.WriteLine($"{patches} patches ({string.Join(", ", uses)}), {fences} fence runs ({gates} with a gate), {things} things on them");
            foreach (GroundUse use in Enum.GetValues(typeof(GroundUse)))
            {
                Assert.IsTrue(uses.ContainsKey(use), $"no ground in the city is a {use}");
            }
            Assert.Greater(fences, 1000, "hardly a fence in the city");
            Assert.Greater(gates, 100, "hardly a gate");
            Assert.Greater(things, 1000, "the alleys and yards are bare");
        }

        /// <summary>Whether a point is on an open car park, which lays its own asphalt (the paving is cut away under it).</summary>
        private static bool OnACarPark(Vec2 p)
        {
            foreach (BuildingSite site in Plan.Buildings)
            {
                if (!site.IsOpenGround || Math.Abs(site.CentreX - p.X) > 200.0 || Math.Abs(site.CentreZ - p.Y) > 200.0) continue;
                site.WorldToLocal(p.X, p.Y, out double lx, out double lz);
                if (Math.Abs(lx) <= site.Params.Width * 0.5 + 0.5 && Math.Abs(lz) <= site.Params.Depth * 0.5 + 0.5) return true;
            }
            return false;
        }

        [Test]
        public void NothingStandsInADoorwayOrAcrossAnOutsideStair()
        {
            int zones = 0, stairs = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b += 3)
            {
                List<Vec2[]> clear = BlockGrounds.KeepClearOf(Plan, b);
                if (clear.Count == 0) continue;
                zones += clear.Count;
                stairs += clear.Count - Plan.LotsOf(b).FindAll(lot => Plan.MainBuildingOf(lot.Id) >= 0).Count;
                foreach (GroundPatch patch in BlockGrounds.For(Plan, b))
                {
                    foreach (OpenPiece piece in patch.Pieces)
                    {
                        foreach (Vec2[] zone in clear)
                        {
                            Assert.IsFalse(BlockGrounds.Inside(zone, piece.At, 0.0), $"a {piece.Kind} stands in a doorway or on an outside stair at {piece.At}");
                        }
                    }
                    foreach (FenceRun run in patch.Fences)
                    {
                        Vec2 dir = (run.B - run.A) / run.Length;
                        for (double t = 0.3; t < run.Length; t += 1.2)
                        {
                            foreach (Vec2[] zone in clear)
                            {
                                Assert.IsFalse(BlockGrounds.Inside(zone, run.A + dir * t, 0.0), $"a fence runs across a doorway or an outside stair at {run.A + dir * t}");
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine($"{zones} places kept clear in a third of the blocks, {stairs} of them outside stairs");
            Assert.Greater(zones, 1000);
            Assert.Greater(stairs, 20, "no outside stair is kept clear: are the roof stairs and bridge stairs not found?");
        }

        [Test]
        public void CourtsAreOfSeveralKindsAndTheLandByTheExpresswaysIsUsed()
        {
            var courts = new Dictionary<BlockGrounds.CourtKind, int>();
            var under = new Dictionary<BlockGrounds.UnderpassKind, int>();
            int tents = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Leftovers != null)
                {
                    foreach (Vec2[] left in block.Leftovers)
                    {
                        Vec2 middle = PlanMath.Centroid(left);
                        Assert.IsTrue(PlanMath.PointInPolygon(middle, block.Inner), $"a leftover of block {b} lies outside it");
                        foreach (PlanLot lot in Plan.LotsOf(b))
                        {
                            Assert.IsFalse(PlanMath.PointInPolygon(middle, lot.Lot), $"a leftover of block {b} lies on lot {lot.Id}");
                        }
                    }
                }
                foreach (GroundPatch patch in BlockGrounds.For(Plan, b))
                {
                    if (patch.Use == GroundUse.Court)
                    {
                        courts.TryGetValue(BlockGrounds.CourtKindOf(patch), out int n);
                        courts[BlockGrounds.CourtKindOf(patch)] = n + 1;
                    }
                    if (patch.Use != GroundUse.Underpass) continue;
                    under.TryGetValue(BlockGrounds.UnderpassKindOf(patch), out int k);
                    under[BlockGrounds.UnderpassKindOf(patch)] = k + 1;
                    foreach (OpenPiece piece in patch.Pieces)
                    {
                        if (piece.Kind == OpenProp.Tent) tents++;
                        Assert.IsTrue(BlockGrounds.ClearOfTheExpressway(Plan, piece.At, 0.0), $"a {piece.Kind} stands under a deck too low to walk under, or against a pier, at {piece.At}");
                    }
                }
            }
            TestContext.WriteLine($"courts: {string.Join(", ", courts)}; by the expressways: {string.Join(", ", under)}; {tents} tents");
            foreach (BlockGrounds.CourtKind kind in Enum.GetValues(typeof(BlockGrounds.CourtKind)))
            {
                Assert.IsTrue(courts.ContainsKey(kind), $"no court is a {kind}");
            }
            foreach (BlockGrounds.UnderpassKind kind in Enum.GetValues(typeof(BlockGrounds.UnderpassKind)))
            {
                Assert.IsTrue(under.ContainsKey(kind), $"no land by an expressway is a {kind}");
            }
            Assert.Greater(tents, 10, "the camps have no tents");
        }

        [Test]
        public void EveryMachineLaysTheGroundOutAlike()
        {
            PlanWorld again = PlanWorld.Create(Seed, Plan.Data.Config);
            int compared = 0;
            for (int b = 0; b < Plan.Data.Blocks.Count && compared < 400; b += 7)
            {
                List<GroundPatch> one = BlockGrounds.For(Plan, b), two = BlockGrounds.For(again, b);
                Assert.AreEqual(one.Count, two.Count, $"block {b}");
                for (int i = 0; i < one.Count; i++)
                {
                    compared++;
                    Assert.AreEqual(one[i].Use, two[i].Use);
                    Assert.AreEqual(one[i].Poly.Length, two[i].Poly.Length);
                    Assert.AreEqual(one[i].Fences.Count, two[i].Fences.Count);
                    Assert.AreEqual(one[i].Pieces.Count, two[i].Pieces.Count);
                    for (int k = 0; k < one[i].Pieces.Count; k++)
                    {
                        Assert.AreEqual(one[i].Pieces[k].Kind, two[i].Pieces[k].Kind);
                        Assert.AreEqual(one[i].Pieces[k].At.X, two[i].Pieces[k].At.X, 0.0);
                    }
                }
            }
            Assert.Greater(compared, 100);
        }

        [Test]
        public void AYardsUseGoesByItsDistrict()
        {
            for (int i = 0; i <= 20; i++)
            {
                double roll = i / 20.0;
                Assert.AreNotEqual(GroundUse.Garden, BlockGrounds.YardUse(ZoneKind.Industrial, roll, 500.0, 20.0), "a garden among the sheds");
                Assert.AreNotEqual(GroundUse.Parking, BlockGrounds.YardUse(ZoneKind.Urban, roll, BlockGrounds.ParkingYardArea - 1.0, 20.0), "a car park too small for cars");
                Assert.AreNotEqual(GroundUse.Parking, BlockGrounds.YardUse(ZoneKind.Urban, roll, 500.0, BlockGrounds.ParkingYardWidth - 0.5), "a car park too narrow to turn in");
            }
            Assert.AreEqual(GroundUse.Parking, BlockGrounds.YardUse(ZoneKind.Urban, 0.0, 500.0, 20.0));
            Assert.AreEqual(GroundUse.Vacant, BlockGrounds.YardUse(ZoneKind.Residential, 0.99, 500.0, 20.0));
        }

        [Test]
        public void ThePatchesAreLaidWithNoHoleInTheGroundAndTheirFencesAreBuilt()
        {
            Plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            var built = new Dictionary<(int, int), (MeshBuffer ground, MeshBuffer pavement, Vector3 origin)>();
            int laid = 0;
            GroundPatch fenced = null;
            for (int b = 0; b < Plan.Data.Blocks.Count && laid < 60; b++)
            {
                PlanBlock block = Plan.Data.Blocks[b];
                if (block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 500.0) continue;
                foreach (GroundPatch patch in BlockGrounds.For(Plan, b))
                {
                    if (fenced == null && patch.Fences.Count > 0 && patch.Fences[0].GateAt < 0.0) fenced = patch;
                    Vec2 middle = PlanMath.Centroid(patch.Poly);
                    if (Plan.BuildingAt(middle.X, middle.Y, 1.0) >= 0 || OnACarPark(middle)) continue;   // under one of its lot's own wings, or a car park's own asphalt
                    float paving = (float)(Plan.GroundHeight(middle.X, middle.Y) + PlanBuildings.PavingRise);
                    // (Within half a metre: on a bank beside a levelled road the mesh, straight between its corners, lies a hand off the ground it follows.)
                    // Where an expressway's ramp comes down onto the ground the ramp is the ground (the paving and the patches are cut away under a
                    // deck lying low, CitySurfaceBuilder.RampFeet): its surface, with the roads', within a metre.
                    Assert.IsTrue(StairLaneTests.SurfaceNear(World, built, middle, paving - 0.5f, paving + 0.5f, false)
                        || Plan.Data.Expressways.Covers(middle, 1.0) && StairLaneTests.SurfaceNear(World, built, middle, paving - 1.0f, paving + 1.0f, true),
                        $"no ground at the middle of the {patch.Use} patch at {middle}: a hole where it was cut out of the paving");
                    laid++;
                }
            }
            Assert.Greater(laid, 20, "no patches near the spawn to lay");

            // A fence is in the mesh: something stands a metre and a half over the paving at the middle of a run's first span.
            Assert.IsNotNull(fenced, "no fenced patch near the spawn");
            FenceRun run = fenced.Fences[0];
            Vec2 at = run.A + (run.B - run.A).Normalized * Math.Min(1.2, run.Length * 0.5);
            int cx = PlanWorld.ChunkOf(at.X), cz = PlanWorld.ChunkOf(at.Y);
            bool found = false;
            for (int dx = -1; dx <= 1 && !found; dx++)
            {
                for (int dz = -1; dz <= 1 && !found; dz++)
                {
                    var origin = new Vector3((cx + dx) * (float)PlanWorld.ChunkSize, 0, (cz + dz) * (float)PlanWorld.ChunkSize);
                    var structures = new MeshBuffer();
                    CitySurfaceBuilder.Build(World, cx + dx, cz + dz, origin, new MeshBuffer(), new MeshBuffer(), structures, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), false);
                    float ground = (float)(Plan.GroundHeight(at.X, at.Y) + PlanBuildings.PavingRise);
                    foreach (Vector3 v in structures.Vertices)
                    {
                        Vector3 w = v + origin;
                        if (Mathf.Abs(w.x - (float)at.X) < 1.6f && Mathf.Abs(w.z - (float)at.Y) < 1.6f && w.y > ground + 1.5f && w.y < ground + 3.0f)
                        {
                            found = true;
                            break;
                        }
                    }
                }
            }
            Assert.IsTrue(found, $"the {run.Kind} fence at {at} was not built");
        }
    }
}
