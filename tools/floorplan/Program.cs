using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using CityX.World;
using CityX.World.Plan;
using Rect = UnityEngine.Rect;

/// <summary>
/// The floor plans of the city's buildings (World/Interiors), outside Unity.
///   survey [seed]            every building with a plan: how many, their flats and rooms, and anything wrong with one
///   draw [id] [seed]         one building's ground, typical and top floors, to floorplan-[id].png
///   sheet [seed] [count] [type]   the typical floors of [count] buildings from small to large (of one BuildingType, if given), to floorplan-sheet.png
///   furnish [seed]           what stands in every room and how it is lit: counted, and anything wrong with it
/// </summary>
public static partial class Program
{
    private const int DefaultSeed = CitySeed.Default;

    public static int Main(string[] args)
    {
        string command = args.Length > 0 ? args[0] : "survey";
        if (command == "draw")
        {
            int id = int.Parse(args[1]);
            PlanWorld world = PlanWorld.For(args.Length > 2 ? int.Parse(args[2]) : DefaultSeed);
            return Draw(world.Buildings[id], $"floorplan-{id}.png");
        }
        if (command == "sheet")
        {
            return Sheet(PlanWorld.For(args.Length > 1 ? int.Parse(args[1]) : DefaultSeed), args.Length > 2 ? int.Parse(args[2]) : 12,
                args.Length > 3 ? (BuildingType?)Enum.Parse(typeof(BuildingType), args[3], true) : null);
        }
        if (command == "furnish")
        {
            return Furnish(PlanWorld.For(args.Length > 1 ? int.Parse(args[1]) : DefaultSeed));
        }
        return Survey(PlanWorld.For(args.Length > 1 ? int.Parse(args[1]) : DefaultSeed));
    }

    // ---- survey ----

