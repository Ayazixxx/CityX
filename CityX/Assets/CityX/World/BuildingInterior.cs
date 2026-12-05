using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// Where a building's floor slabs and staircases go. Ported from
    /// city_chunk.gd's own _build_interior and _stairwell_for_floor.
    ///
    /// LAYOUT ONLY, NO GEOMETRY, which is the split this project already uses
    /// between CityChunkGenerator and CityMeshBuilder: the decisions live in a
    /// pure function that a test can interrogate, and the mesh builder turns
    /// the answer into triangles. Every unobvious number below was arrived at
    /// by something looking wrong in the Godot build, and is carried across as
    /// a reason rather than as a magic constant.
    /// </summary>
    public static class BuildingInterior
    {
        /// <summary>
        /// city_chunk.gd MAX_INTERIOR_FLOORS. A cap, not a target: past this
        /// the remainder is dumped onto the top floor as extra height, and a
        /// tall enough single flight stops being climbable at any sane
        /// floor angle.
        /// </summary>
        public const int MaxFloors = 10;

        public const float StairWidth = 1.8f;

        /// <summary>
        /// How far off the wall a flight starts, and -- subtracted from the
        /// room's half-extent -- how long its run is.
        /// </summary>
        public const float StairMargin = 1.0f;

        /// <summary>
        /// Flush against the side wall a flight hugs, but NOT zero: zero puts
        /// the stair's outer face exactly coplanar with the wall, and
        /// coincident geometry z-fights.
        /// </summary>
        public const float StairSideMargin = 0.05f;

        /// <summary>
        /// Rise per step. Steps per flight are derived from this and the
        /// flight's own rise rather than being a fixed count -- a fixed count
        /// at a tall story height came out over a metre per riser, giant
        /// against a 1.8m person.
        /// </summary>
        public const float StairStepHeight = 0.25f;

        /// <summary>
        /// A storey, in window rows. city_chunk.gd's STORY_HEIGHT_FLOORS.
        ///
        /// Measured in ROWS rather than metres so a floor always lands on the
        /// same grid the facade is divided by. A storey given in metres would
        /// put a slab through the middle of a window on most buildings.
        /// </summary>
        public const int StoreyHeightRows = 2;

        /// <summary>DOOR_HEIGHT_FLOORS. One row, for the same reason.</summary>
        public const int DoorHeightRows = 1;


        /// <summary>DOOR_WIDTH.</summary>
        public const float DoorWidth = 1.6f;

        /// <summary>A pair of front doors: two 1.2 m leaves (a real pair of 0.9 m doors at the city's 1.3 times).</summary>
        public const float DoubleDoorWidth = 2.4f;

        /// <summary>The share of buildings whose front entrance is a pair of doors (owner, 2026-10-15: "15% percent of buildings have double doors").</summary>
        public const double DoubleEntranceShare = 0.15;

        private const ulong DoubleEntranceSalt = 0x44424C44UL;   // "DBLD"

        /// <summary>
        /// True when a building's front entrance is a pair of doors rather than one. Only an ordinary building with a street door of its own (not
        /// a sealed or roof-top block, a round one or a special one with entrances of its own), with front enough either side of the pair.
        /// Pure: the building's own seed, on a salt of its own.
        /// </summary>
        public static bool HasDoubleEntrance(BuildingSite site)
        {
            if (!site.Exists || site.Shell || site.OnRoof || site.Params.IsSpecial || site.Sides >= 3 || site.Params.Width < DoubleDoorWidth + 4.0f)
            {
                return false;
            }
            return WorldHash.Unit01(0, 0, DoubleEntranceSalt, unchecked((ulong)(uint)site.Seed)) < DoubleEntranceShare;
        }

        /// <summary>How wide a building's front doorway is: one door's, or a pair's.</summary>
        public static float EntranceWidth(BuildingSite site)
        {
            return HasDoubleEntrance(site) ? DoubleDoorWidth : DoorWidth;
        }

        /// <summary>
        /// Slab and wall thickness, city_chunk.gd's WALL_THICKNESS.
        ///
        /// A slab has real thickness rather than being one flat sheet: two
        /// coincident faces at the same y let the staircase from the floor
        /// above bleed through what should read as a solid ceiling, which was
        /// confirmed in a screenshot rather than argued about.
        /// </summary>
        public const float SlabThickness = 0.2f;

        /// <summary>
        /// How thick an outer wall is. Its OUTSIDE face is where the footprint ends; its inside face is this far in. A wall with no
        /// thickness has windows that are flush holes and looks like a cardboard box: with it, every opening has reveals the sun shadows.
        /// </summary>
        public const float WallThickness = 0.30f;

        /// <summary>How far in from the outside face a window's glass sits (the rest of the thickness is the inside reveal).</summary>
        public const float GlassSetBack = 0.14f;

        /// <summary>How far in from the outside face the entrance door's leaf stands, so the doorway is a recess.</summary>
        public const float DoorSetBack = 0.10f;

        /// <summary>The facade's own window-row height for a building this tall.</summary>
        public static float RowHeight(float buildingHeight)
        {
            return CellLayout.For(buildingHeight, CellLayout.NominalFloorMetres).Size;
        }

        public static float StoreyHeight(float buildingHeight)
        {
            return RowHeight(buildingHeight) * StoreyHeightRows;
        }

        public static float DoorHeight(float buildingHeight)
        {
            return RowHeight(buildingHeight) * DoorHeightRows;   // the whole ground row: the player is 2.6 m tall, so a "real" 2.4 m door is a crawlspace
        }

        /// <summary>How many floors a building this tall gets, with no floor plan to say otherwise: ten at most.</summary>
        public static int FloorCountFor(float buildingHeight)
        {
            return FloorCount(buildingHeight, StoreyHeight(buildingHeight));
        }

        /// <summary>
        /// How many floors the building on a site is fitted out with: every storey where it has a floor plan (InteriorPlan), else what its
        /// height alone gives it.
        /// </summary>
        public static int FloorCountFor(BuildingSite site)
        {
            InteriorPlan plan = InteriorPlan.For(site);
            return plan != null ? plan.FloorCount : FloorCountFor(site.Params.Height);
        }

        /// <summary>
        /// How many floors fit in a building of this height, capped.
        /// </summary>
        public static int FloorCount(float height, float storyHeight)
        {
            if (storyHeight <= 0.0f)
            {
                return 1;
            }
            return Mathf.Clamp(Mathf.FloorToInt(height / storyHeight), 1, MaxFloors);
        }

        /// <summary>
        /// The ceiling of one floor, above the building's own base.
        ///
        /// THE TOP FLOOR SWALLOWS EVERYTHING THE CAP LEFT OVER, which is what
        /// _build_interior does -- "size.y if is_top". On an ordinary building
        /// that is a few metres of extra headroom. On anything that hits
        /// MaxFloors it is every metre above the seventh storey, so the top
        /// floor of a supertall is a single room hundreds of metres tall with
        /// a staircase climbing all of it.
        ///
        /// IT COSTS MORE HERE THAN IT EVER DID IN GODOT, and not because the
        /// rule changed. city_chunk.gd caps a building at MAX_HEIGHT = 96m and
        /// _add_staircase's own comment budgets "up to ~65" steps for the
        /// worst top floor. This city's art direction goes to 320m, so the
        /// same rule now produces a 281m top floor and 1154 steps. The rule is
        /// carried across unchanged because it is a design call rather than a
        /// porting one, and CityMeshBuilderTests pins what it costs.
        /// </summary>
        public static float FloorTop(int floorIndex, int floorCount, float buildingHeight,
            float storeyHeight)
        {
            if (floorIndex >= floorCount - 1)
            {
                // Under the cap the top floor swallows the leftover (under one storey), as before. A tall building that hit the cap is
                // fitted out only as far as the cap and sealed above: a stair cannot climb two hundred metres at a walkable slope.
                return IsSealedTop(buildingHeight, storeyHeight, floorCount) ? floorCount * storeyHeight : buildingHeight;
            }
            return (floorIndex + 1) * storeyHeight;
        }

        /// <summary>
        /// True where the building is taller than its fitted-out floors by a whole storey or more: the top floor then ends at its own ceiling,
        /// the space above is a sealed void, and the roof has no stair.
        /// </summary>
        public static bool IsSealedTop(float buildingHeight, float storeyHeight, int floorCount)
        {
            return floorCount >= MaxFloors && buildingHeight - floorCount * storeyHeight >= storeyHeight - 0.01f;
        }

        /// <summary>
        /// How far a flight runs into the room: all the way to the room's own
        /// centre, less the margin off the wall.
        ///
        /// REACHING THE CENTRE IS DELIBERATE. A short run, stopping a little
        /// way off the back wall, read as a stubby out-of-place little
        /// staircase rather than a real flight. The front half of the room
        /// past the stairs stays open floor.
        /// </summary>
        public static float RunFor(float halfX, float halfZ)
        {
            return Mathf.Max(Mathf.Min(halfX, halfZ) - StairMargin, 0.1f);
        }

        /// <summary>One floor's flight, and the hole it needs in the slab above.</summary>
        public readonly struct Stairwell
        {
            /// <summary>
            /// THE TOP OF THE FLIGHT, against the wall it climbs towards.
            ///
            /// Easy to read the other way round, and I did: _add_staircase's
            /// first step sits here and is the FULL rise tall, with each one
            /// after it shorter, out into the room. So the flight is highest
            /// at the wall. You walk from the middle of the room up to the
            /// wall and arrive at the floor above -- which is what
            /// _stairwell_for_floor's own "climbs toward the back wall" means,
            /// and it is correct.
            /// </summary>
            public readonly Vector3 WallPoint;

            /// <summary>
            /// The way the flight EXTENDS, which is away from the wall and
            /// therefore downward: from the top, at the wall, out to the foot
            /// in the middle of the room.
            /// </summary>
            public readonly Vector3 RunDirection;

            /// <summary>Across the flight, towards the side wall it hugs.</summary>
            public readonly Vector3 WidthDirection;

            /// <summary>
            /// The opening in the slab above, in the building's own local X/Z.
            /// It matches the stairs' own footprint EXACTLY. A wider hole was
            /// tried, to make the opening read as more than the stairs'
            /// silhouette, and it left strips of floor hanging over open air
            /// -- an unintentional pit rather than a stairwell.
            /// </summary>
            public readonly Rect Hole;

            public Stairwell(Vector3 wallPoint, Vector3 runDirection, Vector3 widthDirection,
                Rect hole)
            {
                WallPoint = wallPoint;
                RunDirection = runDirection;
                WidthDirection = widthDirection;
                Hole = hole;
            }

            /// <summary>
            /// The FOOT of the flight, out in the middle of the room -- where
            /// somebody starts climbing. See WallPoint for which end is which.
            /// </summary>
            public Vector3 FootOf(float run) => WallPoint + RunDirection * run;
        }

        /// <summary>One step: a box resting on the floor, as Godot builds them.</summary>
        public readonly struct Step
        {
            /// <summary>The middle of the box, including its own height.</summary>
            public readonly Vector3 Centre;

            /// <summary>
            /// The box's full size, in WORLD AXES.
            ///
            /// _add_staircase orients each step by the flight's own basis and
            /// sizes it (width, height, tread) in that basis. Every flight in
            /// this city runs along a world axis, so the same box is an
            /// axis-aligned one -- which is what a mesh buffer wants, and
            /// which cannot be silently misread as world XYZ the way a
            /// flight-local size can.
            /// </summary>
            public readonly Vector3 Size;

            public Step(Vector3 centre, Vector3 size)
            {
                Centre = centre;
                Size = size;
            }

            public float Top => Centre.y + Size.y * 0.5f;
        }

        /// <summary>
        /// Every step of one flight, in the building's own local space.
        ///
        /// EACH STEP IS A BOX STANDING ON THE FLOOR, not a floating tread:
        /// the one at the wall is the full rise tall and each one after it is
        /// shorter, so the stack reads as a solid flight from the side and
        /// there is nothing to fall through. That is _add_staircase's own
        /// shape, and it is why the flight is highest at the wall.
        /// </summary>
        public static Step[] Steps(Stairwell well, float run, float floorY, float rise)
        {
            int count = StepsFor(rise);
            float depth = run / count;
            var steps = new Step[count];

            // The flight's own two horizontal axes, as world extents. Both are
            // axis-aligned unit vectors at right angles, so adding them gives
            // exactly the box's X and Z size whichever way round the flight
            // happens to run.
            Vector3 across = Abs(well.WidthDirection) * StairWidth;
            Vector3 alongRun = Abs(well.RunDirection);

            for (int i = 0; i < count; i++)
            {
                float height = rise * (count - i) / count;
                Vector3 at = well.WallPoint + well.RunDirection * (depth * i + depth * 0.5f);
                steps[i] = new Step(
                    new Vector3(at.x, floorY + height * 0.5f, at.z),
                    across + alongRun * depth + new Vector3(0.0f, height, 0.0f));
            }
            return steps;
        }

        private static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        /// <summary>How much of the floor the carved corner room takes.</summary>
        public const float RoomWidthFraction = 0.4f;

        public const float RoomDepthFraction = 0.42f;

        /// <summary>
        /// Below this a room is a cupboard rather than a room, and the floor it
        /// was carved out of is left a sliver.
        /// </summary>
        public const float MinRoomSize = 2.4f;

        /// <summary>
        /// One floor's carved-off corner room, with the doorway into it.
        ///
        /// ALWAYS ON THE BACK WALL, never the wall the building's own entrance
        /// is in, and always the back corner this floor's staircase is not
        /// using. Every floor gets one, so more than one room reads as a
        /// property of the building rather than a rare extra.
        /// </summary>
        public readonly struct Room
        {
            /// <summary>False when the floor is too small to carve.</summary>
            public readonly bool Exists;

            /// <summary>Footprint in the building's own local X/Z.</summary>
            public readonly Rect Plan;

            /// <summary>
            /// The X of the wall carrying the doorway: the room's inner side,
            /// away from the exterior corner it hugs. Its other inner side,
            /// at Plan's maximum Z, is solid -- one door is enough.
            /// </summary>
            public readonly float DoorWallX;

            public readonly float DoorZ0;
            public readonly float DoorZ1;

            public Room(bool exists, Rect plan, float doorWallX, float doorZ0, float doorZ1)
            {
                Exists = exists;
                Plan = plan;
                DoorWallX = doorWallX;
                DoorZ0 = doorZ0;
                DoorZ1 = doorZ1;
            }
        }

        /// <summary>
        /// The corner this floor's room takes: 0 for the back-left, 1 for the
        /// back-right. Ported from _room_corner_for_floor.
        ///
        /// It dodges the staircase. Floors 0 and 1 put their flight in a BACK
        /// corner, so the room takes the other one. Floors 2 and 3 put theirs
        /// at the front, where the room cannot reach at all, so those just
        /// alternate to keep consecutive floors from looking identical.
        /// </summary>
        public static int RoomCornerFor(int floorIndex)
        {
            int stairCorner = ((floorIndex % 4) + 4) % 4;
            if (stairCorner == 0)
            {
                return 1;
            }
            if (stairCorner == 1)
            {
                return 0;
            }
            return ((floorIndex % 2) + 2) % 2 == 0 ? 0 : 1;
        }

        /// <param name="stepX">The lines across the back wall an inside wall may meet it on are this far apart (0: anywhere).</param>
        /// <param name="stepZ">... and across the side walls.</param>
        public static Room RoomFor(int floorIndex, float halfX, float halfZ, float stepX = 0.0f, float stepZ = 0.0f)
        {
            if (halfX < MinRoomSize + 0.5f || halfZ < MinRoomSize + 0.5f)
            {
                return default;
            }

            // Capped at half the footprint (see RoomIn), so it can never reach the far corner.
            return RoomIn(RoomCornerFor(floorIndex) == 0, halfX, halfZ, stepX, stepZ);
        }

        /// <summary>
        /// The carved room in the back-left (<paramref name="left"/>) or back-right corner. Its two inner walls meet the outer walls on the
        /// lines between their windows (<paramref name="stepX"/>, <paramref name="stepZ"/>, from the corner, as the window cells are laid):
        /// sized as a share of the floor they ended in the middle of a window (owner, 2026-12-04: "there shouldnt be walls mid window").
        /// </summary>
        public static Room RoomIn(bool left, float halfX, float halfZ, float stepX = 0.0f, float stepZ = 0.0f)
        {
            if (halfX < MinRoomSize + 0.5f || halfZ < MinRoomSize + 0.5f)
            {
                return default;
            }
            float width = OnALine(Mathf.Clamp(2.0f * halfX * RoomWidthFraction, MinRoomSize, halfX - 0.5f), stepX, MinRoomSize, halfX - 0.5f);
            float depth = OnALine(Mathf.Clamp(2.0f * halfZ * RoomDepthFraction, MinRoomSize, halfZ - 0.5f), stepZ, MinRoomSize, halfZ - 0.5f);
            float x0 = left ? -halfX : halfX - width;
            float x1 = left ? -halfX + width : halfX;
            float z0 = -halfZ;
            float z1 = -halfZ + depth;

            float doorZ0 = z0 + (depth - DoorWidth) * 0.5f;
            return new Room(true, Rect.MinMaxRect(x0, z0, x1, z1),
                left ? x1 : x0, doorZ0, doorZ0 + DoorWidth);
        }

        /// <summary>
        /// The whole number of <paramref name="step"/>s nearest <paramref name="wanted"/> that lies between <paramref name="least"/> and
        /// <paramref name="most"/>; <paramref name="wanted"/> itself where there is no step, or no such number.
        /// </summary>
        private static float OnALine(float wanted, float step, float least, float most)
        {
            if (step <= 1e-3f)
            {
                return wanted;
            }
            int first = Mathf.CeilToInt(least / step - 1e-4f), last = Mathf.FloorToInt(most / step + 1e-4f);
            if (first > last)
            {
                return wanted;
            }
            return Mathf.Clamp(Mathf.RoundToInt(wanted / step), first, last) * step;
        }

        /// <summary>
        /// The stairwell for a floor whose flight must not come out under <paramref name="avoid"/> (another volume of the building standing on
        /// this one's roof): the first corner, going round from the usual one, whose opening clears it. Where none does, the usual one.
        /// </summary>
        public static Stairwell StairwellFor(int floorIndex, float halfX, float halfZ, float run, Rect avoid)
        {
            for (int turn = 0; turn < 4; turn++)
            {
                Stairwell candidate = StairwellFor(floorIndex + turn, halfX, halfZ, run);
                if (!candidate.Hole.Overlaps(avoid))
                {
                    return candidate;
                }
            }
            return StairwellFor(floorIndex, halfX, halfZ, run);
        }

        /// <summary>
        /// Which corner this floor's flight hugs, and where that puts it.
        ///
        /// AGAINST A ROTATING CORNER, not the middle of the room and not the
        /// same wall every floor. Centred read as an odd freestanding block in
        /// an otherwise empty room. The same corner every floor made climbing
        /// several in a row feel like one room repeated. Rotating the corner
        /// keeps every flight flush against real walls while still climbing
        /// towards a different one each floor -- and, because the corner turns
        /// rather than jumping across, the next flight starts along the SAME
        /// wall the previous one topped out at. A walk along one wall to reach
        /// it, not a diagonal march across the open room.
        /// </summary>
        public static Stairwell StairwellFor(int floorIndex, float halfX, float halfZ, float run)
        {
            int corner = ((floorIndex % 4) + 4) % 4;
            float halfWidth = StairWidth * 0.5f;

            float sideX;
            float sideZ;
            bool nearAxisIsZ;
            switch (corner)
            {
                case 0: sideX = -1.0f; sideZ = -1.0f; nearAxisIsZ = true; break;   // back-left
                case 1: sideX = 1.0f; sideZ = -1.0f; nearAxisIsZ = false; break;   // back-right
                case 2: sideX = 1.0f; sideZ = 1.0f; nearAxisIsZ = true; break;     // front-right
                default: sideX = -1.0f; sideZ = 1.0f; nearAxisIsZ = false; break;  // front-left
            }

            // nearWall points from the room's centre at the wall this flight
            // climbs towards; hug points at the different side wall it stays
            // flush against the whole way. The run direction is the opposite of
            // nearWall by construction: away from that wall, into the room.
            Vector3 nearWall;
            Vector3 hug;
            float nearExtent;
            float hugExtent;
            if (nearAxisIsZ)
            {
                nearWall = new Vector3(0.0f, 0.0f, sideZ);
                hug = new Vector3(sideX, 0.0f, 0.0f);
                nearExtent = halfZ;
                hugExtent = halfX;
            }
            else
            {
                nearWall = new Vector3(sideX, 0.0f, 0.0f);
                hug = new Vector3(0.0f, 0.0f, sideZ);
                nearExtent = halfX;
                hugExtent = halfZ;
            }

            Vector3 runDirection = -nearWall;
            Vector3 wallPoint = nearWall * (nearExtent - StairMargin)
                                + hug * (hugExtent - StairSideMargin - halfWidth);
            Vector3 farPoint = wallPoint + runDirection * run;

            Vector3 a = wallPoint - hug * halfWidth;
            Vector3 b = farPoint + hug * halfWidth;
            var hole = Rect.MinMaxRect(
                Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z),
                Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));

            return new Stairwell(wallPoint, runDirection, hug, hole);
        }

        /// <summary>
        /// Steps in one flight. At least two, so a very short rise is still a
        /// pair of steps rather than a ramp or a single kerb.
        /// </summary>
        public static int StepsFor(float rise)
        {
            return Mathf.Max(2, Mathf.RoundToInt(rise / StairStepHeight));
        }
    }
}
