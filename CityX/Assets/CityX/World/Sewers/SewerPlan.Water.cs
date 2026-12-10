using System;
using CityX.World.Plan;

namespace CityX.World
{
    /// <summary>
    /// THE WATER IN THE SEWERS (docs/SEWERS.md; owner, 2026-11-09: water "ankle deep mostly, up to waist deep in some areas"; 2026-11-13: "add
    /// water to the sewers right now there isnt any"). Like the tunnels it is a pure function of the plan: every machine pours the same water,
    /// and nothing of it is sent.
    ///
    /// A room's water is ankle deep over its floor, or waist deep in a flooded neighbourhood (one in <see cref="FloodedShare"/>, a few
    /// hundred metres of it). A tunnel's water runs from the depth in the room at one end to the depth in the room at the other, so a
    /// flooded quarter deepens along the tunnels into it, never in a step. A mouth's tunnel drains: its water falls to the channel alone by
    /// the headwall. The surface follows the floor, as running water down a sloping street's tunnel does.
    /// </summary>
    public sealed partial class SewerPlan
    {
        /// <summary>The water over the walkways almost everywhere: round a 2.6 m body's ankles (its legs are a 1.8 m person's).</summary>
        public const double AnkleDeep = 0.14;

        /// <summary>The water over the walkways in a flooded neighbourhood: at the body's waist.</summary>
        public const double WaistDeep = 0.95;

        /// <summary>The share of neighbourhoods whose sewers are flooded waist deep.</summary>
        public const double FloodedShare = 0.2;

        /// <summary>How big a neighbourhood that floods together is, metres (at the classic scale).</summary>
        public const double FloodCell = 240.0;

        /// <summary>A mouth's water by its headwall: under the walkways, in the channel only.</summary>
        public const double DrainedAtMouth = -0.12;

        /// <summary>
        /// How fast a tunnel's water runs, metres a second: downhill, or out of a mouth. A body wading in it is carried in step with the depth
        /// (Wading.FlowCarry): hardly at all on an ankle-deep walkway, half a metre a second waist deep, the most in a flooded channel, where
        /// walking against it is still half a wading walk (owner, 2026-11-13: "make it so you can feel it but not to a point where its just
        /// annoying"). A room's water is still.
        /// </summary>
        public const double CurrentSpeed = 0.9;

        private void PourWater()
        {
            foreach (SewerRoom room in _rooms)
            {
                // A room with a way down in its floor is dry: its water runs down it, and the tunnels' water runs to it.
                if (room != null) room.Water = room.Drop != null ? 0.0 : WaterDepthAt(room.Node.P);
            }
            for (int edgeId = 0; edgeId < _tubes.Length; edgeId++)
            {
                SewerTube tube = _tubes[edgeId];
                if (tube == null) continue;
                RoadEdge edge = _plan.Data.Edges[edgeId];
                double own = WaterDepthAt((tube.At(tube.Start) + tube.At(tube.End)) * 0.5);
                tube.WaterStart = Room(edge.A.Id)?.Water ?? own;
                tube.WaterEnd = Room(edge.B.Id)?.Water ?? own;
                tube.DrainsTo = Room(edge.B.Id)?.Drop != null ? 1 : Room(edge.A.Id)?.Drop != null ? -1 : 0;
            }
            foreach (SewerOutfall outfall in AllOutfalls)
            {
                outfall.Tube.WaterStart = Room(outfall.From.Id)?.Water ?? AnkleDeep;
                outfall.Tube.WaterEnd = DrainedAtMouth;
            }
        }

        /// <summary>How deep the water stands over the floor in the neighbourhood of a place: ankle deep, or waist deep where it is flooded.</summary>
        public double WaterDepthAt(Vec2 place)
        {
            double cell = FloodCell * _plan.Data.Config.Scale;
            int cx = (int)Math.Floor(place.X / cell), cy = (int)Math.Floor(place.Y / cell);
            return WorldHash.Unit01(cx, cy, Salt + 13UL, unchecked((ulong)(long)_plan.Seed)) < FloodedShare ? WaistDeep : AnkleDeep;
        }

        /// <summary>The way a tunnel's water runs: downhill along it, the way its distances run where it is level (out of a mouth).</summary>
        public static Vec2 Downstream(SewerTube tube)
        {
            if (tube.DrainsTo != 0) return tube.Dir * tube.DrainsTo;
            double fall = tube.Floors[0] - tube.Floors[tube.Floors.Length - 1];
            return fall < 0.0 ? -tube.Dir : tube.Dir;
        }

        /// <summary>How deep a tunnel's water is over its walkways a distance along it.</summary>
        public static double WaterAlong(SewerTube tube, double along)
        {
            double t = PlanMath.Clamp01((along - tube.Start) / Math.Max(1e-9, tube.End - tube.Start));
            return tube.WaterStart + (tube.WaterEnd - tube.WaterStart) * t;
        }

