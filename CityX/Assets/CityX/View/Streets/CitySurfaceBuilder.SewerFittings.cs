using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// WHAT HANGS IN A TUNNEL (docs/SEWERS.md "What is in a tunnel"; SewerPlan.Fittings.cs says where): the ribs its vault stands on, pipes
    /// along one wall with their collars and brackets, lamps on a drooping cable down the other, lengths of railing over the channel. All
    /// of it in the chunk's own mesh, so it collides, each piece built by the chunk its middle is in. A lamp that burns is told to
    /// SewerLampSites, which gives it its glow and, near the eye, its light.
    /// </summary>
    public static partial class CitySurfaceBuilder
    {
        /// <summary>A rib: how far it stands in from the tunnel's face, and half its length along the tunnel, by the style.</summary>
        private static void RibSize(SewerStyle style, out double inset, out double half)
        {
            switch (style)
            {
                case SewerStyle.RoundPipe: inset = 0.07; half = 0.16; break;
                case SewerStyle.ConcreteBox: inset = 0.26; half = 0.3; break;
                case SewerStyle.StoneArch: inset = 0.3; half = 0.36; break;
                default: inset = 0.2; half = 0.28; break;
            }
        }

        /// <summary>The lamps' colours: a warm bulb in the old brick and stone, a cold tube in the concrete.</summary>
        private static readonly Color WarmLamp = new Color(1.0f, 0.74f, 0.4f);
        private static readonly Color ColdLamp = new Color(0.72f, 0.9f, 1.0f);

        /// <summary>The share of burning lamps that are failing, and flicker.</summary>
        private const float FailingShare = 0.14f;

        /// <summary>How far over its lamps the cable is hooked to the wall, and how far it droops between two of them.</summary>
        private const double CableOverLamp = 0.34, CableDroop = 0.38;
        private const int CablePieces = 6;

        private const int PipeSides = 8;

        private static Color LampColour(SewerStyle style) => style == SewerStyle.RoundPipe || style == SewerStyle.ConcreteBox ? ColdLamp : WarmLamp;

        /// <summary>The pipes' paints: rust, old green, bare grey iron, a faded red main.</summary>
        private static Color32 SewerPipeLook(int paint)
        {
            switch (paint & 3)
            {
                case 0: return SewerPack(new Color(0.36f, 0.24f, 0.17f), (int)WallMaterial.Metal, 0.95f, true);
                case 1: return SewerPack(new Color(0.27f, 0.36f, 0.31f), (int)WallMaterial.Metal, 0.8f, true);
                case 2: return SewerPack(new Color(0.42f, 0.43f, 0.44f), (int)WallMaterial.Metal, 0.7f, true);
                default: return SewerPack(new Color(0.45f, 0.2f, 0.16f), (int)WallMaterial.Metal, 0.85f, true);
            }
        }

        /// <summary>A rib's face: cut stone under brick, darker stone under stone, a darker band of the same concrete.</summary>
        private static Color32 SewerRibLook(SewerStyle style, int tone)
        {
            switch (style)
            {
                case SewerStyle.BrickVault: return SewerPack(new Color(0.5f, 0.51f, 0.5f), (int)WallMaterial.Stone, 0.75f, true);
                case SewerStyle.StoneArch: return SewerPack(StoneTones[tone % StoneTones.Length] * 0.8f, (int)WallMaterial.Stone, 0.85f, true);
                case SewerStyle.RoundPipe: return SewerPack(new Color(0.46f, 0.47f, 0.46f), (int)WallMaterial.Concrete, 0.85f, true);
                default: return SewerPack(new Color(0.56f, 0.56f, 0.54f), (int)WallMaterial.Concrete, 0.7f, true);
            }
        }

        private static void BuildSewerFittings(Context ctx, MeshBuffer buffer, SewerTube tube, int salt, List<SewerLampSite> burning)
        {
            SewerFittings fittings = tube.Fittings;
            SewerSection section = tube.Section;
            int rings = tube.Stations.Length;

            if (fittings.RibEvery > 0)
            {
                RibSize(section.Style, out double inset, out double half);
                buffer.Look = SewerRibLook(section.Style, tube.Tone);
                for (int i = 1; i + 1 < rings; i++)
                {
                    if (i % fittings.RibEvery == 0 && ctx.Contains(tube.At(tube.Stations[i])))
                    {
                        SewerRib(ctx, buffer, tube, tube.Stations[i], inset, half);
                    }
                }
            }

            foreach (SewerPipe pipe in fittings.Pipes)
            {
                SewerPipeRun(ctx, buffer, tube, pipe);
            }

            SewerLampRow(ctx, buffer, tube, salt, burning);

            foreach (SewerRail rail in fittings.Rails)
            {
                SewerRailing(ctx, buffer, tube, rail, fittings.Side);
            }
        }

        // ---------------------------------------------------------------- ribs

        /// <summary>A point of a tunnel's opening moved in from its face: level on a wall's foot, square to the face over it.</summary>
        private static Vec2 RibPoint(SewerSection section, int k, double inset)
        {
            Vec2[] opening = section.Opening;
            Vec2 p = opening[k];
            Vec2 along = opening[Math.Min(k + 1, opening.Length - 1)] - opening[Math.Max(k - 1, 0)];
            Vec2 inward = along.Perp;
            if (Vec2.Dot(inward, new Vec2(0.0, section.Crown * 0.4) - p) < 0.0) inward = -inward;
            if (p.Y < 1e-6)
            {
                inward = new Vec2(-Math.Sign(p.X), 0.0);
            }
            double length = inward.Length;
            return length < 1e-9 ? p : p + inward * (inset / length);
        }

        /// <summary>A rib round a tunnel at a distance along it: its inner face, and the two faces that look along the tunnel.</summary>
        private static void SewerRib(Context ctx, MeshBuffer buffer, SewerTube tube, double at, double inset, double half)
        {
            SewerSection section = tube.Section;
            Vec2[] opening = section.Opening;
            double from = at - half, to = at + half, floorFrom = tube.FloorAt(from), floorTo = tube.FloorAt(to);
            var back = new Vector3((float)-tube.Dir.X, 0.0f, (float)-tube.Dir.Y);
            var across = new Vector3((float)tube.Dir.Y, 0.0f, (float)-tube.Dir.X);
            float run = 0.0f;
            for (int k = 0; k + 1 < opening.Length; k++)
            {
                Vec2 p = opening[k], q = opening[k + 1], pIn = RibPoint(section, k, inset), qIn = RibPoint(section, k + 1, inset);
                float width = (float)(q - p).Length;
                Vector3 a = TubePoint(ctx, tube, from, floorFrom, pIn), b = TubePoint(ctx, tube, to, floorTo, pIn);
                Vector3 c = TubePoint(ctx, tube, to, floorTo, qIn), d = TubePoint(ctx, tube, from, floorFrom, qIn);
                Vector3 inward = across * (float)-(q.Y - p.Y) + Vector3.up * (float)(q.X - p.X);
                Vector3 normal = Vector3.Cross(b - a, d - a);
                if (normal.sqrMagnitude > 1e-10f)
                {
                    normal.Normalize();
                    if (Vector3.Dot(normal, inward) < 0.0f) normal = -normal;
                    buffer.AddQuad(a, b, c, d, normal, new Vector2(0.0f, run), new Vector2((float)(half * 2.0), run),
                        new Vector2((float)(half * 2.0), run + width), new Vector2(0.0f, run + width));
                }
                var uvIn = new Vector2((float)inset, run);
                buffer.AddQuad(TubePoint(ctx, tube, from, floorFrom, p), TubePoint(ctx, tube, from, floorFrom, q), d, a, back,
                    new Vector2(0.0f, run), new Vector2(0.0f, run + width), uvIn + new Vector2(0.0f, width), uvIn);
                buffer.AddQuad(TubePoint(ctx, tube, to, floorTo, p), TubePoint(ctx, tube, to, floorTo, q), c, b, -back,
                    new Vector2(0.0f, run), new Vector2(0.0f, run + width), uvIn + new Vector2(0.0f, width), uvIn);
                run += width;
            }
        }

        // ---------------------------------------------------------------- pipes

        /// <summary>
        /// A pipe along a tunnel, ring to ring as the tunnel's own walls are: at every ring a collar where two lengths are bolted and a
        /// bracket to the wall (or a hanger to the crown, for one hung under it); at each of the tunnel's ends it turns up into the vault.
        /// </summary>
        private static void SewerPipeRun(Context ctx, MeshBuffer buffer, SewerTube tube, SewerPipe pipe)
        {
            SewerSection section = tube.Section;
            int rings = tube.Stations.Length;
            var at = new Vec2(pipe.X, pipe.Y);
            float radius = (float)pipe.Radius;
            // Hung under the crown, or strapped to the wall beside it.
            bool hung = Math.Abs(pipe.X) < section.HalfWidth * 0.5;
            Vec2 fixedTo = hung ? new Vec2(pipe.X, section.HeightAt(pipe.X)) : new Vec2(Math.Sign(pipe.X) * section.HalfWidthAt(pipe.Y), pipe.Y);
            for (int i = 0; i + 1 < rings; i++)
            {
                double s0 = tube.Stations[i], s1 = tube.Stations[i + 1];
                if (!ctx.Contains(tube.At((s0 + s1) * 0.5))) continue;
                Vector3 a = TubePoint(ctx, tube, s0, tube.Floors[i], at), b = TubePoint(ctx, tube, s1, tube.Floors[i + 1], at);
                buffer.Look = SewerPipeLook(pipe.Paint);
                AddRoundBar(buffer, a, b, radius, i == 0, i + 2 == rings);
                if (i == 0 || i + 2 == rings)
                {
                    // The riser at an end: from the pipe up into the vault over it.
                    double end = i == 0 ? s0 : s1, floor = i == 0 ? tube.Floors[i] : tube.Floors[i + 1];
                    double inFrom = i == 0 ? pipe.Radius : -pipe.Radius;
                    Vector3 foot = TubePoint(ctx, tube, end + inFrom, floor, at);
                    Vector3 head = TubePoint(ctx, tube, end + inFrom, floor, new Vec2(pipe.X, section.HeightAt(pipe.X) + 0.05));
                    AddRoundBar(buffer, foot, head, radius, false, false);
                }
                // The collar and what holds it, at the ring this length starts from (the last ring's are the room's wall).
                if (i == 0) continue;
                Vector3 along = (b - a).normalized;
                buffer.Look = SewerIron(true);
                AddRoundBar(buffer, a - along * 0.07f, a + along * 0.07f, radius * 1.32f, true, true);
                // (Stopping a centimetre and a half short of the wall: its end would lie in the wall's own face.)
                Vector3 fixedAt = TubePoint(ctx, tube, s0, tube.Floors[i], fixedTo);
                CityProps.AddBeam(buffer, a, fixedAt + (a - fixedAt).normalized * 0.015f, 0.035f);
            }
        }

        /// <summary>A round bar from <paramref name="a"/> to <paramref name="b"/>: <see cref="PipeSides"/> faces, and a flat end where asked.</summary>
        private static void AddRoundBar(MeshBuffer buffer, Vector3 a, Vector3 b, float radius, bool capStart, bool capEnd)
        {
            Vector3 axis = b - a;
            float length = axis.magnitude;
            if (length < 1e-4f) return;
            axis /= length;
            Vector3 side = Mathf.Abs(axis.y) < 0.9f ? Vector3.Cross(axis, Vector3.up).normalized : Vector3.Cross(axis, Vector3.right).normalized;
            Vector3 up = Vector3.Cross(side, axis).normalized;
            float girth = 2.0f * Mathf.PI * radius / PipeSides;
            for (int k = 0; k < PipeSides; k++)
            {
                float a0 = 2.0f * Mathf.PI * k / PipeSides, a1 = 2.0f * Mathf.PI * (k + 1) / PipeSides, mid = (a0 + a1) * 0.5f;
                Vector3 r0 = (side * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * radius, r1 = (side * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * radius;
                Vector3 normal = side * Mathf.Cos(mid) + up * Mathf.Sin(mid);
                buffer.AddQuad(a + r0, b + r0, b + r1, a + r1, normal, new Vector2(0.0f, k * girth), new Vector2(length, k * girth),
                    new Vector2(length, (k + 1) * girth), new Vector2(0.0f, (k + 1) * girth));
                if (capStart)
                {
                    buffer.AddTriangle(a, a + r0, a + r1, -axis, Vector2.zero, new Vector2(radius, 0.0f), new Vector2(radius, girth));
                }
                if (capEnd)
                {
                    buffer.AddTriangle(b, b + r0, b + r1, axis, Vector2.zero, new Vector2(radius, 0.0f), new Vector2(radius, girth));
                }
            }
        }

        // ---------------------------------------------------------------- lamps

        /// <summary>
        /// A tunnel's lamps down one wall, each a back plate, a cage and its lens, and the cable drooping from one to the next. A burning
        /// one is told to <paramref name="burning"/>.
        /// </summary>
        private static void SewerLampRow(Context ctx, MeshBuffer buffer, SewerTube tube, int salt, List<SewerLampSite> burning)
        {
            SewerFittings fittings = tube.Fittings;
            SewerSection section = tube.Section;
            int side = fittings.Side;
            double wall = section.HalfWidthAt(SewerPlan.LampHeight);
            Color colour = LampColour(section.Style);
            for (int i = 0; i < fittings.Lamps.Length; i++)
            {
                SewerLamp lamp = fittings.Lamps[i];
                if (ctx.Contains(tube.At(lamp.Along)))
                {
                    double floor = tube.FloorAt(lamp.Along);
                    buffer.Look = SewerIron(true);
                    TubeBox(ctx, buffer, tube, floor, lamp.Along - 0.15, lamp.Along + 0.15, side * (wall - 0.05), side * (wall - 0.01), SewerPlan.LampHeight - 0.2, SewerPlan.LampHeight + 0.2);
                    TubeBox(ctx, buffer, tube, floor, lamp.Along - 0.13, lamp.Along + 0.13, side * (wall - 0.2), side * (wall - 0.05), SewerPlan.LampHeight + 0.14, SewerPlan.LampHeight + 0.18);
                    buffer.Look = lamp.Lit
                        ? SewerPack(Color.Lerp(colour, Color.white, 0.5f), (int)WallMaterial.Plaster, 0.1f, true)
                        : SewerPack(new Color(0.3f, 0.32f, 0.33f), (int)WallMaterial.Plaster, 0.6f, true);
                    TubeBox(ctx, buffer, tube, floor, lamp.Along - 0.09, lamp.Along + 0.09, side * (wall - 0.17), side * (wall - 0.05), SewerPlan.LampHeight - 0.14, SewerPlan.LampHeight + 0.14);
                    if (lamp.Lit && burning != null)
                    {
                        Vector3 lens = TubePoint(ctx, tube, lamp.Along, floor, new Vec2(side * (wall - 0.24), SewerPlan.LampHeight)) + ctx.Origin;
                        var into = new Vector3((float)tube.Dir.Y, 0.0f, (float)-tube.Dir.X) * -side;
                        burning.Add(new SewerLampSite(lens, into, colour, LatticeHash(salt, i, 61) < FailingShare));
                    }
                }
                if (i + 1 < fittings.Lamps.Length)
                {
                    SewerCable(ctx, buffer, tube, side, lamp.Along, fittings.Lamps[i + 1].Along);
                }
            }
        }

        /// <summary>The cable from one lamp's hook to the next, drooping between them, and the drop from each hook to its lamp.</summary>
        private static void SewerCable(Context ctx, MeshBuffer buffer, SewerTube tube, int side, double from, double to)
        {
            SewerSection section = tube.Section;
            double hook = SewerPlan.LampHeight + CableOverLamp;
            buffer.Look = SewerPack(new Color(0.08f, 0.08f, 0.09f), (int)WallMaterial.Metal, 0.5f, true);
            Vector3 Point(double t)
            {
                double along = from + (to - from) * t, height = hook - CableDroop * 4.0 * t * (1.0 - t);
                return TubePoint(ctx, tube, along, tube.FloorAt(along), new Vec2(side * (section.HalfWidthAt(height) - 0.04), height));
            }
            for (int k = 0; k < CablePieces; k++)
            {
                double t0 = (double)k / CablePieces, t1 = (double)(k + 1) / CablePieces;
                if (!ctx.Contains(tube.At(from + (to - from) * (t0 + t1) * 0.5))) continue;
                CityProps.AddBeam(buffer, Point(t0), Point(t1), 0.014f);
            }
        }

        /// <summary>A room's lamp: a bulkhead on the ceiling, a third of the way out from the middle (clear of the ladder's collar) toward the first corner.</summary>
        private static void SewerRoomLamp(Context ctx, MeshBuffer buffer, SewerRoom room, SewerStyle style, List<SewerLampSite> burning)
        {
            const double out_ = 0.42;
            Vec2 at = room.Node.P + (room.Plate[0] - room.Node.P) * out_;
            double ceiling = room.CentreCeiling + (room.Ceiling[0] - room.CentreCeiling) * out_;
            Vector3 centre = ctx.Local(at.X, ceiling, at.Y);
            Color colour = LampColour(style);
            buffer.Look = SewerIron(true);
            buffer.AddBox(centre + new Vector3(-0.2f, -0.07f, -0.2f), centre + new Vector3(0.2f, 0.02f, 0.2f), true);
            buffer.Look = room.LampLit
                ? SewerPack(Color.Lerp(colour, Color.white, 0.5f), (int)WallMaterial.Plaster, 0.1f, true)
                : SewerPack(new Color(0.3f, 0.32f, 0.33f), (int)WallMaterial.Plaster, 0.6f, true);
            buffer.AddBox(centre + new Vector3(-0.12f, -0.2f, -0.12f), centre + new Vector3(0.12f, -0.07f, 0.12f), true);
            if (room.LampLit && burning != null)
            {
                burning.Add(new SewerLampSite(centre + ctx.Origin + Vector3.down * 0.3f, Vector3.down, colour, LatticeHash(room.Node.Id, 3, 61) < FailingShare));
            }
        }

        // ---------------------------------------------------------------- railings

        /// <summary>A length of railing along a walkway's edge: a post every two metres or so, a top rail and a middle one.</summary>
        private static void SewerRailing(Context ctx, MeshBuffer buffer, SewerTube tube, SewerRail rail, int side)
        {
            SewerSection section = tube.Section;
            double x = side * (section.ChannelHalfWidth + SewerPlan.RailInset);
            int bays = Math.Max(1, (int)Math.Round((rail.To - rail.From) / 2.2));
            buffer.Look = SewerIron(true);
            for (int i = 0; i <= bays; i++)
            {
                double along = rail.From + (rail.To - rail.From) * i / bays, floor = tube.FloorAt(along);
                if (ctx.Contains(tube.At(along)))
                {
                    CityProps.AddBeam(buffer, TubePoint(ctx, tube, along, floor, new Vec2(x, -0.05)), TubePoint(ctx, tube, along, floor, new Vec2(x, SewerPlan.RailHeight)), 0.03f);
                }
                if (i == bays) break;
                double next = rail.From + (rail.To - rail.From) * (i + 1) / bays, nextFloor = tube.FloorAt(next);
                if (!ctx.Contains(tube.At((along + next) * 0.5))) continue;
                foreach (double height in new[] { SewerPlan.RailHeight, SewerPlan.RailHeight * 0.52 })
                {
                    CityProps.AddBeam(buffer, TubePoint(ctx, tube, along, floor, new Vec2(x, height)), TubePoint(ctx, tube, next, nextFloor, new Vec2(x, height)), 0.024f);
                }
            }
        }

        // ---------------------------------------------------------------- a box in a tunnel's own frame

        /// <summary>
        /// A box laid in a tunnel's own frame: from one distance along it to another, between two distances across and two heights over
        /// the walkways' height <paramref name="floor"/>. All six faces.
        /// </summary>
        private static void TubeBox(Context ctx, MeshBuffer buffer, SewerTube tube, double floor, double from, double to, double x0, double x1, double y0, double y1)
        {
            if (x0 > x1) (x0, x1) = (x1, x0);
            Vector3 P(double along, double x, double y) => TubePoint(ctx, tube, along, floor, new Vec2(x, y));
            var dir = new Vector3((float)tube.Dir.X, 0.0f, (float)tube.Dir.Y);
            // Across grows to the right of the way the distances run (TubePoint).
            var across = new Vector3((float)tube.Dir.Y, 0.0f, (float)-tube.Dir.X);
            float length = (float)(to - from), width = (float)(x1 - x0), height = (float)(y1 - y0);
            Vector2 u0 = Vector2.zero;
            buffer.AddQuad(P(from, x0, y0), P(from, x1, y0), P(from, x1, y1), P(from, x0, y1), -dir, u0, new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height));
            buffer.AddQuad(P(to, x0, y0), P(to, x1, y0), P(to, x1, y1), P(to, x0, y1), dir, u0, new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height));
            buffer.AddQuad(P(from, x0, y0), P(to, x0, y0), P(to, x0, y1), P(from, x0, y1), -across, u0, new Vector2(length, 0), new Vector2(length, height), new Vector2(0, height));
            buffer.AddQuad(P(from, x1, y0), P(to, x1, y0), P(to, x1, y1), P(from, x1, y1), across, u0, new Vector2(length, 0), new Vector2(length, height), new Vector2(0, height));
            buffer.AddQuad(P(from, x0, y1), P(to, x0, y1), P(to, x1, y1), P(from, x1, y1), Vector3.up, u0, new Vector2(length, 0), new Vector2(length, width), new Vector2(0, width));
            buffer.AddQuad(P(from, x0, y0), P(to, x0, y0), P(to, x1, y0), P(from, x1, y0), Vector3.down, u0, new Vector2(length, 0), new Vector2(length, width), new Vector2(0, width));
        }
    }
}
