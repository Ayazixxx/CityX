using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>One room of one floor of one building: the thing a light switch switches. Room 0 is the floor's open hall, room 1 its corner room.</summary>
    public readonly struct RoomKey : IEquatable<RoomKey>
    {
        public readonly int Building;
        public readonly int Floor;
        public readonly int Room;

        public RoomKey(int building, int floor, int room)
        {
            Building = building;
            Floor = floor;
            Room = room;
        }

        public bool Equals(RoomKey other) => Building == other.Building && Floor == other.Floor && Room == other.Room;
        public override bool Equals(object obj) => obj is RoomKey other && Equals(other);
        public override int GetHashCode() => unchecked((Building * 397) ^ (Floor * 31) ^ Room);
        public override string ToString() => $"building {Building} floor {Floor} room {Room}";
    }

    /// <summary>
    /// The kinds of ceiling light a room can have. From what games and real interiors use (2026-10-09 research): offices are lit by recessed panel
    /// grids and rows of fluorescent tubes (cool white, even, a little harsh); homes and old buildings by a central fitting or pendants on cords (warm,
    /// pooled); shops and lobbies by many small downlights (neutral, bright). Each has its own light colour, so a lit window says what is inside.
    /// </summary>
    public enum LightPattern
    {
        PanelGrid = 0,
        FluorescentRows = 1,
        Pendants = 2,
        CentreFitting = 3,
        Downlights = 4,
    }

    /// <summary>One light fitting: its housing (what is built, lit or not) and the glowing face under it, in the building's own frame (x, z relative to
    /// its centre; y in metres above sea level, like the builder's).</summary>
    public readonly struct Fixture
    {
        public readonly Vector3 HousingMin;
        public readonly Vector3 HousingMax;

        /// <summary>The cord or rods it hangs by (zero size when it is flush with the ceiling).</summary>
        public readonly Vector3 CordMin;
        public readonly Vector3 CordMax;

        /// <summary>The glowing face: the underside of the housing, a hair below it.</summary>
        public readonly Vector3 GlowMin;
        public readonly Vector3 GlowMax;

        public Fixture(Vector3 housingMin, Vector3 housingMax, Vector3 cordMin, Vector3 cordMax)
        {
            HousingMin = housingMin;
            HousingMax = housingMax;
            CordMin = cordMin;
            CordMax = cordMax;
            GlowMin = new Vector3(housingMin.x + 0.02f, housingMin.y - 0.01f, housingMin.z + 0.02f);
            GlowMax = new Vector3(housingMax.x - 0.02f, housingMin.y - 0.01f, housingMax.z - 0.02f);
        }

        public bool HasCord => CordMax.y > CordMin.y;
    }

    /// <summary>Everything about one room's lighting: its fittings, where the real lights go, what colour, and where its switch is.</summary>
    public sealed class RoomLightPlan
    {
        public RoomKey Key;
        public LightPattern Pattern;

        /// <summary>The room's floor plan in the building's frame.</summary>
        public Rect Area;
        public Color Colour;
        public readonly List<Fixture> Fixtures = new List<Fixture>();

        /// <summary>
        /// Where the room's lamps are (few: the fittings glow, these light the room), in the building's frame: each a spot just under its fittings,
        /// shining straight down (RoomLighting.LampOuterAngle).
        /// </summary>
        public readonly List<Vector3> LightPoints = new List<Vector3>();
        public float LightRange;
        public float LightIntensity;

        /// <summary>
        /// The light the floor throws back up, under each lamp: a spot a little below the floor shining straight up (RoomLighting.BounceOuterAngle),
        /// which is what lights the ceiling and the tops of the walls. One per lamp, in the building's frame.
        /// </summary>
        public readonly List<Vector3> BouncePoints = new List<Vector3>();
        public float BounceRange;
        public float BounceIntensity;

        /// <summary>The heights of the room's floor and of its ceiling (the underside of the slab over it), in the building's frame.</summary>
        public float FloorY;
        public float CeilingY;

        /// <summary>The rooms carved out of this one's floor plan, which have their own switch and light (a hall's corner room and enclosed stairwell).</summary>
        public readonly List<Rect> Cuts = new List<Rect>();

        /// <summary>The floor plan its bounced light fills, in the building's frame: <see cref="Area"/>, out to the glass of the windows in its outer walls.</summary>
        public Rect FillArea;

        /// <summary>All the room's floors to the middle of their walls, where it has more than one (an L) or is open to another room; else none.</summary>
        public readonly List<Rect> Legs = new List<Rect>();

        /// <summary>
        /// The floors of the rooms no wall parts from this one (an open office from its aisle), and of the ones open to those: they have
        /// their own switches, but this room's light falls into them.
        /// </summary>
        public readonly List<Rect> OpenTo = new List<Rect>();

        /// <summary>Where this room is open to another, each a line (a rectangle of no width).</summary>
        public readonly List<Rect> Openings = new List<Rect>();

        /// <summary>
        /// The light the room's own floor, walls and ceiling throw back and forth (<see cref="RoomLighting.FillFor"/>), the same units as the
        /// lamps' floor light: it reaches every surface of the room, where the lamps shine and where they do not.
        /// </summary>
        public float FillLight;

        /// <summary>The switch plate's centre, on the wall, and the way it faces (into the room), in the building's frame.</summary>
        public Vector3 Switch;
        public Vector3 SwitchFacing;
    }

    /// <summary>
    /// Room lights and their switches, as a pure function of the building and its rooms (the builder draws the fittings; CityStreamer lights them).
    /// Every room -- each floor's open hall and its corner room -- has a switch by its door and lights on its ceiling. ONLY ONE BUILDING IN TEN HAS
    /// POWER (<see cref="PoweredShare"/>); in the rest the switch clicks and nothing happens. <see cref="PowerGrid"/> is where power is decided, so
    /// a later "turn the electricity back on" only has to add to it.
    /// </summary>
    public static partial class RoomLighting
    {
        /// <summary>The share of buildings that have electricity (owner, 2026-10-09: "10% of the buildings").</summary>
        public const double PoweredShare = 0.10;

        /// <summary>How high a switch is on the wall, above the floor (a 2.6 m player: about 1.3x a real 1.1 m).</summary>
        public const float SwitchHeight = 1.45f;

        /// <summary>The switch plate: square, and how far it stands off the wall.</summary>
        public const float SwitchSize = 0.22f;
        public const float SwitchDepth = 0.04f;

        /// <summary>How far beside the doorway the switch is, on the latch side.</summary>
        public const float SwitchBesideDoor = 0.45f;

        /// <summary>No room has more fittings than this (a 40 m office floor gets wider spacing, not hundreds of panels).</summary>
        public const int MaxFixtures = 16;

        /// <summary>No room has more lamps than this (and as many bounces).</summary>
        public const int MaxLightPoints = 16;   // a lamp for every cell of a 4x4 split (6, then 9, left the far parts of big halls dark)

        // ---- The real lights (2026-10-09 research: ceiling lights in games are DOWNWARD SPOTS -- they pool light on the floor and leave the
        // ---- ceiling to the light bounced off it -- not point lights, which burn a hot spot into the ceiling an arm's length above them and
        // ---- shine through the slab into the storey above; and a fake bounce stands in for the global illumination a game cannot afford.)

        /// <summary>A lamp's cone, degrees across: wide, so the pools of neighbouring lamps meet on the floor; full strength inside the inner cone.</summary>
        public const float LampOuterAngle = 140.0f;
        public const float LampInnerAngle = 100.0f;

        /// <summary>How far under its fitting's glowing face a lamp is, metres.</summary>
        public const float LampBelowFitting = 0.08f;

        /// <summary>How bright the floor straight under a lamp is (URP's light units: intensity over distance squared). A lamp is as bright as its height needs.</summary>
        public const float FloorLight = 1.3f;   // 0.9 left big rooms dim (owner, 2026-10-10: "some rooms arent getting lit up enough")

        /// <summary>A lamp reaches this many times its height above the floor (far enough for its cone's edge to land on the floor).</summary>
        public const float LampReachPerHeight = 2.6f;

        /// <summary>The bounce's cone: nearly the whole half-space above it, so it lights the ceiling and the walls but never the floor it stands under.</summary>
        public const float BounceOuterAngle = 170.0f;
        public const float BounceInnerAngle = 110.0f;

        /// <summary>
        /// How far below the floor's surface the bounce stands: inside the slab, under half its thickness. Below the surface, so the floor faces away
        /// from it (it does not light the floor the lamp already lights); inside the slab, so it is above the ceiling of the room below and its upward
        /// cone misses it. (It was 0.8 m, deeper than the 0.2 m slab: every lit room's bounces stood half a metre under the ceiling of the room
        /// below and burnt bright ovals into it.)
        /// </summary>
        public const float BounceBelowFloor = 0.08f;

        /// <summary>How bright the ceiling straight over a bounce is, the same units as <see cref="FloorLight"/>: about a third of the floor's, which is
        /// roughly what a pale floor gives back.</summary>
        public const float CeilingLight = 0.32f;

        /// <summary>The bounce reaches this many times the height from it to the ceiling.</summary>
        public const float BounceReachPerHeight = 1.6f;

        /// <summary>
        /// The share of the light landing on a room's surfaces that they give back (pale plaster walls, a white ceiling, a mid floor). It goes on
        /// bouncing between them, so all the bounces together give back r / (1 - r) of what the lamps sent (<see cref="FillFor"/>).
        /// </summary>
        public const float RoomReflectance = 0.5f;

        /// <summary>
        /// The bounced light is never more than this share of the light straight under a lamp: a small, tall room crowded with lamps (a corner room
        /// split into four cells) would otherwise be lit flat, its lamps' pools lost.
        /// </summary>
        public const float MaxFillShare = 0.6f;

        /// <summary>Nothing hangs lower than this above the floor (a 2.6 m player, with room to jump a little).</summary>
        public const float HeadroomMetres = 3.2f;

        /// <summary>Fittings keep this far from the walls.</summary>
        public const float WallMargin = 1.0f;

        private const ulong PatternSalt = 0x4C49474854UL;   // "LIGHT"

        /// <summary>The light each kind gives: cool fluorescent, warm tungsten, neutral LED.</summary>
        public static Color ColourOf(LightPattern pattern)
        {
            switch (pattern)
            {
                case LightPattern.PanelGrid: return new Color(0.97f, 0.96f, 0.95f);   // neutral LED panel (was bluer: offices read cold at night)
                case LightPattern.FluorescentRows: return new Color(0.88f, 0.96f, 0.96f);
                case LightPattern.Pendants: return new Color(1.00f, 0.74f, 0.45f);
                case LightPattern.CentreFitting: return new Color(1.00f, 0.86f, 0.66f);
                default: return new Color(1.00f, 0.94f, 0.84f);
            }
        }

        /// <summary>The kind of lighting a room has: by what the building is (its zone) and rolled from its seed, the hall and the corner room apart.</summary>
        public static LightPattern PatternFor(BuildingSite site, int floor, int room)
        {
            double r = WorldHash.Unit01(floor, room, PatternSalt, unchecked((ulong)(long)site.Seed));
            LightPattern[] choices;
            switch (site.Zone)
            {
                case ZoneKind.Core:
                    choices = new[] { LightPattern.PanelGrid, LightPattern.PanelGrid, LightPattern.Downlights, LightPattern.FluorescentRows };
                    break;
                case ZoneKind.Urban:
                    choices = new[] { LightPattern.PanelGrid, LightPattern.FluorescentRows, LightPattern.Downlights, LightPattern.CentreFitting };
                    break;
                case ZoneKind.Industrial:
                    choices = new[] { LightPattern.FluorescentRows, LightPattern.FluorescentRows, LightPattern.Pendants };
                    break;
                case ZoneKind.Residential:
                case ZoneKind.OldTown:
                    choices = new[] { LightPattern.CentreFitting, LightPattern.Pendants, LightPattern.CentreFitting, LightPattern.Downlights };
                    break;
                default:
                    choices = new[] { LightPattern.CentreFitting, LightPattern.Pendants, LightPattern.FluorescentRows };
                    break;
            }
            return choices[Math.Min(choices.Length - 1, (int)(r * choices.Length))];
        }

        /// <summary>
        /// The lighting of one room. <paramref name="area"/> is its floor plan in the building's frame (x, z relative to the centre); fittings keep
        /// out of <paramref name="avoid"/> (the corner room, for the hall; the stair's hole in the ceiling). <paramref name="floorY"/> and
        /// <paramref name="ceilingY"/> are the heights of the floor and the underside of the ceiling. The switch is given by the caller (by the door).
        /// </summary>
        public static RoomLightPlan Plan(BuildingSite site, int floor, int room, Rect area, IList<Rect> avoid, float floorY, float ceilingY,
            Vector3 switchAt, Vector3 switchFacing, LightPattern? pattern = null)
        {
            var plan = new RoomLightPlan
            {
                Key = new RoomKey(site.Id, floor, room),
                Area = area,
                FillArea = area,
                Pattern = pattern ?? PatternFor(site, floor, room),
                Switch = switchAt,
                SwitchFacing = switchFacing,
                FloorY = floorY,
                CeilingY = ceilingY,
            };
            plan.Colour = ColourOf(plan.Pattern);

            Rect inner = Rect.MinMaxRect(area.xMin + WallMargin, area.yMin + WallMargin, area.xMax - WallMargin, area.yMax - WallMargin);
            if (inner.width <= 0.0f || inner.height <= 0.0f)
            {
                inner = Rect.MinMaxRect(area.center.x - 0.1f, area.center.y - 0.1f, area.center.x + 0.1f, area.center.y + 0.1f);
            }

            // The size of one fitting and how far apart they stand, by kind.
            float sx, sz, thick, drop, spacing;
            switch (plan.Pattern)
            {
                case LightPattern.PanelGrid: sx = 1.2f; sz = 0.6f; thick = 0.06f; drop = 0.0f; spacing = 4.0f; break;
                case LightPattern.FluorescentRows: sx = 2.4f; sz = 0.2f; thick = 0.1f; drop = 0.9f; spacing = 3.2f; break;
                case LightPattern.Pendants: sx = 0.42f; sz = 0.42f; thick = 0.3f; drop = 2.2f; spacing = 4.2f; break;
                case LightPattern.Downlights: sx = 0.28f; sz = 0.28f; thick = 0.05f; drop = 0.0f; spacing = 2.6f; break;
                default: sx = 0.9f; sz = 0.9f; thick = 0.12f; drop = 0.0f; spacing = 6.0f; break;
            }
            // A small room gets smaller fittings: a 2.4 m tube does not fit a 2.4 m room.
            sx = Mathf.Max(0.2f, Mathf.Min(sx, area.width - 0.6f));
            sz = Mathf.Max(0.2f, Mathf.Min(sz, area.height - 0.6f));

            // A ceiling 6 m up (a storey is two window rows) would leave a flush fitting lost in the dark: everything hangs a little.
            float underside = ceilingY - Mathf.Min(drop, Mathf.Max(0.0f, ceilingY - floorY - HeadroomMetres)) - thick;

            // Where the fittings' CENTRES may go: the inner rectangle shrunk by half a fitting, so a whole fitting stays inside it.
            Rect walls = inner;
            inner = Centres(walls, sx, sz);

            int cols = Mathf.Max(1, Mathf.FloorToInt(inner.width / spacing) + 1);
            int rows = Mathf.Max(1, Mathf.FloorToInt(inner.height / spacing) + 1);
            if (plan.Pattern == LightPattern.CentreFitting && Mathf.Max(area.width, area.height) < 14.0f)   // a big hall gets a grid of them, or most of it is dark
            {
                cols = Mathf.Clamp(cols, 1, 2);
                rows = Mathf.Clamp(rows, 1, 2);
            }
            while (cols * rows > MaxFixtures)
            {
                if (cols >= rows) cols--; else rows--;
            }

            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++)
                {
                    float x = cols == 1 ? inner.center.x : Mathf.Lerp(inner.xMin, inner.xMax, i / (float)(cols - 1));
                    float z = rows == 1 ? inner.center.y : Mathf.Lerp(inner.yMin, inner.yMax, j / (float)(rows - 1));
                    var foot = Rect.MinMaxRect(x - sx * 0.5f - 0.3f, z - sz * 0.5f - 0.3f, x + sx * 0.5f + 0.3f, z + sz * 0.5f + 0.3f);
                    if (Blocked(foot, avoid))
                    {
                        continue;
                    }
                    var min = new Vector3(x - sx * 0.5f, underside, z - sz * 0.5f);
                    var max = new Vector3(x + sx * 0.5f, underside + thick, z + sz * 0.5f);
                    Vector3 cordMin = Vector3.zero, cordMax = Vector3.zero;
                    if (underside + thick < ceilingY - 0.02f)
                    {
                        cordMin = new Vector3(x - 0.02f, underside + thick, z - 0.02f);
                        cordMax = new Vector3(x + 0.02f, ceilingY, z + 0.02f);
                    }
                    plan.Fixtures.Add(new Fixture(min, max, cordMin, cordMax));
                }
            }

            // Every spot of the grid fell on the corner room or the stair hole: one fitting at the free spot nearest the middle, so no room is dark --
            // the fitting as it is, else turned a quarter round, else a small one anywhere off the walls (seed 83920571's building 7475: the top
            // floor's only free strip of ceiling, between the corner room and two stair holes, was 2.3 m wide, and a 2.4 m tube lay across it).
            if (plan.Fixtures.Count == 0)
            {
                Rect offWalls = Rect.MinMaxRect(area.xMin + 0.3f, area.yMin + 0.3f, area.xMax - 0.3f, area.yMax - 0.3f);
                float small = Mathf.Min(0.6f, Mathf.Max(sx, sz));
                bool found = TryFreeSpot(Centres(walls, sx, sz), sx, sz, 0.3f, avoid, area.center, out Vector2 best);
                if (!found && TryFreeSpot(Centres(walls, sz, sx), sz, sx, 0.3f, avoid, area.center, out best))
                {
                    (sx, sz) = (sz, sx);   // turned a quarter round
                    found = true;
                }
                if (!found && TryFreeSpot(Centres(offWalls, small, small), small, small, 0.1f, avoid, area.center, out best))
                {
                    sx = sz = small;
                    found = true;
                }
                if (found)
                {
                    var min = new Vector3(best.x - sx * 0.5f, underside, best.y - sz * 0.5f);
                    var max = new Vector3(best.x + sx * 0.5f, underside + thick, best.y + sz * 0.5f);
                    bool cord = underside + thick < ceilingY - 0.02f;
                    plan.Fixtures.Add(new Fixture(min, max,
                        cord ? new Vector3(best.x - 0.02f, underside + thick, best.y - 0.02f) : Vector3.zero,
                        cord ? new Vector3(best.x + 0.02f, ceilingY, best.y + 0.02f) : Vector3.zero));
                }
            }

            // The lamps: one per cell of a 1x1, 2x2 or 3x3 split of the room (by its size) that has fittings in it (at most MaxLightPoints),
            // under the middle of those fittings, shining down; and under each, below the floor, its bounce shining up. A big open-plan floor
            // needs more than four to read as lit.
            float span = Mathf.Max(area.width, area.height);
            int split = SplitFor(span);
            for (int qz = 0; qz < split; qz++)
            {
                for (int qx = 0; qx < split; qx++)
                {
                    Vector3 sum = Vector3.zero;
                    int n = 0;
                    foreach (Fixture f in plan.Fixtures)
                    {
                        if (InCell(f, area, split, qx, qz))
                        {
                            sum += (f.HousingMin + f.HousingMax) * 0.5f;
                            n++;
                        }
                    }
                    if (n > 0 && plan.LightPoints.Count < MaxLightPoints)
                    {
                        Vector3 middle = sum / n;
                        // Fittings either side of what the room keeps clear of (an enclosed stairwell in the middle of a hall, its corner room, a
                        // stair hole) can have their middle in it: the lamp then hangs under the fitting nearest that middle, never in a room with
                        // a switch of its own nor over a hole down to the storey below.
                        if (Blocked(Rect.MinMaxRect(middle.x - 0.05f, middle.z - 0.05f, middle.x + 0.05f, middle.z + 0.05f), avoid))
                        {
                            Vector3 under = middle;
                            float nearest = float.MaxValue;
                            foreach (Fixture f in plan.Fixtures)
                            {
                                Vector3 c = (f.HousingMin + f.HousingMax) * 0.5f;
                                if (InCell(f, area, split, qx, qz) && (c - middle).sqrMagnitude < nearest)
                                {
                                    nearest = (c - middle).sqrMagnitude;
                                    under = c;
                                }
                            }
                            middle = under;
                        }
                        plan.LightPoints.Add(new Vector3(middle.x, underside - LampBelowFitting, middle.z));
                        plan.BouncePoints.Add(new Vector3(middle.x, floorY - BounceBelowFloor, middle.z));
                    }
                }
            }

            // A lamp is as bright as its height needs to light the floor the same, whatever the ceiling (a homely room's warm lamps a little less).
            float lampHeight = Mathf.Max(1.0f, underside - LampBelowFitting - floorY);
            bool homely = plan.Pattern == LightPattern.Pendants || plan.Pattern == LightPattern.CentreFitting;
            // Far enough for the cone to land on the floor, never as far as the floor of the storey below, nor the bounce as far as the ceiling of
            // the storey above (the slab between casts no shadow). A storey, not this room: a top floor can be taller than the floors under it.
            float storeyClear = BuildingInterior.StoreyHeight(site.Params.Height) - BuildingInterior.SlabThickness;
            plan.LightRange = Mathf.Min(Mathf.Clamp(lampHeight * LampReachPerHeight, 6.0f, 16.0f), lampHeight + storeyClear * 0.9f);
            plan.LightIntensity = FloorLight * lampHeight * lampHeight * (homely ? 0.85f : 1.0f);
            float bounceHeight = ceilingY - floorY + BounceBelowFloor;
            plan.BounceRange = Mathf.Min(Mathf.Clamp(bounceHeight * BounceReachPerHeight, 6.0f, 18.0f), bounceHeight + storeyClear * 0.9f);
            plan.BounceIntensity = CeilingLight * bounceHeight * bounceHeight;
            return plan;
        }

        /// <summary>
        /// Every room of a building, lit: each floor's hall (its switch on the front wall beside where the entrance is) and its corner room (its switch
        /// inside, beside the doorway). The same rooms CityMeshBuilder.BuildBuilding builds (BuildingStairs.RoomFor, the stair holes), in the building's
        /// frame. Empty for a building with no inside to go into (a sealed sculpture, a round tower).
        /// </summary>
        public static List<RoomLightPlan> PlansFor(BuildingSite site)
        {
            var plans = new List<RoomLightPlan>();
            if (!site.Exists || site.Shell || site.Sides >= 3)
            {
                return plans;
            }
            float height = site.Params.Height;
            float storey = BuildingInterior.StoreyHeight(height);
            int floors = BuildingInterior.FloorCountFor(site);
            float halfX = site.Params.Width * 0.5f;
            float halfZ = site.Params.Depth * 0.5f;
            float wall = BuildingInterior.WallThickness;
            BuildingStairs.Layout stairs = BuildingStairs.PlanFor(site);
            var avoid = new List<Rect>(3);

            // A building with a floor plan: its rooms' lights are built with each storey's walls (StoreyDetail). Here, its stairwell's.
            if (InteriorPlan.For(site) != null)
            {
                for (int floor = 0; floor < floors; floor++)
                {
                    StairPlan flight = stairs.Floors[floor];
                    RoomLightPlan stairwell = flight != null && flight.Enclosed
                        ? StairwellPlan(site, floor, flight, site.BaseHeight + floor * storey,
                            site.BaseHeight + BuildingInterior.FloorTop(floor, floors, height, storey) - BuildingInterior.SlabThickness)
                        : null;
                    if (stairwell != null)
                    {
                        stairwell.FillLight = FillFor(stairwell);
                        plans.Add(stairwell);
                    }
                }
                return plans;
            }

            for (int floor = 0; floor < floors; floor++)
            {
                float floorY = site.BaseHeight + floor * storey;
                float ceilingY = site.BaseHeight + BuildingInterior.FloorTop(floor, floors, height, storey) - BuildingInterior.SlabThickness;
                StairPlan flight = stairs.Floors[floor];
                StairPlan arriving = floor > 0 ? stairs.Floors[floor - 1] : stairs.Basement;
                BuildingInterior.Room room = BuildingStairs.RoomFor(site, floor, flight, arriving);

                // The hall: the whole floor inside the outer walls, round the corner room and the stair's hole.
                bool shaft = flight != null && flight.Enclosed;
                Rect shaftWalls = shaft
                    ? Rect.MinMaxRect(flight.Bounds.xMin - BuildingStairs.CoreWall, flight.Bounds.yMin - BuildingStairs.CoreWall, flight.Bounds.xMax + BuildingStairs.CoreWall, flight.Bounds.yMax + BuildingStairs.CoreWall)
                    : Rect.zero;
                avoid.Clear();
                if (room.Exists) avoid.Add(room.Plan);
                if (flight != null) avoid.Add(flight.Hole);
                if (arriving != null) avoid.Add(arriving.Hole);
                if (shaft) avoid.Add(shaftWalls);   // the stairwell lights itself
                var hall = Rect.MinMaxRect(-halfX + wall, -halfZ + wall, halfX - wall, halfZ - wall);
                HallSwitch(site, floor, floorY, halfX, halfZ, arriving ?? flight, arriving != null, room.Exists ? room.Plan : Rect.zero,
                    out Vector3 hallSwitch, out Vector3 hallSwitchFacing);
                RoomLightPlan hallPlan = Plan(site, floor, 0, hall, avoid, floorY, ceilingY, hallSwitch, hallSwitchFacing);
                float toGlass = wall - BuildingInterior.GlassSetBack;   // the window reveals in its outer walls (the corner room's plan already reaches them)
                hallPlan.FillArea = Rect.MinMaxRect(hall.xMin - toGlass, hall.yMin - toGlass, hall.xMax + toGlass, hall.yMax + toGlass);
                if (room.Exists) hallPlan.Cuts.Add(room.Plan);
                if (shaft) hallPlan.Cuts.Add(shaftWalls);
                plans.Add(hallPlan);

                if (room.Exists)
                {
                    // Inside the corner room, on the wall with its doorway, just past the doorway's far jamb.
                    bool roomIsWest = room.Plan.center.x < room.DoorWallX;
                    float sx = room.DoorWallX + (roomIsWest ? -1.0f : 1.0f) * (SwitchDepth * 0.5f + 0.01f);
                    var roomSwitch = new Vector3(sx, floorY + SwitchHeight, Mathf.Min(room.DoorZ1 + SwitchBesideDoor, room.Plan.yMax - 0.3f));
                    avoid.Clear();
                    if (flight != null) avoid.Add(flight.Hole);
                    if (arriving != null) avoid.Add(arriving.Hole);
                    plans.Add(Plan(site, floor, 1, room.Plan, avoid, floorY, ceilingY, roomSwitch, roomIsWest ? Vector3.left : Vector3.right));
                }

                // An enclosed stairwell is a room of its own, with its own light and a switch inside beside its doorway (owner, 2026-10-10: "the
                // rooms with the stairwells should have lights and switches in there"). Its light keeps off the hole the flight climbs through.
                if (shaft)
                {
                    RoomLightPlan stairwell = StairwellPlan(site, floor, flight, floorY, ceilingY);
                    if (stairwell != null)
                    {
                        plans.Add(stairwell);
                    }
                }
            }
            foreach (RoomLightPlan plan in plans)
            {
                plan.FillLight = FillFor(plan);
            }
            return plans;
        }

        /// <summary>
        /// The light a lit room's own surfaces throw back and forth, spread evenly over all of them (2026-10-22: rooms lit by downward lamps alone
        /// were dark right beside their fittings -- the ceiling round them, the tops of the walls, the underside of a stair -- because nothing stood
        /// in for the light a real room bounces off its walls). Every lamp sends pi times its straight-down brightness into the room (a fitting
        /// under a flat ceiling lights the half of the world below it, brightest straight down); the room's floor, walls and ceiling give back
        /// <see cref="RoomReflectance"/> of it, again and again; and that is spread over all of them. So a small room is brighter than a big hall
        /// with the same lamps, as in a real building.
        /// </summary>
        public static float FillFor(RoomLightPlan plan)
        {
            Rect area = plan.Area;
            float floorArea = area.width * area.height;
            foreach (Rect cut in plan.Cuts)
            {
                float w = Mathf.Min(area.xMax, cut.xMax) - Mathf.Max(area.xMin, cut.xMin);
                float d = Mathf.Min(area.yMax, cut.yMax) - Mathf.Max(area.yMin, cut.yMin);
                floorArea -= Mathf.Max(0.0f, w) * Mathf.Max(0.0f, d);
            }
            float surfaces = 2.0f * Mathf.Max(0.0f, floorArea) + 2.0f * (area.width + area.height) * (plan.CeilingY - plan.FloorY);
            if (surfaces <= 0.0f)
            {
                return 0.0f;
            }
            float sent = Mathf.PI * plan.LightIntensity * plan.LightPoints.Count;
            return Mathf.Min(sent / surfaces * RoomReflectance / (1.0f - RoomReflectance), MaxFillShare * FloorLight);
        }

        /// <summary>
        /// Where a hall's switch is: on the ground floor beside the street door, on the inside of the front wall; on a storey above, where
        /// somebody coming up arrives: beside the stairwell's doorway on the hall's face of its wall, or with an open stair on the outer
        /// wall nearest where it comes out. (Until 2026-12-11 every storey's was where the ground floor's is, on the front wall over the
        /// street door, as far from the stairs as the building is deep: owner, "they should be on the wall by the entrance like real life
        /// light switches".)
        /// </summary>
        private static void HallSwitch(BuildingSite site, int floor, float floorY, float halfX, float halfZ, StairPlan stair, bool comesOutHere,
            Rect cornerRoom, out Vector3 at, out Vector3 facing)
        {
            float wall = BuildingInterior.WallThickness, y = floorY + SwitchHeight, off = SwitchDepth * 0.5f;
            at = new Vector3(BuildingInterior.EntranceWidth(site) * 0.5f + SwitchBesideDoor, y, halfZ - wall - off);
            facing = Vector3.back;
            if (floor == 0 || stair == null)
            {
                return;
            }
            if (stair.Enclosed)
            {
                Rect b = stair.Bounds;
                float out_ = BuildingStairs.CoreWall + off + 0.01f, beside = BuildingStairs.CoreDoor * 0.5f + SwitchBesideDoor;
                float alongZ = Mathf.Min(b.center.y + beside, b.yMax - 0.3f), alongX = Mathf.Min(b.center.x + beside, b.xMax - 0.3f);
                switch (stair.DoorSide)
                {
                    case 0: at = new Vector3(b.xMin - out_, y, alongZ); facing = Vector3.left; break;
                    case 1: at = new Vector3(b.xMax + out_, y, alongZ); facing = Vector3.right; break;
                    case 2: at = new Vector3(alongX, y, b.yMin - out_); facing = Vector3.back; break;
                    default: at = new Vector3(alongX, y, b.yMax + out_); facing = Vector3.forward; break;
                }
                return;
            }
            // An open stair: the outer wall nearest where it comes out on this storey, off the corner room's stretch of it.
            Vector2 exit = comesOutHere ? stair.ExitPoint : stair.EntryPoint;
            float inX = halfX - wall - off, inZ = halfZ - wall - off, keep = wall + 0.6f;
            float x = Mathf.Clamp(exit.x, -halfX + keep, halfX - keep), z = Mathf.Clamp(exit.y, -halfZ + keep, halfZ - keep);
            (Vector3 At, Vector3 Facing)[] walls =
            {
                (new Vector3(x, y, inZ), Vector3.back), (new Vector3(x, y, -inZ), Vector3.forward),
                (new Vector3(inX, y, z), Vector3.left), (new Vector3(-inX, y, z), Vector3.right),
            };
            float nearest = float.MaxValue;
            foreach ((Vector3 on, Vector3 into) in walls)
            {
                float far = new Vector2(on.x - exit.x, on.z - exit.y).sqrMagnitude;
                bool inTheRoom = cornerRoom.width > 0.0f && on.x > cornerRoom.xMin - 0.4f && on.x < cornerRoom.xMax + 0.4f
                    && on.z > cornerRoom.yMin - 0.4f && on.z < cornerRoom.yMax + 0.4f;
                if (far < nearest && !inTheRoom)
                {
                    nearest = far;
                    at = on;
                    facing = into;
                }
            }
        }

        /// <summary>The room number of a floor's enclosed stairwell (0 is the hall, 1 the corner room).</summary>
        public const int StairwellRoom = 2;

        /// <summary>The lighting of a floor's enclosed stairwell, or null if no fitting finds room on its ceiling.</summary>
        private static RoomLightPlan StairwellPlan(BuildingSite site, int floor, StairPlan flight, float floorY, float ceilingY)
        {
            Rect b = flight.Bounds;
            float d = SwitchDepth * 0.5f + 0.01f;
            float midX = b.center.x, midZ = b.center.y;
            float beside = BuildingStairs.CoreDoor * 0.5f + SwitchBesideDoor;
            Vector3 at;
            Vector3 facing;
            switch (flight.DoorSide)
            {
                case 0: at = new Vector3(b.xMin + d, 0.0f, Mathf.Min(midZ + beside, b.yMax - 0.3f)); facing = Vector3.right; break;
                case 1: at = new Vector3(b.xMax - d, 0.0f, Mathf.Min(midZ + beside, b.yMax - 0.3f)); facing = Vector3.left; break;
                case 2: at = new Vector3(Mathf.Min(midX + beside, b.xMax - 0.3f), 0.0f, b.yMin + d); facing = Vector3.forward; break;
                default: at = new Vector3(Mathf.Min(midX + beside, b.xMax - 0.3f), 0.0f, b.yMax - d); facing = Vector3.back; break;
            }
            at.y = floorY + SwitchHeight;
            var avoid = new List<Rect> { flight.Hole };
            RoomLightPlan plan = Plan(site, floor, StairwellRoom, b, avoid, floorY, ceilingY, at, facing);
            if (plan.Fixtures.Count > 0)
            {
                return plan;
            }

            // Nearly all of a stairwell's ceiling is the opening its flight climbs through, so its light is a WALL light, over the doorway on the
            // inside, as real stairwells are lit: a fitting on the wall, its lamp in front of it shining down, the bounce under it.
            float lampBottom = Mathf.Min(floorY + BuildingInterior.DoorHeight(site.Params.Height) + 0.25f, ceilingY - 0.35f);
            if (lampBottom < floorY + HeadroomMetres)
            {
                return null;
            }
            Vector3 wallMid;
            switch (flight.DoorSide)
            {
                case 0: wallMid = new Vector3(b.xMin, 0.0f, midZ); break;
                case 1: wallMid = new Vector3(b.xMax, 0.0f, midZ); break;
                case 2: wallMid = new Vector3(midX, 0.0f, b.yMin); break;
                default: wallMid = new Vector3(midX, 0.0f, b.yMax); break;
            }
            Vector3 along = new Vector3(Mathf.Abs(facing.z), 0.0f, Mathf.Abs(facing.x)) * (WallLightLength * 0.5f);
            Vector3 outFrom = facing * WallLightDepth;
            Vector3 c0 = wallMid - along, c1 = wallMid + along + outFrom;
            var min = new Vector3(Mathf.Min(c0.x, c1.x), lampBottom, Mathf.Min(c0.z, c1.z));
            var max = new Vector3(Mathf.Max(c0.x, c1.x), lampBottom + 0.12f, Mathf.Max(c0.z, c1.z));
            plan.Fixtures.Add(new Fixture(min, max, Vector3.zero, Vector3.zero));
            Vector3 lamp = wallMid + facing * 0.45f;
            plan.LightPoints.Clear();
            plan.BouncePoints.Clear();
            plan.LightPoints.Add(new Vector3(lamp.x, lampBottom - LampBelowFitting, lamp.z));
            plan.BouncePoints.Add(new Vector3(lamp.x, floorY - BounceBelowFloor, lamp.z));
            float height = lampBottom - LampBelowFitting - floorY;
            plan.LightIntensity = FloorLight * height * height;
            float storeyClear = BuildingInterior.StoreyHeight(site.Params.Height) - BuildingInterior.SlabThickness;
            plan.LightRange = Mathf.Min(Mathf.Clamp(height * LampReachPerHeight, 6.0f, 16.0f), height + storeyClear * 0.9f);
            return plan;
        }

        /// <summary>A stairwell's wall light: how long along the wall and how far it stands out from it.</summary>
        public const float WallLightLength = 0.6f;
        public const float WallLightDepth = 0.18f;

        /// <summary>How many lamps a room gets across (and down): one per 8 m or so of its longer side, up to 4.</summary>
        public static int SplitFor(float span)
        {
            return span > 30.0f ? 4 : (span > 20.0f ? 3 : (span > 10.0f ? 2 : 1));
        }

        /// <summary>Where the centre of a fitting <paramref name="fx"/> by <paramref name="fz"/> may go so all of it stays inside <paramref name="within"/>.</summary>
        private static Rect Centres(Rect within, float fx, float fz)
        {
            float px = Mathf.Max(0.0f, (within.width - fx) * 0.5f), pz = Mathf.Max(0.0f, (within.height - fz) * 0.5f);
            return Rect.MinMaxRect(within.center.x - px, within.center.y - pz, within.center.x + px, within.center.y + pz);
        }

        /// <summary>
        /// The free spot for a fitting <paramref name="fx"/> by <paramref name="fz"/> (kept <paramref name="margin"/> clear of everything to
        /// avoid) nearest <paramref name="towards"/>, its centre in <paramref name="centres"/>, on a 25 cm grid. False when there is none.
        /// </summary>
        private static bool TryFreeSpot(Rect centres, float fx, float fz, float margin, IList<Rect> avoid, Vector2 towards, out Vector2 best)
        {
            best = Vector2.zero;
            float bestDistance = float.MaxValue;
            for (float x = centres.xMin; x <= centres.xMax + 0.01f; x += 0.25f)
            {
                for (float z = centres.yMin; z <= centres.yMax + 0.01f; z += 0.25f)
                {
                    float d = (new Vector2(x, z) - towards).sqrMagnitude;
                    var foot = Rect.MinMaxRect(x - fx * 0.5f - margin, z - fz * 0.5f - margin, x + fx * 0.5f + margin, z + fz * 0.5f + margin);
                    if (d < bestDistance && !Blocked(foot, avoid))
                    {
                        bestDistance = d;
                        best = new Vector2(x, z);
                    }
                }
            }
            return bestDistance < float.MaxValue;
        }

        /// <summary>Whether a fitting's centre falls in cell (<paramref name="qx"/>, <paramref name="qz"/>) of <paramref name="area"/> cut into <paramref name="split"/> x split cells.</summary>
        private static bool InCell(Fixture f, Rect area, int split, int qx, int qz)
        {
            Vector3 c = (f.HousingMin + f.HousingMax) * 0.5f;
            int cx = Mathf.Clamp(Mathf.FloorToInt((c.x - area.xMin) / area.width * split), 0, split - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((c.z - area.yMin) / area.height * split), 0, split - 1);
            return cx == qx && cz == qz;
        }

        private static bool Blocked(Rect foot, IList<Rect> avoid)
        {
            if (avoid == null)
            {
                return false;
            }
            for (int i = 0; i < avoid.Count; i++)
            {
                if (avoid[i].width > 0.0f && avoid[i].Overlaps(foot))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// The lamp over a powered building's front door (2026-10-09 lighting pass). From research on night cities in games: pools of warm light at
    /// doorways with the street dark between them are what make a night street read as a place, and warm light against the cool moonlit dark is
    /// the contrast a night scene is made of. In a city where nine buildings in ten have no power, a lit doorway is also how you find the ones that
    /// do. It is not switched: it comes on at dusk and goes off at dawn. A pure function of the building, like everything else about it.
    /// </summary>
    public static class EntranceLighting
    {
        /// <summary>Warm, a little more orange than a room's tungsten: an outdoor lamp.</summary>
        public static readonly Color Colour = new Color(1.0f, 0.76f, 0.50f);

        /// <summary>How bright the ground straight under it is (RoomLighting.FloorLight's units): brighter than a room, a pool in the dark.</summary>
        public const float GroundLight = 0.9f;

        public const float OuterAngle = 130.0f;
        public const float InnerAngle = 70.0f;

        /// <summary>How far out from the wall the lamp hangs (under the canopy, which reaches 1.15 m out), and how far under the door's head.</summary>
        public const float OutFromWall = 0.55f;
        public const float BelowDoorHead = 0.02f;

        /// <summary>How far from straight down it leans out over the steps and the pavement.</summary>
        public const float LeanOut = 0.3f;

        /// <summary>The lamp's glowing box: across, deep and tall, metres.</summary>
        public static readonly Vector3 LampSize = new Vector3(0.42f, 0.10f, 0.26f);

        /// <summary>Whether a building has a lamp over its door: it has power, a door, and it is a building of its own (not a volume on a roof).</summary>
        public static bool Has(BuildingSite site)
        {
            // A garage, a car park, a mall's corridors and anchors have open entrances, no hinged door to light (CityStreamer.AddDoors).
            return site.Exists && !site.Shell && !site.OnRoof && !site.Params.IsSpecial && PowerGrid.IsOn(site);
        }

        /// <summary>Where the lamp is, which way it shines, and how bright and far it reaches, in the world.</summary>
        public static void Place(BuildingSite site, out Vector3 at, out Vector3 shining, out float intensity, out float range)
        {
            float doorTop = site.BaseHeight + BuildingInterior.DoorHeight(site.Params.Height);
            site.LocalToWorld(0.0, site.FrontHalfDepth + OutFromWall, out double x, out double z);
            at = new Vector3((float)x, doorTop - BelowDoorHead, (float)z);
            var outward = new Vector3((float)-site.AxisZ, 0.0f, (float)site.AxisX);
            shining = (Vector3.down + outward * LeanOut).normalized;
            // As bright as it needs to be to light the street the same, whether the door is up a flight of steps or not.
            float drop = Mathf.Max(2.0f, at.y - site.DoorGroundHeight);
            intensity = GroundLight * drop * drop;
            range = Mathf.Clamp(drop * 2.6f, 6.0f, 16.0f);
        }

        /// <summary>Whether it is lit, by how much daylight there is (0 night .. 1 day): from dusk to dawn.</summary>
        public static bool IsLitAt(float daylight)
        {
            return daylight < 0.35f;
        }
    }

    /// <summary>
    /// Which buildings have electricity. One in ten, rolled once per building from its seed; <see cref="Restore"/> is the hook for turning a
    /// building's power back on later (a generator, a repaired substation -- owner, 2026-10-09: "we will make a way to turn the electricity back on later").
    /// </summary>
    public static class PowerGrid
    {
        private const ulong PowerSalt = 0x504F574552UL;   // "POWER"

        private static readonly HashSet<int> Restored = new HashSet<int>();

        /// <summary>Whether the building was built with power (before anything is restored).</summary>
        public static bool HasPowerFromTheStart(BuildingSite site)
        {
            return WorldHash.Unit01(site.Id, 0, PowerSalt, unchecked((ulong)(long)site.Seed)) < RoomLighting.PoweredShare;
        }

        /// <summary>Whether a building's lights work now.</summary>
        public static bool IsOn(BuildingSite site)
        {
            lock (Restored)
            {
                return Restored.Contains(site.Id) || HasPowerFromTheStart(site);
            }
        }

        /// <summary>Turns a building's power on (the future "electricity back on" mechanic calls this).</summary>
        public static void Restore(int building)
        {
            lock (Restored)
            {
                Restored.Add(building);
            }
        }

        /// <summary>Forgets every restored building (a new world).</summary>
        public static void Reset()
        {
            lock (Restored)
            {
                Restored.Clear();
            }
        }
    }

    /// <summary>
    /// Which rooms have their lights switched on: shared by everyone in a session (RoomLightsNetwork keeps every machine's copy the same). Pure state
    /// and an event; nothing here draws anything.
    /// </summary>
    public static class RoomLights
    {
        private static readonly Dictionary<RoomKey, bool> On = new Dictionary<RoomKey, bool>();

        /// <summary>A switch was set (by anyone, on any machine). Raised on the main thread.</summary>
        public static event Action<RoomKey, bool> Changed;

        /// <summary>When a session is running, a flip goes through this so every machine hears of it; null in singleplayer.</summary>
        public static IRoomLightRelay Relay;

        public static bool IsOn(RoomKey key) => On.TryGetValue(key, out bool on) && on;

        /// <summary>What the player does at a switch: flips it (through the session when there is one).</summary>
        public static void Flip(RoomKey key)
        {
            bool now = !IsOn(key);
            Set(key, now);
            Relay?.Send(key, now);
        }

        /// <summary>Sets a switch (a flip here, or one heard from another machine). Raises <see cref="Changed"/> when it moved.</summary>
        public static void Set(RoomKey key, bool on)
        {
            if (IsOn(key) == on)
            {
                return;
            }
            if (on)
            {
                On[key] = true;
            }
            else
            {
                On.Remove(key);
            }
            Changed?.Invoke(key, on);
        }

        /// <summary>Every switch that is on (what a player joining a session is told).</summary>
        public static List<RoomKey> AllOn() => new List<RoomKey>(On.Keys);

        public static void Clear()
        {
            var was = new List<RoomKey>(On.Keys);
            On.Clear();
            foreach (RoomKey key in was)
            {
                Changed?.Invoke(key, false);
            }
        }
    }

    /// <summary>Carries a switch flip to the other machines in a session (RoomLightsNetwork).</summary>
    public interface IRoomLightRelay
    {
        void Send(RoomKey key, bool on);
    }
}
