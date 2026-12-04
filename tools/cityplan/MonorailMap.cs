using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// monorail [seed] [out.png]: the region's monorail (World/Plan/MonorailPlanner, docs/LAYERED_CITY_PLAN.md) measured and drawn over its
/// streets: the line, its stations (district centres ringed), its piers; how long, how steep, how far between stations, how high over
/// the street and over the expressways it crosses, how long its longest span is. The game's own city unless CITYX_CITY_SCALE says
/// otherwise.
/// </summary>
public static class MonorailMap
{
    public static int Run(int seed, string png)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlanWorld plan = PlanWorld.Create(seed, PlanConfig.For(CityScale.Active));
        long planMs = watch.ElapsedMilliseconds;
        watch.Restart();
        MonorailNetwork monorail = MonorailPlan.For(plan);
        Console.WriteLine($"scale {CityScale.Active.Name}, seed {seed}: plan {planMs} ms, monorail {watch.ElapsedMilliseconds} ms; "
            + $"{plan.Data.Centres.Count} district centres, {monorail.Lines.Count} lines, {monorail.Stations.Count} stations, {monorail.Piers.Count} piers");
        int problems = 0;
        foreach (MonorailLine line in monorail.Lines)
        {
            int n = line.P.Length;
            double steepest = 0.0, lowest = double.MaxValue, highest = 0.0, sharpest = 0.0, underDeck = double.MaxValue;
            int overDecks = 0, onStreets = 0;
            var classes = new double[3];
            for (int i = 0; i < n; i++)
            {
                double ground = plan.GroundHeight(line.P[i].X, line.P[i].Y), over = line.Top[i] - ground;
                lowest = Math.Min(lowest, over);
                highest = Math.Max(highest, over);
                double deck = plan.Data.Expressways.DeckOver(line.P[i], 2.0, out _);
                if (!double.IsNaN(deck))
                {
                    overDecks++;
                    underDeck = Math.Min(underDeck, line.Top[i] - MonorailNetwork.BeamDepth - deck);
                }
                if (i > 0)
                {
                    steepest = Math.Max(steepest, Math.Abs(line.Top[i] - line.Top[i - 1]) / Math.Max(1e-6, line.S[i] - line.S[i - 1]));
                }
                if (i > 0 && i + 1 < n)
                {
                    Vec2 a = (line.P[i] - line.P[i - 1]).Normalized, b = (line.P[i + 1] - line.P[i]).Normalized;
                    sharpest = Math.Max(sharpest, Math.Sqrt(Math.Max(0.0, 2.0 - 2.0 * Vec2.Dot(a, b))) / MonorailPlanner.Step);
                }
                // On which kind of street: the nearest road's class.
                RoadEdge nearest = null;
                double best = 30.0;
                var near = new List<RoadEdge>();
                foreach (RoadNode node in new[] { RouteFinder.Nearest(plan.Data, line.P[i]) })
                {
                    foreach (RoadEdge edge in node.Edges)
                    {
                        if (!edge.Alive) continue;
                        double d = RoadNetwork.SegmentDistance(edge.A.P, edge.B.P, line.P[i], line.P[i]);
                        if (d < best) { best = d; nearest = edge; }
                    }
                }
                if (nearest != null)
                {
                    onStreets++;
                    classes[(int)nearest.Class] += MonorailPlanner.Step;
                }
            }
            Console.WriteLine($"line {line.Id}: {line.Length / 1000.0:F2} km, {line.Stations.Count} stations; beam {lowest:F1} to {highest:F1} m over the street, "
                + $"steepest {steepest * 100.0:F1}%, tightest curve {(sharpest > 1e-6 ? 1.0 / sharpest : double.PositiveInfinity):F0} m radius");
            Console.WriteLine($"  along boulevards {classes[2] / 1000.0:F2} km, arterials {classes[1] / 1000.0:F2} km, streets {classes[0] / 1000.0:F2} km; "
                + $"over expressway decks at {overDecks} points, the beam's underside least {(overDecks > 0 ? underDeck : double.NaN):F1} m over a deck");
            // (how the street itself rises and falls under the line)
            double steepestStreet = 0.0, lowGround = double.MaxValue, highGround = double.MinValue;
            for (int i = 10; i < n; i += 10)
            {
                double g0 = plan.GroundHeight(line.P[i - 10].X, line.P[i - 10].Y), g1 = plan.GroundHeight(line.P[i].X, line.P[i].Y);
                steepestStreet = Math.Max(steepestStreet, Math.Abs(g1 - g0) / (line.S[i] - line.S[i - 10]));
                lowGround = Math.Min(lowGround, g1);
                highGround = Math.Max(highGround, g1);
            }
            Console.WriteLine($"  the street under it: {lowGround:F0} to {highGround:F0} m, steepest {steepestStreet * 100.0:F1}% over 30 m");
            if (steepest > MonorailPlanner.MaxGrade * 1.6) { problems++; Console.WriteLine("  PROBLEM: steeper than the grade allows"); }
            if (lowest < MonorailPlanner.RailHeight - 0.5) { problems++; Console.WriteLine("  PROBLEM: lower over the street than it should be"); }
            if (overDecks > 0 && underDeck < 5.0) { problems++; Console.WriteLine("  PROBLEM: too low over an expressway"); }

            double before = double.NaN;
            var gaps = new List<double>();
            foreach (int id in line.Stations)
            {
                MonorailStation station = monorail.Stations[id];
                if (!double.IsNaN(before)) gaps.Add(station.S - before);
                before = station.S;
                // Level through its platforms?
                line.At(station.S - MonorailPlanner.StationLength * 0.5, out _, out _, out double a);
                line.At(station.S + MonorailPlanner.StationLength * 0.5, out _, out _, out double b);
                bool covered = plan.Data.Expressways.Covers(station.P, 6.0);
                string flags = (Math.Abs(a - b) > 0.25 ? " NOT LEVEL" : "") + (covered ? " UNDER A DECK" : "");
                if (flags.Length > 0) problems++;
                Console.WriteLine($"  station {station.Id}{(station.Centre >= 0 ? $" (centre {station.Centre})" : "")}{(station.End ? " END" : "")}{(station.BlockStoreys > 0 ? $" BLOCK of {station.BlockStoreys} storeys, look {station.BlockLook}" : "")}: {station.S:F0} m along, "
                    + $"({station.P.X:F0}, {station.P.Y:F0}), {station.Top - station.Ground:F1} m over the street{flags}");
            }
            gaps.Sort();
            if (gaps.Count > 0)
            {
                Console.WriteLine($"  between stations: least {gaps[0]:F0} m, median {gaps[gaps.Count / 2]:F0} m, most {gaps[gaps.Count - 1]:F0} m");
            }
            foreach (MonorailGate gate in monorail.Gates)
            {
                if (gate.Line == line.Id)
                {
                    Console.WriteLine($"  gate {gate.Id}: {gate.S:F0} m along, ({gate.P.X:F0}, {gate.P.Y:F0}), {2.0 * gate.HalfLength:F0} m long, {gate.Storeys} storeys, look {gate.Look}, "
                        + $"{gate.Top - gate.Ground:F1} m over the street");
                }
            }
            // Its trains, and its platforms (narrower where the street is).
            MonorailTimetable timetable = MonorailTimetable.For(monorail, line.Id);
            double narrowest = double.MaxValue;
            int narrow = 0;
            foreach (int id in line.Stations)
            {
                StationShape shape = monorail.ShapeOf(plan, id);
                narrowest = Math.Min(narrowest, shape.Width);
                if (shape.Width < StationShape.PlatformWidth - 0.01) narrow++;
            }
            Console.WriteLine($"  trains: {timetable.Trains}, there and back in {timetable.Cycle / 60.0:F1} min, one every {timetable.Cycle / Math.Max(1, timetable.Trains):F0} s each way at a station; "
                + $"two beams from {line.SingleUntil:F0} to {line.SingleFrom:F0} m along; platforms narrower than {StationShape.PlatformWidth} m at {narrow} stations (least {narrowest:F2} m)");
        }
        double longest = 0.0;
        for (int i = 1; i < monorail.Piers.Count; i++)
        {
            if (monorail.Piers[i].Line == monorail.Piers[i - 1].Line) longest = Math.Max(longest, (monorail.Piers[i].P - monorail.Piers[i - 1].P).Length);
        }
        int inBuildings = 0;
        foreach (MonorailPier pier in monorail.Piers)
        {
            if (plan.BuildingAt(pier.P.X, pier.P.Y, 0.5) >= 0) inBuildings++;
        }
        // The beam itself through a building: any point of the line inside a footprint lower than the roof.
        int through = 0;
        foreach (MonorailLine line in monorail.Lines)
        {
            for (int i = 0; i < line.P.Length; i += 2)
            {
                int building = plan.BuildingAtHeight(line.P[i].X, line.Top[i] + 1.0, line.P[i].Y, 2.0);
                if (building >= 0) through++;
            }
        }
        Console.WriteLine($"longest span between piers {longest:F0} m; piers standing in a building {inBuildings}; points of the beam inside a building {through}");
        if (inBuildings > 0 || through > 0) problems++;
        Console.WriteLine(problems == 0 ? "nothing wrong with it" : $"{problems} PROBLEMS");
        Draw(plan, monorail, png);
        return problems == 0 ? 0 : 1;
    }

    private static void Draw(PlanWorld plan, MonorailNetwork monorail, string path)
    {
        const int size = 3000;
        double half = plan.Data.Config.Half;
        double scale = size / (2.0 * half);
        PointF At(Vec2 p) => new PointF((float)((p.X + half) * scale), (float)(size - (p.Y + half) * scale));
        using var image = new Bitmap(size, size, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(24, 26, 30));
        foreach (RoadEdge e in plan.Data.Edges)
        {
            if (!e.Alive) continue;
            Color colour = e.Class == RoadClass.Boulevard ? Color.FromArgb(120, 120, 128) : e.Class == RoadClass.Arterial ? Color.FromArgb(84, 86, 92) : Color.FromArgb(52, 54, 60);
            using var pen = new Pen(colour, e.Class == RoadClass.Boulevard ? 3.0f : e.Class == RoadClass.Arterial ? 2.0f : 1.0f);
            g.DrawLine(pen, At(e.A.P), At(e.B.P));
        }
        using (var deck = new Pen(Color.FromArgb(150, 110, 60), 3.0f))
        {
            foreach (ViaductPath v in plan.Data.Expressways.Paths)
            {
                for (int i = 1; i < v.P.Length; i++) g.DrawLine(deck, At(v.P[i - 1]), At(v.P[i]));
            }
        }
        foreach (MonorailLine line in monorail.Lines)
        {
            using var pen = new Pen(Color.FromArgb(60, 220, 255), 5.0f) { LineJoin = LineJoin.Round };
            var points = new PointF[line.P.Length];
            for (int i = 0; i < points.Length; i++) points[i] = At(line.P[i]);
            g.DrawLines(pen, points);
        }
        using var font = new Font("Segoe UI", 20, FontStyle.Bold);
        foreach (MonorailStation station in monorail.Stations)
        {
            PointF at = At(station.P);
            float r = station.Centre >= 0 ? 16.0f : 10.0f;
            g.FillEllipse(Brushes.White, at.X - r, at.Y - r, 2 * r, 2 * r);
            if (station.Centre >= 0)
            {
                g.DrawEllipse(new Pen(Color.Gold, 5.0f), at.X - r - 6, at.Y - r - 6, 2 * r + 12, 2 * r + 12);
            }
            g.DrawString(station.Id.ToString(), font, Brushes.White, at.X + r + 6, at.Y - 18);
        }
        for (int c = 0; c < plan.Data.Centres.Count; c++)
        {
            PointF at = At(plan.Data.Centres[c]);
            g.DrawLine(new Pen(Color.Gold, 3.0f), at.X - 14, at.Y, at.X + 14, at.Y);
            g.DrawLine(new Pen(Color.Gold, 3.0f), at.X, at.Y - 14, at.X, at.Y + 14);
        }
        // A place to find on it (CITYX_MAP_MARK="x,z"): where a player starts, say.
        string[] mark = (Environment.GetEnvironmentVariable("CITYX_MAP_MARK") ?? "").Split(',');
        if (mark.Length == 2 && double.TryParse(mark[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double markX)
            && double.TryParse(mark[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double markY))
        {
            PointF at = At(new Vec2(markX, markY));
            using var red = new Pen(Color.FromArgb(255, 70, 60), 6.0f);
            g.DrawEllipse(red, at.X - 22, at.Y - 22, 44, 44);
            g.FillEllipse(Brushes.OrangeRed, at.X - 8, at.Y - 8, 16, 16);
            g.DrawString("START", font, Brushes.OrangeRed, at.X + 28, at.Y - 18);
        }
        image.Save(path, ImageFormat.Png);
        Console.WriteLine($"-> {path}");
    }
}
