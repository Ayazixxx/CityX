using System.Collections.Generic;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.World
{
    /// <summary>What hangs on a building's service walls.</summary>
    public enum WallFixtureKind
    {
        /// <summary>A rainwater pipe from the roof's edge down to the ground.</summary>
        Downpipe,

        /// <summary>A kitchen's extract duct, from over the street storey up the wall.</summary>
        Duct,

        /// <summary>A bulkhead lamp over head height.</summary>
        Lamp,

        /// <summary>An electricity or gas cabinet at chest height.</summary>
        MeterBox,
    }

    /// <summary>
    /// One thing on a wall: which wall, where along it (metres from the building's centre in its own frame: x along the south wall, z along the
    /// east and west), and the ground outside the wall there, which its height is counted from.
    /// </summary>
    public readonly struct WallFixture
    {
        public readonly WallFixtureKind Kind;
        public readonly WindowGrid.Wall Wall;
        public readonly float U;
        public readonly float Ground;

        /// <summary>A lamp with power: it glows at night. One without is dead glass.</summary>
        public readonly bool Lit;

        public WallFixture(WallFixtureKind kind, WindowGrid.Wall wall, float u, float ground, bool lit)
        {
            Kind = kind;
            Wall = wall;
            U = u;
            Ground = ground;
            Lit = lit;
        }
    }

    /// <summary>
    /// THE SERVICE SIDE OF A BUILDING (docs/OPEN_SPACE.md section 12): the walls that face an alley, a yard or a court, not a street, carry
    /// what a street front hides: rainwater pipes, a kitchen's duct, bulkhead lamps, meter cabinets. Until now a wall onto an alley was the
    /// same clean face as the one onto the street.
    ///
    /// LAYOUT ONLY, like BuildingDecor: a pure function of the plan and the building, so a test asks where each thing hangs without building
    /// a triangle. Everything stands on a PIER, the solid strip between two window columns (nothing crosses glass), and narrower than one.
    /// </summary>
    public static class WallFixtures
    {
        /// <summary>The walls that can be service walls: every one but the door's.</summary>
        public static readonly WindowGrid.Wall[] Walls = { WindowGrid.Wall.East, WindowGrid.Wall.West, WindowGrid.Wall.South };

        /// <summary>A wall shorter than this carries nothing, metres.</summary>
        public const float MinWall = 5.0f;

        /// <summary>A wall is a service wall when the ground this far out from it is still inside the block's lot lines (a street front has its pavement there).</summary>
        public const double ServiceProbe = 2.0;

        /// <summary>Nothing hangs where another building stands within this of the wall (a gap nobody walks down or sees into), metres.</summary>
        public const double NeighbourClear = 1.7;

        /// <summary>A lamp's middle over where a body walks (WalkedFrom), metres: over a 2.6 m body's head with its capsule's skin.</summary>
        public const float LampHeight = 3.05f;

        /// <summary>One lamp to about this much wall, metres.</summary>
        public const float LampEvery = 16.0f;

        /// <summary>The share of lamps that still have power.</summary>
        public const double LampLitShare = 0.7;

        /// <summary>A duct's underside over where a body walks (WalkedFrom), metres: it is walked under.</summary>
        public const float DuctBottom = 2.95f;

        /// <summary>No duct on a building taller than this, metres: a kitchen's duct climbs a few storeys, not a tower.</summary>
        public const float DuctTallest = 42.0f;

        /// <summary>A meter cabinet's underside over the ground outside, metres.</summary>
        public const float MeterBottom = 0.85f;

        public const double DownpipeChance = 0.75, MeterChance = 0.5, DuctChanceShop = 0.55, DuctChance = 0.14;

        /// <summary>How wide each thing is along its wall, metres: none goes on a pier narrower than itself (a pier is 0.45 m between two 1.6 m windows).</summary>
        public const float PipeWidth = 0.11f, DuctWidth = 0.40f, MeterWidth = 0.40f, LampWidth = 0.40f;

        /// <summary>A lamp from the foot of its back plate to the top of its hood, metres.</summary>
        public const float LampTall = 0.34f;

        private const ulong Stream = 0x57414C46UL;   // "WALF"

        /// <summary>Whether a building has a service side at all: an ordinary block with solid wall between its windows.</summary>
        public static bool Eligible(BuildingSite site, in WindowPlan plan)
        {
            if (!site.Exists || site.Params.IsSpecial || site.Shell || site.OnRoof || site.Wing || site.Sides >= 3)
            {
                return false;
            }
            return plan.Style != FacadeStyle.Curtain && plan.Style != FacadeStyle.Ribbon;
        }

        /// <summary>
        /// What a lamp's and a duct's heights are counted from: the ground outside or the building's own floor, whichever is higher. On a
        /// slope the floor stands over the ground on the low side, and what clears a body on the ground there clears one at the floor's
        /// height too (a stair's landing, a neighbour's terrace).
        /// </summary>
        public static float WalkedFrom(BuildingSite site, in WallFixture fixture) => Mathf.Max(fixture.Ground, site.BaseHeight);

        /// <summary>Half a wall's length, metres.</summary>
        public static float HalfOf(BuildingSite site, WindowGrid.Wall wall)
        {
            return (wall == WindowGrid.Wall.South || wall == WindowGrid.Wall.North ? site.Params.Width : site.Params.Depth) * 0.5f;
        }

        /// <summary>A point of a wall (u metres along from the building's centre) pushed <paramref name="outward"/> metres out of it, in the world.</summary>
        public static Vec2 WorldAt(BuildingSite site, WindowGrid.Wall wall, double u, double outward)
        {
            double halfX = site.Params.Width * 0.5, halfZ = site.Params.Depth * 0.5;
            double lx, lz;
            switch (wall)
            {
                case WindowGrid.Wall.East: lx = halfX + outward; lz = u; break;
                case WindowGrid.Wall.West: lx = -halfX - outward; lz = u; break;
                case WindowGrid.Wall.South: lx = u; lz = -halfZ - outward; break;
                default: lx = u; lz = halfZ + outward; break;
            }
            site.LocalToWorld(lx, lz, out double wx, out double wz);
            return new Vec2(wx, wz);
        }

        /// <summary>
        /// Whether a wall faces the inside of its block (an alley, a yard, a court) and not a street: the ground <see cref="ServiceProbe"/> out
        /// from it, at three places along it, lies inside the block's lot lines.
        /// </summary>
        public static bool IsServiceWall(PlanWorld plan, BuildingSite site, WindowGrid.Wall wall)
        {
            if (site.Id < 0 || site.Id >= plan.LotOfBuilding.Length)
            {
                return false;
            }
            int lot = plan.LotOfBuilding[site.Id];
            if (lot < 0 || lot >= plan.Data.Lots.Count)
            {
                return false;
            }
            PlanBlock block = plan.Data.Blocks[plan.Data.Lots[lot].BlockIndex];
            if (block.Outer == null || block.Plaza || block.Mall)
            {
                return false;
            }
            float half = HalfOf(site, wall);
            for (int i = -1; i <= 1; i++)
            {
                Vec2 p = WorldAt(site, wall, half * 0.5 * i, ServiceProbe);
                if (!PlanMath.PointInPolygon(p, block.Outer))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Everything that hangs on a building's service walls.</summary>
        public static List<WallFixture> For(CityWorld world, BuildingSite site)
        {
            var fixtures = new List<WallFixture>();
            WindowPlan windows = WindowPlan.For(world, site);
            PlanWorld plan = world.Plan;
            if (plan == null || !Eligible(site, windows) || plan.OnTutorialLot(site.CentreX, site.CentreZ, site.Params.Width)
                || site.Id < 0 || site.Id >= plan.LotOfBuilding.Length || plan.LotOfBuilding[site.Id] < 0)
            {
                return fixtures;
            }
            ApartmentFront front = ApartmentFront.For(site, windows);
            RoofStair roofStair = RoofStairs.For(world, site);
            Footbridges.For(world, site);
            int block = plan.Data.Lots[plan.LotOfBuilding[site.Id]].BlockIndex;
            List<Vec2[]> keepClear = BlockGrounds.KeepClearZones(plan, block);
            var rng = new DeterministicRandom(unchecked((ulong)(uint)site.Seed), Stream);
            var clearings = new List<FacadeClearing>();
            var free = new List<float>();
            bool ducted = site.Params.Height > DuctTallest;
            foreach (WindowGrid.Wall wall in Walls)
            {
                // (The dice are rolled for every wall, used or not, so one wall's layout never depends on its neighbour's.)
                double pipeRoll = rng.NextDouble(), meterRoll = rng.NextDouble(), ductRoll = rng.NextDouble(), endRoll = rng.NextDouble();
                uint lampBits = rng.NextUInt();
                float half = HalfOf(site, wall);
                if (half * 2.0f < MinWall || front.Covers(wall) || (roofStair != null && roofStair.Stair.Wall == wall) || !IsServiceWall(plan, site, wall))
                {
                    continue;
                }
                // The piers this wall has free: not against another block of the building, not in a bridge's landing or under its stair, not
                // facing a neighbour's wall across a gap, not on a stair's ground.
                clearings.Clear();
                Footbridges.ClearingsOn(site, wall, clearings, 0.4f);
                CellLayout columns = windows.ColumnsFor(half * 2.0f);
                float pier = columns.Size * CellLayout.WindowMarginRatio * 2.0f;
                free.Clear();
                for (int k = 1; k < columns.Count; k++)
                {
                    float u = -half + k * columns.Size;
                    if (site.ContactTopCentred(wall, u - 0.4f, u + 0.4f) > 0.0f || InAClearing(clearings, u))
                    {
                        continue;
                    }
                    Vec2 near = WorldAt(site, wall, u, NeighbourClear * 0.5);
                    int there = plan.BuildingAt(near.X, near.Y, NeighbourClear * 0.5 - 0.05);
                    if (there >= 0 && there != site.Id)
                    {
                        continue;
                    }
                    Vec2 foot = WorldAt(site, wall, u, 0.3);
                    if (KeptClear(keepClear, foot) || plan.OnTutorialLot(foot.X, foot.Y, 1.0))
                    {
                        continue;
                    }
                    free.Add(u);
                }
                if (free.Count == 0)
                {
                    continue;
                }
                // The east and west walls' far end from the street is their south end (the door's wall is the north one); the south wall's by its dice.
                bool atStart = wall != WindowGrid.Wall.South || endRoll < 0.5;
                int taken = -1, metered = -1, ductAt = -1;
                if (pipeRoll < DownpipeChance && pier >= PipeWidth)
                {
                    taken = atStart ? 0 : free.Count - 1;
                    fixtures.Add(Make(plan, site, WallFixtureKind.Downpipe, wall, free[taken], false));
                }
                if (meterRoll < MeterChance && free.Count >= 3 && pier >= MeterWidth)
                {
                    metered = atStart ? 1 : free.Count - 2;
                    fixtures.Add(Make(plan, site, WallFixtureKind.MeterBox, wall, free[metered], false));
                }
                if (!ducted && ductRoll < (windows.Storefront ? DuctChanceShop : DuctChance) && free.Count >= 4 && pier >= DuctWidth)
                {
                    ductAt = atStart ? free.Count - 2 : 1;
                    fixtures.Add(Make(plan, site, WallFixtureKind.Duct, wall, free[ductAt], false));
                    ducted = true;
                }
                // The lamps: one to every LampEvery metres, each on the free pier nearest its even place along the wall.
                int lamps = pier >= LampWidth ? Mathf.Max(1, Mathf.RoundToInt(half * 2.0f / LampEvery)) : 0;
                int last = -1;
                for (int i = 0; i < lamps; i++)
                {
                    float wanted = -half + (i + 0.5f) * (half * 2.0f / lamps);
                    int best = -1;
                    for (int f = 0; f < free.Count; f++)
                    {
                        if (f == taken || f == ductAt || f == last || f == metered)
                        {
                            continue;
                        }
                        if (best < 0 || Mathf.Abs(free[f] - wanted) < Mathf.Abs(free[best] - wanted))
                        {
                            best = f;
                        }
                    }
                    if (best < 0 || Mathf.Abs(free[best] - wanted) > LampEvery * 0.5f)
                    {
                        continue;
                    }
                    last = best;
                    bool lit = ((lampBits >> (i * 5 % 27)) & 31U) / 32.0 < LampLitShare;
                    fixtures.Add(Make(plan, site, WallFixtureKind.Lamp, wall, free[best], lit));
                }
            }
            return fixtures;
        }

        private static WallFixture Make(PlanWorld plan, BuildingSite site, WallFixtureKind kind, WindowGrid.Wall wall, float u, bool lit)
        {
            Vec2 foot = WorldAt(site, wall, u, 0.3);
            float ground = (float)(plan.GroundHeight(foot.X, foot.Y) + PlanBuildings.PavingRise);
            return new WallFixture(kind, wall, u, ground, lit);
        }

        private static bool InAClearing(List<FacadeClearing> clearings, float u)
        {
            foreach (FacadeClearing c in clearings)
            {
                if (u > c.U0 - 0.3f && u < c.U1 + 0.3f)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool KeptClear(List<Vec2[]> zones, Vec2 p)
        {
            foreach (Vec2[] zone in zones)
            {
                if (PlanMath.PointInPolygon(p, zone))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
