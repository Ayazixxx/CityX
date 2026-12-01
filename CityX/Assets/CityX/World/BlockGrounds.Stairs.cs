using System;
using System.Collections.Generic;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// The outside stairs a block's ground is kept clear of (BlockGrounds.KeepClearOf): each building's stair up to its roof and each
    /// footbridge's stair down to the street, as the rectangle it stands on with room to walk at its foot and along its open side. Apart
    /// from the rest of BlockGrounds because the stairs are worked out with the bridges (Footbridges, RoofStairs), which the plan's own
    /// tools do without.
    /// </summary>
    public static partial class BlockGrounds
    {
        /// <summary>Round an outside stair's own ground, this much more is kept clear to walk on, metres.</summary>
        public const float StairWalkRoom = 1.6f;

        static partial void StairZones(PlanWorld plan, int blockIndex, List<Vec2[]> into)
        {
            var world = new CityWorld(plan);
            foreach (PlanLot lot in plan.LotsOf(blockIndex))
            {
                int main = plan.MainBuildingOf(lot.Id);
                if (main < 0) continue;
                BuildingSite site = plan.Buildings[main];
                RoofStair roof = RoofStairs.For(world, site);
                if (roof != null) AddStairZone(roof.Stair, into);
                foreach (Footbridge bridge in Footbridges.For(world, site))
                {
                    if (bridge.Stair != null) AddStairZone(bridge.Stair, into);
                }
            }
        }

        private static void AddStairZone(StreetStair stair, List<Vec2[]> into)
        {
            if (stair == null || stair.Points == null || stair.Points.Length < 2) return;
            Vector2 along = stair.Along, outward = stair.Out;
            Vector3 origin = stair.Points[0];
            float a0 = float.MaxValue, a1 = float.MinValue, o0 = float.MaxValue, o1 = float.MinValue;
            foreach (Vector3 p in stair.Points)
            {
                var d = new Vector2(p.x - origin.x, p.z - origin.z);
                float a = Vector2.Dot(d, along), o = Vector2.Dot(d, outward);
                a0 = Mathf.Min(a0, a);
                a1 = Mathf.Max(a1, a);
                o0 = Mathf.Min(o0, o);
                o1 = Mathf.Max(o1, o);
            }
            float half = stair.Width * 0.5f;
            a0 -= half + StairWalkRoom;
            a1 += half + StairWalkRoom;
            o0 -= half + 0.2f;
            o1 += half + StairWalkRoom;
            Vec2 At(float a, float o) => new Vec2(origin.x + along.x * a + outward.x * o, origin.z + along.y * a + outward.y * o);
            var zone = new[] { At(a0, o0), At(a1, o0), At(a1, o1), At(a0, o1) };
            if (PlanMath.SignedArea(zone) < 0.0) Array.Reverse(zone);
            into.Add(zone);
        }
    }
}
