using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// monorailat [seed] [station | s<metres along> | x y] [half] [out.png]: a close plan of the monorail round one of its stations (or a point), to
/// scale: carriageways and pavements, the blocks, the lots and the buildings on them, the expressways' decks, the line's own strip,
/// its beams, its piers' columns, the station's platforms, frames and stairs (docs/LAYERED_CITY_PLAN.md).
/// </summary>
public static class MonorailCloseUp
{
    public static int Run(string[] args)
    {
        int seed = int.Parse(args[1]);
        PlanWorld plan = PlanWorld.Create(seed, PlanConfig.For(CityScale.Active));
        MonorailNetwork monorail = MonorailPlan.For(plan);
        int next = 2;
        Vec2 centre;
        if (args.Length > next + 1 && double.TryParse(args[next + 1], out double y) && double.TryParse(args[next], out double x) && args[next].Contains('.'))
        {
            centre = new Vec2(x, y);
            next += 2;
        }
        else if (args.Length > next && args[next].StartsWith("s"))
        {
            // (s1234: the point so many metres along the first line.)
            monorail.Lines[0].At(double.Parse(args[next].Substring(1)), out centre, out _, out _);
            next++;
        }
        else
        {
            centre = monorail.Stations[args.Length > next ? int.Parse(args[next]) : 0].P;
            next++;
        }
        double half = args.Length > next ? double.Parse(args[next]) : 110.0;
        string png = args.Length > next + 1 ? args[next + 1] : "monorailat.png";
        Draw(plan, monorail, centre, half, png);
        Console.WriteLine($"-> {png}");
        return 0;
    }

