using System;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// THE INSIDE OF A BUILDING THAT HAS A FLOOR PLAN (docs/BUILDING_TYPES.md): every storey fitted out, a stairwell (and where the building
    /// is tall enough, a lift) in the same place on each, and each storey's rooms by type (ApartmentLayout: flats of every kind, hotels,
    /// offices, warehouses and workshops); a building with none keeps one open room a floor up to ten storeys (BuildingInterior,
    /// BuildingStairs).
    ///
    /// Pure: from the building alone, the same on every machine, worked out once and kept.
    /// </summary>
    public sealed class InteriorPlan
    {
        /// <summary>Every storey of the building: no cap, no sealed space under the roof.</summary>
        public int FloorCount;

        public float Storey;

        /// <summary>The stairs, one core on every storey (all flights null in a building of one storey with nothing to climb to).</summary>
        public BuildingStairs.Layout Stairs;

        public bool HasLift;

        /// <summary>The lift shaft, wall middle to wall middle, in the building's frame; its doors are in <see cref="LiftDoorSide"/> (0 -x, 1 +x, 2 -z, 3 +z).</summary>
        public Rect Lift;

        public int LiftDoorSide;

        public EntranceKind Entrance;

        /// <summary>What its floors are laid out as (flats, offices, open floors of desks): what its rooms are furnished as follows.</summary>
        public FloorProgramme Programme;

        public FloorPlan Ground, Typical, Top;

        /// <summary>
        /// The plan of the storeys the monorail's tunnel goes through (MonorailTunnels), from <see cref="TunnelFirst"/> to
        /// <see cref="TunnelLast"/>: the typical one without what the tunnel takes (FloorPlanCut). Null in a building with no tunnel.
        /// </summary>
        public FloorPlan Tunnelled;
        public int TunnelFirst = -1, TunnelLast = -1;

        /// <summary>The tunnel reaches the stairwell or the lift shaft: a building the plan should not have cut a tunnel through (a test counts them).</summary>
        public bool TunnelInTheCore;

        /// <summary>
        /// The number a storey's room <paramref name="index"/> goes by as a RoomKey's room (its light switch, its furniture, whose it is): past
        /// the numbers a building with no plan uses (its hall 0, its corner room 1, its stairwell 2).
        /// </summary>
        public static int RoomNumber(int index) => FirstRoomNumber + index;

        public const int FirstRoomNumber = 16;

        /// <summary>More rooms than any storey has (the largest floors have some hundreds): what a room's number is checked against when it comes over the wire.</summary>
        public const int MostRoomsAStorey = 4096;

        /// <summary>The plan of a storey: the ground floor's, the top floor's (in a building of three storeys or more), or the one all the others share.</summary>
        public FloorPlan Floor(int floor)
        {
            if (Tunnelled != null && floor >= TunnelFirst && floor <= TunnelLast)
            {
                return Tunnelled;
            }
            return floor <= 0 ? Ground : floor == FloorCount - 1 && FloorCount >= 3 ? Top : Typical;
        }

        /// <summary>How many storeys fit in a building this tall, every one of them counted (BuildingInterior.FloorCountFor stops at ten).</summary>
        public static int StoreysIn(float height)
        {
            return Mathf.Max(1, WindowGrid.RowsFor(height).Count / BuildingInterior.StoreyHeightRows);
        }

        /// <summary>The building's floor plan, or null where it has none (not a block of flats, sealed, round, or too small for a corridor).</summary>
        public static InteriorPlan For(BuildingSite site)
        {
            if (!site.Exists || site.Shell || site.Sides >= 3 || site.Params.IsSpecial || !HasProgramme(BuildingTypes.For(site), out _))
            {
                return null;
            }
            var key = new SiteKey(site);
            if (Cache.TryGetValue(key, out InteriorPlan known))
            {
                return known == None ? null : known;
            }
            InteriorPlan made = Make(site);
            if (Cache.Count >= CacheLimit)
            {
                Cache.Clear();
            }
            Cache[key] = made ?? None;
            return made;
        }

        /// <summary>
        /// Whether a type of building is laid out by a floor plan, and as what: blocks of flats, old walk-ups, housing blocks, hotels,
        /// office blocks, office towers, warehouses and workshops so far (not the car parks or the malls).
        /// </summary>
        public static bool HasProgramme(BuildingType type, out FloorProgramme programme)
        {
            switch (type)
            {
                case BuildingType.Apartments: programme = FloorProgramme.Flats; return true;
                case BuildingType.OldWalkUp: programme = FloorProgramme.WalkUp; return true;
                case BuildingType.HousingBlock: programme = FloorProgramme.SmallFlats; return true;
                case BuildingType.Hotel: programme = FloorProgramme.Hotel; return true;
                case BuildingType.OfficeTower: programme = FloorProgramme.OpenOffices; return true;
                case BuildingType.OfficeBlock: programme = FloorProgramme.Offices; return true;
                case BuildingType.Warehouse: programme = FloorProgramme.Warehouse; return true;
                case BuildingType.Workshop: programme = FloorProgramme.Workshop; return true;
                default: programme = FloorProgramme.Flats; return false;
            }
        }

        /// <summary>How many buildings' plans are kept before the store is emptied and starts again.</summary>
        public const int CacheLimit = 8192;

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<SiteKey, InteriorPlan> Cache =
            new System.Collections.Concurrent.ConcurrentDictionary<SiteKey, InteriorPlan>();

        /// <summary>Kept for a building found to have no plan, so it is not worked out again.</summary>
        private static readonly InteriorPlan None = new InteriorPlan();

        /// <summary>A building, by everything that tells one from another (its id alone repeats from world to world).</summary>
        private readonly struct SiteKey : IEquatable<SiteKey>
        {
            private readonly int _id, _seed, _tunnelStorey;
            private readonly float _width, _depth, _height, _tunnelFrom;

            public SiteKey(BuildingSite site)
            {
                _id = site.Id;
                _seed = site.Seed;
                _width = site.Params.Width;
                _depth = site.Params.Depth;
                _height = site.Params.Height;
                // (And the monorail's tunnel through it, which its storeys are laid out round.)
                _tunnelStorey = site.Tunnel.Has ? site.Tunnel.FirstStorey * 2 + (site.Tunnel.AlongX ? 1 : 0) : -1;
                _tunnelFrom = site.Tunnel.Has ? site.Tunnel.From : 0.0f;
            }

            public bool Equals(SiteKey o) => _id == o._id && _seed == o._seed && _width == o._width && _depth == o._depth && _height == o._height
                && _tunnelStorey == o._tunnelStorey && _tunnelFrom == o._tunnelFrom;

            public override bool Equals(object obj) => obj is SiteKey k && Equals(k);

            public override int GetHashCode() => unchecked(((_id * 397) ^ _seed) * 397 ^ _width.GetHashCode() ^ (_height.GetHashCode() << 1));
        }

        /// <summary>
        /// How many equal stretches a wall <paramref name="span"/> long is cut into by the lines an inside wall may meet it on: its window
        /// columns, and where the wall is glass from end to end (a curtain wall, ribbon windows: panes up to 7.7 m wide) as many lines
        /// within each pane as keep them under <see cref="WidestGlassStep"/> apart.
        /// </summary>
        public static int WallLines(in WindowPlan windows, float span)
        {
            CellLayout columns = windows.ColumnsFor(span);
            return columns.Count * LinesPerCell(windows, columns.Size);
        }

        /// <summary>
        /// How many equal stretches one window cell <paramref name="cellSize"/> wide is cut into by the lines an inside wall may meet it on:
        /// one, but where the wall is glass from end to end as many as keep them under <see cref="WidestGlassStep"/> apart. The window's frame
        /// draws a bar on each line inside its pane (CityMeshBuilder.AddWindowFrame), so a wall that meets the glass meets it at a bar.
        /// </summary>
        public static int LinesPerCell(in WindowPlan windows, float cellSize)
        {
            bool glass = windows.Style == FacadeStyle.Curtain || windows.Style == FacadeStyle.Ribbon;
            return glass ? Mathf.Max(1, Mathf.CeilToInt(cellSize / WidestGlassStep - 0.01f)) : 1;
        }

        public const float WidestGlassStep = 2.4f;

        private static InteriorPlan Make(BuildingSite site)
        {
            float height = site.Params.Height;
            float storey = BuildingInterior.StoreyHeight(height);
            int floors = StoreysIn(height);
            bool basement = site.Params.HasBasement;
            // Nobody stands on a pitched roof, nor under a sealed block: no flight up to either.
            bool roofCovered = site.RoofSealed || RoofShape.For(site).Pitched;
            float topRise = height - (floors - 1) * storey;
            BuildingStairs.CoreSize(Mathf.Max(topRise, storey), out float stairLength, out float stairWidth);

            WindowPlan windows = WindowPlan.For(site);
            BuildingType type = BuildingTypes.For(site);
            HasProgramme(type, out FloorProgramme programme);
            var input = new ApartmentLayout.Input
            {
                Width = site.Params.Width,
                Depth = site.Params.Depth,
                ColumnsX = WallLines(windows, site.Params.Width),
                ColumnsZ = WallLines(windows, site.Params.Depth),
                Seed = site.Seed,
                StairLength = stairLength,
                StairWidth = stairWidth,
                Stair = floors > 1 || basement || !roofCovered,
                Lift = BuildingTypes.HasLift(type, floors),
                Balconies = FloorProgrammes.IsHomes(programme) && ApartmentFront.For(site, windows).Balconies,
                Programme = programme,
                EntranceWidth = BuildingInterior.EntranceWidth(site),
            };
            Rect obstacle = site.HasRoofObstacle
                ? Rect.MinMaxRect(site.ObstacleX0 - 0.4f, site.ObstacleZ0 - 0.4f, site.ObstacleX1 + 0.4f, site.ObstacleZ1 + 0.4f)
                : Rect.zero;
            input.RoofObstacle = roofCovered ? Rect.zero : obstacle;
            ApartmentLayout.Result layout = ApartmentLayout.Plan(input);
            if (layout == null)
            {
                return null;
            }
            BuildingStairs.Layout stairs = layout.HasStair
                ? BuildingStairs.CoreAt(height, floors, basement, layout.Stair, layout.StairDoorSide, obstacle, roofCovered)
                : new BuildingStairs.Layout { FloorCount = floors, Storey = storey, Floors = new StairPlan[floors], RoofCovered = roofCovered };
            if (stairs.RoofCovered && !roofCovered)
            {
                // Its one stairwell would come up under the volume that stands on its roof, and that roof is the way into the volume: it
                // keeps stairs that change from floor to floor (BuildingStairs), whose last flight comes out beside it.
                return null;
            }
            // The monorail through it: the storeys its tunnel takes are laid out round the tunnel.
            FloorPlan tunnelled = null;
            bool inTheCore = false;
            BuildingTunnel tunnel = MonorailTunnels.Of(site);
            if (tunnel != null)
            {
                Rect band = tunnel.Band(site.Params.Width * 0.5f, site.Params.Depth * 0.5f);
                tunnelled = FloorPlanCut.Without(layout.Typical, band, out inTheCore);
                inTheCore |= layout.HasStair && FloorPlanCut.Reaches(band, layout.Stair) || layout.HasLift && FloorPlanCut.Reaches(band, layout.Lift);
            }
            return new InteriorPlan
            {
                Tunnelled = tunnelled, TunnelFirst = tunnel != null ? tunnel.FirstStorey : -1, TunnelLast = tunnel != null ? tunnel.LastStorey : -1,
                TunnelInTheCore = inTheCore,
                FloorCount = floors,
                Storey = storey,
                Stairs = stairs,
                HasLift = layout.HasLift,
                Lift = layout.Lift,
                LiftDoorSide = layout.LiftDoorSide,
                Entrance = layout.Entrance,
                Programme = programme,
                Ground = layout.Ground,
                Typical = layout.Typical,
                Top = layout.Top,
            };
        }
    }
}