    private static int Survey(PlanWorld world)
    {
        int apartments = 0, planned = 0, lifts = 0, problems = 0, underRoofVolume = 0, noWayUp = 0;
        long storeys = 0, flats = 0, rooms = 0, walls = 0, doors = 0, shaped = 0;
        var byType = new SortedDictionary<RoomType, int>();
        var byBedrooms = new int[4];
        var byEntrance = new int[4];
        var unplannedArea = new List<float>();
        var flatAreas = new List<float>();
        float largest = 0.0f;
        int largestIn = -1;
        var kinds = new SortedDictionary<string, List<int>>();
        var byBuilding = new SortedDictionary<BuildingType, int[]>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (BuildingSite site in world.Buildings)
        {
            BuildingType type = BuildingTypes.For(site);
            if (!site.Exists || !InteriorPlan.HasProgramme(type, out _) || site.Shell || site.Sides >= 3 || site.Params.IsSpecial)
            {
                continue;
            }
            apartments++;
            InteriorPlan plan = InteriorPlan.For(site);
            if (!byBuilding.TryGetValue(type, out int[] counted)) byBuilding[type] = counted = new int[2];
            counted[0]++;
            if (plan != null) counted[1]++;
            if (plan == null)
            {
                unplannedArea.Add(site.Params.Width * site.Params.Depth);
                continue;
            }
            planned++;
            storeys += plan.FloorCount;
            if (plan.HasLift) lifts++;
            if (site.HasRoofObstacle) underRoofVolume++;
            if (site.HasRoofObstacle && !site.RoofSealed && plan.Stairs.RoofCovered) noWayUp++;
            byEntrance[(int)plan.Entrance]++;
            for (int f = 0; f < plan.FloorCount; f++)
            {
                FloorPlan floor = plan.Floor(f);
                flats += floor.Flats.Count;
                rooms += floor.Rooms.Count;
                walls += floor.Walls.Count;
                doors += floor.Doors.Count;
            }
            foreach (PlannedRoom room in plan.Typical.Rooms)
            {
                byType.TryGetValue(room.Type, out int n);
                byType[room.Type] = n + 1;
            }
            foreach (PlannedFlat flat in plan.Typical.Flats)
            {
                byBedrooms[Math.Min(3, flat.Bedrooms)]++;
                float area = 0.0f;
                for (int r = 0; r < plan.Typical.Rooms.Count; r++)
                {
                    if (plan.Typical.Rooms[r].Flat == plan.Typical.Flats.IndexOf(flat))
                    {
                        for (int p = 0; p < plan.Typical.Rooms[r].Parts; p++) area += plan.Typical.Rooms[r].Part(p).width * plan.Typical.Rooms[r].Part(p).height;
                        if (plan.Typical.Rooms[r].Parts > 1) shaped++;
                    }
                }
                flatAreas.Add(area);
                if (area > largest) { largest = area; largestIn = site.Id; }
            }
            foreach (string problem in FloorPlanFaults.Of(site, plan))
            {
                problems++;
                string kind = System.Text.RegularExpressions.Regex.Replace(problem, "[0-9.]+", "#");
                if (!kinds.TryGetValue(kind, out var seen)) kinds[kind] = seen = new List<int>();
                seen.Add(site.Id);
            }
        }
        foreach (KeyValuePair<BuildingType, int[]> kind in byBuilding)
        {
            Console.WriteLine($"{kind.Key}: {kind.Value[0]}, {kind.Value[1]} with a plan");
        }
        Console.WriteLine($"{apartments} buildings laid out by a floor plan (flats, offices); {planned} with a plan ({(double)planned / apartments:P1}), {lifts} of them with a lift; made in {watch.ElapsedMilliseconds} ms");
        Console.WriteLine($"  {storeys} storeys, {flats} flats, {rooms} rooms, {walls} stretches of wall, {doors} doorways");
        Console.WriteLine($"  {underRoofVolume} have another volume on their roof; in {noWayUp} of those the stairs cannot come out beside it");
        Console.WriteLine($"  a typical floor's rooms: {string.Join(", ", Pairs(byType))}");
        Console.WriteLine($"  rooms of a typical floor that are not one rectangle: {shaped}");
        Console.WriteLine($"  a typical floor's flats: studio {byBedrooms[0]}, one bedroom {byBedrooms[1]}, two {byBedrooms[2]}");
        Console.WriteLine($"  entrances: plain {byEntrance[0]}, one mailbox {byEntrance[1]}, mailboxes on the wall {byEntrance[2]}, a mail room {byEntrance[3]}");
        Print("flat area m2", flatAreas);
        Console.WriteLine($"  the largest flat is in #{largestIn}");
        Print("floor area m2 of those with no plan", unplannedArea);
        foreach (KeyValuePair<string, List<int>> kind in kinds)
        {
            Console.WriteLine($"  {kind.Value.Count,6} x {kind.Key}   (e.g. #{kind.Value[0]}, #{kind.Value[kind.Value.Count / 2]})");
        }
        Console.WriteLine(problems == 0 ? "  nothing wrong with any of them" : $"  {problems} PROBLEMS");
        return problems == 0 ? 0 : 1;
    }

    private static IEnumerable<string> Pairs(SortedDictionary<RoomType, int> counts)
    {
        foreach (KeyValuePair<RoomType, int> pair in counts) yield return $"{pair.Key} {pair.Value}";
    }

    private static void Print(string what, List<float> values)
    {
        if (values.Count == 0) return;
        values.Sort();
        float At(double share) => values[Math.Min(values.Count - 1, (int)(share * values.Count))];
        Console.WriteLine($"  {what}: {values.Count} of them; least {values[0]:0}, 10% {At(0.1):0}, half {At(0.5):0}, 90% {At(0.9):0}, most {values[values.Count - 1]:0}");
    }

    // ---- pictures ----