        /// <summary>
        /// The water over a point in the sewers: its surface and its bottom (the channel's bed, or the floor), or false where the point is in
        /// no tunnel or room. A point above the surface is still "in" it (its depth is then negative): the caller takes the depth.
        /// </summary>
        public bool TryWaterAt(double x, double y, double z, out double surface, out double bottom) => TryWaterAt(x, y, z, out surface, out bottom, out _);

        /// <summary>The same, and the way the water there runs (metres a second on the ground; zero in a room).</summary>
        public bool TryWaterAt(double x, double y, double z, out double surface, out double bottom, out Vec2 flow)
        {
            var p = new Vec2(x, z);
            int cx = PlanWorld.ChunkOf(x), cy = PlanWorld.ChunkOf(z);
            if (InTheOldWorks(p, y))
            {
                // Far under the drains, whose tunnels pass overhead: the old works' own water, or none (the neck of a way down).
                foreach (SewerTube old in OldTubesIn(cx, cy))
                {
                    if (InTube(old, p, y, out _) && TryTubeWater(old, p, out surface, out bottom, out flow)) return true;
                }
                SewerHall hall = HallAt(x, y, z);
                surface = bottom = 0.0;
                flow = new Vec2(0.0, 0.0);
                if (hall == null) return false;
                bottom = (p - hall.Centre).Length <= hall.BasinRadius ? hall.Floor - BasinDepth : hall.Floor;
                surface = hall.Floor - BasinWaterUnder;
                return true;
            }
            // The room the point is in, if it is in one: a tunnel's end runs a little way over the plate of the room it comes into, and
            // there the water is the tunnel's; but a tunnel of a street that only passes close by the junction has no part in the room.
            SewerRoom within = null;
            double roomFloor = 0.0;
            foreach (int nodeId in _plan.JunctionsIn(cx, cy))
            {
                SewerRoom room = Room(nodeId);
                if (room != null && TryRoomFloor(room, p, out roomFloor))
                {
                    within = room;
                    break;
                }
            }
            foreach (int edgeId in _plan.EdgesIn(cx, cy))
            {
                RoadEdge edge = _plan.Data.Edges[edgeId];
                if (within != null && edge.A != within.Node && edge.B != within.Node) continue;
                if (TryTubeWater(Tube(edgeId), p, out surface, out bottom, out flow)) return true;
                foreach (SewerOutfall outfall in Outfalls(edgeId))
                {
                    if (TryTubeWater(outfall.Tube, p, out surface, out bottom, out flow)) return true;
                }
            }
            if (within != null)
            {
                bottom = roomFloor;
                surface = roomFloor + within.Water;
                flow = new Vec2(0.0, 0.0);
                return true;
            }
            surface = bottom = 0.0;
            flow = new Vec2(0.0, 0.0);
            return false;
        }

        private static bool TryTubeWater(SewerTube tube, Vec2 p, out double surface, out double bottom, out Vec2 flow)
        {
            surface = bottom = 0.0;
            flow = new Vec2(0.0, 0.0);
            if (tube == null) return false;
            double along = Vec2.Dot(p - tube.Origin, tube.Dir);
            if (along < tube.Start || along > tube.End) return false;
            double across = Math.Abs(Vec2.Cross(tube.Dir, p - tube.Origin));
            double water = WaterAlong(tube, along);
            if (across > tube.Section.HalfWidthAt(Math.Max(water, 0.01))) return false;
            double floor = tube.FloorAt(along);
            bool inChannel = across <= tube.Section.ChannelHalfWidth;
            if (!inChannel && water <= 0.0) return false;   // the walkway beside a drained channel is dry
            bottom = inChannel ? floor - tube.Section.ChannelDepth : floor;
            surface = floor + water;
            flow = Downstream(tube) * CurrentSpeed;
            return true;
        }

        /// <summary>The floor of a room under a point of its plate (each wedge from its middle to a side is a plane, as it is built).</summary>
        public static bool TryRoomFloor(SewerRoom room, Vec2 p, out double floor)
        {
            Vec2 centre = room.Node.P;
            int n = room.Plate.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vec2 a = room.Plate[i], b = room.Plate[next];
                double area = Vec2.Cross(a - centre, b - centre);
                if (Math.Abs(area) < 1e-9) continue;
                double u = Vec2.Cross(p - centre, b - centre) / area;   // the share of a
                double v = Vec2.Cross(a - centre, p - centre) / area;   // the share of b
                if (u < -1e-6 || v < -1e-6 || u + v > 1.0 + 1e-6) continue;
                floor = room.CentreFloor + (room.Floor[i] - room.CentreFloor) * u + (room.Floor[next] - room.CentreFloor) * v;
                return true;
            }
            floor = 0.0;
            return false;
        }
    }
}
