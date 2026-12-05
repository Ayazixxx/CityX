using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// THE LADDER UP A LIFT'S SHAFT (docs/BUILDING_TYPES.md "Elevators": a dead lift's "empty shaft is a way up (a ladder) or down (a
    /// drop)"): on the side wall beside the doorways, from the pit at the street to the underside of the cabin, with every doorway under
    /// the cabin a landing to step off onto when its doors stand open.
    /// </summary>
    public sealed partial class LiftPlan
    {
        /// <summary>How far into the shaft from its door wall the middle of the rungs is.</summary>
        public const float LadderFromDoorWall = Ladders.RungHalfWidth + 0.12f;

        /// <summary>A landing is stepped onto this far along the doorway from the jamb by the ladder, and this far past the wall.</summary>
        private const float LandingAlong = 0.6f, LandingPast = 0.55f;

        /// <summary>Under the cabin, a ladder shorter than this is no ladder (the cabin stands at the street).</summary>
        private const float LeastLadder = 3.0f;

        private LadderLandings _landings;

        /// <summary>Where a point of the building's frame at a height is in the world.</summary>
        private Vector3 InWorld(Vector2 local, float y)
        {
            LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector3((float)x, y, (float)z);
        }

        /// <summary>A level direction of the building's frame, in the world.</summary>
        private Vector3 DirectionInWorld(Vector2 local)
        {
            return new Vector3((float)(local.x * AxisX - local.y * AxisZ), 0.0f, (float)(local.x * AxisZ + local.y * AxisX));
        }

        /// <summary>The middle of a rung, in the building's frame: in the room left for the ladder beside the cabin, near the door wall.</summary>
        public Vector2 LadderLine => OnDoorWall(LadderAt, -(FloorPlan.WallThickness * 0.5f + LadderFromDoorWall));

        /// <summary>Where along the door's wall the plane of the rungs is.</summary>
        public float LadderAt => (DoorSide < 2 ? Inside.yMin : Inside.xMin) + Ladders.OffWall;

        /// <summary>The ladder as it is now: up to under the cabin. False where the cabin stands too low for one.</summary>
        public bool TryLadder(out Ladder ladder)
        {
            ladder = default;
            if (Station >= 0)
            {
                return false;   // a station's lift always runs: its shaft is never open
            }
            float height = FloorY(Lifts.Shared.FloorOf(this)) - CabinSlab - FloorY(0);
            if (height < LeastLadder)
            {
                return false;
            }
            if (_landings == null)
            {
                Vector2 lip = OnDoorWall(DoorFrom + LandingAlong, -FloorPlan.WallThickness * 0.5f);
                Vector2 stand = OnDoorWall(DoorFrom + LandingAlong, FloorPlan.WallThickness * 0.5f + LandingPast);
                int building = Site.Id;
                _landings = new LadderLandings
                {
                    First = Interior.Storey, Every = Interior.Storey, Count = Floors - 1,
                    Lip = InWorld(lip, 0.0f), Stand = InWorld(stand, 0.0f), Normal = DirectionInWorld(-DoorOut),
                    // (Landing 0 is the first storey up.)
                    Open = landing => Lifts.Shared.IsPried(building, landing + 1),
                };
            }
            ladder = new Ladder
            {
                Foot = InWorld(LadderLine, FloorY(0)), Normal = DirectionInWorld(DoorAlong), Height = height, TopOpen = false, Landings = _landings,
            };
            return true;
        }
    }
}
