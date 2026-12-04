using UnityEngine;

namespace CityX.World
{
    public static partial class ApartmentLayout
    {
        // --- a flat's rooms (metres) ---

        // (Sized for the 2.6 m body: the smallest rooms were a third smaller until the owner, 2026-12-04, found them "too cramped and
        // werent really even traversable in a way where you can walk around it freely you have to like step over furniture".)

        /// <summary>How deep the strip of small rooms along the corridor is (the hall, the bathroom, the kitchen), and the least it leaves for the rooms with windows.</summary>
        private const float ServiceDepth = 3.8f;

        private const float WindowRoomDepth = 3.4f;

        private const float HallWidth = 2.6f;
        private const float BathroomWidth = 3.6f;
        private const float SmallBathroom = 3.2f;
        private const float MinKitchen = 3.6f;
        private const float MaxKitchen = 5.4f;
        private const float MinCloset = 1.9f;
        private const float ClosetWidth = 2.1f;

        /// <summary>The narrowest leg a room reaches into the strip of small rooms with.</summary>
        private const float MinLeg = 1.2f;

        /// <summary>The least a living room and a bedroom are wide along the windows, and what a bedroom aims for.</summary>
        private const float MinLiving = 4.8f;

        private const float MinBedroom = 3.9f;
        private const float BedroomWidth = 4.5f;

        /// <summary>A flat this wide may have two bedrooms.</summary>
        private const float TwoBedroomsFrom = 13.5f;