    private static void Draw(PlanWorld plan, MonorailNetwork monorail, Vec2 centre, double half, string png)
    {
        const int size = 1600;
        double scale = size / (2.0 * half);
        PointF At(Vec2 p) => new PointF((float)((p.X - centre.X + half) * scale), (float)(size - (p.Y - centre.Y + half) * scale));
        PointF[] All(IList<Vec2> poly)
        {
            var points = new PointF[poly.Count];
            for (int i = 0; i < points.Length; i++) points[i] = At(poly[i]);
            return points;
        }
        bool Near(Vec2 p, double reach) => Math.Abs(p.X - centre.X) < half + reach && Math.Abs(p.Y - centre.Y) < half + reach;
        using var image = new Bitmap(size, size, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(70, 72, 76));   // pavement and whatever is no block
        double pavement = plan.Data.Config.SidewalkWidth;

        using (var ground = new SolidBrush(Color.FromArgb(104, 100, 92)))
        {
            foreach (PlanBlock block in plan.Data.Blocks)
            {
                IList<Vec2> outline = block.Outer ?? block.Poly;
                if (outline != null && outline.Count >= 3 && Near(outline[0], 400.0)) g.FillPolygon(ground, All(outline));
            }
        }
        using (var garden = new SolidBrush(Color.FromArgb(74, 104, 66)))
        {
            foreach (PlanBlock block in plan.Data.Blocks)
            {
                if (block.Strips == null) continue;
                foreach (Vec2[] strip in block.Strips)
                {
                    if (Near(strip[0], 100.0)) g.FillPolygon(garden, All(strip));
                }
            }
        }
        using (var lotPen = new Pen(Color.FromArgb(150, 146, 136), 1.0f))
        using (var building = new SolidBrush(Color.FromArgb(150, 132, 118)))
        using (var front = new Pen(Color.FromArgb(240, 200, 90), 2.0f))
        {
            foreach (PlanLot lot in plan.Data.Lots)
            {
                if (lot.Lot == null || !Near(lot.Lot[0], 120.0)) continue;
                g.DrawPolygon(lotPen, All(lot.Lot));
                if (lot.Footprint != null && lot.Footprint.Length >= 3) g.FillPolygon(building, All(lot.Footprint));
                if (lot.FrontEdge >= 0 && lot.FrontEdge < lot.Lot.Length)
                {
                    g.DrawLine(front, At(lot.Lot[lot.FrontEdge]), At(lot.Lot[(lot.FrontEdge + 1) % lot.Lot.Length]));
                }
            }
        }
        // Carriageways.
        using (var road = new SolidBrush(Color.FromArgb(38, 40, 44)))
        {
            foreach (EdgeGeometry e in plan.Geometry.Edges)
            {
                if (e == null || !(Near(e.A, 300.0) || Near(e.B, 300.0))) continue;
                Vec2 across = e.Dir.Perp * e.HalfWidth;
                g.FillPolygon(road, All(new[] { e.A + across, e.B + across, e.B - across, e.A - across }));
            }
            foreach (JunctionGeometry j in plan.Geometry.Junctions)
            {
                if (j?.Plate != null && j.Plate.Length >= 3 && Near(j.Plate[0], 100.0)) g.FillPolygon(road, All(j.Plate));
            }
        }
        // Expressway decks.
        using (var deck = new SolidBrush(Color.FromArgb(150, 170, 120, 60)))
        {
            foreach (ViaductPath v in plan.Data.Expressways.Paths)
            {
                for (int i = 1; i < v.P.Length; i++)
                {
                    if (!Near(v.P[i], 60.0)) continue;
                    g.FillPolygon(deck, All(new[]
                    {
                        v.P[i - 1] + v.N[i - 1] * v.HalfLeft[i - 1], v.P[i] + v.N[i] * v.HalfLeft[i], v.P[i] - v.N[i] * v.HalfRight[i], v.P[i - 1] - v.N[i - 1] * v.HalfRight[i - 1],
                    }));
                }
            }
        }
        // The line: its strip, its two beams.
        foreach (MonorailLine line in monorail.Lines)
        {
            using var strip = new SolidBrush(Color.FromArgb(70, 60, 220, 255));
            using var beam = new Pen(Color.FromArgb(60, 220, 255), (float)(MonorailNetwork.BeamWidth * scale));
            for (int i = 1; i < line.P.Length; i++)
            {
                if (!Near(line.P[i], 30.0)) continue;
                Vec2 a = line.P[i - 1], b = line.P[i], n = (b - a).Normalized.Perp;
                g.FillPolygon(strip, All(new[] { a + n * line.Half[i - 1], b + n * line.Half[i], b - n * line.Half[i], a - n * line.Half[i - 1] }));
                for (int side = -1; side <= 1; side += 2)
                {
                    g.DrawLine(beam, At(line.BeamPoint(i - 1, side)), At(line.BeamPoint(i, side)));
                }
            }
        }
        using (var column = new SolidBrush(Color.White))
        {
            float r = (float)(MonorailPlanner.ColumnSize * 0.5 * scale);
            foreach (MonorailPier pier in monorail.Piers)
            {
                if (!Near(pier.P, 20.0)) continue;
                for (int k = 0; k < pier.Feet.Length; k++)
                {
                    PointF at = At(pier.Foot(k));
                    g.FillRectangle(column, at.X - r, at.Y - r, 2 * r, 2 * r);
                }
            }
            using var platform = new SolidBrush(Color.FromArgb(200, 230, 230, 240));
            using var flight = new SolidBrush(Color.FromArgb(230, 250, 150, 60));
            using var landing = new SolidBrush(Color.FromArgb(230, 250, 210, 120));
            using var font = new Font("Segoe UI", 14, FontStyle.Bold);
            foreach (MonorailStation station in monorail.Stations)
            {
                if (!Near(station.P, 120.0)) continue;
                StationShape shape = monorail.ShapeOf(plan, station.Id);
                double h = StationShape.HalfLength;
                for (int side = -1; side <= 1; side += 2)
                {
                    g.FillPolygon(platform, All(new[] { shape.At(-h, side * shape.Edge), shape.At(h, side * shape.Edge), shape.At(h, side * shape.Outer), shape.At(-h, side * shape.Outer) }));
                }
                Vec2 lane = station.Along.Perp * (StationShape.StairWidth * 0.5);
                for (int side = 0; side < 2; side++)
                {
                    foreach (StationStair part in shape.Stairs[side])
                    {
                        g.FillPolygon(part.IsLanding ? landing : flight, All(new[] { part.From + lane, part.To + lane, part.To - lane, part.From - lane }));
                    }
                }
                foreach (double along in shape.Columns)
                {
                    foreach (double left in new[] { shape.ColumnOut[0], -shape.ColumnOut[1] })
                    {
                        PointF at = At(shape.At(along, left));
                        g.FillRectangle(column, at.X - r, at.Y - r, 2 * r, 2 * r);
                    }
                }
                g.DrawString($"station {station.Id}", font, Brushes.White, At(shape.At(0.0, 0.0)));
            }
        }
        // A scale: ten metres.
        using (var rule = new Pen(Color.White, 3.0f))
        {
            g.DrawLine(rule, 30, size - 30, 30 + (float)(10.0 * scale), size - 30);
        }
        image.Save(png, ImageFormat.Png);
    }
}
