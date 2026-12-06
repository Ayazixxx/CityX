using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    public static partial class ApartmentLayout
    {
        private enum Slot : byte
        {
            Free,
            Stair,
            Lift,
            Link,

            /// <summary>The ground floor's entrance hall and the mail room beside it: flats on every other floor.</summary>
            Hall,
            Mail,

            /// <summary>The ground floor's lobby along the front wall: flats on every other floor.</summary>
            Lobby,
        }

        private enum Storey
        {
            Ground,
            Typical,
            Top,
        }

        /// <summary>A strip of rooms beside a corridor: across the spine from <see cref="V0"/> to <see cref="V1"/>.</summary>
        private struct Band
        {
            public float V0, V1;
            public int Spine;

            /// <summary>Its corridor runs along its V0 side (the band reaches away toward +v).</summary>
            public bool CorridorLow;

            public float Depth => V1 - V0;

            /// <summary>Across the spine, <paramref name="d"/> metres into the band from its corridor's line.</summary>
            public float At(float d) => CorridorLow ? V0 + d : V1 - d;
        }

        private struct Spine
        {
            public float V0, V1;
        }

        /// <summary>What is left behind the stairwell or the lift, out to the band's far side: a room for the flat next door, if it has one to open off.</summary>
        private struct Remainder
        {
            public int Band;
            public float A0, A1, Back;
        }

        /// <summary>
        /// One throw of the dice for one building. Everything here is in the spine's own frame: u along the spines, v across them (x and z, or
        /// z and x: <see cref="_alongX"/>), and inside a band a along the spine and d in from the corridor.
        /// </summary>
        private sealed partial class Builder
        {
            private readonly Input _in;
            private readonly int _attempt;
            private readonly ulong _seed;

            private readonly bool _alongX;
            private readonly float _hu, _hv, _outerHu;
            private readonly int _nu, _nv;
            private readonly float _su, _sv;
            private readonly float _outerHv;

            private readonly List<Band> _bands = new List<Band>();
            private readonly List<Spine> _spines = new List<Spine>();
            private Slot[][] _slots;

            /// <summary>How far each spine's corridor runs on the storey being laid (short of a lift across its end, of the lobby).</summary>
            private float[] _corridorFrom, _corridorTo;
            private int[] _corridorRoom;

            // The ground floor's way in.
            private int _hallBand = -1, _hallC0, _hallC1, _mailC0, _mailC1;
            private int _lobbyColumns;

            // The stairwell.
            private int _stairBand = -1, _stairC0, _stairC1;
            private bool _stairDeep, _stairFlushLow;

            /// <summary>The stairwell lies along the outer wall at its band's far side, not along the corridor (out from under what stands on the roof).</summary>
            private bool _stairFar;

            // The lift: in a band, or across the end of a corridor.
            private bool _lift, _liftAtEnd, _liftEndHigh, _liftFlushLow;
            private int _liftBand, _liftC0, _liftC1, _liftSpine;

            private readonly List<PlannedSpan> _doors = new List<PlannedSpan>();
            private readonly List<PlannedSpan> _open = new List<PlannedSpan>();
            private readonly List<PlannedSpan> _selfWalled = new List<PlannedSpan>();
            private readonly List<Remainder> _remainders = new List<Remainder>();
            private readonly Result _result = new Result();

            /// <summary>The floor has no room for a corridor and a band of flats at all: no other throw will find one.</summary>
            public bool TooSmall { get; private set; }

            public Builder(in Input input, int attempt)
            {
                _in = input;
                _attempt = attempt;
                _seed = unchecked((ulong)(uint)input.Seed);
                float wall = BuildingInterior.WallThickness;
                bool square = Mathf.Abs(input.Width - input.Depth) < 0.15f * Mathf.Max(input.Width, input.Depth);
                _alongX = square ? Roll(0) < 0.5f : input.Width > input.Depth;
                _outerHu = (_alongX ? input.Width : input.Depth) * 0.5f;
                _outerHv = (_alongX ? input.Depth : input.Width) * 0.5f;
                _hu = _outerHu - wall;
                _hv = _outerHv - wall;
                _nu = Mathf.Max(1, _alongX ? input.ColumnsX : input.ColumnsZ);
                _nv = Mathf.Max(1, _alongX ? input.ColumnsZ : input.ColumnsX);
                _su = 2.0f * _outerHu / _nu;
                _sv = 2.0f * _outerHv / _nv;
            }

            /// <summary>A die of this throw: <paramref name="what"/> names it, <paramref name="index"/> tells one use of it from the next.</summary>
            private float Roll(int what, int index = 0)
            {
                return (float)WorldHash.Unit01(what + _attempt * 4096, index, Salt, _seed);
            }

            /// <summary>Column line <paramref name="i"/> along the spine (the two ends are the inside faces of the end walls).</summary>
            private float U(int i) => i <= 0 ? -_hu : i >= _nu ? _hu : -_outerHu + i * _su;

            private float V(int j) => j <= 0 ? -_hv : j >= _nv ? _hv : -_outerHv + j * _sv;

            /// <summary>
            /// The first column line of the end walls at least <paramref name="d"/> into a band from its corridor: a wall along the spines
            /// that may run out to an end wall stands there, not <paramref name="d"/> in.
            /// </summary>
            private float OnLine(float d) => Mathf.Ceil((d - 0.001f) / _sv) * _sv;

            /// <summary>Whether a slot of a band would leave free columns beside it too narrow for a flat.</summary>
            private bool LeavesTooLittle(int band, int c0, int c1)
            {
                int low = c0, high = c1;
                while (low > 0 && _slots[band][low - 1] == Slot.Free)
                {
                    low--;
                }
                while (high < _nu && _slots[band][high] == Slot.Free)
                {
                    high++;
                }
                return low < c0 && U(c0) - U(low) < MinFlat || high > c1 && U(high) - U(c1) < MinFlat;
            }

            /// <summary>The fewest columns from <paramref name="from"/> on that span <paramref name="metres"/>, or -1 past the end.</summary>
            private int ColumnsFor(int from, float metres)
            {
                for (int to = from + 1; to <= _nu; to++)
                {
                    if (U(to) - U(from) >= metres - 0.001f)
                    {
                        return to;
                    }
                }
                return -1;
            }

            public Result Build()
            {
                if (!LayStrips())
                {
                    TooSmall = true;
                    return null;
                }
                _slots = new Slot[_bands.Count][];
                _corridorFrom = new float[_spines.Count];
                _corridorTo = new float[_spines.Count];
                _corridorRoom = new int[_spines.Count];
                for (int b = 0; b < _bands.Count; b++)
                {
                    _slots[b] = new Slot[_nu];
                }
                ReserveEntrance();
                if (!ReserveLinks() || _in.Stair && !PlaceStair() || _in.Lift && !PlaceLift())
                {
                    return null;
                }
                PickEntranceKind();

                _result.Typical = Lay(Storey.Typical);
                // A floor with nothing on it to go to (no flat; on an office floor, no room to work in; in a shed, no hall) is no plan.
                bool used = FloorProgrammes.IsHomes(_in.Programme)
                    ? _result.Typical.Flats.Count > 0
                    : _result.Typical.Rooms.Exists(room => FloorProgrammes.IsWorkRoom(_in.Programme, room.Type));
                // A block drawn with balconies has a home against that wall on its floors: one with only its stairs and store rooms there
                // would have balconies nobody walks out onto.
                used &= !_in.Balconies || _result.Typical.Balconies.Count > 0;
                if (!used)
                {
                    return null;
                }
                _result.Ground = Lay(Storey.Ground);
                _result.Top = Lay(Storey.Top);
                return FloorWalls.Reaches(_result.Ground) && FloorWalls.Reaches(_result.Typical) && FloorWalls.Reaches(_result.Top) ? _result : null;
            }

            // ---- strips ----

            /// <summary>The corridors and the bands beside them, across the floor. False where not even one corridor with one band fits.</summary>
            private bool LayStrips()
            {
                int corridor = Mathf.Max(1, Mathf.CeilToInt(MinCorridor / _sv - 0.001f));
                float stairDeep = _in.StairLength + 2.0f * BuildingStairs.CoreWall;
                float doorHalf = _in.EntranceWidth * 0.5f + 0.15f;

                // One spine with a band either side, where both bands are deep enough.
                int best = -1;
                float bestScore = float.MinValue;
                for (int c = 1; c + corridor < _nv; c++)
                {
                    float low = V(c) - V(0), high = V(_nv) - V(c + corridor);
                    if (low < MinBand || high < MinBand || Mathf.Max(low, high) > MaxBand)
                    {
                        continue;
                    }
                    float score = -Mathf.Abs(low - high) * 0.25f + Roll(1, c) * 2.0f;
                    // A corridor the street door opens straight into (the spines run away from the street).
                    if (!_alongX && V(c) <= -doorHalf && V(c + corridor) >= doorHalf)
                    {
                        score += 6.0f;
                    }
                    // A band the stairwell stands in end on, and not the balconies' one.
                    bool highFits = high >= stairDeep, lowFits = low >= stairDeep && !(_alongX && _in.Balconies);
                    if (_in.Stair && (highFits || lowFits))
                    {
                        score += 3.0f;
                    }
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = c;
                    }
                }
                if (best >= 0)
                {
                    AddBand(V(0), V(best), 0, false);
                    _spines.Add(new Spine { V0 = V(best), V1 = V(best + corridor) });
                    AddBand(V(best + corridor), V(_nv), 0, true);
                    return true;
                }

                // Several spines, where one would leave its bands too deep.
                for (int n = 2; n <= 12; n++)
                {
                    int rooms = _nv - n * corridor;
                    int each = rooms / (2 * n);
                    if (each < 1 || each * _sv - BuildingInterior.WallThickness < MinBand)
                    {
                        break;
                    }
                    // More spines while the bands are deeper than wanted and could still be made of fewer columns.
                    if (each > 1 && each * _sv > ManySpinesBand && n < 12)
                    {
                        continue;
                    }
                    int spare = rooms - each * 2 * n;
                    var columns = new int[2 * n];
                    for (int i = 0; i < 2 * n; i++)
                    {
                        columns[i] = each;
                    }
                    // What is left over goes to the bands with windows first, then inward.
                    for (int i = 0; spare > 0; i++, spare--)
                    {
                        int k = i % (2 * n);
                        columns[k % 2 == 0 ? k / 2 : 2 * n - 1 - k / 2]++;
                    }
                    int at = 0;
                    for (int s = 0; s < n; s++)
                    {
                        AddBand(V(at), V(at + columns[2 * s]), s, false);
                        at += columns[2 * s];
                        _spines.Add(new Spine { V0 = V(at), V1 = V(at + corridor) });
                        at += corridor;
                        AddBand(V(at), V(at + columns[2 * s + 1]), s, true);
                        at += columns[2 * s + 1];
                    }
                    return true;
                }

                // One band with its corridor along an outer wall. Balconies are the band's: then the corridor is on the street side.
                int alongWall = Mathf.CeilToInt((MinCorridor + BuildingInterior.WallThickness) / _sv - 0.001f);
                if (alongWall >= _nv || V(_nv) - V(alongWall) < MinBand)
                {
                    return false;
                }
                bool corridorHigh = _alongX && _in.Balconies || Roll(2) < 0.5f;
                if (corridorHigh)
                {
                    AddBand(V(0), V(_nv - alongWall), 0, false);
                    _spines.Add(new Spine { V0 = V(_nv - alongWall), V1 = V(_nv) });
                }
                else
                {
                    _spines.Add(new Spine { V0 = V(0), V1 = V(alongWall) });
                    AddBand(V(alongWall), V(_nv), 0, true);
                }
                return true;
            }

            private void AddBand(float v0, float v1, int spine, bool corridorLow)
            {
                _bands.Add(new Band { V0 = v0, V1 = v1, Spine = spine, CorridorLow = corridorLow });
            }

            /// <summary>The band's far side is the back wall, where the balconies are (spines along x), or its low end is (spines along z).</summary>
            private bool OnBalconies(int band, int c0)
            {
                if (!_in.Balconies)
                {
                    return false;
                }
                return _alongX ? !_bands[band].CorridorLow && _bands[band].V0 <= -_hv + 0.001f : c0 == 0;
            }

            // ---- the ground floor's way in ----

            /// <summary>
            /// The street door is in the middle of the front wall (+z). Spines along x: a hall through the front band to its corridor (none where
            /// the corridor itself runs along the front wall). Spines along z: a corridor that ends at the door, or a lobby along the front wall
            /// that every corridor ends in.
            /// </summary>
            private void ReserveEntrance()
            {
                if (_alongX)
                {
                    int front = _bands.Count - 1;
                    if (_bands[front].V1 < _hv - 0.001f)
                    {
                        return;   // the corridor is along the front wall
                    }
                    float half = _in.EntranceWidth * 0.5f + HallBesideDoor;
                    _hallBand = front;
                    _hallC0 = Mathf.Clamp(Mathf.FloorToInt((_outerHu - half) / _su + 0.001f), 0, _nu - 1);
                    _hallC1 = Mathf.Clamp(Mathf.CeilToInt((_outerHu + half) / _su - 0.001f), _hallC0 + 1, _nu);
                    for (int c = _hallC0; c < _hallC1; c++)
                    {
                        _slots[front][c] = Slot.Hall;
                    }
                    return;
                }
                float doorHalf = _in.EntranceWidth * 0.5f + 0.15f;
                foreach (Spine spine in _spines)
                {
                    if (spine.V0 <= -doorHalf && spine.V1 >= doorHalf)
                    {
                        return;   // the door opens into the end of a corridor
                    }
                }
                _lobbyColumns = 1;
                while (_lobbyColumns < _nu - 1 && U(_nu) - U(_nu - _lobbyColumns) < LobbyDepth)
                {
                    _lobbyColumns++;
                }
                for (int b = 0; b < _bands.Count; b++)
                {
                    for (int c = _nu - _lobbyColumns; c < _nu; c++)
                    {
                        _slots[b][c] = Slot.Lobby;
                    }
                }
            }

            /// <summary>The street door opens into the end of a corridor (spines along z, no lobby): that end is the entrance on every floor's plan.</summary>
            private bool DoorAtCorridorEnd => !_alongX && _lobbyColumns == 0;

            private void PickEntranceKind()
            {
                if (!FloorProgrammes.HasMailboxes(_in.Programme))
                {
                    _result.Entrance = EntranceKind.Plain;   // an office's post, and a hotel's, goes to its reception
                    return;
                }
                float roll = Roll(3);
                _result.Entrance = roll < 0.3f ? EntranceKind.Plain : roll < 0.5f ? EntranceKind.SingleMailbox : roll < 0.8f ? EntranceKind.MailboxesOnWall
                    : EntranceKind.MailRoom;
                if (_result.Entrance != EntranceKind.MailRoom)
                {
                    return;
                }
                // A mail room is a room beside the hall, on the ground floor only: where the hall has free floor beside it.
                if (_hallBand >= 0)
                {
                    bool high = Roll(4) < 0.5f;
                    for (int side = 0; side < 2; side++, high = !high)
                    {
                        int c0 = high ? _hallC1 : -1, c1 = -1;
                        if (high)
                        {
                            c1 = ColumnsFor(c0, MailRoomWidth);
                        }
                        else
                        {
                            for (int c = _hallC0 - 1; c >= 0 && c1 < 0; c--)
                            {
                                if (U(_hallC0) - U(c) >= MailRoomWidth - 0.001f)
                                {
                                    c0 = c;
                                    c1 = _hallC0;
                                }
                            }
                        }
                        if (c0 >= 0 && c1 > c0 && AllFree(_hallBand, c0, c1))
                        {
                            _mailC0 = c0;
                            _mailC1 = c1;
                            for (int c = c0; c < c1; c++)
                            {
                                _slots[_hallBand][c] = Slot.Mail;
                            }
                            return;
                        }
                    }
                }
                _result.Entrance = EntranceKind.MailboxesOnWall;
            }

            private const float MailRoomWidth = 2.8f;

            /// <summary>How far in from the street wall a mail room reaches; behind it the same columns are a store off the corridor.</summary>
            private const float MailRoomDepth = 4.4f;

            private bool AllFree(int band, int c0, int c1)
            {
                if (c0 < 0 || c1 > _nu || c1 <= c0)
                {
                    return false;
                }
                for (int c = c0; c < c1; c++)
                {
                    if (_slots[band][c] != Slot.Free)
                    {
                        return false;
                    }
                }
                return true;
            }

            // ---- what stands in the same place on every floor ----

            /// <summary>A way through the two bands between each pair of neighbouring spines (two on a long floor).</summary>
            private bool ReserveLinks()
            {
                int width = 1;
                while (width < _nu && U(_nu / 2 + width) - U(_nu / 2) < MinCorridor)
                {
                    width++;
                }
                int count = 2.0f * _hu >= TwoLinksFrom ? 2 : 1;
                for (int s = 0; s + 1 < _spines.Count; s++)
                {
                    for (int k = 0; k < count; k++)
                    {
                        float share = count == 1 ? Mathf.Lerp(0.35f, 0.65f, Roll(5, s)) : Mathf.Lerp(0.2f, 0.3f, Roll(5, s * 2 + k)) + 0.5f * k;
                        int c0 = Mathf.Clamp(Mathf.RoundToInt(share * _nu - width * 0.5f), 1, _nu - _lobbyColumns - width - 1);
                        int low = 2 * s + 1, high = 2 * s + 2;
                        if (c0 < 1 || !AllFree(low, c0, c0 + width) || !AllFree(high, c0, c0 + width))
                        {
                            return false;
                        }
                        for (int c = c0; c < c0 + width; c++)
                        {
                            _slots[low][c] = Slot.Link;
                            _slots[high][c] = Slot.Link;
                        }
                    }
                }
                return true;
            }

            /// <summary>
            /// The stairwell: end on to its corridor in a band deep enough for it, along the corridor with a recess for its doorway in a
            /// shallower one. Anywhere along any band, by the dice: seldom in the balconies' band.
            /// </summary>
            private bool PlaceStair()
            {
                float deep = _in.StairLength + 2.0f * BuildingStairs.CoreWall;
                float across = _in.StairWidth + 2.0f * BuildingStairs.CoreWall;
                float total = 0.0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    float pick = pass == 1 ? Roll(6) * total : 0.0f;
                    float cursor = 0.0f;
                    for (int b = 0; b < _bands.Count; b++)
                    {
                        bool endOn = _bands[b].Depth >= deep;
                        float need = endOn ? across : deep + StairRecess;
                        for (int c0 = 0; c0 < _nu; c0++)
                        {
                            int c1 = ColumnsFor(c0, need);
                            if (c1 < 0 || !AllFree(b, c0, c1))
                            {
                                continue;
                            }
                            // End on at the very end of a band, its far wall would meet the end wall between two columns: seldom.
                            bool atEnd = c0 == 0 || c1 == _nu;
                            // At the end of a band the stair keeps off the end wall (end on), or has its recess there (along the corridor);
                            // elsewhere it stands at whichever side of its slot is clear of what stands on the roof, else by the dice. Under
                            // that, its top flight could not come out: only where nowhere else will do.
                            bool flushLow = c0 == 0 ? false : c1 == _nu || Roll(7, b * 64 + c0) < 0.5f;
                            bool covered = UnderTheRoofVolume(b, c0, c1, endOn, flushLow);
                            if (covered && !atEnd && !UnderTheRoofVolume(b, c0, c1, endOn, !flushLow))
                            {
                                flushLow = !flushLow;
                                covered = false;
                            }
                            float weight = (endOn ? 4.0f : 1.0f) * (OnBalconies(b, c0) ? 0.1f : 1.0f) * (LeavesTooLittle(b, c0, c1) ? 0.15f : 1.0f)
                                * (endOn && atEnd ? 0.02f : 1.0f) * (covered ? 0.001f : 1.0f);
                            cursor += weight;
                            if (pass == 0)
                            {
                                total += weight;
                            }
                            else if (pick < cursor)
                            {
                                TakeStairSlot(b, c0, c1, endOn, flushLow, false);
                                return true;
                            }
                        }
                        // Under a volume on the roof (a tower on its podium) the open roof is the strip round it: the stairwell along the
                        // outer wall there, with the way to it from the corridor across the band, comes out on it.
                        if (!CanStandAtTheFarSide(b))
                        {
                            continue;
                        }
                        for (int c0 = 0; c0 < _nu; c0++)
                        {
                            int c1 = ColumnsFor(c0, deep + StairRecess);
                            if (c1 < 0 || !AllFree(b, c0, c1))
                            {
                                continue;
                            }
                            for (int flush = 0; flush < 2; flush++)
                            {
                                bool flushLow = flush == 0;
                                if (UnderTheRoofVolume(b, c0, c1, false, flushLow, true))
                                {
                                    continue;
                                }
                                float weight = FarSideWeight * (OnBalconies(b, c0) ? 0.1f : 1.0f) * (LeavesTooLittle(b, c0, c1) ? 0.15f : 1.0f);
                                cursor += weight;
                                if (pass == 0)
                                {
                                    total += weight;
                                }
                                else if (pick < cursor)
                                {
                                    TakeStairSlot(b, c0, c1, false, flushLow, true);
                                    return true;
                                }
                            }
                        }
                    }
                    if (total <= 0.0f)
                    {
                        return false;
                    }
                }
                return false;
            }

            /// <summary>
            /// How likely the stairwell is to stand along the outer wall where it may, beside one place along the corridor: seldom
            /// where the corridor will do, and nearly always where every place along the corridor is under the volume on the roof.
            /// </summary>
            private const float FarSideWeight = 0.05f;

            private void TakeStairSlot(int b, int c0, int c1, bool endOn, bool flushLow, bool far)
            {
                _stairBand = b;
                _stairC0 = c0;
                _stairC1 = c1;
                _stairDeep = endOn;
                _stairFlushLow = flushLow;
                _stairFar = far;
                for (int c = c0; c < c1; c++)
                {
                    _slots[b][c] = Slot.Stair;
                }
            }

            /// <summary>
            /// Whether the stairwell may lie along the far side of a band: under a volume on the roof only (elsewhere the corridor's
            /// side is where a stair belongs), in a band whose far side is an outer wall, deep enough for it and not the balconies'.
            /// </summary>
            private bool CanStandAtTheFarSide(int b)
            {
                Band band = _bands[b];
                float across = _in.StairWidth + 2.0f * BuildingStairs.CoreWall;
                bool outer = Mathf.Abs(band.At(band.Depth)) >= _hv - 0.01f;
                return _in.RoofObstacle.width > 0.0f && outer && band.Depth >= across && !(_in.Balconies && _alongX && band.At(band.Depth) < 0.0f);
            }

            /// <summary>The stairwell's own length of its slot: from its low side, or up to its high one.</summary>
            private void StairAlong(int c0, int c1, bool endOn, bool flushLow, out float s0, out float s1)
            {
                float along = (endOn ? _in.StairWidth : _in.StairLength) + 2.0f * BuildingStairs.CoreWall;
                s0 = flushLow ? U(c0) : U(c1) - along;
                s1 = s0 + along;
            }

            /// <summary>Whether a stairwell so placed would stand under the volume on the building's roof.</summary>
            private bool UnderTheRoofVolume(int band, int c0, int c1, bool endOn, bool flushLow, bool far = false)
            {
                if (_in.RoofObstacle.width <= 0.0f)
                {
                    return false;
                }
                StairAlong(c0, c1, endOn, flushLow, out float s0, out float s1);
                float into = (endOn ? _in.StairLength : _in.StairWidth) + 2.0f * BuildingStairs.CoreWall;
                float depth = _bands[band].Depth;
                return far
                    ? Box(s0, s1, _bands[band].At(depth - into), _bands[band].At(depth)).Overlaps(_in.RoofObstacle)
                    : Box(s0, s1, _bands[band].At(0.0f), _bands[band].At(into)).Overlaps(_in.RoofObstacle);
            }

            /// <summary>
            /// The lift: across the end of a corridor, or in a band. Often beside the stairwell or facing it across the corridor, as often
            /// somewhere else along the floor (owner, 2026-12-03: "stairwell's and elevators dont need to be beside eachother ... we want
            /// variation in the building layouts").
            /// </summary>
            private bool PlaceLift()
            {
                float total = 0.0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    float pick = pass == 1 ? Roll(8) * total : 0.0f;
                    float cursor = 0.0f;
                    for (int s = 0; s < _spines.Count; s++)
                    {
                        for (int end = 0; end < 2; end++)
                        {
                            bool high = end == 1;
                            if (_spines[s].V1 - _spines[s].V0 < LiftShaft - 0.01f)
                            {
                                continue;   // the corridor is narrower than a lift
                            }
                            // Not the end the street door or the lobby is at, nor across the stairwell's doorway, a hall or a link.
                            if (high && !_alongX || !EndIsFlats(s, high))
                            {
                                continue;
                            }
                            cursor += 2.0f;
                            if (pass == 0)
                            {
                                total += 2.0f;
                            }
                            else if (pick < cursor)
                            {
                                _lift = true;
                                _liftAtEnd = true;
                                _liftSpine = s;
                                _liftEndHigh = high;
                                return true;
                            }
                        }
                    }
                    for (int b = 0; b < _bands.Count; b++)
                    {
                        for (int c0 = 0; c0 < _nu; c0++)
                        {
                            int c1 = ColumnsFor(c0, LiftShaft);
                            if (c1 < 0 || !AllFree(b, c0, c1))
                            {
                                continue;
                            }
                            bool sameSpine = _stairBand >= 0 && _bands[b].Spine == _bands[_stairBand].Spine;
                            bool beside = b == _stairBand && (c1 == _stairC0 || c0 == _stairC1);
                            bool facing = sameSpine && b != _stairBand && c0 < _stairC1 && c1 > _stairC0;
                            float weight = (beside ? 6.0f : facing ? 4.0f : 0.35f) * (OnBalconies(b, c0) ? 0.1f : 1.0f)
                                * (LeavesTooLittle(b, c0, c1) ? 0.15f : 1.0f);
                            cursor += weight;
                            if (pass == 0)
                            {
                                total += weight;
                            }
                            else if (pick < cursor)
                            {
                                _lift = true;
                                _liftBand = b;
                                _liftC0 = c0;
                                _liftC1 = c1;
                                // Off the end wall at the end of a band; against the stairwell where it is beside it; else by the dice.
                                _liftFlushLow = c0 == 0 ? false : c1 == _nu || (beside ? c0 == _stairC1 : Roll(9) < 0.5f);
                                for (int c = c0; c < c1; c++)
                                {
                                    _slots[b][c] = Slot.Lift;
                                }
                                return true;
                            }
                        }
                    }
                    if (total <= 0.0f)
                    {
                        return false;
                    }
                }
                return false;
            }

            // ---- mapping to the building's frame ----

            private Rect Box(float u0, float u1, float v0, float v1)
            {
                float a = Mathf.Min(u0, u1), b = Mathf.Max(u0, u1), c = Mathf.Min(v0, v1), d = Mathf.Max(v0, v1);
                return _alongX ? Rect.MinMaxRect(a, c, b, d) : Rect.MinMaxRect(c, a, d, b);
            }

            private int AddRoom(FloorPlan plan, RoomType type, int flat, float u0, float u1, float v0, float v1)
            {
                plan.Rooms.Add(new PlannedRoom(Box(u0, u1, v0, v1), type, flat));
                return plan.Rooms.Count - 1;
            }

            /// <summary>One more rectangle for a room: the leg of an L.</summary>
            private void AddPart(FloorPlan plan, int room, float u0, float u1, float v0, float v1)
            {
                plan.Rooms[room] = plan.Rooms[room].With(Box(u0, u1, v0, v1));
            }

            /// <summary>A stretch of a line along the spines, at <paramref name="v"/>.</summary>
            private PlannedSpan AlongSpine(float v, float u0, float u1)
            {
                return new PlannedSpan(_alongX, v, Mathf.Min(u0, u1), Mathf.Max(u0, u1));
            }

            /// <summary>A stretch of a line across the spines, at <paramref name="u"/>.</summary>
            private PlannedSpan AcrossSpine(float u, float v0, float v1)
            {
                return new PlannedSpan(!_alongX, u, Mathf.Min(v0, v1), Mathf.Max(v0, v1));
            }

            private void Door(PlannedSpan span) => _doors.Add(span);

            private void NoWall(PlannedSpan span) => _open.Add(span);

            /// <summary>The side of a rectangle that faces along +u or -u, +v or -v, as BuildingStairs numbers them: 0 -x, 1 +x, 2 -z, 3 +z.</summary>
            private int Side(bool acrossSpine, bool positive)
            {
                bool x = acrossSpine != _alongX;   // an across-spine direction is z when the spines run along x
                return (x ? 0 : 2) + (positive ? 1 : 0);
            }

            // ---- one storey ----

            private FloorPlan Lay(Storey storey)
            {
                var plan = new FloorPlan();
                _doors.Clear();
                _open.Clear();
                _selfWalled.Clear();
                _remainders.Clear();
                _washroomLaid = _breakRoomLaid = _shedOfficeLaid = _shedSideRoomLaid = false;
                bool ground = storey == Storey.Ground;
                float lobbyFrom = ground && _lobbyColumns > 0 ? U(_nu - _lobbyColumns) : _hu;

                int stairRoom = -1;
                Vector2 outsideStairDoor = default;

                // The corridors, short of a lift across one's end and of the ground floor's lobby.
                for (int s = 0; s < _spines.Count; s++)
                {
                    Spine spine = _spines[s];
                    float u0 = -_hu, u1 = lobbyFrom;
                    if (_lift && _liftAtEnd && _liftSpine == s)
                    {
                        // Its front wall runs out to the side wall where the corridor is along one: on a column line.
                        float shaftU0 = _liftEndHigh ? U(_nu - EndShaftColumns()) : -_hu, shaftU1 = _liftEndHigh ? _hu : U(EndShaftColumns());
                        AddRoom(plan, RoomType.LiftShaft, -1, shaftU0, shaftU1, spine.V0, spine.V1);
                        float doorU = _liftEndHigh ? shaftU0 : shaftU1, mid = (spine.V0 + spine.V1) * 0.5f;
                        Door(AcrossSpine(doorU, mid - LiftDoor * 0.5f, mid + LiftDoor * 0.5f));
                        _result.HasLift = true;
                        _result.Lift = Box(shaftU0, shaftU1, spine.V0, spine.V1);
                        _result.LiftDoorSide = Side(false, !_liftEndHigh);
                        if (_liftEndHigh)
                        {
                            u1 = Mathf.Min(u1, shaftU0);
                        }
                        else
                        {
                            u0 = shaftU1;
                        }
                    }
                    _corridorRoom[s] = AddRoom(plan, RoomType.Corridor, -1, u0, u1, spine.V0, spine.V1);
                    _corridorFrom[s] = u0;
                    _corridorTo[s] = u1;
                    if (lobbyFrom < _hu)
                    {
                        NoWall(AcrossSpine(lobbyFrom, spine.V0, spine.V1));
                    }
                }
                if (lobbyFrom < _hu)
                {
                    AddRoom(plan, RoomType.EntranceHall, -1, lobbyFrom, _hu, -_hv, _hv);
                }

                // The links between spines: one room through both bands.
                for (int s = 0; s + 1 < _spines.Count; s++)
                {
                    Slot[] slots = _slots[2 * s + 1];
                    for (int c = 0; c < _nu; c++)
                    {
                        if (slots[c] != Slot.Link)
                        {
                            continue;
                        }
                        int end = c;
                        while (end < _nu && slots[end] == Slot.Link)
                        {
                            end++;
                        }
                        AddRoom(plan, RoomType.Corridor, -1, U(c), U(end), _spines[s].V1, _spines[s + 1].V0);
                        NoWall(AlongSpine(_spines[s].V1, U(c), U(end)));
                        NoWall(AlongSpine(_spines[s + 1].V0, U(c), U(end)));
                        c = end;
                    }
                }

                for (int b = 0; b < _bands.Count; b++)
                {
                    Band band = _bands[b];
                    if (b == _stairBand)
                    {
                        stairRoom = LayStair(plan, band, out outsideStairDoor);
                    }
                    if (_lift && !_liftAtEnd && b == _liftBand)
                    {
                        LayLift(plan, band);
                    }
                    if (ground && b == _hallBand)
                    {
                        LayHall(plan, band);
                    }
                    LayFlats(plan, b, storey);
                }
                LayRemainders(plan);
                ShortenCorridors(plan, ground, stairRoom >= 0, outsideStairDoor);

                FloorWalls.Build(plan, _doors, _open, _selfWalled, _alongX ? _hu : _hv, _alongX ? _hv : _hu);
                if (stairRoom >= 0)
                {
                    int outside = plan.RoomAt(outsideStairDoor);
                    if (outside >= 0)
                    {
                        plan.Links.Add(new Vector2Int(stairRoom, outside));
                    }
                }
                if (_in.Balconies && !ground)
                {
                    FloorWalls.Balconies(plan, _alongX ? _hv : _hu);
                }
                return plan;
            }

            // ---- a landing, not a corridor ----

            /// <summary>The least that is left of a corridor cut short, and the least and the most the cut takes past the door it begins at.</summary>
            private const float MinLanding = 3.2f, PastTheDoor = 0.3f, MostPastTheDoor = 2.8f;

            /// <summary>How near a corridor's new end may come to the next way off it.</summary>
            private const float ShortOfTheNext = 0.35f;

            /// <summary>
            /// THE END OF A CORRIDOR PAST ITS LAST DOOR IS NOBODY'S WAY TO ANYWHERE BUT THAT DOOR, so it is given to that flat: the corridor ends
            /// short of the end wall, in a wall with the flat's front door in it, and what lay beyond is the flat's own hallway, reaching
            /// from its front door past its rooms to the window at the end (owner, 2026-12-03, from plans of real flats: a hallway inside the
            /// bigger flats; flats round a landing rather than strung along a corridor). On a short floor, cut at both ends, the corridor is
            /// a landing in the middle with the stairs, the lift and a few front doors round it. More often the shorter the corridor is.
            ///
            /// Only where the last way off the corridor at that end is a flat's front door, and never past the next way off it (another
            /// flat's door, the stairwell's, a link, the entrance hall).
            /// </summary>
            private void ShortenCorridors(FloorPlan plan, bool ground, bool hasStair, Vector2 outsideStairDoor)
            {
                for (int s = 0; s < _spines.Count; s++)
                {
                    for (int end = 0; end < 2; end++)
                    {
                        // (On the ground floor of a building whose corridors run back from the street, the street door is in the
                        // corridor's front end.)
                        if (!(ground && !_alongX && end == 1))
                        {
                            ShortenCorridor(plan, s, end == 1, ground, hasStair, outsideStairDoor);
                        }
                    }
                }
            }

            private void ShortenCorridor(FloorPlan plan, int s, bool high, bool ground, bool hasStair, Vector2 outsideStairDoor)
            {
                Spine spine = _spines[s];
                float from = _corridorFrom[s], to = _corridorTo[s], length = to - from;
                // (A lift across this end, or the ground floor's lobby: the corridor does not reach the end wall.)
                if (high ? to < _hu - 0.01f : from > -_hu + 0.01f)
                {
                    return;
                }
                float chance = length < 26.0f ? 0.8f : length < 45.0f ? 0.5f : 0.25f;
                if (Roll(40 + (high ? 1 : 0), s) >= chance)
                {
                    return;
                }

                // Every way off the corridor, by how far from this end it begins and ends.
                bool Off(PlannedSpan span, out float near, out float far)
                {
                    near = far = 0.0f;
                    float u0, u1;
                    if (span.AlongX == _alongX)
                    {
                        if (Mathf.Abs(span.At - spine.V0) > 0.005f && Mathf.Abs(span.At - spine.V1) > 0.005f)
                        {
                            return false;
                        }
                        u0 = span.From;
                        u1 = span.To;
                    }
                    else
                    {
                        if (span.To <= spine.V0 + 0.005f || span.From >= spine.V1 - 0.005f)
                        {
                            return false;
                        }
                        u0 = u1 = span.At;
                    }
                    if (u1 < from - 0.005f || u0 > to + 0.005f)
                    {
                        return false;
                    }
                    near = high ? _hu - u1 : u0 + _hu;
                    far = high ? _hu - u0 : u1 + _hu;
                    return true;
                }

                int owner = -1;
                float ownerNear = float.MaxValue, ownerFar = 0.0f, next = length;
                for (int i = 0; i < _doors.Count; i++)
                {
                    if (Off(_doors[i], out float near, out float far))
                    {
                        if (near < ownerNear)
                        {
                            next = Mathf.Min(next, ownerNear);
                            owner = i;
                            ownerNear = near;
                            ownerFar = far;
                        }
                        else
                        {
                            next = Mathf.Min(next, near);
                        }
                    }
                }
                foreach (PlannedSpan open in _open)
                {
                    if (Off(open, out float near, out _)) next = Mathf.Min(next, near);
                }
                foreach (PlannedSpan wall in _selfWalled)
                {
                    if (Off(wall, out float near, out _)) next = Mathf.Min(next, near);
                }
                if (hasStair)
                {
                    // The floor before the stairwell's doorway stays the corridor's.
                    float u = _alongX ? outsideStairDoor.x : outsideStairDoor.y, v = _alongX ? outsideStairDoor.y : outsideStairDoor.x;
                    if (v > spine.V0 - 0.005f && v < spine.V1 + 0.005f)
                    {
                        next = Mathf.Min(next, (high ? _hu - u : u + _hu) - BuildingStairs.DoorLobby);
                    }
                }
                if (ground)
                {
                    // Nor the floor inside the street door, where that opens straight into the corridor (the middle of the front wall, +z).
                    float front = (_alongX ? _hv : _hu) - 0.3f;
                    float u = _alongX ? 0.0f : front, v = _alongX ? front : 0.0f;
                    if (v > spine.V0 - 0.005f && v < spine.V1 + 0.005f)
                    {
                        next = Mathf.Min(next, (high ? _hu - u : u + _hu) - (_in.EntranceWidth * 0.5f + 0.5f));
                    }
                }
                if (owner < 0 || next <= ownerNear || _doors[owner].AlongX != _alongX)
                {
                    return;   // the last way off is no door in the corridor's side
                }

                // The room inside that door: a flat's, or nothing is cut.
                PlannedSpan door = _doors[owner];
                float inside = Mathf.Abs(door.At - spine.V0) < 0.005f ? door.At - 0.3f : door.At + 0.3f;
                float middle = (door.From + door.To) * 0.5f;
                int room = plan.RoomAt(_alongX ? new Vector2(middle, inside) : new Vector2(inside, middle));
                if (room < 0 || plan.Rooms[room].Flat < 0)
                {
                    return;
                }
                float cut = Mathf.Min(next - ShortOfTheNext, ownerFar + PastTheDoor + Roll(42 + (high ? 1 : 0), s) * (MostPastTheDoor - PastTheDoor));
                if (spine.V0 < -_hv + 0.01f || spine.V1 > _hv - 0.01f)
                {
                    // A corridor along an outer wall: its new end wall runs out to that wall, so it stands on a column line of it, the
                    // last one before the next way off.
                    int line = -1;
                    for (int c = 1; c < _nu; c++)
                    {
                        float at = high ? _hu - U(c) : U(c) + _hu;
                        if (at >= ownerFar + PastTheDoor - 0.05f && at <= next - ShortOfTheNext && (line < 0 || Mathf.Abs(at - cut) < Mathf.Abs((high ? _hu - U(line) : U(line) + _hu) - cut)))
                        {
                            line = c;
                        }
                    }
                    if (line < 0)
                    {
                        return;
                    }
                    cut = high ? _hu - U(line) : U(line) + _hu;
                }
                if (cut < ownerFar + PastTheDoor - 0.05f || length - cut < MinLanding)
                {
                    return;
                }

                float cutU = high ? _hu - cut : -_hu + cut;
                AddPart(plan, room, high ? cutU : -_hu, high ? _hu : cutU, spine.V0, spine.V1);
                if (high)
                {
                    to = cutU;
                }
                else
                {
                    from = cutU;
                }
                plan.Rooms[_corridorRoom[s]] = new PlannedRoom(Box(from, to, spine.V0, spine.V1), RoomType.Corridor, -1);
                _corridorFrom[s] = from;
                _corridorTo[s] = to;
                // Its front door moves to the corridor's new end; where it was is the open way from the hallway into the flat.
                _doors.RemoveAt(owner);
                float across = (spine.V0 + spine.V1) * 0.5f;
                Door(AcrossSpine(cutU, across - FlatDoor * 0.5f, across + FlatDoor * 0.5f));
            }

            /// <summary>Whether only flats face the end of a corridor where a lift across it would stand.</summary>
            private bool EndIsFlats(int spine, bool high)
            {
                int columns = EndShaftColumns();
                for (int b = 0; b < _bands.Count; b++)
                {
                    if (_bands[b].Spine == spine && !AllFree(b, high ? _nu - columns : 0, high ? _nu : columns))
                    {
                        return false;
                    }
                }
                return true;
            }

            /// <summary>How many columns a lift across the end of a corridor takes.</summary>
            private int EndShaftColumns()
            {
                int columns = 1;
                while (columns < _nu - 1 && U(columns) - U(0) < LiftShaft)
                {
                    columns++;
                }
                return columns;
            }

            /// <summary>The stairwell in its slot, and what its slot leaves over. Returns its room, and a point just outside its doorway.</summary>
            private int LayStair(FloorPlan plan, in Band band, out Vector2 outsideDoor)
            {
                float a0 = U(_stairC0), a1 = U(_stairC1);
                float length = _in.StairLength + 2.0f * BuildingStairs.CoreWall, width = _in.StairWidth + 2.0f * BuildingStairs.CoreWall;
                float t = BuildingStairs.CoreWall;
                int room;
                StairAlong(_stairC0, _stairC1, _stairDeep, _stairFlushLow, out float s0, out float s1);
                if (_stairDeep)
                {
                    room = AddRoom(plan, RoomType.Stairwell, -1, s0, s1, band.At(0.0f), band.At(length));
                    _result.Stair = Box(s0 + t, s1 - t, band.At(t), band.At(length - t));
                    _result.StairDoorSide = Side(true, !band.CorridorLow);
                    Rect at = Box((s0 + s1) * 0.5f, (s0 + s1) * 0.5f, band.At(-0.6f), band.At(-0.6f));
                    outsideDoor = at.center;
                    _remainders.Add(new Remainder { Band = _stairBand, A0 = a0, A1 = a1, Back = Mathf.Min(OnLine(length), band.Depth) });
                }
                else if (_stairFar)
                {
                    // Along the outer wall, its doorway in the end that faces the way across the band from the corridor.
                    float r0 = _stairFlushLow ? s1 : a0, r1 = _stairFlushLow ? a1 : s0;
                    float inner = band.Depth - width;
                    room = AddRoom(plan, RoomType.Stairwell, -1, s0, s1, band.At(inner), band.At(band.Depth));
                    _result.Stair = Box(s0 + t, s1 - t, band.At(inner + t), band.At(band.Depth - t));
                    _result.StairDoorSide = Side(false, _stairFlushLow);
                    AddRoom(plan, RoomType.Corridor, -1, r0, r1, band.At(0.0f), band.At(band.Depth));
                    NoWall(AlongSpine(band.At(0.0f), r0, r1));
                    float doorU = _stairFlushLow ? s1 + 0.6f : s0 - 0.6f;
                    outsideDoor = Box(doorU, doorU, band.At(inner + width * 0.5f), band.At(inner + width * 0.5f)).center;
                    // Between the corridor and the stair: a store off the corridor, or where it is shallow a nook of the corridor.
                    if (inner >= MinStoreDepth)
                    {
                        AddRoom(plan, RoomType.Storage, -1, s0, s1, band.At(0.0f), band.At(inner));
                        CorridorDoor(band, s0, s1, band.At(0.0f), RoomDoor);
                    }
                    else if (inner >= MinNook)
                    {
                        AddRoom(plan, RoomType.Corridor, -1, s0, s1, band.At(0.0f), band.At(inner));
                        NoWall(AlongSpine(band.At(0.0f), s0, s1));
                        NoWall(AcrossSpine(_stairFlushLow ? s1 : s0, band.At(0.0f), band.At(inner)));
                    }
                }
                else
                {
                    // Along the corridor, its doorway in the end that faces the recess.
                    float r0 = _stairFlushLow ? s1 : a0, r1 = _stairFlushLow ? a1 : s0;
                    room = AddRoom(plan, RoomType.Stairwell, -1, s0, s1, band.At(0.0f), band.At(width));
                    _result.Stair = Box(s0 + t, s1 - t, band.At(t), band.At(width - t));
                    _result.StairDoorSide = Side(false, _stairFlushLow);
                    // The recess reaches a column line of the end walls, so the store behind (which may run out to one) starts on it.
                    float recess = Mathf.Min(OnLine(width), band.Depth);
                    if (band.Depth - recess < MinStoreDepth)
                    {
                        // No room for a store: the recess has the windows, and so has a nook behind the stair, open to it.
                        recess = band.Depth;
                        if (band.Depth - width >= MinNook)
                        {
                            AddRoom(plan, RoomType.Corridor, -1, s0, s1, band.At(width), band.At(band.Depth));
                            NoWall(AcrossSpine(_stairFlushLow ? s1 : s0, band.At(width), band.At(band.Depth)));
                        }
                    }
                    AddRoom(plan, RoomType.Corridor, -1, r0, r1, band.At(0.0f), band.At(recess));
                    NoWall(AlongSpine(band.At(0.0f), r0, r1));
                    float doorU = _stairFlushLow ? s1 + 0.6f : s0 - 0.6f;
                    outsideDoor = Box(doorU, doorU, band.At(width * 0.5f), band.At(width * 0.5f)).center;
                    if (band.Depth - recess >= MinStoreDepth)
                    {
                        AddRoom(plan, RoomType.Storage, -1, a0, a1, band.At(recess), band.At(band.Depth));
                        float mid = (r0 + r1) * 0.5f, half = Mathf.Min(RoomDoor, r1 - r0 - 0.5f) * 0.5f;
                        Door(AlongSpine(band.At(recess), mid - half, mid + half));
                    }
                }
                _result.HasStair = true;
                Rect shaft = plan.Rooms[room].Area;
                _selfWalled.Add(new PlannedSpan(true, shaft.yMin, shaft.xMin, shaft.xMax));
                _selfWalled.Add(new PlannedSpan(true, shaft.yMax, shaft.xMin, shaft.xMax));
                _selfWalled.Add(new PlannedSpan(false, shaft.xMin, shaft.yMin, shaft.yMax));
                _selfWalled.Add(new PlannedSpan(false, shaft.xMax, shaft.yMin, shaft.yMax));
                return room;
            }

            /// <summary>The shallowest and the narrowest a store room is; a smaller leftover is closed off as a duct.</summary>
            private const float MinStoreDepth = 2.4f;

            private const float MinStoreWidth = 2.2f;

            /// <summary>The shallowest the floor behind a stairwell is to be left open as a nook; shallower, it is closed off.</summary>
            private const float MinNook = 1.2f;

            /// <summary>A lift's shaft reaches back to the column line behind it where that is this near.</summary>
            private const float ShaftToLine = 0.5f;

            private void LayLift(FloorPlan plan, in Band band)
            {
                float a0 = U(_liftC0), a1 = U(_liftC1);
                float s0 = _liftFlushLow ? a0 : a1 - LiftShaft, s1 = s0 + LiftShaft;
                float back = Mathf.Min(OnLine(LiftShaft), band.Depth);
                // (Where the column line behind it is less than a wall's thickness and a little more beyond the shaft, the shaft reaches it:
                // the room behind would else have its wall against the shaft's, the two in one.)
                float depth = back - LiftShaft < ShaftToLine ? back : LiftShaft;
                // At the end of a band with next to nothing between it and the end wall, the shaft takes its whole slot, back to a column line
                // of that wall: its back wall would else meet the end wall between two columns.
                if ((_liftC0 == 0 || _liftC1 == _nu) && a1 - a0 - LiftShaft < MinStoreWidth)
                {
                    s0 = a0;
                    s1 = a1;
                    depth = back;
                }
                else if (a1 - a0 - LiftShaft < ShaftToLine)
                {
                    // Likewise across: a slot a hair wider than the shaft is all shaft, or the wall beside it would be against the shaft's.
                    s0 = a0;
                    s1 = a1;
                }
                AddRoom(plan, RoomType.LiftShaft, -1, s0, s1, band.At(0.0f), band.At(depth));
                float mid = (s0 + s1) * 0.5f;
                Door(AlongSpine(band.At(0.0f), mid - LiftDoor * 0.5f, mid + LiftDoor * 0.5f));
                _result.HasLift = true;
                _result.Lift = Box(s0, s1, band.At(0.0f), band.At(depth));
                _result.LiftDoorSide = Side(true, !band.CorridorLow);
                _remainders.Add(new Remainder { Band = _liftBand, A0 = a0, A1 = a1, Back = back });
            }

            /// <summary>The entrance hall through the front band, and the mail room beside it where the building has one.</summary>
            private void LayHall(FloorPlan plan, in Band band)
            {
                float a0 = U(_hallC0), a1 = U(_hallC1);
                AddRoom(plan, RoomType.EntranceHall, -1, a0, a1, band.At(0.0f), band.At(band.Depth));
                NoWall(AlongSpine(band.At(0.0f), a0, a1));
                if (_mailC1 <= _mailC0)
                {
                    return;
                }
                float m0 = U(_mailC0), m1 = U(_mailC1);
                float front = Mathf.Max(0.0f, Mathf.Floor((band.Depth - MailRoomDepth + 0.001f) / _sv) * _sv);
                if (front < MinStoreDepth)
                {
                    front = 0.0f;
                }
                AddRoom(plan, RoomType.MailRoom, -1, m0, m1, band.At(front), band.At(band.Depth));
                float wall = _mailC0 >= _hallC1 ? m0 : m1;
                float at = (front + band.Depth) * 0.5f;
                Door(AcrossSpine(wall, band.At(at - RoomDoor * 0.5f), band.At(at + RoomDoor * 0.5f)));
                if (front > 0.0f)
                {
                    AddRoom(plan, RoomType.Storage, -1, m0, m1, band.At(0.0f), band.At(front));
                    float mid = (m0 + m1) * 0.5f, half = Mathf.Min(RoomDoor, m1 - m0 - 0.5f) * 0.5f;
                    Door(AlongSpine(band.At(0.0f), mid - half, mid + half));
                }
            }

            /// <summary>The flats of one band: whatever its slots leave free on this storey, cut into flats, and a store where no flat fits.</summary>
            private void LayFlats(FloorPlan plan, int b, Storey storey)
            {
                Slot[] slots = _slots[b];
                bool ground = storey == Storey.Ground;
                for (int c = 0; c < _nu; c++)
                {
                    if (!IsFree(slots[c], ground))
                    {
                        continue;
                    }
                    int end = c;
                    while (end < _nu && IsFree(slots[end], ground))
                    {
                        end++;
                    }
                    LayRun(plan, b, c, end, storey);
                    c = end;
                }
            }

            private static bool IsFree(Slot slot, bool ground)
            {
                return slot == Slot.Free || !ground && (slot == Slot.Hall || slot == Slot.Mail || slot == Slot.Lobby);
            }

            private void LayRun(FloorPlan plan, int b, int c0, int c1, Storey storey)
            {
                Band band = _bands[b];
                float metres = U(c1) - U(c0);
                if (metres < MinStoreWidth)
                {
                    return;   // too narrow for a door: closed off, a duct
                }
                if (FloorProgrammes.IsSheds(_in.Programme))
                {
                    LayShedRun(plan, b, c0, c1, storey);
                    return;
                }
                if (!FloorProgrammes.IsHomes(_in.Programme))
                {
                    LayOfficeRun(plan, b, c0, c1, storey);
                    return;
                }
                FloorProgrammes.HomeWidths(_in.Programme, out float least, out float narrow, out float wide);
                if (metres < least)
                {
                    AddRoom(plan, RoomType.Storage, -1, U(c0), U(c1), band.At(0.0f), band.At(band.Depth));
                    // Its door, in as much of its wall as the corridor runs along (as a flat's front door: FrontDoor).
                    float lo = Mathf.Max(U(c0), _corridorFrom[band.Spine]) + 0.25f, hi = Mathf.Min(U(c1), _corridorTo[band.Spine]) - 0.25f;
                    float half = Mathf.Min(RoomDoor, hi - lo) * 0.5f;
                    float mid = Mathf.Clamp((U(c0) + U(c1)) * 0.5f, lo + half, hi - half);
                    Door(AlongSpine(band.At(0.0f), mid - half, mid + half));
                    return;
                }
                // Fewer, bigger flats on the top floor.
                float wanted = Mathf.Lerp(narrow, wide, Roll(10, b * 64 + c0)) * (storey == Storey.Top ? 1.5f : 1.0f);
                int count = Mathf.Max(1, Mathf.RoundToInt(metres / wanted));
                int columns = c1 - c0;
                count = Mathf.Min(count, columns);
                int[] cuts = null;
                for (; count >= 1; count--)
                {
                    cuts = Cuts(c0, columns, count, Mathf.FloorToInt(Roll(11, b * 64 + c0) * count));
                    bool wideEnough = true;
                    for (int i = 0; i < count && wideEnough; i++)
                    {
                        wideEnough = U(cuts[i + 1]) - U(cuts[i]) >= least;
                    }
                    if (wideEnough)
                    {
                        break;
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    LayFlat(plan, b, cuts[i], cuts[i + 1], storey);
                }
            }

            /// <summary><paramref name="columns"/> columns from <paramref name="c0"/> cut into <paramref name="count"/> runs as even as they come, the longer ones from <paramref name="first"/> on.</summary>
            private static int[] Cuts(int c0, int columns, int count, int first)
            {
                var cuts = new int[count + 1];
                int each = columns / count, spare = columns % count;
                cuts[0] = c0;
                for (int i = 0; i < count; i++)
                {
                    bool longer = (i - first + count) % count < spare;
                    cuts[i + 1] = cuts[i] + each + (longer ? 1 : 0);
                }
                return cuts;
            }

            /// <summary>
            /// What the stairwell and the lift leave between themselves and the band's far side becomes a room of the flat next door, where
            /// that flat has a living room, a bedroom or a kitchen to open it off (or of the store next door); else it stays shut, a duct.
            /// </summary>
            private void LayRemainders(FloorPlan plan)
            {
                foreach (Remainder left in _remainders)
                {
                    Band band = _bands[left.Band];
                    float depth = band.Depth - left.Back;
                    if (depth < MinStoreDepth)
                    {
                        continue;
                    }
                    // The doorway is near the band's far side, where every flat has its rooms with windows.
                    float doorD = band.Depth - 1.2f;
                    bool lowFirst = Roll(12, left.Band) < 0.5f;
                    for (int side = 0; side < 2; side++)
                    {
                        bool low = side == 0 == lowFirst;
                        float wall = low ? left.A0 : left.A1;
                        float beyond = low ? wall - 0.4f : wall + 0.4f;
                        int next = plan.RoomAt(Box(beyond, beyond, band.At(doorD), band.At(doorD)).center);
                        if (next < 0)
                        {
                            continue;
                        }
                        PlannedRoom beside = plan.Rooms[next];
                        // (On an office floor a room next door has it as its store.)
                        bool store = beside.Flat < 0 && (beside.Type == RoomType.Storage || beside.Type == RoomType.Office || beside.Type == RoomType.OpenOffice
                            || beside.Type == RoomType.MeetingRoom || beside.Type == RoomType.BreakRoom || beside.Type == RoomType.WarehouseHall
                            || beside.Type == RoomType.WorkshopFloor);
                        bool lived = beside.Flat >= 0
                            && (beside.Type == RoomType.LivingRoom || beside.Type == RoomType.Bedroom || beside.Type == RoomType.Kitchen);
                        if (!store && !lived)
                        {
                            continue;
                        }
                        bool bedroom = lived && left.A1 - left.A0 >= 3.2f && depth >= 3.0f;
                        AddRoom(plan, store ? RoomType.Storage : bedroom ? RoomType.Bedroom : RoomType.Closet, beside.Flat, left.A0, left.A1,
                            band.At(left.Back), band.At(band.Depth));
                        float half = (bedroom || store ? RoomDoor : SmallDoor) * 0.5f;
                        Door(AcrossSpine(wall, band.At(doorD - half), band.At(doorD + half)));
                        break;
                    }
                }
            }
        }
    }
}
