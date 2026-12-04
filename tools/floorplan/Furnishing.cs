using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using CityX.World;
using CityX.World.Plan;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;
using Rect = UnityEngine.Rect;
using Vector2 = UnityEngine.Vector2;

/// <summary>What stands in the rooms and how they are lit (World/Interiors/RoomFurnishing, RoomLighting.Storeys): counted, checked, drawn.</summary>
public static partial class Program
{
    /// <summary>The storeys of a building whose plans differ: the ground floor, one of the typical ones, the top.</summary>
    private static List<int> DistinctStoreys(InteriorPlan plan)
    {
        var storeys = new List<int> { 0 };
        if (plan.FloorCount > 1) storeys.Add(1);
        if (plan.FloorCount > 2) storeys.Add(plan.FloorCount - 1);
        return storeys;
    }

    private static int Furnish(PlanWorld world)
    {
        var rooms = new SortedDictionary<RoomType, int>();
        var furnished = new SortedDictionary<RoomType, int>();
        var pieces = new SortedDictionary<RoomType, int>();
        var kinds = new SortedDictionary<RoomType, SortedDictionary<Kind, int>>();
        var states = new int[3];
        int flats = 0, livedIn = 0, livedInWithBed = 0, kitchens = 0, kitchensWithSink = 0, bathrooms = 0, bathroomsWithToilet = 0;
        int unlit = 0, lit = 0, fixtures = 0, lamps = 0, storeys = 0, mostLamps = 0;
        var faults = new SortedDictionary<string, List<string>>();
        void Fault(string kind, BuildingSite site, int floor, int room)
        {
            if (!faults.TryGetValue(kind, out List<string> seen)) faults[kind] = seen = new List<string>();
            seen.Add($"#{site.Id} floor {floor} room {room}");
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var homes = new List<HomeRoom>();
        foreach (BuildingSite site in world.Buildings)
        {
            InteriorPlan plan = site.Exists ? InteriorPlan.For(site) : null;
            if (plan == null)
            {
                continue;
            }
            foreach (int floor in DistinctStoreys(plan))
            {
                storeys++;
                FloorPlan layout = plan.Floor(floor);
                for (int flat = 0; flat < layout.Flats.Count; flat++)
                {
                    flats++;
                    states[(int)RoomFurnishing.StateOf(site, floor, flat)]++;
                }
                homes.Clear();
                HomeRoom.OnStorey(site, floor, homes);
                foreach (HomeRoom home in homes)
                {
                    bool bed = false;
                    foreach (RoomShell shell in home.Rooms)
                    {
                        List<PlacedFurniture> found = RoomFurnishing.In(shell, plan);
                        Count(rooms, shell.Type, 1);
                        Count(furnished, shell.Type, found.Count > 0 ? 1 : 0);
                        Count(pieces, shell.Type, found.Count);
                        if (!kinds.TryGetValue(shell.Type, out SortedDictionary<Kind, int> byKind)) kinds[shell.Type] = byKind = new SortedDictionary<Kind, int>();
                        bool sink = false, toilet = false;
                        for (int i = 0; i < found.Count; i++)
                        {
                            PlacedFurniture piece = found[i];
                            byKind.TryGetValue(piece.What.Kind, out int n);
                            byKind[piece.What.Kind] = n + 1;
                            bed |= piece.What.IsBed;
                            sink |= piece.What.Kind == Kind.Sink;
                            toilet |= piece.What.Kind == Kind.Toilet;
                            if (!shell.Holds(piece.Middle, piece.Reach, 0.03f)) Fault($"a {piece.What.Kind} off its room's floor", site, floor, shell.Index);
                            if (piece.What.Flat) continue;
                            if (!piece.What.Hung)
                            {
                                foreach (Rect clear in shell.KeepClear)
                                {
                                    if (piece.Middle.x + piece.Reach.x > clear.xMin + 0.02f && piece.Middle.x - piece.Reach.x < clear.xMax - 0.02f
                                        && piece.Middle.y + piece.Reach.y > clear.yMin + 0.02f && piece.Middle.y - piece.Reach.y < clear.yMax - 0.02f)
                                    {
                                        Fault($"a {piece.What.Kind} on floor kept clear", site, floor, shell.Index);
                                    }
                                }
                            }
                            for (int j = 0; j < i; j++)
                            {
                                if (PlacedFurniture.InEachOther(piece, found[j], 0.02f)) Fault($"a {piece.What.Kind} in a {found[j].What.Kind}", site, floor, shell.Index);
                            }
                        }
                        if (shell.Type == RoomType.Kitchen) { kitchens++; if (sink) kitchensWithSink++; }
                        if (shell.Type == RoomType.Bathroom) { bathrooms++; if (toilet) bathroomsWithToilet++; }
                    }
                    if (home.Claimable && RoomFurnishing.StateOf(site, floor, home.Rooms[0].Flat) == FlatState.LivedIn)
                    {
                        livedIn++;
                        if (bed) livedInWithBed++;
                    }
                }

                // The lights: one plan a room, a fitting on its ceiling inside it, a switch on one of its walls.
                var plans = new Dictionary<int, RoomLightPlan>();
                foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, floor)) plans[lights.Key.Room] = lights;
                for (int index = 0; index < layout.Rooms.Count; index++)
                {
                    if (!RoomLighting.IsLitByItsStorey(layout.Rooms[index].Type)) continue;
                    if (!plans.TryGetValue(InteriorPlan.RoomNumber(index), out RoomLightPlan lights) || lights.Fixtures.Count == 0)
                    {
                        unlit++;
                        Fault($"a {layout.Rooms[index].Type} with no light", site, floor, index);
                        continue;
                    }
                    lit++;
                    fixtures += lights.Fixtures.Count;
                    lamps += lights.LightPoints.Count;
                    mostLamps = Math.Max(mostLamps, lights.LightPoints.Count);
                    RoomShell shell = RoomShell.Of(site, plan, floor, index);
                    foreach (Fixture fixture in lights.Fixtures)
                    {
                        var middle = new Vector2((fixture.HousingMin.x + fixture.HousingMax.x) * 0.5f, (fixture.HousingMin.z + fixture.HousingMax.z) * 0.5f);
                        var reach = new Vector2((fixture.HousingMax.x - fixture.HousingMin.x) * 0.5f, (fixture.HousingMax.z - fixture.HousingMin.z) * 0.5f);
                        if (!shell.Holds(middle, reach, 0.03f)) Fault($"a {layout.Rooms[index].Type}'s fitting through its wall", site, floor, index);
                    }
                    var at = new Vector2(lights.Switch.x, lights.Switch.z);
                    if (!shell.Holds(at, new Vector2(0.02f, 0.02f), 0.05f)) Fault($"a {layout.Rooms[index].Type}'s switch outside it", site, floor, index);
                }
            }
        }
        Console.WriteLine($"{storeys} storeys furnished and lit in {watch.ElapsedMilliseconds} ms ({(double)watch.ElapsedMilliseconds / storeys:0.00} ms a storey)");
        Console.WriteLine($"  {flats} flats: lived in {states[0]}, half empty {states[1]}, bare {states[2]}; of those lived in, {(double)livedInWithBed / Math.Max(1, livedIn):P1} have a bed");
        Console.WriteLine($"  kitchens with a sink {(double)kitchensWithSink / Math.Max(1, kitchens):P1}, bathrooms with a toilet {(double)bathroomsWithToilet / Math.Max(1, bathrooms):P1}");
        foreach (KeyValuePair<RoomType, int> room in rooms)
        {
            var top = new List<KeyValuePair<Kind, int>>(kinds[room.Key]);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            var named = new List<string>();
            for (int i = 0; i < Math.Min(9, top.Count); i++) named.Add($"{top[i].Key} {(double)top[i].Value / room.Value:0.00}");
            Console.WriteLine($"  {room.Key,-12} {room.Value,7} rooms, {(double)furnished[room.Key] / room.Value:P0} with something, "
                + $"{(double)pieces[room.Key] / room.Value:0.0} pieces each: {string.Join(", ", named)}");
        }
        Console.WriteLine($"  lights: {lit} rooms lit, {unlit} dark; {(double)fixtures / Math.Max(1, lit):0.0} fittings and {(double)lamps / Math.Max(1, lit):0.0} lamps a room, {mostLamps} at most");
        int problems = 0;
        foreach (KeyValuePair<string, List<string>> fault in faults)
        {
            problems += fault.Value.Count;
            Console.WriteLine($"  {fault.Value.Count,6} x {fault.Key}   (e.g. {fault.Value[0]}; {fault.Value[fault.Value.Count / 2]})");
        }
        Console.WriteLine(problems == 0 ? "  nothing wrong with any of them" : $"  {problems} PROBLEMS");
        return problems == 0 ? 0 : 1;
    }

    private static void Count(SortedDictionary<RoomType, int> counts, RoomType type, int more)
    {
        counts.TryGetValue(type, out int n);
        counts[type] = n + more;
    }

    private static Color ColourOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.Bed: case Kind.DoubleBed: return Color.FromArgb(70, 100, 170);
            case Kind.Sofa: case Kind.Armchair: case Kind.Chair: return Color.FromArgb(70, 130, 80);
            case Kind.Fridge: case Kind.Sink: case Kind.Stove: case Kind.Counter: return Color.FromArgb(235, 235, 235);
            case Kind.Toilet: case Kind.Basin: case Kind.Bathtub: return Color.FromArgb(120, 200, 215);
            case Kind.Rug: return Color.FromArgb(200, 120, 110);
            case Kind.Plant: return Color.FromArgb(60, 150, 60);
            case Kind.Television: return Color.FromArgb(40, 40, 45);
            case Kind.Mailbox: case Kind.MailboxBank: case Kind.Locker: case Kind.Shelves: case Kind.Radiator: return Color.FromArgb(120, 135, 145);
            default: return Color.FromArgb(150, 105, 65);
        }
    }

    /// <summary>The furniture, the fittings and the switches of one storey over its painted plan.</summary>
    private static void PaintFurniture(Graphics g, BuildingSite site, InteriorPlan plan, int storey, Func<float, float> x, Func<float, float> y, float scale)
    {
        var homes = new List<HomeRoom>();
        HomeRoom.OnStorey(site, storey, homes);
        using (var outline = new Pen(Color.FromArgb(40, 30, 20), 1.0f))
        using (var hung = new Pen(Color.FromArgb(40, 30, 20), 1.0f) { DashStyle = DashStyle.Dash })
        {
            foreach (HomeRoom home in homes)
            {
                List<PlacedFurniture> found = FoundFurniture.In(home);
                // Rugs first, what hangs on the wall last.
                for (int pass = 0; pass < 3; pass++)
                {
                    foreach (PlacedFurniture piece in found)
                    {
                        if ((piece.What.Flat ? 0 : piece.What.Hung ? 2 : 1) != pass) continue;
                        float yaw = piece.Yaw * (float)Math.PI / 180.0f;
                        var across = new Vector2((float)Math.Cos(yaw), -(float)Math.Sin(yaw));
                        var ahead = new Vector2((float)Math.Sin(yaw), (float)Math.Cos(yaw));
                        Rect foot = piece.What.Foot;
                        PointF Corner(float u, float v)
                        {
                            Vector2 p = piece.At + across * u + ahead * v;
                            return new PointF(x(p.x), y(p.y));
                        }
                        PointF[] corners = { Corner(foot.xMin, foot.yMin), Corner(foot.xMax, foot.yMin), Corner(foot.xMax, foot.yMax), Corner(foot.xMin, foot.yMax) };
                        if (piece.What.Hung)
                        {
                            g.DrawPolygon(hung, corners);
                            continue;
                        }
                        using (var brush = new SolidBrush(ColourOf(piece.What.Kind))) g.FillPolygon(brush, corners);
                        g.DrawPolygon(outline, corners);
                        // Its front: a darker line along it.
                        if (!piece.What.Flat && scale > 9.0f) g.DrawLine(new Pen(Color.FromArgb(20, 20, 20), 2.0f), corners[2], corners[3]);
                    }
                }
            }
        }
        foreach (RoomLightPlan lights in RoomLighting.PlansFor(site, storey))
        {
            foreach (Fixture fixture in lights.Fixtures)
            {
                g.DrawRectangle(Pens.Gold, x(fixture.HousingMin.x), y(fixture.HousingMin.z), (fixture.HousingMax.x - fixture.HousingMin.x) * scale, (fixture.HousingMax.z - fixture.HousingMin.z) * scale);
            }
            float r = Math.Max(2.0f, 0.12f * scale);
            g.FillEllipse(Brushes.Magenta, x(lights.Switch.x) - r, y(lights.Switch.z) - r, 2 * r, 2 * r);
        }
    }
}