        private sealed partial class Builder
        {
            /// <summary>
            /// One flat, columns <paramref name="c0"/> to <paramref name="c1"/> of a band. Out at the band's far side (the windows, in an
            /// outer band): the living room, with a bedroom beside it or one either side. Along the corridor, a strip of small rooms: the hall
            /// inside the front door, the bathroom, the kitchen; and what those leave of the strip belongs to the room beyond it, so a living
            /// room is an L round its kitchen and a bedroom an L round its closet or its own bathroom (owner, 2026-12-03, with plans of real
            /// flats: "every room shouldnt just be a square or rectangle").
            ///
            /// AT THE END OF A BAND the flat is turned so that no wall along the strip runs out to the end wall (it would meet it between two
            /// columns, in a window): what stands against the end wall is a bedroom the band's whole depth, or the living room with its
            /// kitchen open to it.
            /// </summary>
            private void LayFlat(FloorPlan plan, int b, int c0, int c1, Storey storey)
            {
                if (_in.Programme == FloorProgramme.Hotel)
                {
                    LayHotelRoom(plan, b, c0, c1);
                    return;
                }
                Band band = _bands[b];
                int flat = plan.Flats.Count;
                int die = b * 64 + c0;
                float a0 = U(c0), a1 = U(c1), width = a1 - a0, depth = band.Depth;
                bool endLow = c0 == 0, endHigh = c1 == _nu, bothEnds = endLow && endHigh;

                if (bothEnds && width < HallWidth + SmallBathroom + MinLeg)
                {
                    LayOneRoomFlat(plan, band, flat, c0, c1);
                    return;
                }

                float service = ServiceDepth;
                if (depth - service < WindowRoomDepth)
                {
                    service = Mathf.Max(depth - WindowRoomDepth, depth * 0.5f);
                }

                // The rooms with windows, cut on the long wall's column lines.
                int bedColumns = Mathf.Max(Mathf.CeilToInt(MinBedroom / _su - 0.001f), Mathf.RoundToInt(BedroomWidth / _su));
                int livingColumns = Mathf.CeilToInt(MinLiving / _su - 0.001f);
                int columns = c1 - c0;
                int bedrooms = 0;
                float more = storey == Storey.Top ? 0.15f : 0.0f;
                int most = FloorProgrammes.MostBedrooms(_in.Programme);
                if (bothEnds)
                {
                    bedrooms = 0;   // the one flat of its band: one room, its bathroom in the middle of the strip
                }
                else if (most >= 2 && columns >= livingColumns + 2 * bedColumns && width >= TwoBedroomsFrom && Roll(20, die) < 0.7f + more)
                {
                    bedrooms = 2;
                }
                else if (most >= 1 && columns >= livingColumns + bedColumns && Roll(21, die) < 0.85f + more)
                {
                    bedrooms = 1;
                }

                // t runs along the flat from one side wall (0) to the other (width); mirrored, from the other one. An end wall is put at
                // t = 0 with one bedroom (the living room's side) and at t = width otherwise (the kitchen's, or the second bedroom's).
                bool mirror = endLow || endHigh ? (bedrooms == 1 ? endHigh : endLow) : Roll(22, die) < 0.5f;
                bool endAtWidth = bothEnds || (mirror ? endLow : endHigh);
                float T(int column) => mirror ? a1 - U(column) : U(column) - a0;
                float A(float t) => mirror ? a1 - t : a0 + t;
                int Column(int fromStart) => mirror ? c1 - fromStart : c0 + fromStart;

                float livingT0 = bedrooms == 2 ? T(Column(bedColumns)) : 0.0f;
                float livingT1 = bedrooms >= 1 ? T(Column(columns - bedColumns)) : width;
                float near = band.At(service), far = band.At(depth), line = band.At(0.0f);

                int first = plan.Rooms.Count;
                int living = AddRoom(plan, RoomType.LivingRoom, flat, A(livingT0), A(livingT1), near, far);
                int bedBefore = -1, bedAfter = -1;
                if (bedrooms == 2)
                {
                    bedBefore = AddRoom(plan, RoomType.Bedroom, flat, A(0.0f), A(livingT0), near, far);
                    BedroomDoor(band, A(livingT0), service);
                }
                if (bedrooms >= 1)
                {
                    bedAfter = AddRoom(plan, RoomType.Bedroom, flat, A(livingT1), A(width), near, far);
                    BedroomDoor(band, A(livingT1), service);
                }

                // Rooms of the strip, and legs of the rooms beyond it, between t0 and t1.
                int Strip(RoomType type, float t0, float t1) => AddRoom(plan, type, flat, A(t0), A(t1), line, near);
                void Leg(int room, float t0, float t1) => AddPart(plan, room, A(t0), A(t1), line, near);
                void OffBedroom(RoomType type, float t0, float t1)
                {
                    Strip(type, t0, t1);
                    float mid = (t0 + t1) * 0.5f, half = Mathf.Min(SmallDoor, t1 - t0 - 0.4f) * 0.5f;
                    Door(AlongSpine(near, A(mid - half), A(mid + half)));
                }

                // Under the bedrooms: the flat's bathroom beside the hall; of what is left, a closet, or more of the bedroom.
                float bathT0, bathT1;
                if (bedrooms == 2)
                {
                    bathT1 = livingT0;
                    bathT0 = Mathf.Max(0.0f, bathT1 - BathroomWidth);
                    if (bathT0 < MinLeg)
                    {
                        bathT0 = 0.0f;
                    }
                    else if (bathT0 >= MinCloset && Roll(25, die) < 0.45f)
                    {
                        OffBedroom(RoomType.Closet, 0.0f, bathT0);
                    }
                    else
                    {
                        Leg(bedBefore, 0.0f, bathT0);
                    }
                    UnderSecondBedroom(bedAfter, livingT1, width, endAtWidth, die, Leg, OffBedroom);
                }
                else if (bedrooms == 1)
                {
                    bathT0 = livingT1;
                    bathT1 = Mathf.Min(width, bathT0 + BathroomWidth);
                    if (width - bathT1 < MinLeg)
                    {
                        bathT1 = width;
                    }
                    else if (width - bathT1 >= MinCloset && Roll(25, die) < 0.45f)
                    {
                        OffBedroom(RoomType.Closet, bathT1, width);
                    }
                    else
                    {
                        Leg(bedAfter, bathT1, width);
                    }
                }
                else if (bothEnds)
                {
                    float bath = Mathf.Min(BathroomWidth, width - HallWidth - MinLeg);
                    bathT0 = Mathf.Max(HallWidth, (width - bath) * 0.5f);
                    bathT1 = bathT0 + bath;
                }
                else
                {
                    bathT0 = 0.0f;
                    bathT1 = Mathf.Min(BathroomWidth, width - HallWidth);
                }

                // Under the living room, from the bathroom's side: the hall, then the kitchen at the far end, and between them more of the
                // living room where there is room for it. One bedroom: the bathroom is past the living room's far end, so all of this is
                // laid from that end back; s runs from the bathroom's side either way.
                bool fromFar = bedrooms == 1;
                float span = bothEnds ? bathT0 : bedrooms == 0 ? width - bathT1 : livingT1 - livingT0;
                float origin = bothEnds ? bathT0 : fromFar ? livingT1 : bedrooms == 0 ? bathT1 : livingT0;
                float S(float s) => bothEnds || fromFar ? origin - s : origin + s;
                float kitchen = bothEnds ? 0.0f : span - HallWidth >= MinKitchen ? Mathf.Min(span - HallWidth, MaxKitchen) : 0.0f;
                float spare = span - HallWidth - kitchen;
                float hall = HallWidth;
                float leg = 0.0f;
                if (spare >= MinLeg && Roll(26, die) < 0.7f)
                {
                    leg = spare;
                }
                else
                {
                    hall += spare;
                }
                // Some flats have no hall of their own: the front door opens into the living room's leg.
                bool vestibule = bothEnds || Roll(27, die) >= 0.2f;

                float h0 = Mathf.Min(S(0.0f), S(hall)), h1 = Mathf.Max(S(0.0f), S(hall));
                if (vestibule)
                {
                    Strip(RoomType.FlatHall, h0, h1);
                    NoWall(AlongSpine(near, A(h0), A(h1)));
                }
                else
                {
                    Leg(living, h0, h1);
                }
                FrontDoor(band, A(h0), A(h1), line);
                if (leg > 0.0f)
                {
                    Leg(living, Mathf.Min(S(hall), S(hall + leg)), Mathf.Max(S(hall), S(hall + leg)));
                }

                Strip(RoomType.Bathroom, bathT0, bathT1);
                SideDoor(band, A(bothEnds || fromFar ? bathT0 : bathT1), service, SmallDoor);

                if (bothEnds)
                {
                    // Past the bathroom, out to the other end wall: the kitchen, open to the living room.
                    Strip(RoomType.Kitchen, bathT1, width);
                    NoWall(AlongSpine(near, A(bathT1), A(width)));
                }
                else if (kitchen > 0.0f)
                {
                    float k0 = Mathf.Min(S(span - kitchen), S(span)), k1 = Mathf.Max(S(span - kitchen), S(span));
                    Strip(RoomType.Kitchen, k0, k1);
                    // Against an end wall it is open to the living room: its wall would run out to the end wall.
                    bool atEnd = bedrooms < 2 && (endLow || endHigh);
                    if (atEnd || Roll(23, die) < 0.5f)
                    {
                        NoWall(AlongSpine(near, A(k0), A(k1)));
                    }
                    else
                    {
                        SideDoor(band, A(S(span - kitchen)), service, RoomDoor);
                    }
                }

                plan.Flats.Add(new PlannedFlat(first, plan.Rooms.Count - first, bedrooms));
            }

