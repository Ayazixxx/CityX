using CityX.World;
using UnityEngine;

namespace CityX.View
{
    public static partial class CityMeshBuilder
    {
        /// <summary>How thick the lift's shut doors are, and the steel they are made of.</summary>
        private const float LiftDoorThickness = 0.06f;

        private static readonly Color LiftDoorSteel = new Color(0.62f, 0.64f, 0.66f);

        /// <summary>
        /// ONE STOREY'S INSIDE WALLS, in a building with a floor plan (World.InteriorPlan): the walls between its rooms, a lintel over every
        /// doorway, and the lift's shut doors. In the building's own frame (x and z from its centre, y the world's), for StoreyDetailStreamer
        /// to stand where the building does.
        ///
        /// NOT IN THE CHUNK'S MESH. A block of flats has forty rooms a storey and a tower of them thousands; the chunk keeps what is seen
        /// from the street (the outer walls, the floors, the stairs), and a storey's rooms are built when somebody is near enough to see
        /// into them.
        /// </summary>
        public static void BuildStorey(BuildingSite site, int floor, MeshBuffer buffer)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null || floor < 0 || floor >= interior.FloorCount)
            {
                return;
            }
            FloorPlan plan = interior.Floor(floor);
            float floorY = site.BaseHeight + floor * interior.Storey;
            float ceilingY = site.BaseHeight + BuildingInterior.FloorTop(floor, interior.FloorCount, site.Params.Height, interior.Storey)
                - BuildingInterior.SlabThickness;
            float lintelY = Mathf.Min(floorY + FloorPlan.DoorHeight, ceilingY - 0.2f);
            float half = FloorPlan.WallThickness * 0.5f;

            buffer.Look = InteriorLooks.For(site).Wall;
            foreach (PlannedSpan wall in plan.Walls)
            {
                AddSpanBox(buffer, wall, half, floorY, ceilingY, false);
            }
            foreach (PlannedSpan door in plan.Doors)
            {
                AddSpanBox(buffer, door, half, lintelY, ceilingY, true);
            }
            if (plan.LiftDoor >= 0)
            {
                buffer.Look = SurfaceLook.Pack(LiftDoorSteel, (int)WallMaterial.Metal, 0.1f, indoors: true);
                AddSpanBox(buffer, plan.Doors[plan.LiftDoor], LiftDoorThickness * 0.5f, floorY, lintelY, false);
            }
            buffer.Look = SurfaceLook.Default;
        }

        /// <summary>A stretch of a floor plan's line as a box <paramref name="half"/> either side of it, from <paramref name="y0"/> to <paramref name="y1"/>.</summary>
        private static void AddSpanBox(MeshBuffer buffer, PlannedSpan span, float half, float y0, float y1, bool underside)
        {
            Vector3 min = span.AlongX ? new Vector3(span.From, y0, span.At - half) : new Vector3(span.At - half, y0, span.From);
            Vector3 max = span.AlongX ? new Vector3(span.To, y1, span.At + half) : new Vector3(span.At + half, y1, span.To);
            buffer.AddBox(min, max, underside);
        }
    }
}
