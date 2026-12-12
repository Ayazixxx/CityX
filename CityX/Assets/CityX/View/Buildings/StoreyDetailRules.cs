using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// Which storeys of a building with a floor plan have their inside walls built for a viewer (StoreyDetailStreamer): those level with
    /// the viewer, give or take one, of a building the viewer is in or near. Built a little nearer than they are dropped, so standing at
    /// the edge does not build and drop the same storey over and over.
    /// </summary>
    public static class StoreyDetailRules
    {
        /// <summary>A storey is built when the viewer is within this of the building's walls, metres, and dropped beyond the second.</summary>
        public const float BuildWithin = 45.0f;

        public const float DropBeyond = 60.0f;

        /// <summary>Built this many storeys above and below the one the viewer is level with; dropped beyond the second.</summary>
        public const int BuildStoreysEitherSide = 1;

        public const int DropStoreysBeyond = 2;

        /// <summary>How far round the viewer's chunk buildings are looked for, chunks: a building is listed under the chunk its middle is in.</summary>
        public const int ReachChunks = 7;

        /// <summary>The buildings that may be near enough to <paramref name="viewer"/> to have a storey built: those of the chunks round it.</summary>
        public static void BuildingsRound(PlanWorld plan, Vector3 viewer, List<int> into)
        {
            into.Clear();
            int chunkX = PlanWorld.ChunkOf(viewer.x), chunkY = PlanWorld.ChunkOf(viewer.z);
            for (int cx = chunkX - ReachChunks; cx <= chunkX + ReachChunks; cx++)
            {
                for (int cy = chunkY - ReachChunks; cy <= chunkY + ReachChunks; cy++)
                {
                    foreach (int building in plan.BuildingsOwnedBy(cx, cy))
                    {
                        into.Add(building);
                    }
                }
            }
        }

        /// <summary>How far a point (world x, z) is outside a building's walls, metres: 0 inside them.</summary>
        public static float Outside(in BuildingSite site, double x, double z)
        {
            site.WorldToLocal(x, z, out double localX, out double localZ);
            double dx = System.Math.Max(0.0, System.Math.Abs(localX) - site.Params.Width * 0.5);
            double dz = System.Math.Max(0.0, System.Math.Abs(localZ) - site.Params.Depth * 0.5);
            return (float)System.Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The storey of <paramref name="plan"/>'s building a viewer at height <paramref name="y"/> is level with: the lowest below it, the top one above it.</summary>
        public static int LevelWith(in BuildingSite site, InteriorPlan plan, float y) => LevelWith(site, plan.Storey, plan.FloorCount, y);

        private static int LevelWith(in BuildingSite site, float storey, int floors, float y)
        {
            return Mathf.Clamp(Mathf.FloorToInt((y - site.BaseHeight) / storey), 0, floors - 1);
        }

        /// <summary>
        /// The storeys to have built for a viewer at <paramref name="viewer"/> (world): false when the building is too far. With
        /// <paramref name="keeping"/>, the wider range within which a storey already built is kept.
        /// </summary>
        public static bool Storeys(in BuildingSite site, InteriorPlan plan, Vector3 viewer, bool keeping, out int first, out int last)
        {
            return Storeys(site, plan.Storey, plan.FloorCount, viewer, keeping, out first, out last);
        }

        /// <summary>The same for a building of <paramref name="floors"/> storeys, each <paramref name="storey"/> metres high.</summary>
        public static bool Storeys(in BuildingSite site, float storey, int floors, Vector3 viewer, bool keeping, out int first, out int last)
        {
            first = 0;
            last = -1;
            if (floors <= 0 || Outside(site, viewer.x, viewer.z) > (keeping ? DropBeyond : BuildWithin))
            {
                return false;
            }
            int level = LevelWith(site, storey, floors, viewer.y);
            int either = keeping ? DropStoreysBeyond : BuildStoreysEitherSide;
            first = Mathf.Max(0, level - either);
            last = Mathf.Min(floors - 1, level + either);
            return true;
        }
    }
}
