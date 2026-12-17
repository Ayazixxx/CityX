using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityX.World
{
    /// <summary>
    /// A BUILDING'S LIFT AS ITS FLOOR PLAN HAS IT (docs/BUILDING_TYPES.md, "Elevators"): the shaft through every storey, the doorway in the
    /// same wall of it on each, where the call button is on a landing and the panel in the cabin. In the building's frame (x and z from
    /// its centre, y the world's). Pure: from the building alone.
    /// </summary>
    public sealed partial class LiftPlan
    {
        /// <summary>The cabin's inside height, metres (a 2.6 m body with headroom), how thick its floor and its roof are, and how far its floor stands over a landing's.</summary>
        public const float CabinHeight = 3.3f, CabinSlab = 0.12f, CabinSill = 0.02f;

        /// <summary>How far the cabin's walls stand inside the shaft's, how thick they are, and how far its front is inside the shaft's door wall (its own doors slide in between).</summary>
        public const float CabinGap = 0.03f, CabinWall = 0.04f, CabinFront = 0.1f;

        /// <summary>The room left beside the cabin for the shaft's ladder, on the side wall at the least of the door wall's length.</summary>
        public const float LadderSpace = 0.3f;

        /// <summary>The buttons: how high, how far past the doorway's jamb, the plate's size and how far it stands out of the wall.</summary>
        public const float ButtonHeight = 1.45f, ButtonBesideDoor = 0.3f, ButtonSize = 0.18f, ButtonDepth = 0.04f;

        /// <summary>The building it is in and that building's floor plan; neither for a monorail station's lift (<see cref="Station"/> is 0 or more), which stands on its own.</summary>
        public BuildingSite Site;
        public InteriorPlan Interior;

        /// <summary>What the lifts' shared state knows it by (Lifts, LiftsNetwork): its building's number, or a station lift's own (<see cref="StationId"/>).</summary>
        public int Id;

        /// <summary>The shaft, wall middle to wall middle, and the space between its walls' faces.</summary>
        public Rect Shaft, Inside;

        /// <summary>The wall its doorways are in: 0 the one at the least x, 1 the most x, 2 the least z, 3 the most z.</summary>
        public int DoorSide;

        /// <summary>The doorway, from where to where along its wall (z for sides 0 and 1, x for 2 and 3).</summary>
        public float DoorFrom, DoorTo;

        public int Floors => _levels != null ? _levels.Length : Interior.FloorCount;

        public float FloorY(int floor) => _levels != null ? _levels[floor] : Site.BaseHeight + floor * Interior.Storey;

        /// <summary>Whether it runs: its building's power, and a station's lift always (the trains just run and so do their stations).</summary>
        public bool Powered => Station >= 0 || PowerGrid.IsOn(Site);

        /// <summary>The world direction of the frame's +X (unit); its +Z is that turned a quarter counter-clockwise, as a building's is.</summary>
        public double AxisX => Station < 0 ? Site.AxisX : _axisX;
        public double AxisZ => Station < 0 ? Site.AxisZ : _axisZ;

        /// <summary>A point of the lift's frame in the world.</summary>
        public void LocalToWorld(double localX, double localZ, out double worldX, out double worldZ)
        {
            if (Station < 0)
            {
                Site.LocalToWorld(localX, localZ, out worldX, out worldZ);
                return;
            }
            worldX = _originX + localX * _axisX - localZ * _axisZ;
            worldZ = _originZ + localX * _axisZ + localZ * _axisX;
        }

        /// <summary>A place in the world as a point of the lift's frame.</summary>
        public void WorldToLocal(double worldX, double worldZ, out double localX, out double localZ)
        {
            if (Station < 0)
            {
                Site.WorldToLocal(worldX, worldZ, out localX, out localZ);
                return;
            }
            double dx = worldX - _originX, dz = worldZ - _originZ;
            localX = dx * _axisX + dz * _axisZ;
            localZ = -dx * _axisZ + dz * _axisX;
        }

        /// <summary>Whether a body with its feet at <paramref name="feet"/> stands in the cabin while it is at a storey.</summary>
        public bool IsRiding(int floor, Vector3 feet)
        {
            WorldToLocal(feet.x, feet.z, out double x, out double z);
            float over = feet.y - FloorY(floor);
            return Holds(new Vector2((float)x, (float)z)) && over > -0.5f && over < CabinHeight;
        }

        /// <summary>How far on either side of a landing's doors and the cabin's a body's feet are when the doors would shut on it, metres (a body is half a metre wide).</summary>
        public const float DoorwayReach = 0.3f;

        /// <summary>Whether a body with its feet at <paramref name="feet"/> stands where the doors of a storey and the cabin's there would shut on it.</summary>
        public bool InTheDoorway(int floor, Vector3 feet)
        {
            WorldToLocal(feet.x, feet.z, out double x, out double z);
            float over = feet.y - FloorY(floor);
            float along = (float)(DoorSide < 2 ? z : x);
            float outward = Vector2.Dot(new Vector2((float)x, (float)z) - OnDoorWall(along, 0.0f), DoorOut);
            return along > DoorFrom && along < DoorTo && outward < DoorwayReach && outward > CabinDoorsOut - DoorwayReach && over > -0.5f && over < CabinHeight;
        }

        /// <summary>Where the cabin's own doors slide, metres out of the shaft from the middle of its door wall (so under 0): between that wall and the cabin's front.</summary>
        public const float CabinDoorsOut = -(FloorPlan.WallThickness * 0.5f + CabinGap + CabinFront * 0.5f);

        /// <summary>Out of the shaft through its doorway, level and one long.</summary>
        public Vector2 DoorOut => DoorSide == 0 ? Vector2.left : DoorSide == 1 ? Vector2.right : DoorSide == 2 ? Vector2.down : Vector2.up;

        /// <summary>Along the door's wall, toward where <see cref="DoorTo"/> is.</summary>
        public Vector2 DoorAlong => DoorSide < 2 ? Vector2.up : Vector2.right;

        /// <summary>The line the door's wall is on: its x (sides 0, 1) or its z.</summary>
        public float DoorLine => DoorSide == 0 ? Shaft.xMin : DoorSide == 1 ? Shaft.xMax : DoorSide == 2 ? Shaft.yMin : Shaft.yMax;

        /// <summary>A point of the door's wall <paramref name="along"/> it, <paramref name="outward"/> metres out of the shaft from the wall's middle.</summary>
        public Vector2 OnDoorWall(float along, float outward)
        {
            return (DoorSide < 2 ? new Vector2(DoorLine, along) : new Vector2(along, DoorLine)) + DoorOut * outward;
        }

        /// <summary>Where the call button is on a landing: on the wall beside the doorway, outside the shaft.</summary>
        public Vector3 CallButton(int floor)
        {
            Vector2 at = OnDoorWall(DoorTo + ButtonBesideDoor, FloorPlan.WallThickness * 0.5f + ButtonDepth * 0.5f);
            return new Vector3(at.x, FloorY(floor) + ButtonHeight, at.y);
        }

        /// <summary>Where the cabin's panel is with the cabin at a storey: on its front inside, beside the doorway.</summary>
        public Vector3 Panel(int floor)
        {
            Vector2 at = OnDoorWall(DoorTo + ButtonBesideDoor, -(FloorPlan.WallThickness * 0.5f + CabinGap + CabinFront + CabinWall + ButtonDepth * 0.5f));
            return new Vector3(at.x, FloorY(floor) + ButtonHeight, at.y);
        }

        /// <summary>The cabin's outside: just inside the shaft's walls, and the ladder's room in from the wall the ladder is on.</summary>
        public Rect Cabin
        {
            get
            {
                bool alongZ = DoorSide < 2;
                return Rect.MinMaxRect(Inside.xMin + (alongZ ? CabinGap : LadderSpace), Inside.yMin + (alongZ ? LadderSpace : CabinGap),
                    Inside.xMax - CabinGap, Inside.yMax - CabinGap);
            }
        }

        /// <summary>Whether a point of a storey (in the building's frame) is in the cabin's floor.</summary>
        public bool Holds(Vector2 local) => Inside.Contains(local);

        /// <summary>
        /// Where the cabin stands before anybody has moved it: at the street in a building with power; in a dead one it is stuck at
        /// the top, so the shaft under it is a way up from the street.
        /// </summary>
        public int HomeFloor => Station >= 0 || PowerGrid.HasPowerFromTheStart(Site) ? 0 : Floors - 1;

        private const int KeptLimit = 512;

        private static readonly CityX.Core.KeptInUse<InteriorPlan, LiftPlan> Kept = new CityX.Core.KeptInUse<InteriorPlan, LiftPlan>(KeptLimit);

        /// <summary>The building's lift, or null where it has none (no floor plan, too low for one).</summary>
        public static LiftPlan For(BuildingSite site)
        {
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior == null || !interior.HasLift)
            {
                return null;
            }
            if (Kept.TryGetValue(interior, out LiftPlan known))
            {
                return known;
            }
            FloorPlan ground = interior.Ground;
            if (ground.LiftDoor < 0)
            {
                return null;
            }
            PlannedSpan door = ground.Doors[ground.LiftDoor];
            float half = FloorPlan.WallThickness * 0.5f;
            Rect shaft = interior.Lift;
            var plan = new LiftPlan
            {
                Site = site, Interior = interior, Id = site.Id, Shaft = shaft,
                Inside = Rect.MinMaxRect(shaft.xMin + half, shaft.yMin + half, shaft.xMax - half, shaft.yMax - half),
                DoorSide = interior.LiftDoorSide, DoorFrom = door.From, DoorTo = door.To,
            };
            Kept.Keep(interior, plan);
            return plan;
        }
    }

    public enum LiftPhase
    {
        /// <summary>Standing at a storey with its doors shut.</summary>
        Shut = 0,
        Opening = 1,
        Open = 2,
        Closing = 3,

        /// <summary>Between two storeys, doors shut: it is at the one it left until half way, then at the one it goes to.</summary>
        Moving = 4,
    }

    /// <summary>What somebody does at a lift.</summary>
    public enum LiftAsk
    {
        /// <summary>The button on a landing: the cabin comes and opens.</summary>
        Call = 0,

        /// <summary>A storey picked on the cabin's panel: the doors shut and it goes there.</summary>
        Send = 1,

        /// <summary>A dead lift's landing doors forced apart: they stay open.</summary>
        Pry = 2,

        /// <summary>Somebody stands in the doorway: the doors wait, or open again, and the storey picked is kept.</summary>
        Hold = 3,
    }

    /// <summary>Carries what somebody does at a lift to the other machines in a session (Character.LiftsNetwork).</summary>
    public interface ILiftRelay
    {
        void Send(int building, int floor, LiftAsk ask);
    }

    /// <summary>
    /// WHERE EVERY LIFT'S CABIN IS AND WHAT ITS DOORS ARE DOING, AND WHICH DEAD LIFTS' DOORS HAVE BEEN FORCED: shared by everyone in a
    /// session (each machine runs the same few rules on what it hears, so nothing but the button presses is sent), kept in memory like
    /// the lights and the doors. A lift nobody has touched stands at <see cref="LiftPlan.HomeFloor"/> and is not kept at all. A lift is
    /// known by its <see cref="LiftPlan.Id"/>: a building's number, or a station lift's own.
    ///
    /// THE CABIN DOES NOT TRAVEL. It shuts its doors, waits as long as the ride would take, and half way through is at the other storey:
    /// whoever stands in it is carried there in the same moment (<see cref="Carried"/>), with nothing to see from inside a shut cabin
    /// nor from a landing with its doors shut. So no body rides a moving floor, which a body that owns its own movement does badly.
    /// </summary>
    public sealed class Lifts
    {
        /// <summary>Seconds: the doors opening or shutting, how long they stand open, a ride's start and stop together, and each storey of it.</summary>
        public const float DoorSeconds = 0.9f, OpenSeconds = 5.0f, RideBaseSeconds = 1.6f, SecondsAStorey = 0.7f, MostRideSeconds = 12.0f;

        /// <summary>How often doors that stand open are held for whoever is in their way, seconds: well before they would shut.</summary>
        public const float HoldEverySeconds = 1.0f;

        /// <summary>How long forced doors take to come apart.</summary>
        public const float PrySeconds = 0.7f;

        public static Lifts Shared { get; } = new Lifts();

        /// <summary>When a session is running, what a player does at a lift goes through this so every machine hears of it; null alone.</summary>
        public ILiftRelay Relay;

        /// <summary>A lift's cabin or doors changed (its building).</summary>
        public event Action<int> Changed;

        /// <summary>A cabin has just gone from one storey to another (its building, from, to): whoever is in it goes with it.</summary>
        public event Action<int, int, int> Carried;

        private sealed class Car
        {
            public LiftPlan Plan;
            public int Floor, Target;

            /// <summary>The storey it left, once it has arrived at the other.</summary>
            public int From;

            /// <summary>The storeys it was called to while it was busy, in the order they called: it goes to each when it has done what it is doing.</summary>
            public readonly List<int> Waiting = new List<int>();
            public LiftPhase Phase;
            public float Since, Ride;
            public bool Arrived;
        }

        private readonly Dictionary<int, Car> _cars = new Dictionary<int, Car>();
        private readonly List<Car> _busy = new List<Car>();
        private readonly Dictionary<long, float> _pried = new Dictionary<long, float>();

        private static long DoorKey(int building, int floor) => ((long)building << 12) | (uint)(floor & 0xFFF);

        /// <summary>How long a ride over so many storeys takes.</summary>
        public static float RideSeconds(int storeys) => RideBaseSeconds + Mathf.Min(Mathf.Abs(storeys) * SecondsAStorey, MostRideSeconds);

        /// <summary>The storey a lift's cabin is at.</summary>
        public int FloorOf(LiftPlan plan) => _cars.TryGetValue(plan.Id, out Car car) ? car.Floor : plan.HomeFloor;

        public LiftPhase PhaseOf(LiftPlan plan) => _cars.TryGetValue(plan.Id, out Car car) ? car.Phase : LiftPhase.Shut;

        /// <summary>The storey a moving cabin is going to (its own when it is not moving).</summary>
        public int TargetOf(LiftPlan plan) => _cars.TryGetValue(plan.Id, out Car car) ? car.Target : plan.HomeFloor;

        public bool IsPried(int building, int floor) => _pried.ContainsKey(DoorKey(building, floor));

        /// <summary>How far open the doors of a landing are, 0 shut to 1 open: the cabin's own are those of the landing it stands at.</summary>
        public float DoorOpen(LiftPlan plan, int floor, float now)
        {
            float open = 0.0f;
            if (_pried.TryGetValue(DoorKey(plan.Id, floor), out float since))
            {
                open = Mathf.Clamp01((now - since) / PrySeconds);
            }
            if (_cars.TryGetValue(plan.Id, out Car car) && car.Floor == floor)
            {
                float u = Mathf.Clamp01((now - car.Since) / DoorSeconds);
                float cabin = car.Phase == LiftPhase.Open ? 1.0f : car.Phase == LiftPhase.Opening ? u : car.Phase == LiftPhase.Closing ? 1.0f - u : 0.0f;
                open = Mathf.Max(open, cabin);
            }
            return open;
        }

        /// <summary>What a player does at a lift: here at once, and through the session on every machine. False: it cannot be done.</summary>
        public bool Use(LiftPlan plan, int floor, LiftAsk ask, float now)
        {
            if (!Do(plan, floor, ask, now))
            {
                return false;
            }
            Relay?.Send(plan.Id, floor, ask);
            return true;
        }

        /// <summary>What a lift is about: where it is going (or stands), and the storeys it is asked for at after that, in turn.</summary>
        public (int Target, int[] Waiting) ErrandOf(LiftPlan plan) =>
            _cars.TryGetValue(plan.Id, out Car car) ? (car.Target, car.Waiting.ToArray()) : (plan.HomeFloor, Array.Empty<int>());

        /// <summary>Whether a lift's doors are shutting, or will before long unless they are held (<see cref="LiftAsk.Hold"/>).</summary>
        public bool WantsHolding(LiftPlan plan, float now) => _cars.TryGetValue(plan.Id, out Car car)
            && (car.Phase == LiftPhase.Closing || car.Phase == LiftPhase.Open && now - car.Since >= HoldEverySeconds);

        /// <summary>
        /// What the server says was done at a lift, and where its own goes now (<see cref="ErrandOf"/>): done here too, and the lift here goes where the
        /// server's goes. Two players who call one to two storeys in the same moment each have their own done first, and the cabin was at one storey for
        /// the one and at another for the other from then on.
        /// </summary>
        public void Hear(LiftPlan plan, int floor, LiftAsk ask, int target, int[] waiting, float now)
        {
            waiting ??= Array.Empty<int>();
            // Gone on already to the storey the server's still waits with: a moment ahead, not astray.
            bool ahead = plan != null && waiting.Length > 0 && FloorOf(plan) == target && TargetOf(plan) == waiting[0];
            Do(plan, floor, ask, now);
            if (plan == null || ahead || target < 0 || target >= plan.Floors || Array.Exists(waiting, w => w < 0 || w >= plan.Floors) || !plan.Powered)
            {
                return;
            }
            Car car = CarOf(plan);
            car.Waiting.Clear();
            car.Waiting.AddRange(waiting);
            if (car.Target == target)
            {
                return;
            }
            if (car.Phase == LiftPhase.Moving)
            {
                car.Target = target;
                car.Arrived = false;
                Begin(car, car.Floor == target ? LiftPhase.Opening : LiftPhase.Moving, now);
            }
            else
            {
                Send(car, target, now);
            }
            if (!_busy.Contains(car))
            {
                _busy.Add(car);
            }
            Changed?.Invoke(plan.Id);
        }

        /// <summary>Does it on this machine (a player here, or heard from another machine). False: it cannot be done, or changes nothing.</summary>
        public bool Do(LiftPlan plan, int floor, LiftAsk ask, float now)
        {
            if (plan == null || floor < 0 || floor >= plan.Floors)
            {
                return false;
            }
            bool power = plan.Powered;
            if (ask == LiftAsk.Pry)
            {
                // Only a dead lift's doors give: a live one holds them shut.
                long key = DoorKey(plan.Id, floor);
                if (power || _pried.ContainsKey(key))
                {
                    return false;
                }
                _pried[key] = now;
                Changed?.Invoke(plan.Id);
                return true;
            }
            if (!power)
            {
                return false;
            }
            Car car = CarOf(plan);
            bool done = ask == LiftAsk.Call ? Call(car, floor, now) : ask == LiftAsk.Hold ? Hold(car, floor, now) : Send(car, floor, now);
            if (done)
            {
                if (car.Phase != LiftPhase.Shut && !_busy.Contains(car))
                {
                    _busy.Add(car);
                }
                Changed?.Invoke(plan.Id);
            }
            return done;
        }

        private Car CarOf(LiftPlan plan)
        {
            if (!_cars.TryGetValue(plan.Id, out Car car))
            {
                car = new Car { Plan = plan, Floor = plan.HomeFloor, Target = plan.HomeFloor, Phase = LiftPhase.Shut };
                _cars[plan.Id] = car;
            }
            return car;
        }

        private static bool Call(Car car, int floor, float now)
        {
            bool here = car.Floor == floor && car.Target == floor;
            switch (car.Phase)
            {
                case LiftPhase.Shut:
                    if (here)
                    {
                        Begin(car, LiftPhase.Opening, now);
                    }
                    else
                    {
                        car.Target = floor;
                        car.Arrived = false;
                        Begin(car, LiftPhase.Moving, now);
                    }
                    return true;
                case LiftPhase.Open:
                    if (here)
                    {
                        car.Since = now;   // held open a while longer
                        return true;
                    }
                    break;
                case LiftPhase.Opening:
                    if (here)
                    {
                        return false;
                    }
                    break;
                case LiftPhase.Closing:
                    if (here)
                    {
                        OpenAgain(car, now);
                        return true;
                    }
                    break;
            }
            if (car.Target == floor || car.Waiting.Contains(floor))
            {
                return false;   // on its way there already, or asked for there already
            }
            car.Waiting.Add(floor);   // it comes when it has done what it is doing
            return true;
        }

        /// <summary>From where the shutting doors have got to.</summary>
        private static void OpenAgain(Car car, float now)
        {
            float shut = Mathf.Clamp01((now - car.Since) / DoorSeconds);
            car.Phase = LiftPhase.Opening;
            car.Since = now - (1.0f - shut) * DoorSeconds;
        }

        private static bool Hold(Car car, int floor, float now)
        {
            if (car.Floor != floor || car.Phase != LiftPhase.Open && car.Phase != LiftPhase.Closing)
            {
                return false;
            }
            if (car.Phase == LiftPhase.Closing) OpenAgain(car, now);
            else car.Since = now;
            return true;
        }

        private static bool Send(Car car, int floor, float now)
        {
            if (car.Phase == LiftPhase.Moving || floor == car.Floor && car.Target == floor)
            {
                return false;
            }
            if (car.Target == floor && car.Phase == LiftPhase.Closing)
            {
                return false;
            }
            car.Target = floor;
            car.Arrived = false;
            switch (car.Phase)
            {
                case LiftPhase.Shut:
                    Begin(car, LiftPhase.Moving, now);
                    break;
                case LiftPhase.Open:
                    Begin(car, LiftPhase.Closing, now);
                    break;
                case LiftPhase.Opening:
                    float open = Mathf.Clamp01((now - car.Since) / DoorSeconds);
                    car.Phase = LiftPhase.Closing;
                    car.Since = now - (1.0f - open) * DoorSeconds;
                    break;
            }
            return true;
        }

        private static void Begin(Car car, LiftPhase phase, float at)
        {
            car.Phase = phase;
            car.Since = at;
        }

        /// <summary>Moves every lift that is doing something on to where it is at <paramref name="now"/>.</summary>
        public void Tick(float now)
        {
            for (int i = _busy.Count - 1; i >= 0; i--)
            {
                Car car = _busy[i];
                bool changed = false;
                while (Step(car, now))
                {
                    changed = true;
                }
                if (car.Phase == LiftPhase.Shut)
                {
                    _busy.RemoveAt(i);
                }
                if (changed)
                {
                    Changed?.Invoke(car.Plan.Id);
                }
            }
        }

        /// <summary>One change of a lift that is due by <paramref name="now"/>; false when none is.</summary>
        private bool Step(Car car, float now)
        {
            switch (car.Phase)
            {
                case LiftPhase.Opening:
                    if (now - car.Since < DoorSeconds) return false;
                    Begin(car, LiftPhase.Open, car.Since + DoorSeconds);
                    return true;
                case LiftPhase.Open:
                    if (now - car.Since < OpenSeconds) return false;
                    Begin(car, LiftPhase.Closing, car.Since + OpenSeconds);
                    return true;
                case LiftPhase.Closing:
                    if (now - car.Since < DoorSeconds) return false;
                    float shutAt = car.Since + DoorSeconds;
                    if (car.Target == car.Floor && car.Waiting.Count > 0)
                    {
                        car.Target = car.Waiting[0];
                        car.Waiting.RemoveAt(0);
                    }
                    if (car.Target != car.Floor)
                    {
                        car.Arrived = false;
                        Begin(car, LiftPhase.Moving, shutAt);
                    }
                    else
                    {
                        Begin(car, LiftPhase.Shut, shutAt);
                    }
                    return true;
                case LiftPhase.Moving:
                    if (!car.Arrived)
                    {
                        float ride = RideSeconds(car.Target - car.Floor);
                        if (now - car.Since < ride * 0.5f) return false;
                        int from = car.Floor;
                        car.Arrived = true;
                        car.From = from;
                        car.Ride = ride;
                        car.Floor = car.Target;
                        car.Waiting.Remove(car.Floor);   // (sent there by a rider before its turn came)
                        Carried?.Invoke(car.Plan.Id, from, car.Floor);
                        return true;
                    }
                    if (now - car.Since < car.Ride) return false;
                    Begin(car, LiftPhase.Opening, car.Since + car.Ride);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Where another player's copy is shown whose feet its owner says are at <paramref name="feet"/>: in a moving lift, in the cabin as it stands
        /// here. Each machine carries its own body as its own cabin changes storey, and the word of it comes a moment before or after the cabin here
        /// does so: without this, two riders saw each other gone from the cabin, or sliding through the floors between.
        /// </summary>
        public Vector3 InItsCabin(Vector3 feet)
        {
            foreach (Car car in _busy)
            {
                LiftPlan plan = car.Plan;
                if (car.Phase != LiftPhase.Moving)
                {
                    continue;
                }
                int other = car.Arrived ? car.From : car.Target;
                float here = plan.FloorY(car.Floor), there = plan.FloorY(other);
                if (feet.y < Mathf.Min(here, there) - 0.5f || feet.y > Mathf.Max(here, there) + LiftPlan.CabinHeight)
                {
                    continue;
                }
                plan.WorldToLocal(feet.x, feet.z, out double x, out double z);
                if (!plan.Holds(new Vector2((float)x, (float)z)))
                {
                    continue;
                }
                if (!plan.IsRiding(car.Floor, feet))
                {
                    feet.y = plan.IsRiding(other, feet) ? feet.y + here - there : here + LiftPlan.CabinSill;
                }
                return feet;
            }
            return feet;
        }

        /// <summary>Every lift that is not where it began, as (building, storey): what a player joining a session is told. A moving one counts as arrived.</summary>
        public List<(int Building, int Floor)> AllMoved()
        {
            var moved = new List<(int, int)>();
            foreach (KeyValuePair<int, Car> car in _cars)
            {
                if (car.Value.Target != car.Value.Plan.HomeFloor || car.Value.Floor != car.Value.Plan.HomeFloor)
                {
                    moved.Add((car.Key, car.Value.Target));
                }
            }
            return moved;
        }

        /// <summary>Every storey a lift is still to come to after where it is going, as (building, storey), each lift's in turn: what a player joining is told.</summary>
        public List<(int Building, int Floor)> AllWaiting()
        {
            var waiting = new List<(int, int)>();
            foreach (KeyValuePair<int, Car> car in _cars)
            {
                foreach (int floor in car.Value.Waiting)
                {
                    waiting.Add((car.Key, floor));
                }
            }
            return waiting;
        }

        /// <summary>Every landing whose doors have been forced, as (building, storey).</summary>
        public List<(int Building, int Floor)> AllPried()
        {
            var pried = new List<(int, int)>();
            foreach (long key in _pried.Keys)
            {
                pried.Add(((int)(key >> 12), (int)(key & 0xFFF)));
            }
            return pried;
        }

        /// <summary>
        /// Puts a lift's cabin at a storey with its doors shut (a joining player's copy of what the server has). One that stands there or is on its way
        /// there is left to it: the server may say it twice.
        /// </summary>
        public void Place(LiftPlan plan, int floor)
        {
            if (plan == null || floor < 0 || floor >= plan.Floors || TargetOf(plan) == floor)
            {
                return;
            }
            Car car = CarOf(plan);
            car.Floor = car.Target = floor;
            car.Waiting.Clear();
            car.Phase = LiftPhase.Shut;
            _busy.Remove(car);
            Changed?.Invoke(plan.Id);
        }

        /// <summary>A landing's doors stand forced (a joining player's copy): open at once.</summary>
        public void PlacePried(LiftPlan plan, int floor)
        {
            if (plan != null && floor >= 0 && floor < plan.Floors)
            {
                _pried[DoorKey(plan.Id, floor)] = float.NegativeInfinity;
                Changed?.Invoke(plan.Id);
            }
        }

        /// <summary>Every lift back where it began, every forced door shut (a new world).</summary>
        public void Clear()
        {
            _cars.Clear();
            _busy.Clear();
            _pried.Clear();
            Changed?.Invoke(-1);
        }
    }
}
