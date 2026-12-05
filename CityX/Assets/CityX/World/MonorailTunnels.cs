using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// The monorail's tunnel through one block of a building (MonorailTunnels), in the building's own frame (x and z from its
    /// centre, heights over its floor).
    /// </summary>
    public sealed class BuildingTunnel
    {
        /// <summary>Which way it runs: along the building's X (in through its west wall and out through its east), or along its Z (south to north).</summary>
        public bool AlongX;

        /// <summary>Its two sides, across the way it runs (z where it runs along X, x where along Z): the cars and a little more.</summary>
        public float From, To;

        /// <summary>The storeys it takes, whole: from the floor of the first to the ceiling of the last.</summary>
        public int FirstStorey, LastStorey;

        /// <summary>Its floor and its ceiling, over the building's floor: the first storey's floor and the last one's top.</summary>
        public float FloorY, CeilingY;

        /// <summary>The two walls it goes through.</summary>
        public WindowGrid.Wall WallA => AlongX ? WindowGrid.Wall.West : WindowGrid.Wall.South;
        public WindowGrid.Wall WallB => AlongX ? WindowGrid.Wall.East : WindowGrid.Wall.North;

        public bool GoesThrough(WindowGrid.Wall wall) => wall == WallA || wall == WallB;

        public bool Takes(int storey) => storey >= FirstStorey && storey <= LastStorey;

        /// <summary>The ground it takes on the storeys it goes through, in the building's frame: from one of its mouths to the other, between its two sides.</summary>
        public Rect Band(float halfWidth, float halfDepth)
        {
            return AlongX ? Rect.MinMaxRect(-halfWidth, From, halfWidth, To) : Rect.MinMaxRect(From, -halfDepth, To, halfDepth);
        }

        /// <summary>Whether a stretch of one of its two walls (along the wall from the building's centre, heights over its floor) is in its mouth.</summary>
        public bool InItsMouth(WindowGrid.Wall wall, float u0, float u1, float y0, float y1)
        {
            return GoesThrough(wall) && u1 > From + 0.01f && u0 < To - 0.01f && y1 > FloorY + 0.01f && y0 < CeilingY - 0.01f;
        }
    }

    /// <summary>
    /// THE MONORAIL THROUGH THE BUILDINGS WE HAVE (the owner, 2026-12-05, of Chongqing's Liziba: "i want to make it go through the
    /// buildings we have"; docs/LAYERED_CITY_PLAN.md). Where the line keeps no strip (MonorailLine.Inside) the lots stand whole to the
    /// pavement and the line runs through whatever is built on them: a block of a building it meets at the cars' height has a
    /// TUNNEL through it, in through one wall and out through the opposite one, as wide as the cars and whole storeys high (so its
    /// floor and its ceiling are floors the building has anyway). The plan says which block and where (BuildingSite.Tunnel, set by
    /// PlanBuildings.Resolve, which made sure the block takes it); this is that tunnel as the building's builders ask for it.
    /// </summary>
    public static class MonorailTunnels
    {
        /// <summary>A tunnel's mouth among its building's doorways (BalconyDoor.Unit): an opening, a row of the wall at a time.</summary>
        public const int MouthUnit = Footbridges.DoorUnitBase + 2000;

        /// <summary>The tunnel through a block of a building, or null.</summary>
        public static BuildingTunnel Of(BuildingSite site)
        {
            SiteTunnel through = site.Tunnel;
            if (!through.Has)
            {
                return null;
            }
            float storey = BuildingInterior.StoreyHeight(site.Params.Height);
            return new BuildingTunnel
            {
                AlongX = through.AlongX, From = through.From, To = through.To, FirstStorey = through.FirstStorey, LastStorey = through.LastStorey,
                FloorY = through.FirstStorey * storey, CeilingY = (through.LastStorey + 1) * storey,
            };
        }

        /// <summary>
        /// A building's tunnel's two mouths as doorways of its walls (BalconyDoor, kind Opening, unit <see cref="MouthUnit"/>): one
        /// for each row of windows the mouth takes, the whole row high, through whatever columns it reaches.
        /// </summary>
        public static void DoorsOf(BuildingSite site, in WindowPlan windows, List<BalconyDoor> into)
        {
            BuildingTunnel tunnel = Of(site);
            if (tunnel == null)
            {
                return;
            }
            CellLayout rows = WindowGrid.RowsFor(site.Params.Height);
            float length = tunnel.AlongX ? site.Params.Depth : site.Params.Width;
            CellLayout columns = windows.ColumnsFor(length);
            int first = Mathf.Clamp(Mathf.FloorToInt((tunnel.From + length * 0.5f) / columns.Size + 1e-4f), 0, columns.Count - 1);
            int last = Mathf.Clamp(Mathf.CeilToInt((tunnel.To + length * 0.5f) / columns.Size - 1e-4f) - 1, first, columns.Count - 1);
            int row0 = tunnel.FirstStorey * BuildingInterior.StoreyHeightRows, row1 = (tunnel.LastStorey + 1) * BuildingInterior.StoreyHeightRows - 1;
            foreach (WindowGrid.Wall wall in new[] { tunnel.WallA, tunnel.WallB })
            {
                for (int row = row0; row <= Mathf.Min(row1, rows.Count - 1); row++)
                {
                    into.Add(new BalconyDoor(MouthUnit, row, first, last - first + 1, tunnel.From, tunnel.To, row * rows.Size, (row + 1) * rows.Size,
                        BalconyDoorKind.Opening, false, wall));
                }
            }
        }

        /// <summary>The stretch of each of the two walls its tunnel goes through that the facade keeps clear (nothing hung or standing out before a mouth).</summary>
        public static void ClearingsOn(BuildingSite site, WindowGrid.Wall wall, List<FacadeClearing> into, float margin)
        {
            BuildingTunnel tunnel = Of(site);
            if (tunnel != null && tunnel.GoesThrough(wall))
            {
                into.Add(new FacadeClearing(tunnel.From - margin, tunnel.To + margin, tunnel.FloorY - margin, tunnel.CeilingY + margin));
            }
        }

        /// <summary>Whether a window cell of a building is in its tunnel's mouth (it has no window and no wall).</summary>
        public static bool IsMouthCell(BuildingSite site, WindowGrid.Wall wall, CellLayout columns, int column, int row)
        {
            if (!site.Tunnel.Has)
            {
                return false;
            }
            BuildingTunnel tunnel = Of(site);
            if (!tunnel.GoesThrough(wall))
            {
                return false;
            }
            float length = columns.Count * columns.Size, rowSize = WindowGrid.RowsFor(site.Params.Height).Size;
            float u0 = column * columns.Size - length * 0.5f;
            return tunnel.InItsMouth(wall, u0, u0 + columns.Size, row * rowSize, (row + 1) * rowSize);
        }
    }
}
