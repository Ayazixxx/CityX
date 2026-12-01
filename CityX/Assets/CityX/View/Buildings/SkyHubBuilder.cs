using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// Builds the sky hub (SkyHubPlan, docs/SKY_HUB.md) under a transform at the middle of the island's top: a green top with a stone walk round
    /// it, a low wall all the way round its edge, and rock tapering away under it. Nothing joins it to the ground: the tutorial's ending sets the
    /// player down on it.
    /// </summary>
    public static class SkyHubBuilder
    {
        /// <summary>How high the wall round the island stands over the floor, and how thick (a body of 2.6 m: waist high).</summary>
        public const float WallHeight = 1.3f;

        public const float WallThickness = 0.5f;

        /// <summary>How wide the stone walk round the island's edge is.</summary>
        private const float RimWalkWidth = 14.0f;

        /// <summary>The cliff at the island's edge, before the rock starts to taper away.</summary>
        private const float CliffHeight = 22.0f;

        /// <summary>How far below the island's top the rock's lowest point hangs.</summary>
        public const float RockDepth = 380.0f;

        private const int RimSegments = 192;
        private const int RockSegments = 64;
        private const int RockRings = 12;

        private static readonly Color32 WallLook = SurfaceLook.Pack(new Color(0.62f, 0.60f, 0.57f), (int)WallMaterial.Stone, 0.3f);
        private static readonly Color32 PavingLook = SurfaceLook.Pack(new Color(0.70f, 0.68f, 0.64f), SurfaceLook.Paving, 0.2f);
        private static readonly Color32 GrassLook = SurfaceLook.Pack(new Color(0.38f, 0.54f, 0.28f), SurfaceLook.Earth, 0.1f);
        private static readonly Color32 RockLook = SurfaceLook.Pack(new Color(0.30f, 0.27f, 0.25f), (int)WallMaterial.Stone, 0.5f);

        public static GameObject Build(Transform parent, Material structure)
        {
            var root = new GameObject("SkyHub");
            root.transform.SetParent(parent, false);

            var top = new MeshBuffer();
            IslandTop(top);
            RimWall(top);
            OldGuysHouseBuilder.Emit(root.transform, "IslandTop", top, structure, true, true);

            var rock = new MeshBuffer();
            Rock(rock);
            OldGuysHouseBuilder.Emit(root.transform, "Rock", rock, structure, true, true);
            return root;
        }

        private static Vector3 At(float angle, float radius, float y) => new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));

        private static Vector3 Outward(float angle) => new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle));

        /// <summary>A quad with its UVs in metres, as the city's walls are, along its bottom edge and up its side.</summary>
        private static void Quad(MeshBuffer buffer, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
            buffer.AddQuad(a, b, c, d, normal, new Vector2(0.0f, 0.0f), new Vector2(w, 0.0f), new Vector2(w, h), new Vector2(0.0f, h));
        }

        private static void IslandTop(MeshBuffer buffer)
        {
            float radius = (float)SkyHubPlan.IslandRadius, walk = radius - RimWalkWidth;
            for (int i = 0; i < RimSegments; i++)
            {
                float a0 = 2.0f * Mathf.PI * i / RimSegments, a1 = 2.0f * Mathf.PI * (i + 1) / RimSegments;
                buffer.Look = PavingLook;
                Quad(buffer, At(a0, walk, 0.0f), At(a0, radius, 0.0f), At(a1, radius, 0.0f), At(a1, walk, 0.0f), Vector3.up);
                buffer.Look = GrassLook;
                Vector3 c = Vector3.zero, p = At(a0, walk, 0.0f), q = At(a1, walk, 0.0f);
                buffer.AddTriangle(c, p, q, Vector3.up, new Vector2(c.x, c.z), new Vector2(p.x, p.z), new Vector2(q.x, q.z));
            }
        }

        /// <summary>The low wall round the island's edge, unbroken.</summary>
        private static void RimWall(MeshBuffer buffer)
        {
            float radius = (float)SkyHubPlan.IslandRadius, top = WallHeight, inner = radius - WallThickness;
            buffer.Look = WallLook;
            for (int i = 0; i < RimSegments; i++)
            {
                float a0 = 2.0f * Mathf.PI * i / RimSegments, a1 = 2.0f * Mathf.PI * (i + 1) / RimSegments;
                Vector3 outward = Outward((a0 + a1) * 0.5f);
                Quad(buffer, At(a0, radius, 0.0f), At(a1, radius, 0.0f), At(a1, radius, top), At(a0, radius, top), outward);
                Quad(buffer, At(a0, inner, 0.0f), At(a1, inner, 0.0f), At(a1, inner, top), At(a0, inner, top), -outward);
                Quad(buffer, At(a0, inner, top), At(a0, radius, top), At(a1, radius, top), At(a1, inner, top), Vector3.up);
            }
        }

        /// <summary>The rock under the island: a cliff at the edge, then tapering to a rough point, flat faced.</summary>
        private static void Rock(MeshBuffer buffer)
        {
            buffer.Look = RockLook;
            float radius = (float)SkyHubPlan.IslandRadius - 0.1f;
            for (int j = 0; j < RockRings; j++)
            {
                for (int i = 0; i < RockSegments; i++)
                {
                    Vector3 a = RockPoint(i, j, radius), b = RockPoint(i + 1, j, radius), c = RockPoint(i + 1, j + 1, radius), d = RockPoint(i, j + 1, radius);
                    RockFace(buffer, a, b, c);
                    RockFace(buffer, a, c, d);
                }
            }
        }

        /// <summary>One flat face of the rock. The rings run round and down in one order, so the way a face looks is the way its corners run, however craggy it is.</summary>
        private static void RockFace(MeshBuffer buffer, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude > 1e-6f)
            {
                buffer.AddTriangle(a, b, c, normal.normalized, new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z));
            }
        }

        /// <summary>A point on the rock: ring 0 at the island's edge, ring 1 at the cliff's foot, the last at the rough point, each a little uneven (never outside the edge).</summary>
        private static Vector3 RockPoint(int segment, int ring, float radius)
        {
            float angle = 2.0f * Mathf.PI * segment / RockSegments;
            if (ring == 0)
            {
                return At(angle, radius, 0.0f);
            }
            float t = (ring - 1f) / (RockRings - 1f);
            float cx = Mathf.Cos(angle), cz = Mathf.Sin(angle);
            // Craggy in how far out each point stands; each ring stays level, so no ring folds over the next (a fold shows the sky through the rock).
            float rough = Mathf.PerlinNoise(cx * 2.5f + 7.0f + ring * 0.31f, cz * 2.5f + 3.0f + ring * 0.23f);
            float fine = Mathf.PerlinNoise(cx * 9.0f + 19.0f + ring * 0.71f, cz * 9.0f + 31.0f + ring * 0.47f);
            float uneven = t > 0.0f ? rough * 0.7f + fine * 0.5f : 0.0f;
            float shape = Mathf.Pow(1.0f - t, 0.6f) * (1.0f - 0.34f * uneven);
            return At(angle, radius * shape, -CliffHeight - (RockDepth - CliffHeight) * t);
        }
    }
}