            /// <summary>
            /// A hotel's guest room, columns <paramref name="c0"/> to <paramref name="c1"/> of a band: a bedroom out at the windows, which
            /// comes down to the corridor as the room's own entry, and beside that entry its bathroom. At a band's end the entry is the
            /// part against the end wall, so the wall over the bathroom stops short of it (it would meet the end wall in a window).
            /// </summary>
            private void LayHotelRoom(FloorPlan plan, int b, int c0, int c1)
            {
                Band band = _bands[b];
                int flat = plan.Flats.Count;
                float a0 = U(c0), a1 = U(c1), width = a1 - a0, depth = band.Depth;
                float service = ServiceDepth;
                if (depth - service < WindowRoomDepth)
                {
                    service = Mathf.Max(depth - WindowRoomDepth, depth * 0.5f);
                }
                bool mirror = c1 == _nu || c0 != 0 && Roll(22, b * 64 + c0) < 0.5f;
                float A(float t) => mirror ? a1 - t : a0 + t;
                float entry = Mathf.Max(GuestEntry, width - GuestBathroom);
                float near = band.At(service), far = band.At(depth), line = band.At(0.0f);

                int first = plan.Rooms.Count;
                int bedroom = AddRoom(plan, RoomType.Bedroom, flat, a0, a1, near, far);
                AddPart(plan, bedroom, Mathf.Min(A(0.0f), A(entry)), Mathf.Max(A(0.0f), A(entry)), line, near);
                FrontDoor(band, A(0.0f), A(entry), line);
                AddRoom(plan, RoomType.Bathroom, flat, Mathf.Min(A(entry), A(width)), Mathf.Max(A(entry), A(width)), line, near);
                SideDoor(band, A(entry), service, SmallDoor);
                plan.Flats.Add(new PlannedFlat(first, plan.Rooms.Count - first, 1));
            }

