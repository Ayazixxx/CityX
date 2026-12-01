using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// An alley is walked (owner, 2026-10-15: "make everything walkable and functionable as a pedestrian not just look good"; the alleys,
    /// 2026-11-30): the real player controller, in a real streamed city, walks from the street's pavement into the service alley nearest the
    /// spawn and down it to its far end, past whatever stands at its mouth (bollards, a gate) and against its walls (dumpsters, crates), on
    /// the alley's own ground all the way.
    /// </summary>
    public sealed class AlleyWalkPlayTests
    {
        private const int Seed = CitySeed.Default;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _made.Clear();
        }

        /// <summary>How far to one side of an alley's middle a body can walk its whole length clear of everything standing in it, or NaN for no straight way.</summary>
        private static double ClearLine(BlockAlley alley, GroundPatch patch)
        {
            Vec2 dir = alley.Dir;
            foreach (double offset in new[] { 0.0, 0.6, -0.6, 1.1, -1.1 })
            {
                if (System.Math.Abs(offset) > alley.Width * 0.5 - 1.0) continue;
                bool clear = true;
                foreach (OpenPiece piece in patch.Pieces)
                {
                    double across = Vec2.Dot(piece.At - alley.A, dir.Perp) - offset;
                    if (System.Math.Abs(across) < System.Math.Max(piece.HalfX, piece.HalfZ) + 0.75) clear = false;
                }
                foreach (FenceRun run in patch.Fences)
                {
                    Vec2 gate = run.A + (run.B - run.A).Normalized * run.GateAt;
                    if (run.GateAt < 0.0 || System.Math.Abs(Vec2.Dot(gate - alley.A, dir.Perp) - offset) > FenceRun.GateWidth * 0.5 - 0.7) clear = false;
                }
                if (clear) return offset;
            }
            return double.NaN;
        }

        [UnityTest]
        public IEnumerator TheRealPlayerWalksInOffTheStreetAndDownAnAlley()
        {
            var world = new CityWorld(Seed);
            PlanWorld plan = world.Plan;
            plan.TryFindSpawn(out double sx, out double sz);
            var spawn = new Vec2(sx, sz);
            BlockAlley alley = null;
            double offset = 0.0, best = double.MaxValue;
            int furnished = 0;
            for (int b = 0; b < plan.Data.Blocks.Count; b++)
            {
                PlanBlock block = plan.Data.Blocks[b];
                if (block.Alleys == null) continue;
                List<GroundPatch> patches = BlockGrounds.For(plan, b);
                for (int i = 0; i < block.Alleys.Count; i++)
                {
                    BlockAlley a = block.Alleys[i];
                    if (!a.OpenA || a.Width < 5.0 || a.Length < 25.0 || a.Length > 110.0) continue;
                    GroundPatch patch = patches[i];   // a block's alleys are its first patches, in their order
                    if (patch.Pieces.Count < 2) continue;   // one with things in it to walk past
                    // Level enough to be a walk and not a climb: the alleys through steep blocks are for the stairs' tests.
                    if (System.Math.Abs(plan.GroundHeight(a.B.X, a.B.Y) - plan.GroundHeight(a.A.X, a.A.Y)) > a.Length * 0.12) continue;
                    double line = ClearLine(a, patch);
                    if (double.IsNaN(line)) continue;
                    // Not one an expressway crosses: its piers stand where they must, an alley or not (the first alley walked on seed
                    // 88224972 had one in its middle, 8 m in).
                    bool underADeck = false;
                    for (double s = 0.0; s <= a.Length && !underADeck; s += 2.0)
                    {
                        underADeck = !BlockGrounds.ClearOfTheExpressway(plan, a.A + a.Dir * s + a.Dir.Perp * line, 1.0);
                    }
                    if (underADeck) continue;
                    furnished++;
                    double d = ((a.A + a.B) * 0.5 - spawn).Length;
                    if (d < best)
                    {
                        best = d;
                        alley = a;
                        offset = line;
                    }
                }
            }
            Assert.IsNotNull(alley, "no furnished alley opening onto a street with a straight way down it");
            Vec2 dir = alley.Dir, mid = (alley.A + alley.B) * 0.5;
            double Paving(double s)
            {
                Vec2 p = alley.A + dir * s + dir.Perp * offset;
                return plan.GroundHeight(p.X, p.Y) + PlanBuildings.PavingRise;
            }
            StairLaneWalkPlayTests.City(_made, Seed, new Vector3((float)mid.X, (float)Paving(alley.Length * 0.5), (float)mid.Y), alley.Length * 0.5 + 10.0);
            yield return null;

            // From the street's pavement, two metres short of the alley's mouth, to a stride short of its far end.
            Vec2 start = alley.A - dir * 2.0 + dir.Perp * offset;
            var made = new PlayerLocomotion[1];
            yield return StairLaneWalkPlayTests.Player(_made, new Vector3((float)start.X, (float)Paving(-2.0) + 0.1f, (float)start.Y), made);
            var walked = new float[2];
            yield return StairLaneWalkPlayTests.Walk(made[0], alley.A, dir, offset, -2.0, alley.Length - 1.5, Paving, walked);
            if (walked[0] < alley.Length - 3.0)
            {
                // What stopped it, for the failure: what is ahead of the body at shin, waist and head height, and how the ground lies under it.
                Vector3 at = made[0].transform.position, ahead = new Vector3((float)dir.X, 0.0f, (float)dir.Y);
                var found = new List<string>();
                foreach (float h in new[] { 0.3f, 1.0f, 1.8f })
                {
                    if (Physics.Raycast(at + Vector3.up * h, ahead, out RaycastHit hit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
                        found.Add($"at {h} m: {hit.collider.name} {hit.distance:F2} m ahead, its face {hit.normal}");
                }
                if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit under, 3.0f, ~0, QueryTriggerInteraction.Ignore))
                    found.Add($"under it: {under.collider.name}, the ground's face {under.normal}");
                Debug.Log($"CityX alley walk stopped at {at}: {string.Join("; ", found)}");
            }
            Debug.Log($"CityX alley walk: an alley {alley.Length:F0} m long and {alley.Width:F1} m wide, {best:F0} m from the spawn (of {furnished} to choose from), " +
                $"{offset:F1} m off its middle: walked to {walked[0]:F1} m, at most {walked[1]:F2} m off its ground");
            Assert.That(walked[0], Is.GreaterThan(alley.Length - 3.0), $"the walk stopped {alley.Length - walked[0]:F1} m short of the alley's end");
            Assert.That(walked[1], Is.LessThan(0.6f), "the body left the alley's ground");
        }
    }
}