    private static readonly Dictionary<RoomType, Color> Colours = new Dictionary<RoomType, Color>
    {
        { RoomType.Corridor, Color.FromArgb(214, 214, 206) },
        { RoomType.EntranceHall, Color.FromArgb(240, 214, 150) },
        { RoomType.Stairwell, Color.FromArgb(150, 150, 160) },
        { RoomType.LiftShaft, Color.FromArgb(90, 90, 110) },
        { RoomType.Storage, Color.FromArgb(188, 170, 150) },
        { RoomType.MailRoom, Color.FromArgb(226, 170, 110) },
        { RoomType.FlatHall, Color.FromArgb(236, 232, 214) },
        { RoomType.LivingRoom, Color.FromArgb(250, 236, 180) },
        { RoomType.Kitchen, Color.FromArgb(250, 196, 150) },
        { RoomType.Bedroom, Color.FromArgb(176, 208, 240) },
        { RoomType.Bathroom, Color.FromArgb(160, 226, 214) },
        { RoomType.Closet, Color.FromArgb(206, 190, 226) },
        { RoomType.Office, Color.FromArgb(196, 214, 236) },
        { RoomType.OpenOffice, Color.FromArgb(222, 232, 244) },
        { RoomType.MeetingRoom, Color.FromArgb(214, 204, 236) },
        { RoomType.BreakRoom, Color.FromArgb(250, 206, 160) },
        { RoomType.Washroom, Color.FromArgb(160, 226, 214) },
        { RoomType.WarehouseHall, Color.FromArgb(226, 214, 190) },
        { RoomType.WorkshopFloor, Color.FromArgb(214, 222, 196) },
        { RoomType.LockerRoom, Color.FromArgb(190, 200, 214) },
    };

    private static readonly Dictionary<RoomType, string> Labels = new Dictionary<RoomType, string>
    {
        { RoomType.Corridor, "" }, { RoomType.EntranceHall, "hall" }, { RoomType.Stairwell, "stairs" }, { RoomType.LiftShaft, "lift" },
        { RoomType.Storage, "store" }, { RoomType.MailRoom, "mail" }, { RoomType.FlatHall, "" }, { RoomType.LivingRoom, "living" },
        { RoomType.Kitchen, "kitchen" }, { RoomType.Bedroom, "bed" }, { RoomType.Bathroom, "bath" }, { RoomType.Closet, "" },
        { RoomType.Office, "office" }, { RoomType.OpenOffice, "desks" }, { RoomType.MeetingRoom, "meeting" }, { RoomType.BreakRoom, "break" },
        { RoomType.Washroom, "wc" }, { RoomType.WarehouseHall, "racks" }, { RoomType.WorkshopFloor, "workshop" }, { RoomType.LockerRoom, "lockers" },
    };

