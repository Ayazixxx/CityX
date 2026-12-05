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
            double steepest = 0.0, lowest = double.MaxValue, highest = 0.0, sharpest = 0.0, sharpestAt = 0.0, underDeck = double.MaxValue;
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
                    double bend = Math.Sqrt(Math.Max(0.0, 2.0 - 2.0 * Vec2.Dot(a, b))) / MonorailPlanner.Step;
                    if (bend > sharpest)
                    {
                        sharpest = bend;
                        sharpestAt = line.S[i];
                    }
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
                + $"steepest {steepest * 100.0:F1}%, tightest curve {(sharpest > 1e-6 ? 1.0 / sharpest : double.PositiveInfinity):F0} m radius ({sharpestAt:F0} m along)");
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
                Vec2 street = station.P - station.Along.Perp * station.Off;
                string flags = (Math.Abs(a - b) > 0.25 ? " NOT LEVEL" : "") + (covered ? " UNDER A DECK" : "");
                if (flags.Length > 0) problems++;
                Console.WriteLine($"  station {station.Id}{(station.Centre >= 0 ? $" (centre {station.Centre})" : "")}{(station.End ? " END" : "")}: {station.S:F0} m along, "
                    + $"({station.P.X:F0}, {station.P.Y:F0}), {station.Top - station.Ground:F1} m over its ground, which is {station.Ground - plan.GroundHeight(street.X, street.Y):+0.0;-0.0} m from its street's{flags}");
            }
            gaps.Sort();
            if (gaps.Count > 0)
            {
                Console.WriteLine($"  between stations: least {gaps[0]:F0} m, median {gaps[gaps.Count / 2]:F0} m, most {gaps[gaps.Count - 1]:F0} m");
            }
            // Its trains, and its platforms (narrower where the street is).
            MonorailTimetable timetable = MonorailTimetable.For(monorail, line.Id);
            int mostFlights = 0, mostRisers = 0, lifts = 0, platforms = 0;
            double longestStair = 0.0;
            var noLift = new List<string>();
            double steepestApron = 0.0;
            string steepestAt = "none";
            foreach (int id in line.Stations)
            {
                StationShape shape = monorail.ShapeOf(plan, id);
                for (int side = 0; side < 2; side++)
                {
                    platforms++;
                    lifts += shape.HasLift[side] ? 1 : 0;
                    if (!shape.HasLift[side])
                    {
                        noLift.Add($"{id} {(side == 0 ? "left" : "right")}");
                    }
                    else
                    {
                        // The apron before its doorway at the street: how far it falls to the ground, in how long.
                        double fall = shape.LiftGround[side] - Math.Min(shape.LiftApronFoot[side][0], shape.LiftApronFoot[side][1]);
                        if (fall / shape.LiftApronLength[side] > steepestApron)
                        {
                            steepestApron = fall / shape.LiftApronLength[side];
                            steepestAt = $"station {id}'s {(side == 0 ? "left" : "right")}: {fall:F2} m in {shape.LiftApronLength[side]:F1} m";
                        }
                    }
                    mostFlights = Math.Max(mostFlights, shape.Flights[side]);
                    mostRisers = Math.Max(mostRisers, shape.Risers[side]);
                    longestStair = Math.Max(longestStair, shape.TowerTo[side] - shape.TowerFrom[side]);
                }
            }
            Console.WriteLine($"  trains: {timetable.Trains}, there and back in {timetable.Cycle / 60.0:F1} min, one every {timetable.Cycle / Math.Max(1, timetable.Trains):F0} s each way at a station; "
                + $"two beams from {line.SingleUntil:F0} to {line.SingleFrom:F0} m along; its stairs have {mostFlights} flights of {mostRisers} steps at the most and stand {longestStair:F0} m past their platform's end at the most");
            Console.WriteLine($"  lifts: {lifts} of its {platforms} platforms have one; the steepest apron down from a lift's doorway at the street is {steepestApron * 100.0:F0} in 100 ({steepestAt})" + (noLift.Count > 0 ? $"; none (no room on the strip beyond that end) at station {string.Join(", ", noLift)}" : string.Empty));
            // Through the buildings: each stretch, and what the line meets there: the buildings it goes through (their roofs over
            // the cars), goes over (their roofs under the beams) and cannot do either with.
            if (line.Inside != null)
            {
                double insideLength = 0.0;
                int stretches = 0, pierced = 0, passedOver = 0, inTheWay = 0;
                var seen = new HashSet<int>();
                var said = new List<string>();
                for (int i = 0; i < line.P.Length; i++)
                {
                    if (!line.Inside[i]) continue;
                    int j = i;
                    while (j + 1 < line.P.Length && line.Inside[j + 1]) j++;
                    stretches++;
                    insideLength += line.S[j] - line.S[i];
                    var here = new List<string>();
                    for (double s = line.S[i]; s <= line.S[j]; s += 1.0)
                    {
                        line.At(s, out Vec2 p, out Vec2 along, out double top);
                        int id = plan.BuildingAt(p.X, p.Y);
                        if (id < 0 || !seen.Add(id)) continue;
                        BuildingSite b = plan.Buildings[id];
                        double roof = b.BaseHeight + b.Params.Height, under = top - MonorailNetwork.BeamDepth, carRoof = top + 5.6;
                        string what = roof > carRoof + 4.0 ? "through" : roof < under - 1.0 ? "over" : "IN THE WAY";
                        pierced += what == "through" ? 1 : 0;
                        passedOver += what == "over" ? 1 : 0;
                        inTheWay += what == "IN THE WAY" ? 1 : 0;
                        b.WorldToLocal(p.X, p.Y, out double lx, out double lz);
                        // Its tunnel, as the plan has it (MonorailNetwork.TunnelThrough): which way, where across, and whether it is one a
                        // tunnel is cut for.
                        string tunnelSaid = "no tunnel's band over it";
                        if (monorail.TunnelThrough(b.CentreX, b.CentreZ, b.AxisX, b.AxisZ, b.Params.Width * 0.5, b.Params.Depth * 0.5, out MonorailNetwork.Tunnel t))
                        {
                            double halfAcross = (t.AlongX ? b.Params.Depth : b.Params.Width) * 0.5;
                            tunnelSaid = $"tunnel along its {(t.AlongX ? "X" : "Z")} from {t.From:F1} to {t.To:F1} of +-{halfAcross:F1}, {t.Floor - b.BaseHeight:F1}..{t.Ceiling - b.BaseHeight:F1} m over its floor{(t.Skew ? ", SKEW" : "")}";
                        }
                        here.Add($"b{id} {what} ({b.Params.Width:F0}x{b.Params.Depth:F0}x{b.Params.Height:F0}, roof {roof - top:+0;-0} m from the beams' top, line {b.Params.Depth * 0.5 - lz:F1} m behind its front{(b.OnRoof ? ", on a roof" : "")}{(b.Wing ? ", a wing" : "")}{(b.Shell ? ", sealed" : "")}{(b.Sides >= 3 ? ", round" : "")}{(b.Params.IsSpecial ? ", " + b.Params.SpecialType : "")}; {tunnelSaid})");
                    }
                    said.Add($"    {line.S[i]:F0}..{line.S[j]:F0} m: {string.Join("; ", here)}");
                    i = j;
                }
                Console.WriteLine($"  through the buildings: {stretches} stretches, {insideLength:F0} m of {line.Length:F0} m; goes through {pierced} buildings, over {passedOver}, {inTheWay} in its way");
                foreach (string one in said) Console.WriteLine(one.Length > 900 ? one.Substring(0, 900) + " ..." : one);
            }
            // Beside its streets: how much of it on each side, how much across or down the middle, and how sharply it moves sideways.
            double leftOf = 0.0, rightOf = 0.0, middle = 0.0, sideways = 0.0, sidewaysAt = 0.0;
            for (int i = 1; i < line.P.Length; i++)
            {
                double ds = line.S[i] - line.S[i - 1], beside = line.RoadHalf[i];
                if (line.Off[i] >= beside) leftOf += ds; else if (line.Off[i] <= -beside) rightOf += ds; else middle += ds;
                if (Math.Abs(line.Off[i] - line.Off[i - 1]) / ds > sideways)
                {
                    sideways = Math.Abs(line.Off[i] - line.Off[i - 1]) / ds;
                    sidewaysAt = line.S[i];
                }
            }
            foreach ((double cornerS, double cornerReach, bool inside) in line.Corners)
            {
                line.At(cornerS, out Vec2 at, out _, out _);
                Console.WriteLine($"  corner {cornerS:F0} m along at ({at.X:F0}, {at.Y:F0}): {(inside ? "through the block inside it" : "close round the junction")}, its curve from {cornerReach:F0} m back");
            }
            Console.WriteLine($"  beside its streets: {leftOf / 1000.0:F2} km on their left, {rightOf / 1000.0:F2} km on their right, {middle / 1000.0:F2} km across or down the middle; "
                + $"moves sideways {sideways * 100.0:F0} in 100 at the most ({sidewaysAt:F0} m along)");
        }
        // The longest span that no station's own frames stand under, and every long one with what it is over (past what a beam alone
        // carries, it hangs from an arch).
        double longest = 0.0;
        for (int i = 1; i < monorail.Piers.Count; i++)
        {
            MonorailPier a = monorail.Piers[i - 1], b = monorail.Piers[i];
            if (a.Line != b.Line) continue;
            double span = (b.P - a.P).Length;
            Vec2 mid = (a.P + b.P) * 0.5;
            bool station = false;
            foreach (MonorailStation s in monorail.Stations) station |= (s.P - mid).Length < span * 0.5;
            if (station) continue;
            longest = Math.Max(longest, span);
            if (span > 45.0)
            {
                bool deck = false;
                for (double t = 0.1; t < 0.95; t += 0.1) deck |= !double.IsNaN(plan.Data.Expressways.DeckOver(a.P + (b.P - a.P) * t, 2.5, out _));
                bool arch = monorail.Lines[a.Line].ArchAt((a.S + b.S) * 0.5, out _, out _);
                Console.WriteLine($"  a span of {span:F0} m ({a.S:F0} to {b.S:F0} m along) at ({mid.X:F0}, {mid.Y:F0}), {(deck ? "over an expressway" : "over a junction")}{(arch ? ": hung from an arch" : "")}");
                if (span > MonorailNetwork.ArchFrom && !arch) problems++;
            }
        }
        int inBuildings = 0, frames = 0, inTheRoad = 0, onTheStrip = 0;
        foreach (MonorailPier pier in monorail.Piers)
        {
            frames += pier.IsFrame ? 1 : 0;
            onTheStrip += !pier.IsFrame && Math.Abs(pier.Feet[0]) < 0.01 ? 1 : 0;
            for (int k = 0; k < pier.Feet.Length; k++)
            {
                Vec2 foot = pier.Foot(k);
                if (plan.BuildingAt(foot.X, foot.Y, 0.5) >= 0) inBuildings++;
                if (MonorailPlanner.OnACarriageway(plan, foot, MonorailPlanner.ColumnSize * 0.5)) inTheRoad++;
            }
        }
        // The frames under the stations: a column under each platform. And their stairs, which come down onto the line's own strip.
        int stationColumns = 0;
        foreach (MonorailStation station in monorail.Stations)
        {
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            for (int side = 0; side < 2; side++)
            {
                double onRoad = 0.0, inBuilding = 0.0, length = 0.0;
                foreach (StationStair part in shape.Stairs[side])
                {
                    double run = (part.To - part.From).Length;
                    for (double d = 0.0; d <= run; d += 0.5)
                    {
                        Vec2 q = part.From + (part.To - part.From) * (d / Math.Max(1e-9, run));
                        length += 0.5;
                        if (!MonorailPlanner.OwnGround(plan, q, StationShape.StairWidth * 0.5 - 0.1)) onRoad += 0.5;
                        if (plan.BuildingAt(q.X, q.Y, StationShape.StairWidth * 0.5) >= 0) inBuilding += 0.5;
                    }
                }
                if (onRoad > 0.0 || inBuilding > 0.0)
                {
                    Console.WriteLine($"  station {station.Id}'s {(side == 0 ? "left" : "right")} stair ({length:F0} m): {onRoad:F0} m of it off the line's own strip (on a street or its pavement), {inBuilding:F0} m in a building; the station is {station.S:F0} m along, {shape.Columns.Count} frames, tower from {shape.TowerFrom[side]:F0} to {shape.TowerTo[side]:F0}");
                    problems++;
                }
            }
            foreach (double along in shape.Columns)
            {
                for (int side = 0; side < 2; side++)
                {
                    Vec2 foot = shape.At(along, (side == 0 ? 1.0 : -1.0) * shape.ColumnOut[side]);
                    stationColumns++;
                    if (plan.BuildingAt(foot.X, foot.Y, 0.5) >= 0) inBuildings++;
                    if (MonorailPlanner.OnACarriageway(plan, foot, MonorailPlanner.ColumnSize * 0.5)) inTheRoad++;
                }
            }
        }
        Console.WriteLine($"{monorail.Piers.Count} piers: {onTheStrip} one column on the line's strip, {monorail.Piers.Count - frames - onTheStrip} one column on a pavement, {frames} frames astride the street; {stationColumns} columns under the stations; columns in a carriageway {inTheRoad}");
        if (inTheRoad > 0) problems++;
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
        // The line's own strip: no building on it, anywhere along the line (asked at points across the strip: a building's reach
        // is squared off at its corners, and one circle as wide as the strip would find the building beside it).
        int onStrip = 0;
        double firstOnStrip = double.NaN;
        foreach (MonorailLine line in monorail.Lines)
        {
            for (int i = 1; i + 1 < line.P.Length; i++)
            {
                Vec2 across = (line.P[i + 1] - line.P[i - 1]).Normalized.Perp;
                bool built = false;
                for (double left = -(line.Half[i] - 0.5); left <= line.Half[i] - 0.5 + 1e-6 && !built; left += (line.Half[i] - 0.5) / 3.0)
                {
                    Vec2 q = line.P[i] + across * left;
                    built = plan.BuildingAt(q.X, q.Y, 0.4) >= 0;
                }
                if (built)
                {
                    onStrip++;
                    if (double.IsNaN(firstOnStrip)) firstOnStrip = line.S[i];
                }
            }
        }
        Console.WriteLine($"points of the line with a building on its strip: {onStrip}{(onStrip > 0 ? $" (the first {firstOnStrip:F0} m along)" : "")}");
        if (onStrip > 0) problems++;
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
