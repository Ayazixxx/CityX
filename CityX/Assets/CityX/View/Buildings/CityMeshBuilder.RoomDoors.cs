using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE DOORS BETWEEN ROOMS AS THEY ARE BUILT (World.RoomDoors): each a slab with a handle either side, in its storey's own mesh, shut
    /// in its doorway or open at its hinge, square to the wall, in the room it opens into. A building's front doors are one colour and
    /// the doors inside its flats another, from its seed.
    /// </summary>
    public static partial class CityMeshBuilder
    {
        private static readonly Color[] DoorPaints =
        {
            new Color(0.90f, 0.89f, 0.85f), new Color(0.58f, 0.42f, 0.27f), new Color(0.34f, 0.24f, 0.17f), new Color(0.44f, 0.52f, 0.58f),
            new Color(0.33f, 0.43f, 0.36f), new Color(0.55f, 0.25f, 0.22f),
        };

        private static readonly Color DoorHandle = new Color(0.20f, 0.20f, 0.22f);

        private const ulong DoorPaintSalt = 0x5041494E54UL;   // "PAINT"

        /// <summary>How far in from a leaf's free edge its handle is, how far it stands off the leaf, and its half size.</summary>
        private const float HandleFromEdge = 0.14f, HandleOut = 0.035f, HandleHalf = 0.03f;

        private static Color32 DoorLook(BuildingSite site, bool front)
        {
            double roll = WorldHash.Unit01(front ? 1 : 0, 0, DoorPaintSalt, unchecked((ulong)(long)site.Seed));
            Color paint = DoorPaints[Mathf.Min(DoorPaints.Length - 1, (int)(roll * DoorPaints.Length))];
            return SurfaceLook.Pack(paint, (int)WallMaterial.Plaster, 0.06f, indoors: true);
        }

        /// <summary>
        /// A storey's doors as they stand now, in the building's frame; those in <paramref name="without"/> (swinging: RoomDoorSwings)
        /// left out.
        /// </summary>
        private static void AddRoomDoors(MeshBuffer buffer, BuildingSite site, int floor, float floorY, ICollection<int> without)
        {
            float top = floorY + FloorPlan.DoorHeight - RoomDoors.UnderLintel;
            foreach (RoomDoor door in RoomDoors.Of(site, floor))
            {
                if (without != null && without.Contains(door.Index))
                {
                    continue;
                }
                bool open = RoomDoors.IsOpen(site, floor, door);
                Rect leaf = door.Leaf(open);
                buffer.Look = DoorLook(site, door.Front);
                buffer.AddBox(new Vector3(leaf.xMin, floorY + 0.01f, leaf.yMin), new Vector3(leaf.xMax, top, leaf.yMax), true);

                // Its handles: near its free edge, one on each face.
                bool leafAlongX = door.Span.AlongX != open;
                float length = leafAlongX ? leaf.width : leaf.height;
                bool hingeAtLow = open ? door.Swing > 0 : door.HingeLow;
                float at = (leafAlongX ? leaf.xMin : leaf.yMin) + (hingeAtLow ? length - HandleFromEdge : HandleFromEdge);
                float face = RoomDoors.LeafThickness * 0.5f + HandleOut * 0.5f;
                buffer.Look = LiftLook(DoorHandle);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 centre = leafAlongX
                        ? new Vector3(at, floorY + RoomDoors.HandleHeight, leaf.center.y + side * face)
                        : new Vector3(leaf.center.x + side * face, floorY + RoomDoors.HandleHeight, at);
                    Vector3 half = leafAlongX ? new Vector3(HandleHalf * 2.0f, HandleHalf, HandleOut * 0.5f) : new Vector3(HandleOut * 0.5f, HandleHalf, HandleHalf * 2.0f);
                    buffer.AddBox(centre - half, centre + half, true);
                }
            }
        }

        /// <summary>
        /// One door's leaf about the foot of its hinge, for the moment it swings (RoomDoorSwings): +z from the hinge to its free edge,
        /// its handles with it.
        /// </summary>
        public static void BuildRoomDoorLeaf(BuildingSite site, in RoomDoor door, MeshBuffer buffer)
        {
            float t = RoomDoors.LeafThickness * 0.5f, top = FloorPlan.DoorHeight - RoomDoors.UnderLintel;
            buffer.Look = DoorLook(site, door.Front);
            buffer.AddBox(new Vector3(-t, 0.01f, 0.0f), new Vector3(t, top, door.Width), true);
            buffer.Look = LiftLook(DoorHandle);
            float face = t + HandleOut * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var centre = new Vector3(side * face, RoomDoors.HandleHeight, door.Width - HandleFromEdge);
                var half = new Vector3(HandleOut * 0.5f, HandleHalf, HandleHalf * 2.0f);
                buffer.AddBox(centre - half, centre + half, true);
            }
            buffer.Look = SurfaceLook.Default;
        }
    }
}