            /// <summary>A guest room's entry is at least this wide, and its bathroom this wide where the room is wide enough for both.</summary>
            private const float GuestEntry = 2.0f, GuestBathroom = 3.0f;

            /// <summary>
            /// The one flat of a band too short for a strip of small rooms: a bathroom the band's whole depth at one end (its wall on a
            /// column line of the long wall) and one room, which the front door opens into.
            /// </summary>
            private void LayOneRoomFlat(FloorPlan plan, in Band band, int flat, int c0, int c1)
            {
                int split = ColumnsFor(c0, SmallBathroom - 0.2f);
                if (split < 0 || split >= c1)
                {
                    split = c0 + 1;
                }
                float line = band.At(0.0f), far = band.At(band.Depth), wall = U(split);
                int first = plan.Rooms.Count;
                AddRoom(plan, RoomType.Bathroom, flat, U(c0), wall, line, far);
                AddRoom(plan, RoomType.LivingRoom, flat, wall, U(c1), line, far);
                FrontDoor(band, wall, U(c1), line);
                Door(AcrossSpine(wall, band.At(band.Depth * 0.5f - SmallDoor * 0.5f), band.At(band.Depth * 0.5f + SmallDoor * 0.5f)));
                plan.Flats.Add(new PlannedFlat(first, 2, 0));
            }

            /// <summary>
            /// What a second bedroom has of the strip of small rooms, from <paramref name="t0"/> to <paramref name="t1"/>: against an end
            /// wall, all of it (the bedroom is the band's whole depth); else its own bathroom, a closet, both with the bedroom reaching down
            /// between, or all of it.
            /// </summary>
            private void UnderSecondBedroom(int bedroom, float t0, float t1, bool atEnd, int die, System.Action<int, float, float> leg,
                System.Action<RoomType, float, float> offBedroom)
            {
                float roll = Roll(24, die);
                float room = t1 - t0;
                if (atEnd || roll < 0.2f)
                {
                    leg(bedroom, t0, t1);
                }
                else if (roll < 0.45f)
                {
                    offBedroom(RoomType.Bathroom, t0, t1);
                }
                else if (roll < 0.65f)
                {
                    offBedroom(RoomType.Closet, t0, t1);
                }
                else if (room >= SmallBathroom + MinLeg)
                {
                    bool closet = roll < 0.8f;
                    float small = closet ? Mathf.Min(ClosetWidth, room - MinLeg) : SmallBathroom;
                    offBedroom(closet ? RoomType.Closet : RoomType.Bathroom, t0, t0 + small);
                    leg(bedroom, t0 + small, t1);
                }
                else
                {
                    offBedroom(RoomType.Closet, t0, t1);
                }
            }

            /// <summary>
            /// The flat's front door, in the hall's stretch of the corridor's wall: in the middle of it, or as near the middle as the
            /// corridor reaches (a lift across the corridor's end, or the ground floor's lobby, faces the last flat's wall).
            /// </summary>
            private void FrontDoor(in Band band, float hallA, float hallB, float line)
            {
                float lo = Mathf.Max(Mathf.Min(hallA, hallB), _corridorFrom[band.Spine]) + 0.2f;
                float hi = Mathf.Min(Mathf.Max(hallA, hallB), _corridorTo[band.Spine]) - 0.2f;
                float half = Mathf.Min(FlatDoor, hi - lo) * 0.5f;
                float mid = Mathf.Clamp((hallA + hallB) * 0.5f, lo + half, hi - half);
                Door(AlongSpine(line, mid - half, mid + half));
            }

            /// <summary>A bedroom's door from the living room: in the wall between them at <paramref name="a"/>, just past the strip of small rooms.</summary>
            private void BedroomDoor(in Band band, float a, float service)
            {
                Door(AcrossSpine(a, band.At(service + 0.4f), band.At(service + 0.4f + RoomDoor)));
            }

            /// <summary>A door in a wall across the strip of small rooms, at <paramref name="a"/>, in the middle of the strip's depth.</summary>
            private void SideDoor(in Band band, float a, float service, float doorWidth)
            {
                float half = Mathf.Min(doorWidth, service - 0.5f) * 0.5f;
                Door(AcrossSpine(a, band.At(service * 0.5f - half), band.At(service * 0.5f + half)));
            }
        }
    }
}
