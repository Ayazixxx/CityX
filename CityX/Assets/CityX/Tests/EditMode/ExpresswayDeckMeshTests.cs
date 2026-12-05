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
    /// The expressways' decks as the game's chunks draw them, away from their feet (RampFootTests has those): a parapet's pieces meet at every
    /// bend of its deck, and an embankment is closed across where the deck goes on as a viaduct. Seen before as a wedge of daylight through
    /// the parapet at each bend, a centimetre or two wide, and as the inside of a ramp's bank seen from under its viaduct, out through the
    /// back of the roadway (docs/HIGHWAYS.md). Played on the game's city, as RampFootTests is.
    /// </summary>
    public sealed class ExpresswayDeckMeshTests
    {
        /// <summary>A deck this far over the ground at every corner is a viaduct whatever else: well clear of lying low.</summary>
        private const double ClearOfTheGround = 1.5;

        /// <summary>An embankment's end is looked at from this far out under the viaduct, metres.</summary>
        private const float LookFrom = 1.0f;

        private CityScale _scaleBefore;
        private CityWorld _world;
        private PlanWorld _plan;
        private readonly Dictionary<(int, int), MeshBuffer[]> _chunks = new Dictionary<(int, int), MeshBuffer[]>();

        [OneTimeSetUp]
        public void PlayTheGamesCity()
        {
            _scaleBefore = CityScale.Active;
            CityScale.Active = CityScale.Default;
            _world = new CityWorld(CitySeed.Default);
            _plan = _world.Plan;
        }

        [OneTimeTearDown]
        public void RestoreScale()
        {
            CityScale.Active = _scaleBefore;
        }

        [Test]
        public void AParapetsPiecesMeetAtEveryBend()
        {
            int bends = 0;
            foreach (ViaductPath path in _plan.Data.Expressways.Paths)
            {
                if (path.Kind == ViaductKind.Mainline) continue;
                // Every fourth bend of every ramp and connector: a few hundred joints, a few dozen chunks.
                for (int i = 2; i + 1 < path.Count && bends < 400; i += 4)
                {
                    if (Math.Abs(Vec2.Cross(path.N[i - 1], path.N[i + 1])) < 0.02) continue;   // straight on
                    foreach (bool left in new[] { true, false })
                    {
                        bool[] parapet = left ? path.ParapetLeft : path.ParapetRight;
                        if (!parapet[i - 1] || !parapet[i]) continue;
                        Vec2 edge = left ? path.Left(i) : path.Right(i);
                        Vec2 inner = edge - path.N[i] * (left ? CitySurfaceBuilder.DeckParapetThickness : -CitySurfaceBuilder.DeckParapetThickness);
                        // The two pieces' inner faces and tops each have a corner there, at the deck and at the parapet's top.
                        Assert.GreaterOrEqual(CornersAt(inner), 4,
                            $"the parapet's pieces do not meet on the inside of path {path.Id}'s bend at sample {i} ({(left ? "left" : "right")}), ({inner.X:F2}, {inner.Y:F2})");
                        bends++;
                    }
                }
            }
            Assert.Greater(bends, 50, "no bends with a parapet round them");
            TestContext.WriteLine($"{bends} bends, the parapet whole round each");
        }

        [Test]
        public void AnEmbankmentIsClosedWhereItsDeckGoesOnAsAViaduct()
        {
            int ends = 0;
            foreach (ViaductPath path in _plan.Data.Expressways.Paths)
            {
                if (path.Kind == ViaductKind.Mainline) continue;
                for (int i = 0; i + 1 < path.Segments && ends < 60; i++)
                {
                    // The joint at sample i + 1, an embankment on one side of it and a deck well clear of the ground on the other.
                    int bank = Embankment(path, i) && WellClear(path, i + 1) ? i : (Embankment(path, i + 1) && WellClear(path, i) ? i + 1 : -1);
                    if (bank < 0) continue;
                    int joint = i + 1;
                    Vec2 toViaduct = path.SegmentDir(bank) * (bank == i ? 1.0 : -1.0);
                    Vec2 from = path.P[joint] + toViaduct * LookFrom;
                    double ground = _plan.GroundHeight(from.X, from.Y), underside = path.Top[joint] - path.Slab;
                    if (underside - ground < 0.4) continue;   // no room to look in under it
                    var eye = new Vector3((float)from.X, (float)(ground + (underside - ground) * 0.5), (float)from.Y);
                    var look = new Vector3((float)-toViaduct.X, 0.0f, (float)-toViaduct.Y);
                    Assert.IsTrue(FirstFace(eye, look, LookFrom + 0.5f, out bool fromInFront) && fromInFront,
                        $"path {path.Id}'s embankment is open at sample {joint}, seen from under its viaduct at ({from.X:F1}, {eye.y:F1}, {from.Y:F1})");
                    ends++;
                }
            }
            Assert.Greater(ends, 10, "no embankment that goes on as a viaduct");
            TestContext.WriteLine($"{ends} ends of embankments, each closed");
        }

        /// <summary>Whether a segment is an embankment by the builder's own rule: its slab within <see cref="CitySurfaceBuilder.EmbankmentBelow"/> of the ground under its middle.</summary>
        private bool Embankment(ViaductPath path, int seg)
        {
            Vec2 mid = (path.P[seg] + path.P[seg + 1]) * 0.5;
            return Math.Min(path.Top[seg], path.Top[seg + 1]) - path.Slab - _plan.GroundHeight(mid.X, mid.Y) <= CitySurfaceBuilder.EmbankmentBelow;
        }

        /// <summary>Whether a segment is a viaduct beyond doubt: clear over the ground under its middle and at its four corners.</summary>
        private bool WellClear(ViaductPath path, int seg)
        {
            if (Embankment(path, seg)) return false;
            foreach ((Vec2 p, double top) in new[]
            {
                (path.Left(seg), path.TopLeft(seg)), (path.Right(seg), path.TopRight(seg)),
                (path.Left(seg + 1), path.TopLeft(seg + 1)), (path.Right(seg + 1), path.TopRight(seg + 1)),
            })
            {
                if (top - _plan.GroundHeight(p.X, p.Y) < ClearOfTheGround) return false;
            }
            return true;
        }

        private MeshBuffer[] Chunk(int cx, int cy)
        {
            if (_chunks.TryGetValue((cx, cy), out MeshBuffer[] built)) return built;
            var b = new MeshBuffer[6];
            for (int i = 0; i < b.Length; i++) b[i] = new MeshBuffer();
            var origin = new Vector3(cx * (float)PlanWorld.ChunkSize, 0.0f, cy * (float)PlanWorld.ChunkSize);
            CitySurfaceBuilder.Build(_world, cx, cy, origin, b[0], b[1], b[2], b[3], b[4], b[5], false);
            _chunks.Add((cx, cy), b);
            return b;
        }

        /// <summary>How many of the parapets' corners lie at a point of the plan (at any height), in the chunks round it.</summary>
        private int CornersAt(Vec2 p)
        {
            const double within = 0.002, reach = 0.5;
            int corners = 0;
            for (int cy = PlanWorld.ChunkOf(p.Y - reach); cy <= PlanWorld.ChunkOf(p.Y + reach); cy++)
            {
                for (int cx = PlanWorld.ChunkOf(p.X - reach); cx <= PlanWorld.ChunkOf(p.X + reach); cx++)
                {
                    double x = p.X - cx * PlanWorld.ChunkSize, z = p.Y - cy * PlanWorld.ChunkSize;
                    foreach (Vector3 v in Chunk(cx, cy)[5].Vertices)
                    {
                        if (Math.Abs(v.x - x) < within && Math.Abs(v.z - z) < within) corners++;
                    }
                }
            }
            return corners;
        }

        /// <summary>The first face of the ground or the paving a level ray meets within <paramref name="reach"/>, and whether it is met from in front.</summary>
        private bool FirstFace(Vector3 eye, Vector3 look, float reach, out bool fromInFront)
        {
            fromInFront = false;
            float nearest = reach;
            Vector3 end = eye + look * reach;
            for (int cy = PlanWorld.ChunkOf(Math.Min(eye.z, end.z)); cy <= PlanWorld.ChunkOf(Math.Max(eye.z, end.z)); cy++)
            {
                for (int cx = PlanWorld.ChunkOf(Math.Min(eye.x, end.x)); cx <= PlanWorld.ChunkOf(Math.Max(eye.x, end.x)); cx++)
                {
                    var local = new Vector3(eye.x - cx * (float)PlanWorld.ChunkSize, eye.y, eye.z - cy * (float)PlanWorld.ChunkSize);
                    MeshBuffer[] chunk = Chunk(cx, cy);
                    for (int layer = 0; layer < 2; layer++)
                    {
                        List<Vector3> v = chunk[layer].Vertices;
                        List<int> t = chunk[layer].Triangles;
                        for (int k = 0; k + 2 < t.Count; k += 3)
                        {
                            Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                            float d = MeshRays.Meets(local, look, a, b, c);
                            if (d <= 0.0f || d >= nearest) continue;
                            nearest = d;
                            fromInFront = Vector3.Dot(Vector3.Cross(b - a, c - a), look) < 0.0f;
                        }
                    }
                }
            }
            return nearest < reach;
        }
    }
}
