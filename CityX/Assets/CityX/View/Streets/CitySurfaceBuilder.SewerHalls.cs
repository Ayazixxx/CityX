using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE OLD WORKS BUILT (docs/SEWERS.md; plan: SewerPlan.Deep.cs): a hall's floor round its basin, its ceiling, its wall with the
    /// tunnels' mouths and the doors in it, its pillars and the beams on them, its lamps; and the way down into it from the drains: the
    /// neck through the rock, the ladder, and in the room above the hole in the floor with its yellow ring.
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>A hall's pillar: half its side, its foot and its head (wider, so high).</summary>
        private const float PillarHalf = 0.5f;
        private const float PillarFootHalf = 0.75f, PillarFootHeight = 0.5f;
        private const float PillarHeadHalf = 0.85f, PillarHeadHeight = 0.6f;

        /// <summary>The beams on the pillars: half their thickness.</summary>
        private const float HallBeamHalf = 0.32f;

        /// <summary>A door in a hall's wall: half its width, its height, how far it stands back in the wall.</summary>
        private const double HallDoorHalf = 0.8, HallDoorHeight = 3.1, HallDoorBack = 0.3;

        /// <summary>A hall's lamps hang on every second pillar, this high.</summary>
        private const float HallLampHeight = 4.2f;

        private static int HallSalt(SewerHall hall) => hall.QuarterX * 7919 + hall.QuarterY * 104729;

        /// <summary>The old tunnels and halls of a chunk (a near one).</summary>
        private static void BuildTheOldWorks(Context ctx, int chunkX, int chunkY, MeshBuffer buffer, SewerPlan sewers, List<SewerLampSite> burning)
        {
            foreach (SewerTube tube in sewers.OldTubesIn(chunkX, chunkY))
            {
                int salt = (int)Math.Round(tube.Origin.X * 3.0 + tube.Origin.Y * 7.0 + tube.Dir.X * 1000.0);
                BuildSewerTube(ctx, buffer, tube, salt);
                BuildSewerFittings(ctx, buffer, tube, salt, burning);
            }
            foreach (SewerHall hall in sewers.HallsIn(chunkX, chunkY))
            {
                if (ctx.Contains(hall.Centre)) BuildSewerHall(ctx, buffer, hall, burning);
            }
        }

        private static void BuildSewerHall(Context ctx, MeshBuffer buffer, SewerHall hall, List<SewerLampSite> burning)
        {
            int n = hall.Plate.Length, salt = HallSalt(hall);
            Vec2 centre = hall.Centre;
            SewerStyle style = hall.Style;
            Func<double, double, double> floor = (x, z) => hall.Floor, bed = (x, z) => hall.Floor - SewerPlan.BasinDepth, ceiling = (x, z) => hall.Ceiling;
            Vec2[] basin = Grown(hall.Plate, centre, hall.BasinRadius / hall.Radius);
            var neck = new List<Vec2[]> { Grown(hall.Drop.Ring, hall.Drop.Centre, CollarThickness) };

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vec2 a = hall.Plate[i], b = hall.Plate[next], ba = basin[i], bb = basin[next];
                // The dry floor, the basin's bed and its side, the ceiling.
                buffer.Look = SewerLook(style, SewerSurface.Walkway, salt, true, hall.Tone);
                Fan(ctx, buffer, new List<Vec2> { ba, a, b, bb }, floor);
                buffer.Look = SewerLook(style, SewerSurface.ChannelBed, salt, true, hall.Tone);
                Fan(ctx, buffer, new List<Vec2> { centre, ba, bb }, bed);
                Vec2 toMiddle = (centre - (ba + bb) * 0.5).Normalized;
                float side = (float)(bb - ba).Length, deep = (float)SewerPlan.BasinDepth;
                buffer.Look = SewerLook(style, SewerSurface.ChannelSide, salt, true, hall.Tone);
                buffer.AddQuad(ctx.Local(ba.X, hall.Floor - deep, ba.Y), ctx.Local(bb.X, hall.Floor - deep, bb.Y), ctx.Local(bb.X, hall.Floor, bb.Y),
                    ctx.Local(ba.X, hall.Floor, ba.Y), Level(toMiddle), new Vector2(0.0f, 0.0f), new Vector2(side, 0.0f), new Vector2(side, deep), new Vector2(0.0f, deep));
                buffer.Look = SewerLook(style, SewerSurface.Vault, salt, true, hall.Tone);
                foreach (List<Vec2> part in Subtract(new List<Vec2> { centre, a, b }, neck))
                {
                    Fan(ctx, buffer, part, ceiling, false);
                }

                // The wall: whole, with a tunnel's mouth, or with a door.
                Vec2 inward = (centre - (a + b) * 0.5).Normalized;
                SewerSection opening = hall.Opening[i];
                buffer.Look = SewerLook(opening?.Style ?? style, SewerSurface.Wall, salt, true, hall.Tone);
                if (opening != null)
                {
                    SewerWall(ctx, buffer, a, b, hall.Floor, hall.Ceiling, opening.Opening, Level(inward));
                }
                else if (hall.Door[i])
                {
                    SewerWall(ctx, buffer, a, b, hall.Floor, hall.Ceiling, HallDoorway, Level(inward));
                    HallDoor(ctx, buffer, a, b, hall.Floor, inward);
                }
                else
                {
                    SewerWall(ctx, buffer, a, b, hall.Floor, hall.Ceiling, null, Level(inward));
                }
            }

            HallPillars(ctx, buffer, hall, burning);
            HallWayDown(ctx, buffer, hall);
        }

        /// <summary>A door's opening in a wall's own plane: across from the wall's middle, up from its foot.</summary>
        private static readonly Vec2[] HallDoorway =
        {
            new Vec2(-HallDoorHalf, 0.0), new Vec2(HallDoorHalf, 0.0), new Vec2(HallDoorHalf, HallDoorHeight), new Vec2(-HallDoorHalf, HallDoorHeight),
        };

        /// <summary>A shut iron door standing back in a wall, the sides of its recess, and a yellow frame round it on the wall's face.</summary>
        private static void HallDoor(Context ctx, MeshBuffer buffer, Vec2 a, Vec2 b, double foot, Vec2 inward)
        {
            Vec2 middle = (a + b) * 0.5, along = (b - a).Normalized, back = -inward * HallDoorBack;
            Vec2 l = middle - along * HallDoorHalf, r = middle + along * HallDoorHalf;
            float width = (float)(HallDoorHalf * 2.0), height = (float)HallDoorHeight, depth = (float)HallDoorBack;
            Vector3 P(Vec2 p, double y) => ctx.Local(p.X, foot + y, p.Y);

            buffer.Look = SewerIron(true);
            buffer.AddQuad(P(l + back, 0.0), P(r + back, 0.0), P(r + back, HallDoorHeight), P(l + back, HallDoorHeight), Level(inward),
                new Vector2(0.0f, 0.0f), new Vector2(width, 0.0f), new Vector2(width, height), new Vector2(0.0f, height));
            buffer.AddQuad(P(l, 0.0), P(l + back, 0.0), P(l + back, HallDoorHeight), P(l, HallDoorHeight), Level(along),
                new Vector2(0.0f, 0.0f), new Vector2(depth, 0.0f), new Vector2(depth, height), new Vector2(0.0f, height));
            buffer.AddQuad(P(r, 0.0), P(r + back, 0.0), P(r + back, HallDoorHeight), P(r, HallDoorHeight), Level(-along),
                new Vector2(0.0f, 0.0f), new Vector2(depth, 0.0f), new Vector2(depth, height), new Vector2(0.0f, height));
            buffer.AddQuad(P(l, HallDoorHeight), P(r, HallDoorHeight), P(r + back, HallDoorHeight), P(l + back, HallDoorHeight), Vector3.down,
                new Vector2(0.0f, 0.0f), new Vector2(width, 0.0f), new Vector2(width, depth), new Vector2(0.0f, depth));
            // Its bars and its handle, proud of the leaf.
            Vec2 face = back + inward * 0.03;
            CityProps.AddBeam(buffer, P(l + face, HallDoorHeight * 0.33), P(r + face, HallDoorHeight * 0.33), 0.04f);
            CityProps.AddBeam(buffer, P(l + face, HallDoorHeight * 0.72), P(r + face, HallDoorHeight * 0.72), 0.04f);
            CityProps.AddBeam(buffer, P(middle + along * (HallDoorHalf * 0.7) + face, 1.25), P(middle + along * (HallDoorHalf * 0.7) + face, 1.6), 0.035f);

            // The paint that says "here" (SewerYellow): the frame.
            buffer.Look = SewerYellow(true);
            Vec2 proud = inward * 0.03;
            CityProps.AddBeam(buffer, P(l + proud, 0.0), P(l + proud, HallDoorHeight), 0.05f);
            CityProps.AddBeam(buffer, P(r + proud, 0.0), P(r + proud, HallDoorHeight), 0.05f);
            CityProps.AddBeam(buffer, P(l + proud, HallDoorHeight), P(r + proud, HallDoorHeight), 0.05f);
        }

        /// <summary>The bearing round a hall its first pillar stands at: the way down comes through the ceiling midway between two.</summary>
        internal static double FirstPillarBearing(SewerHall hall)
        {
            Vec2 toDrop = hall.Drop.Centre - hall.Centre;
            return Math.Atan2(toDrop.Y, toDrop.X) + Math.PI / hall.Pillars;
        }

        /// <summary>
        /// The ring of pillars round the basin, each on a foot and under a head; a ring of beams from head to head and a beam from each
        /// out to the wall; a lamp on the outside of every second one.
        /// </summary>
        private static void HallPillars(Context ctx, MeshBuffer buffer, SewerHall hall, List<SewerLampSite> burning)
        {
            int salt = HallSalt(hall);
            double first = FirstPillarBearing(hall);
            float floor = (float)hall.Floor, top = (float)hall.Ceiling;
            Color lampColour = LampColour(hall.Style);
            var heads = new Vector3[hall.Pillars];
            for (int i = 0; i < hall.Pillars; i++)
            {
                double bearing = first + Math.PI * 2.0 * i / hall.Pillars;
                var outward = new Vec2(Math.Cos(bearing), Math.Sin(bearing));
                Vec2 at = hall.Centre + outward * hall.PillarRing;
                Vector3 foot = ctx.Local(at.X, floor, at.Y);
                buffer.Look = SewerRibLook(hall.Style, hall.Tone);
                buffer.AddBox(foot + new Vector3(-PillarFootHalf, 0.0f, -PillarFootHalf), foot + new Vector3(PillarFootHalf, PillarFootHeight, PillarFootHalf));
                buffer.AddBox(foot + new Vector3(-PillarHalf, PillarFootHeight, -PillarHalf), foot + new Vector3(PillarHalf, top - floor - PillarHeadHeight, PillarHalf));
                buffer.AddBox(foot + new Vector3(-PillarHeadHalf, top - floor - PillarHeadHeight, -PillarHeadHalf),
                    foot + new Vector3(PillarHeadHalf, top - floor, PillarHeadHalf), true);
                heads[i] = foot + Vector3.up * (top - floor - HallBeamHalf);
                Vec2 wall = hall.Centre + outward * (hall.Radius * Math.Cos(Math.PI / 16.0) - 0.05);   // (inside the flat of the widest side)
                CityProps.AddBeam(buffer, heads[i], ctx.Local(wall.X, top - HallBeamHalf, wall.Y), HallBeamHalf);

                if (i % 2 != 0) continue;
                bool lit = hall.Lit && LatticeHash(salt, i, 62) < (float)SewerPlan.LampBurns;
                Vector3 lamp = foot + Level(outward) * (PillarHalf + 0.09f) + Vector3.up * HallLampHeight;
                Vector3 across = Vector3.Cross(Vector3.up, Level(outward));
                buffer.Look = SewerIron(true);
                CityProps.AddBeam(buffer, lamp - Level(outward) * 0.09f, lamp + Vector3.up * 0.02f, 0.035f);
                buffer.Look = lit
                    ? SewerPack(Color.Lerp(lampColour, Color.white, 0.5f), (int)WallMaterial.Plaster, 0.1f, true)
                    : SewerPack(new Color(0.3f, 0.32f, 0.33f), (int)WallMaterial.Plaster, 0.6f, true);
                CityProps.AddBeam(buffer, lamp - across * 0.16f, lamp + across * 0.16f, 0.085f);
                if (lit && burning != null)
                {
                    burning.Add(new SewerLampSite(lamp + ctx.Origin, Level(outward), lampColour, LatticeHash(salt, i, 63) < FailingShare));
                }
            }
            buffer.Look = SewerRibLook(hall.Style, hall.Tone);
            for (int i = 0; i < hall.Pillars; i++)
            {
                CityProps.AddBeam(buffer, heads[i], heads[(i + 1) % hall.Pillars], HallBeamHalf);
            }
        }

        /// <summary>
        /// The way down into a hall: the neck from its ceiling up through the rock to the floor of the room above, its collar standing
        /// down out of the ceiling, and the ladder from the hall's floor to the room's.
        /// </summary>
        private static void HallWayDown(Context ctx, MeshBuffer buffer, SewerHall hall)
        {
            SewerShaft drop = hall.Drop;
            Vec2[] ring = drop.Ring, outer = Grown(ring, drop.Centre, CollarThickness);
            double low = hall.Ceiling - CollarDrop;
            int n = ring.Length, salt = HallSalt(hall);
            buffer.Look = SewerLook(hall.Style, SewerSurface.Wall, salt, true, hall.Tone);
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vec2 a = ring[i], b = ring[next], oa = outer[i], ob = outer[next];
                double topA = SewerPlan.TryRoomFloor(hall.Above, a, out double fa) ? fa : drop.Top, topB = SewerPlan.TryRoomFloor(hall.Above, b, out double fb) ? fb : drop.Top;
                Vec2 inward = (drop.Centre - (a + b) * 0.5).Normalized;
                float side = (float)(b - a).Length;
                buffer.AddQuad(ctx.Local(a.X, low, a.Y), ctx.Local(b.X, low, b.Y), ctx.Local(b.X, topB, b.Y), ctx.Local(a.X, topA, a.Y), Level(inward),
                    new Vector2(0.0f, 0.0f), new Vector2(side, 0.0f), new Vector2(side, (float)(topB - low)), new Vector2(0.0f, (float)(topA - low)));
                buffer.AddQuad(ctx.Local(oa.X, low, oa.Y), ctx.Local(ob.X, low, ob.Y), ctx.Local(ob.X, hall.Ceiling + 0.2, ob.Y), ctx.Local(oa.X, hall.Ceiling + 0.2, oa.Y),
                    Level(-inward), new Vector2(0.0f, 0.0f), new Vector2(side, 0.0f), new Vector2(side, (float)CollarDrop), new Vector2(0.0f, (float)CollarDrop));
                buffer.AddQuad(ctx.Local(a.X, low, a.Y), ctx.Local(b.X, low, b.Y), ctx.Local(ob.X, low, ob.Y), ctx.Local(oa.X, low, oa.Y), Vector3.down,
                    new Vector2((float)a.X, (float)a.Y), new Vector2((float)b.X, (float)b.Y), new Vector2((float)ob.X, (float)ob.Y), new Vector2((float)oa.X, (float)oa.Y));
            }
            BuildLadder(ctx, buffer, Ladders.Of(drop), 0.3f, true);
        }

        /// <summary>The yellow ring painted on a room's floor round the way down in it.</summary>
        private static void DropPaint(Context ctx, MeshBuffer buffer, SewerRoom room)
        {
            Vec2[] ring = room.Drop.Ring, paint = Grown(ring, room.Drop.Centre, 1.45);
            Func<double, double, double> floor = (x, z) => (SewerPlan.TryRoomFloor(room, new Vec2(x, z), out double f) ? f : room.Drop.Top) + 0.012;
            buffer.Look = SewerYellow(true);
            for (int i = 0; i < ring.Length; i++)
            {
                int next = (i + 1) % ring.Length;
                Fan(ctx, buffer, new List<Vec2> { ring[i], ring[next], paint[next], paint[i] }, floor);
            }
        }
    }
}
