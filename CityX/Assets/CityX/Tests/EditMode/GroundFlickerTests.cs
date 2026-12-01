using System.Collections.Generic;
using System.Text;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// No two grounds lie together (owner, 2026-12-01: "these homeless encampements floors keep glitching into the streets below and its leaving
    /// these weird fragments rapidly spazzing", "still seeing floor textures clipping on eachother"). In the chunks round the land by the
    /// expressways near the spawn, the real meshes the streamer builds: no point has two upward faces of the ground or the paving within a few
    /// centimetres of each other, which flicker (z-fighting). It found the lane laid under a court's lots, the block's paving laid again under
    /// the yards (a doubled corner in a yard's outline kept the whole piece, CitySurfaceBuilder.Split) and the yards under a ramp's foot.
    /// </summary>
    public sealed class GroundFlickerTests
    {
        private struct Tri { public Vector3 A, B, C; public Color32 Look; public string Buffer; }

        [Test]
        public void NoTwoGroundsLieTogetherByTheExpressways()
        {
            CityScale before = CityScale.Active;
            CityScale.Active = CityScale.Default;   // the city that is played
            try
            {
                var world = new CityWorld(CitySeed.Default);
                PlanWorld plan = world.Plan;
                plan.TryFindSpawn(out double sx, out double sz);
                var spawn = new Vec2(sx, sz);
                // Chunks holding land by an expressway near the spawn.
                var chunks = new HashSet<(int, int)>();
                for (int b = 0; b < plan.Data.Blocks.Count; b++)
                {
                    PlanBlock block = plan.Data.Blocks[b];
                    if (block.Leftovers == null || block.Outer == null || (PlanMath.Centroid(block.Outer) - spawn).Length > 900.0) continue;
                    foreach (Vec2[] l in block.Leftovers)
                    {
                        Vec2 c = PlanMath.Centroid(l);
                        chunks.Add((PlanWorld.ChunkOf(c.X), PlanWorld.ChunkOf(c.Y)));
                    }
                }
                var sb = new StringBuilder();
                var kinds = new Dictionary<string, int>();
                int shown = 0;
                foreach ((int cx, int cy) in chunks)
                {
                    var origin = new Vector3(cx * (float)PlanWorld.ChunkSize, 0, cy * (float)PlanWorld.ChunkSize);
                    var ground = new MeshBuffer();
                    var pavement = new MeshBuffer();
                    var structures = new MeshBuffer();
                    var markings = new MeshBuffer();
                    var white = new MeshBuffer();
                    CitySurfaceBuilder.Build(world, cx, cy, origin, ground, pavement, structures, markings, white, new MeshBuffer(), false);
                    var tris = new List<Tri>();
                    void Collect(MeshBuffer m, string name)
                    {
                        for (int t = 0; t + 2 < m.Triangles.Count; t += 3)
                        {
                            int i0 = m.Triangles[t], i1 = m.Triangles[t + 1], i2 = m.Triangles[t + 2];
                            Vector3 n = Vector3.Cross(m.Vertices[i1] - m.Vertices[i0], m.Vertices[i2] - m.Vertices[i0]);
                            if (n.sqrMagnitude < 1e-8f || m.Normals[i0].y < 0.85f) continue;   // upward-facing only: what is seen from above
                            tris.Add(new Tri { A = m.Vertices[i0], B = m.Vertices[i1], C = m.Vertices[i2], Look = m.Colors[i0], Buffer = name });
                        }
                    }
                    Collect(ground, "ground");
                    Collect(pavement, "pavement");
                    // A grid over the chunk: the triangles over each point and their heights.
                    float size = (float)PlanWorld.ChunkSize;
                    int cells = Mathf.CeilToInt(size / 4.0f);
                    var grid = new List<int>[cells * cells];
                    for (int i = 0; i < tris.Count; i++)
                    {
                        Tri tr = tris[i];
                        int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(tr.A.x, Mathf.Min(tr.B.x, tr.C.x)) / 4.0f), 0, cells - 1);
                        int x1 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(tr.A.x, Mathf.Max(tr.B.x, tr.C.x)) / 4.0f), 0, cells - 1);
                        int z0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(tr.A.z, Mathf.Min(tr.B.z, tr.C.z)) / 4.0f), 0, cells - 1);
                        int z1 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(tr.A.z, Mathf.Max(tr.B.z, tr.C.z)) / 4.0f), 0, cells - 1);
                        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) (grid[z * cells + x] ??= new List<int>()).Add(i);
                    }
                    for (float x = 0.37f; x < size; x += 0.5f)
                    {
                        for (float z = 0.41f; z < size; z += 0.5f)
                        {
                            List<int> here = grid[Mathf.Min(cells - 1, (int)(z / 4.0f)) * cells + Mathf.Min(cells - 1, (int)(x / 4.0f))];
                            if (here == null) continue;
                            var hits = new List<(float y, int i)>();
                            foreach (int i in here)
                            {
                                if (HeightAt(tris[i], x, z, out float y)) hits.Add((y, i));
                            }
                            for (int a = 0; a < hits.Count; a++)
                            {
                                for (int c = a + 1; c < hits.Count; c++)
                                {
                                    float d = Mathf.Abs(hits[a].y - hits[c].y);
                                    if (d > 0.025f) continue;
                                    Tri ta = tris[hits[a].i], tc = tris[hits[c].i];
                                    string key = $"{ta.Buffer} {Hex(ta.Look)} / {tc.Buffer} {Hex(tc.Look)}";
                                    kinds.TryGetValue(key, out int k);
                                    kinds[key] = k + 1;
                                    if (k == 0 && shown < 12)
                                    {
                                        shown++;
                                        Vector3 w = origin + new Vector3(x, hits[a].y, z);
                                        int block = -1;
                                        for (int bi = 0; bi < plan.Data.Blocks.Count && block < 0; bi++)
                                            if (plan.Data.Blocks[bi].Inner != null && PlanMath.PointInPolygon(new Vec2(w.x, w.z), plan.Data.Blocks[bi].Inner)) block = bi;
                                        string patches = "";
                                        if (block >= 0)
                                            foreach (GroundPatch p in BlockGrounds.For(plan, block))
                                                if (PlanMath.PointInPolygon(new Vec2(w.x, w.z), p.Poly)) patches += $" {p.Use}{(p.Compound ? "*" : "")}(over {p.Over.Count})";
                                        sb.AppendLine($"{key} dy {d:F4} at {w} block {block} patches:{patches}");
                                    }
                                }
                            }
                        }
                    }
                }
                int total = 0;
                foreach (var kv in kinds) total += kv.Value;
                Debug.Log($"CityX ground flicker (the game's city): {chunks.Count} chunks by the expressways, {total} points with two grounds together: " + sb);
                Assert.Greater(chunks.Count, 5, "no land by the expressways near the spawn");
                // (A point or two of a stair's pad or a kerb's corner on the paving, a few centimetres apart, is left: a quarter of a square metre a point.)
                Assert.LessOrEqual(total, 4, "two grounds lie together and flicker: " + sb);
            }
            finally
            {
                CityScale.Active = before;
            }
        }

        private static string Hex(Color32 c) => $"{c.r:X2}{c.g:X2}{c.b:X2}{c.a:X2}";

        private static bool HeightAt(Tri t, float x, float z, out float y)
        {
            y = 0;
            float d = (t.B.z - t.C.z) * (t.A.x - t.C.x) + (t.C.x - t.B.x) * (t.A.z - t.C.z);
            if (Mathf.Abs(d) < 1e-9f) return false;
            float l1 = ((t.B.z - t.C.z) * (x - t.C.x) + (t.C.x - t.B.x) * (z - t.C.z)) / d;
            float l2 = ((t.C.z - t.A.z) * (x - t.C.x) + (t.A.x - t.C.x) * (z - t.C.z)) / d;
            float l3 = 1 - l1 - l2;
            const float e = 1e-4f;
            if (l1 < e || l2 < e || l3 < e) return false;
            y = l1 * t.A.y + l2 * t.B.y + l3 * t.C.y;
            return true;
        }
    }
}
