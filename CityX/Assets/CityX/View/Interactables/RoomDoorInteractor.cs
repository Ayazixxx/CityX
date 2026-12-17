using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// The doors between rooms (World.RoomDoors), opened and shut: E (or the gamepad's left face button) at one moves it, and walking
    /// into a shut one opens it, as a balcony's door does. One of these in the scene (on the CityStreamer): the doors are drawn in their
    /// storey's own mesh (CityMeshBuilder.BuildStorey) and found from the plan; the one the player looks at is named under the crosshair
    /// and worked with E like any other thing looked at (HoverTarget). A door is moved through RoomDoorState, so every machine
    /// in a session hears of it (Character.RoomDoorsNetwork), and its storey is built again with the door the other way (RoomDoorSwings
    /// shows it swinging meanwhile).
    /// </summary>
    public sealed class RoomDoorInteractor : HoverTarget
    {
        /// <summary>How far from a door's handle (level) the player may stand to move it with E, and how far off its floor their feet may be.</summary>
        public const float HandReach = 2.6f, ReachUpDown = 1.2f;

        /// <summary>Walking toward a shut door opens it from this far off its wall, at this speed or more, heading this far inside its jambs.</summary>
        public const float BumpReachMetres = 0.95f, BumpMinSpeed = BuildingDoor.BumpMinSpeed, BumpInset = 0.12f;

        /// <summary>
        /// How long before that, seconds: a moved door is in the way until its storey's walls are made again without it (RoomDoorSwings), some four
        /// frames, and a runner must not be stopped by it.
        /// </summary>
        public const float BumpAheadSeconds = 0.07f;

        /// <summary>How far on either side of its wall a body's feet are when a door would shut on it, metres.</summary>
        public const float InTheDoorwayMetres = 0.35f;

        /// <summary>The last door this machine's player moved: its storey and doorway, and whether it was opened (for tests).</summary>
        public int LastFloor { get; private set; } = -1;

        public int LastDoor { get; private set; } = -1;

        public bool LastOpened { get; private set; }

        private BuildingSite _site;
        private int _floor;
        private RoomDoor _door;
        private Vector3 _handle;
        private bool _found;

        public override Vector3 Centre => _handle;

        public override string Label => BuildingDoor.Name;

        public override string Keys => RoomDoors.IsOpen(_site, _floor, _door) ? BuildingDoor.ShutKeys : BuildingDoor.OpenKeys;

        public override float ReachMetres => HandReach + 1.0f;

        public override float LookDot => 0.7f;

        public override bool Available => _found;

        public override void Use(GameObject player)
        {
            if (_found)
            {
                Use(_site, _floor, _door, !RoomDoors.IsOpen(_site, _floor, _door));
            }
        }

        private void Update()
        {
            _found = false;
            CityWorld world = CurrentWorld.Instance;
            GameObject body = world != null ? LocalPlayerBody.Find() : null;
            if (body == null)
            {
                return;
            }
            Vector3 feet = body.transform.position;
            var controller = body.GetComponent<CharacterController>();
            if (controller != null && controller.enabled && controller.velocity.sqrMagnitude > BumpMinSpeed * BumpMinSpeed
                && TryBump(world, feet, controller.velocity, out BuildingSite at, out int storey, out RoomDoor bumped))
            {
                Use(at, storey, bumped, true);
            }
            Camera camera = Camera.main;
            Vector3 look = camera != null ? camera.transform.forward : body.transform.forward;
            Vector3 eye = camera != null ? camera.transform.position : feet + Vector3.up * 2.2f;
            _found = TryFind(world, feet, eye, look, out _site, out _floor, out _door, out _handle);
        }

        /// <summary>Opens or shuts a door, here and on every machine of the session. Public for tests.</summary>
        public void Use(BuildingSite site, int floor, in RoomDoor door, bool open)
        {
            if (RoomDoors.IsOpen(site, floor, door) == open || !open && SomebodyInTheDoorway(site, floor, door))
            {
                return;
            }
            RoomDoorState.Shared.Use(site.Id, floor, door.Index, !RoomDoorState.Shared.IsMoved(site.Id, floor, door.Index));
            LastFloor = floor;
            LastDoor = door.Index;
            LastOpened = open;
            PositionalSound.Play(open ? DoorSounds.Open : DoorSounds.Shut, Handle(site, floor, door, !open), open ? 0.5f : 0.4f, 1.1f, 0.0f, 18.0f);
        }

        /// <summary>A door is not shut on a player standing in its doorway, this machine's own or another: they would be inside the leaf.</summary>
        private static bool SomebodyInTheDoorway(BuildingSite site, int floor, RoomDoor door) =>
            PlayerBodies.AnyAliveAt(feet => InTheDoorway(site, floor, door, feet));

        /// <summary>Whether a body with its feet at <paramref name="feet"/> stands where a door's leaf is when it is shut.</summary>
        public static bool InTheDoorway(BuildingSite site, int floor, in RoomDoor door, Vector3 feet)
        {
            float over = feet.y - (site.BaseHeight + floor * InteriorPlan.For(site).Storey);
            if (over < -ReachUpDown || over > FloorPlan.DoorHeight)
            {
                return false;
            }
            site.WorldToLocal(feet.x, feet.z, out double lx, out double lz);
            PlannedSpan span = door.Span;
            float across = (span.AlongX ? (float)lz : (float)lx) - span.At, along = span.AlongX ? (float)lx : (float)lz;
            return Mathf.Abs(across) < InTheDoorwayMetres && along > span.From && along < span.To;
        }

        /// <summary>Where a door's handle is in the world, as the door stands open or shut.</summary>
        public static Vector3 Handle(BuildingSite site, int floor, in RoomDoor door, bool open)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            Vector2 hold = door.Hold(open);
            site.LocalToWorld(hold.x, hold.y, out double x, out double z);
            return new Vector3((float)x, site.BaseHeight + floor * interior.Storey + RoomDoors.HandleHeight, (float)z);
        }

        private static bool Storey(CityWorld world, Vector3 feet, out BuildingSite site, out int floor, out List<RoomDoor> doors)
        {
            floor = 0;
            doors = null;
            if (!world.TryBuildingAt(feet + Vector3.up * 0.5f, out site, 0.5))
            {
                return false;
            }
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null)
            {
                return false;
            }
            floor = RoomLighting.StoreyAt(site, interior, feet.y);
            if (Mathf.Abs(feet.y - (site.BaseHeight + floor * interior.Storey)) > ReachUpDown)
            {
                return false;   // on the stairs between two storeys, on a table
            }
            doors = RoomDoors.Of(site, floor);
            return doors.Count > 0;
        }

        /// <summary>
        /// The door a player at <paramref name="feet"/>, looking along <paramref name="look"/>, would move: of those in reach and in
        /// front, the one whose handle is nearest the crosshair.
        /// </summary>
        public static bool TryFind(CityWorld world, Vector3 feet, Vector3 eye, Vector3 look, out BuildingSite site, out int floor, out RoomDoor found,
            out Vector3 handle)
        {
            found = default;
            handle = default;
            if (!Storey(world, feet, out site, out floor, out List<RoomDoor> doors))
            {
                return false;
            }
            float best = float.MaxValue;
            foreach (RoomDoor door in doors)
            {
                Vector3 at = Handle(site, floor, door, RoomDoors.IsOpen(site, floor, door));
                if (new Vector2(at.x - feet.x, at.z - feet.z).magnitude > HandReach || !BuildingDoor.IsLookingToward(eye, look, at))
                {
                    continue;
                }
                Vector3 to = at - eye;
                float degrees = to.sqrMagnitude < 1e-6f ? 0.0f : Vector3.Angle(look, to);
                if (degrees < best)
                {
                    best = degrees;
                    found = door;
                    handle = at;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>The shut door a body at <paramref name="feet"/> moving at <paramref name="velocity"/> is about to walk into.</summary>
        public static bool TryBump(CityWorld world, Vector3 feet, Vector3 velocity, out BuildingSite site, out int floor, out RoomDoor bumped)
        {
            bumped = default;
            if (!Storey(world, feet, out site, out floor, out List<RoomDoor> doors))
            {
                return false;
            }
            site.WorldToLocal(feet.x, feet.z, out double lx, out double lz);
            // The velocity in the building's frame (its +X is the world's (AxisX, AxisZ)).
            float vx = (float)(velocity.x * site.AxisX + velocity.z * site.AxisZ), vz = (float)(-velocity.x * site.AxisZ + velocity.z * site.AxisX);
            foreach (RoomDoor door in doors)
            {
                if (RoomDoors.IsOpen(site, floor, door))
                {
                    continue;
                }
                PlannedSpan span = door.Span;
                float across = (span.AlongX ? (float)lz : (float)lx) - span.At, along = span.AlongX ? (float)lx : (float)lz;
                float toward = -Mathf.Sign(across) * (span.AlongX ? vz : vx);
                if (toward < BumpMinSpeed || Mathf.Abs(across) > BumpReachMetres + toward * BumpAheadSeconds)
                {
                    continue;
                }
                // Where along the wall the body will be when it gets there.
                float there = along + (span.AlongX ? vx : vz) * (Mathf.Abs(across) / toward);
                if (there > span.From + BumpInset && there < span.To - BumpInset)
                {
                    bumped = door;
                    return true;
                }
            }
            return false;
        }
    }
}