    private static int Draw(BuildingSite site, string file)
    {
        InteriorPlan plan = InteriorPlan.For(site);
        if (plan == null)
        {
            Console.WriteLine($"#{site.Id} has no floor plan ({BuildingTypes.For(site)}, {site.Params.Width:0.#} x {site.Params.Depth:0.#})");
            return 1;
        }
        const float Scale = 22.0f, Margin = 40.0f;
        float w = site.Params.Width * Scale + 2 * Margin, h = site.Params.Depth * Scale + 2 * Margin + 24;
        using (var bitmap = new Bitmap((int)(w * 3), (int)h))
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            string[] names = { "ground floor", $"floors 1 to {Math.Max(1, plan.FloorCount - 2)}", "top floor" };
            int[] storeys = { 0, Math.Min(1, plan.FloorCount - 1), plan.FloorCount - 1 };
            for (int i = 0; i < 3; i++)
            {
                Paint(g, site, plan, storeys[i], i * w + Margin, Margin + 24, Scale, true, i > 0);
                g.DrawString(names[i], new Font("Segoe UI", 12, FontStyle.Bold), Brushes.Black, i * w + Margin, 6);
            }
            bitmap.Save(file, ImageFormat.Png);
        }
        Console.WriteLine($"#{site.Id}: {site.Params.Width:0.#} x {site.Params.Depth:0.#} m, {plan.FloorCount} storeys, {plan.Typical.Flats.Count} flats a floor, "
            + $"entrance {plan.Entrance}, lift {(plan.HasLift ? "yes" : "no")} -> {file}");
        foreach (string problem in FloorPlanFaults.Of(site, plan)) Console.WriteLine("  PROBLEM: " + problem);
        return 0;
    }

    private static int Sheet(PlanWorld world, int count, BuildingType? only)
    {
        var sites = new List<BuildingSite>();
        foreach (BuildingSite site in world.Buildings)
        {
            if (site.Exists && InteriorPlan.For(site) != null && (only == null || BuildingTypes.For(site) == only)) sites.Add(site);
        }
        sites.Sort((a, b) => (a.Params.Width * a.Params.Depth).CompareTo(b.Params.Width * b.Params.Depth));
        var picked = new List<BuildingSite>();
        for (int i = 0; i < count; i++)
        {
            // From the small end to the 97th percentile: the very largest would dwarf the rest of the sheet.
            picked.Add(sites[(int)((i + 0.5) / count * 0.97 * sites.Count)]);
        }
        const float Cell = 620.0f;
        int across = (int)Math.Ceiling(Math.Sqrt(count));
        int down = (count + across - 1) / across;
        using (var bitmap = new Bitmap((int)(across * Cell), (int)(down * Cell)))
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < picked.Count; i++)
            {
                BuildingSite site = picked[i];
                InteriorPlan plan = InteriorPlan.For(site);
                float scale = Math.Min((Cell - 70) / site.Params.Width, (Cell - 90) / site.Params.Depth);
                float x = i % across * Cell + 35, y = i / across * Cell + 50;
                Paint(g, site, plan, Math.Min(1, plan.FloorCount - 1), x, y, scale, scale > 9.0f, true);
                g.DrawString($"#{site.Id}  {site.Params.Width:0} x {site.Params.Depth:0} m  {plan.FloorCount} storeys  {plan.Typical.Flats.Count} flats a floor",
                    new Font("Segoe UI", 11, FontStyle.Bold), Brushes.Black, x, y - 30);
            }
            bitmap.Save("floorplan-sheet.png", ImageFormat.Png);
        }
        Console.WriteLine($"{picked.Count} typical floors -> floorplan-sheet.png");
        return 0;
    }

    /// <summary>One floor, the street (the front wall, +z) at the bottom of the picture.</summary>
    private static void Paint(Graphics g, BuildingSite site, InteriorPlan plan, int storey, float left, float top, float scale, bool labels, bool balconies)
    {
        FloorPlan floor = plan.Floor(storey);
        float halfX = site.Params.Width * 0.5f, halfZ = site.Params.Depth * 0.5f;
        float X(float x) => left + (x + halfX) * scale;
        float Y(float z) => top + (z + halfZ) * scale;
        RectangleF Box(Rect r) => new RectangleF(X(r.xMin), Y(r.yMin), r.width * scale, r.height * scale);

        g.FillRectangle(new SolidBrush(Color.FromArgb(70, 70, 70)), X(-halfX), Y(-halfZ), 2 * halfX * scale, 2 * halfZ * scale);
        float wall = BuildingInterior.WallThickness;
        g.FillRectangle(new SolidBrush(Color.FromArgb(120, 116, 110)), X(-halfX + wall), Y(-halfZ + wall), 2 * (halfX - wall) * scale, 2 * (halfZ - wall) * scale);
        var font = new Font("Segoe UI", Math.Max(6.5f, Math.Min(10.0f, scale * 0.42f)));
        foreach (PlannedRoom room in floor.Rooms)
        {
            for (int p = 0; p < room.Parts; p++) g.FillRectangle(new SolidBrush(Colours[room.Type]), Box(room.Part(p)));
        }
        // The stair's own footprint and the lift, over their rooms.
        if (plan.Stairs.Floors.Length > 0 && plan.Stairs.Floors[0] != null)
        {
            StairPlan stair = plan.Stairs.Floors[0];
            using (var pen = new Pen(Color.FromArgb(90, 90, 100), 1))
            {
                foreach (Rect tread in stair.Treads) g.DrawRectangle(pen, X(tread.xMin), Y(tread.yMin), tread.width * scale, tread.height * scale);
            }
            g.FillRectangle(Brushes.OrangeRed, Box(stair.Entry));
        }
        using (var pen = new Pen(Color.Black, Math.Max(1.5f, FloorPlan.WallThickness * scale)))
        {
            foreach (PlannedSpan span in floor.Walls)
            {
                if (span.AlongX) g.DrawLine(pen, X(span.From), Y(span.At), X(span.To), Y(span.At));
                else g.DrawLine(pen, X(span.At), Y(span.From), X(span.At), Y(span.To));
            }
        }
        using (var pen = new Pen(Color.FromArgb(200, 60, 40), Math.Max(1.0f, 0.06f * scale)))
        {
            foreach (PlannedSpan span in floor.Doors)
            {
                if (span.AlongX) g.DrawLine(pen, X(span.From), Y(span.At), X(span.To), Y(span.At));
                else g.DrawLine(pen, X(span.At), Y(span.From), X(span.At), Y(span.To));
            }
        }
        // The windows: a pane in every column of every outer wall.
        WindowPlan windows = WindowPlan.For(site);
        CellLayout alongX = windows.ColumnsFor(site.Params.Width), alongZ = windows.ColumnsFor(site.Params.Depth);
        using (var pen = new Pen(Color.DeepSkyBlue, Math.Max(2.0f, 0.2f * scale)))
        {
            for (int c = 0; c < alongX.Count; c++)
            {
                float a = -halfX + (c + CellLayout.WindowMarginRatio) * alongX.Size, b = -halfX + (c + 1 - CellLayout.WindowMarginRatio) * alongX.Size;
                g.DrawLine(pen, X(a), Y(-halfZ) + 2, X(b), Y(-halfZ) + 2);
                g.DrawLine(pen, X(a), Y(halfZ) - 2, X(b), Y(halfZ) - 2);
            }
            for (int c = 0; c < alongZ.Count; c++)
            {
                float a = -halfZ + (c + CellLayout.WindowMarginRatio) * alongZ.Size, b = -halfZ + (c + 1 - CellLayout.WindowMarginRatio) * alongZ.Size;
                g.DrawLine(pen, X(-halfX) + 2, Y(a), X(-halfX) + 2, Y(b));
                g.DrawLine(pen, X(halfX) - 2, Y(a), X(halfX) - 2, Y(b));
            }
        }
        PaintFurniture(g, site, plan, storey, X, Y, scale);
        // The street door, and the balconies with where their doors may go.
        float door = BuildingInterior.EntranceWidth(site) * 0.5f;
        g.FillRectangle(Brushes.Red, X(-door), Y(halfZ) - 4, 2 * door * scale, 8);
        if (balconies)
        {
            foreach (BalconyUnit unit in floor.Balconies)
            {
                g.DrawRectangle(Pens.SeaGreen, X(unit.From) + 1, Y(-halfZ) - 0.9f * scale, (unit.To - unit.From) * scale - 2, 0.9f * scale);
                if (unit.HasDoor) g.FillRectangle(Brushes.SeaGreen, X(unit.DoorFrom) + 3, Y(-halfZ) - 3, (unit.DoorTo - unit.DoorFrom) * scale - 6, 6);
            }
        }
        if (labels)
        {
            var centred = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            foreach (PlannedRoom room in floor.Rooms)
            {
                if (Labels[room.Type].Length > 0 && room.Area.width * scale > 30 && room.Area.height * scale > 14)
                {
                    g.DrawString(Labels[room.Type], font, Brushes.Black, Box(room.Area), centred);
                }
            }
        }
    }
}
