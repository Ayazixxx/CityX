using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A roof's terrace (World/Buildings/RoofTerrace, docs/BUILDING_SHAPES.md "Roof terraces"): its paving and what stands on it, on the biggest
    /// clear rectangle of the roof inside the parapet. In the wall buffer with the roof's plant (the chunk's collider takes it: the sofas are
    /// stood on, the pavilion walked into); what glows, in the lit glass of a block with power. Far off only what a skyline shows: the
    /// paving, the pavilion, the fire, the pool and the beds' boxes.
    /// </summary>
    public static partial class CityMeshBuilder
    {
        /// <summary>A terrace's paving is this thick on the roof's deck, metres: a lip a foot does not notice.</summary>
        private const float TerracePavingHeight = 0.04f;

        /// <summary>A green roof's mat is this thick, and a strip of gravel this wide is left round it, metres.</summary>
        private const float GreenRoofHeight = 0.08f;

        private const float GreenRoofGravel = 0.35f;

        /// <summary>The pavilion's roof is this far over the deck, metres (a 2.6 m body walks under it with room); a pool's is taller.</summary>
        private const float PavilionHeight = 3.8f;

        private const float PoolPavilionHeight = 5.2f;

        /// <summary>
        /// Draws the roof's terrace, if it is one and has the room, clear of the stair's <paramref name="hatch"/>, a billboard's ground, a
        /// tower top's, the landing of the stair up the outside and the block standing on the roof. Returns the roof it took, for the plant
        /// to keep off; nothing when there is none.
        /// </summary>
        private static Rect AddRoofTerrace(MeshBuffer buffer, MeshBuffer lit, BuildingSite site, float x0, float x1, float z0, float z1, float roofY,
            Rect hatch, Rect board, Rect top, Rect landing, bool far)
        {
            RoofTerraceKind kind = RoofTerraces.KindFor(site);
            if (kind == RoofTerraceKind.None)
            {
                return Rect.zero;
            }
            var taken = new List<Rect>(5);
            if (hatch.width > 0.0f)
            {
                taken.Add(Grown(hatch, 1.2f));
            }
            taken.Add(board);
            taken.Add(top);
            taken.Add(landing);
            if (site.HasRoofObstacle)
            {
                float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
                taken.Add(Grown(Rect.MinMaxRect(site.ObstacleX0 + cx, site.ObstacleZ0 + cz, site.ObstacleX1 + cx, site.ObstacleZ1 + cz), 0.3f));
            }
            float t = ParapetWallThickness;
            RoofTerrace terrace = RoofTerraces.Layout(kind, site.Seed, Rect.MinMaxRect(x0 + t, z0 + t, x1 - t, z1 - t), taken);
            if (terrace == null)
            {
                return Rect.zero;
            }

            Color32 saved = buffer.Look;
            Rect area = terrace.Area;
            if (kind == RoofTerraceKind.GreenRoof)
            {
                buffer.Look = CityProps.DarkConcrete;
                buffer.AddBox(new Vector3(area.xMin, roofY, area.yMin), new Vector3(area.xMax, roofY + TerracePavingHeight, area.yMax));
                buffer.Look = CityProps.DrySedum;
                buffer.AddBox(new Vector3(area.xMin + GreenRoofGravel, roofY, area.yMin + GreenRoofGravel),
                    new Vector3(area.xMax - GreenRoofGravel, roofY + GreenRoofHeight, area.yMax - GreenRoofGravel));
                buffer.Look = saved;
                return area;
            }

            buffer.Look = CityProps.TerracePaving(kind);
            buffer.AddBox(new Vector3(area.xMin, roofY, area.yMin), new Vector3(area.xMax, roofY + TerracePavingHeight, area.yMax));
            float y = roofY + TerracePavingHeight;
            Color32 cushion = CityProps.Cushion(kind);
            foreach (TerracePiece p in terrace.Pieces)
            {
                float cos = p.Cos, sin = p.Sin;
                // The piece's box in its own frame: along the way it faces, and across.
                bool facesX = p.Facing == 1 || p.Facing == 3;
                float along = facesX ? p.HalfX : p.HalfZ, across = facesX ? p.HalfZ : p.HalfX;
                switch (p.Thing)
                {
                    case TerraceThing.Pavilion:
                        CityProps.AddPavilion(buffer, lit, p.X, p.Z, y, cos, sin, along, across,
                            kind == RoofTerraceKind.PoolLounge ? PoolPavilionHeight : PavilionHeight, RoofTerraces.CanopyReach);
                        break;
                    case TerraceThing.FireTable:
                        CityProps.AddFireTable(buffer, lit, p.X, p.Z, y, cos, sin, along, across);
                        break;
                    case TerraceThing.Pool:
                        CityProps.AddTerracePool(buffer, lit, p.X, p.Z, y, cos, sin, along, across);
                        break;
                    case TerraceThing.PlantBed:
                        CityProps.AddPlantBed(buffer, p.X, p.Z, y, cos, sin, along, across, p.Seed, !far);
                        break;
                    case TerraceThing.Shrub:
                        CityProps.AddTerraceShrub(buffer, p.X, p.Z, y, p.Seed, !far);
                        break;
                }
                if (far)
                {
                    continue;
                }
                switch (p.Thing)
                {
                    case TerraceThing.Sofa:
                        CityProps.AddSofa(buffer, p.X, p.Z, y, cos, sin, cushion);
                        break;
                    case TerraceThing.LowTable:
                        CityProps.AddLowTable(buffer, p.X, p.Z, y, cos, sin);
                        break;
                    case TerraceThing.CafeTable:
                        CityProps.AddCafeTable(buffer, p.X, p.Z, y);
                        break;
                    case TerraceThing.Chair:
                        Grown(buffer, p, y, OpenProp.Chair, () => CityProps.AddChair(buffer, p.X, p.Z, y, cos, sin, p.Seed, false));
                        break;
                    case TerraceThing.RoundBench:
                        Grown(buffer, p, y, OpenProp.RoundBench, () => CityProps.AddRoundBench(buffer, p.X, p.Z, y, p.Seed));
                        break;
                    case TerraceThing.Screen:
                        CityProps.AddScreen(buffer, p.X, p.Z, y, cos, sin, across);
                        break;
                    case TerraceThing.Lantern:
                        CityProps.AddLantern(buffer, lit, p.X, p.Z, y);
                        break;
                }
            }
            buffer.Look = saved;
            return area;
        }

        /// <summary>A thing of the open spaces, drawn at life size and grown about its foot to the player's as it is in a plaza (OpenPropSizes).</summary>
        private static void Grown(MeshBuffer buffer, in TerracePiece piece, float y, OpenProp kind, System.Action draw)
        {
            int from = buffer.Vertices.Count, seatsFrom = SeatSites.Noted;
            draw();
            // (What the buffer holds is already where its frame put it: so is the point it grows about.)
            Vector3 foot = buffer.FramePoint(new Vector3(piece.X, y, piece.Z));
            CityProps.Grow(buffer, from, foot, (float)OpenPropSizes.Of(kind));
            SeatSites.Grow(seatsFrom, foot, (float)OpenPropSizes.Of(kind));
        }
    }
}
