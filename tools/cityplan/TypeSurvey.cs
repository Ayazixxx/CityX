using System;
using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;

/// <summary>
/// types [seed] [type]: the buildings of one type (default Apartments) by what the floor-plan generator has to fit into: how many are plain
/// boxes, stand on another volume's roof, are wings, sealed or round; and of the boxes, how wide, deep and tall (docs/BUILDING_TYPES.md).
/// </summary>
public static class TypeSurvey
{
    private const double Storey = 6.4;

    public static void Run(int seed, BuildingType type)
    {
        PlanWorld world = PlanWorld.For(seed);
        int all = 0, round = 0, shell = 0, onRoof = 0, wing = 0, obstacle = 0, basement = 0, contacts = 0;
        var widths = new List<double>();
        var depths = new List<double>();
        var storeys = new List<double>();
        var areas = new List<double>();
        foreach (BuildingSite site in world.Buildings)
        {
            if (!site.Exists || BuildingTypes.For(site) != type) continue;
            all++;
            if (site.Sides >= 3) { round++; continue; }
            if (site.Shell) { shell++; continue; }
            if (site.OnRoof) onRoof++;
            if (site.Wing) wing++;
            if (site.HasRoofObstacle) obstacle++;
            if (site.Params.HasBasement) basement++;
            if (site.Contacts != null && site.Contacts.Length > 0) contacts++;
            widths.Add(site.Params.Width);
            depths.Add(site.Params.Depth);
            storeys.Add(Math.Max(1.0, Math.Floor(site.Params.Height / Storey)));
            areas.Add(site.Params.Width * site.Params.Depth);
        }
        Console.WriteLine($"{type}: {all} volumes; round {round}, sealed {shell}; of the {widths.Count} boxes: on a roof {onRoof}, wings {wing}, "
            + $"with a volume on their roof {obstacle}, with a basement {basement}, against another block {contacts}");
        Print("width (along the street) m", widths);
        Print("depth m", depths);
        Print("floor area m2", areas);
        Print("storeys (6.4 m)", storeys);
        int over10 = 0, over4 = 0; double floors = 0.0, floorsCapped = 0.0;
        foreach (double s in storeys)
        {
            if (s > 10) over10++;
            if (s > 4) over4++;
            floors += s;
            floorsCapped += Math.Min(s, 10.0);
        }
        Console.WriteLine($"  over 4 storeys {over4}, over 10 storeys {over10}; storeys in all {floors:0} (fitted out today, capped at 10: {floorsCapped:0})");
    }

    private static void Print(string what, List<double> values)
    {
        if (values.Count == 0) return;
        values.Sort();
        double At(double share) => values[Math.Min(values.Count - 1, (int)(share * values.Count))];
        Console.WriteLine($"  {what}: least {values[0]:0.#}, 10% {At(0.1):0.#}, 25% {At(0.25):0.#}, half {At(0.5):0.#}, 75% {At(0.75):0.#}, 90% {At(0.9):0.#}, most {values[values.Count - 1]:0.#}");
    }
}
