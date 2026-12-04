using System.Collections.Generic;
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
        /// into them. With them, each room's light fitting and the switch beside its doorway (World.RoomLighting); in a building with power
        /// each room's glow and lamps are handed out in <paramref name="glows"/>, in the same frame, for ChunkRoomLights to switch on and off.
        /// </summary>
        public static void BuildStorey(BuildingSite site, int floor, MeshBuffer buffer, List<RoomGlow> glows = null)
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
            AddStoreyLighting(site, floor, buffer, glows);
            buffer.Look = SurfaceLook.Default;
        }

        /// <summary>The fittings and switches of a storey's rooms, and where the building has power what each room shows when it is lit.</summary>
        private static void AddStoreyLighting(BuildingSite site, int floor, MeshBuffer buffer, List<RoomGlow> glows)
        {
            bool powered = glows != null && PowerGrid.IsOn(site);
            foreach (RoomLightPlan plan in RoomLighting.PlansFor(site, floor))
            {
                buffer.Look = FittingLook;
                foreach (Fixture f in plan.Fixtures)
                {
                    buffer.AddBox(f.HousingMin, f.HousingMax, true);
                    if (f.HasCord)
                    {
                        buffer.AddBox(f.CordMin, f.CordMax);
                    }
                }
                AddSwitchPlate(buffer, plan.Switch, plan.SwitchFacing);
                if (!powered || plan.Fixtures.Count == 0)
                {
                    continue;
                }
                var glow = new RoomGlow
                {
                    Key = plan.Key, Range = plan.LightRange, Intensity = plan.LightIntensity, Colour = plan.Colour,
                    BounceRange = plan.BounceRange, BounceIntensity = plan.BounceIntensity, Plan = plan,
                    Lights = plan.LightPoints.ToArray(), Bounces = plan.BouncePoints.ToArray(),
                    FrameOrigin = Vector3.zero, FrameX = Vector3.right, FrameZ = Vector3.forward,
                };
                foreach (Fixture f in plan.Fixtures)
                {
                    glow.Glow.AddBox(f.GlowMin, new Vector3(f.GlowMax.x, f.GlowMin.y + 0.004f, f.GlowMax.z), true);
                }
                glows.Add(glow);
            }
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
