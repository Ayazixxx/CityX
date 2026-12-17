using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE MONORAIL'S TRAINS NEAR THE VIEWER (World/Plan/MonorailTimetable; docs/LAYERED_CITY_PLAN.md). Where every train is comes from
    /// the shared clock alone (SignalClock), so nothing of them is sent: each machine stands the trains near its own viewer on the beam
    /// where the timetable says they are, four cars each, their doors open while they stand at a station.
    ///
    /// WHOEVER IS IN A CAR, OR ON ITS ROOF, GOES WITH IT: this machine moves its own player by what the car moved, each frame (every body
    /// is its owner's to move). Whoever is on the beam when a train comes is hit by it (owner, 2026-11-30: "it would be funny getting
    /// hit with the train"): hurt, and knocked the way it was going. A car is boarded while the train stands, or from above.
    ///
    /// EVERY OTHER PLAYER'S COPY THAT RIDES is put in its car too: it is shown where its owner was a moment ago, by when its car has
    /// gone metres on (MonorailRiderSync says which car and how the clocks stand; <see cref="PlaceCopies"/>).
    ///
    /// On the city's streamer, which makes it as it wakes. Before the bodies move in a frame, so a rider's own step is taken from where
    /// the car has brought them; after the copies have been put where the network has them (NetworkedBodyMotion, -200).
    /// </summary>
    [DefaultExecutionOrder(-190)]
    [RequireComponent(typeof(CityStreamer))]
    public sealed class MonorailTrains : MonoBehaviour
    {
        /// <summary>A train is stood on the beam when it comes this near the viewer, metres, and taken away beyond the second.</summary>
        public const float ShowWithin = 420.0f, DropBeyond = 520.0f;

        /// <summary>A car's two bogies are this far either side of its middle: where it sits on the beam.</summary>
        public const float BogieOut = 4.0f;

        /// <summary>What being hit by a train costs, the least speed that hits, and how long before the same body is hit again.</summary>
        public const float HitDamage = 45.0f, HitSpeed = 2.0f, HitAgainSeconds = 1.5f;

        /// <summary>A train does not hit whoever it was carrying this short a while ago: they have slipped off it, not stood in its way.</summary>
        public const float NoHitAfterRiding = 0.6f;

        /// <summary>A car is boarded through its doors while its train goes no faster than this.</summary>
        public const float BoardSpeed = 1.2f;

        /// <summary>Feet no further than this under a car's roof top are on the roof.</summary>
        private const float RoofSlack = 0.6f;

        /// <summary>
        /// A car's riding place reaches this far past the middle of the joint to the next car: over a crest the two roofs lean apart,
        /// and a runner between them is still on one of them.
        /// </summary>
        private const float PastTheJoint = 0.3f;

        /// <summary>A body this far over a car's roof still goes with it: a jump on the roof comes down on the roof.</summary>
        public const float RideAbove = 4.0f;

        /// <summary>
        /// A car's lamps (the trains just run: they are always lit): two under its light strip, each this far from the car's middle;
        /// lit only on the trains this near the viewer, the strip's own glow on every one.
        /// </summary>
        private const float LampOut = 3.0f, LampIntensity = 1.5f, LampRange = 6.5f, LampsWithin = 110.0f, GlowBrightness = 2.2f;

        private static readonly Color LampColour = new Color(0.96f, 0.98f, 1.0f);

        /// <summary>One advertisement panel in so many of a car's carries a picture.</summary>
        public const int PictureEvery = 3;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class Train
        {
            public GameObject Root;
            public Transform[] Cars;
            public Transform[][] Leaves;
            public readonly List<Light> Lamps = new List<Light>();
            public bool Lit;
            public TrainState State;
            public int Line, Number;
        }

        private CityStreamer _city;
        private readonly Dictionary<(int Line, int Train), Train> _shown = new Dictionary<(int, int), Train>();
        private readonly List<(int, int)> _gone = new List<(int, int)>();
        private readonly List<(Vector3 Centre, Vector3 Size)> _solids = new List<(Vector3, Vector3)>();
        private readonly List<(Vector3 Middle, int Side, float Width, float Height)> _panels = new List<(Vector3, int, float, float)>();
        private Mesh _carMesh, _leafMesh, _glassMesh, _jointMesh;
        private readonly List<(Vector3 Centre, Vector3 Size)> _jointSolids = new List<(Vector3, Vector3)>();
        private Transform _root;

        private Transform _ridden;
        private Train _riddenTrain;
        private GameObject _rider;
        private float _hitAgainAt, _rodeAt = float.NegativeInfinity;
        private Train _rode;

        /// <summary>How many trains stand on the beam now (for tests).</summary>
        public int ShownCount => _shown.Count;

        /// <summary>The car this machine's player is riding (in it or on its roof), or null.</summary>
        public Transform Ridden => _ridden;

        /// <summary>How many times this machine's player has been hit by a train (for tests).</summary>
        public int Hits { get; private set; }

        public static MonorailTrains Of(CityStreamer city)
        {
            if (city.TryGetComponent(out MonorailTrains trains))
            {
                return trains;
            }
            trains = city.gameObject.AddComponent<MonorailTrains>();
            // (Its doors opened from inside, and every player in the session told of it.)
            MonorailDoorInteractor.Of(city);
            if (!city.TryGetComponent(out MonorailDoorsNetwork _)) city.gameObject.AddComponent<MonorailDoorsNetwork>();
            return trains;
        }

        /// <summary>The cars of a train that stands on the beam now, or null (for tests).</summary>
        public Transform[] CarsOf(int line, int train) => _shown.TryGetValue((line, train), out Train shown) ? shown.Cars : null;

        private void Awake()
        {
            _city = GetComponent<CityStreamer>();
        }

        private void Update()
        {
            Transform viewer = _city.Viewer != null ? _city.Viewer : (Camera.main != null ? Camera.main.transform : null);
            if (viewer != null && _city.World != null)
            {
                Run(viewer.position, SignalClock.Seconds);
            }
        }

        /// <summary>
        /// Stands every train near <paramref name="viewer"/> where it is at <paramref name="clock"/>, and takes this machine's player
        /// with the car they ride. Public so a test can run the clock itself.
        /// </summary>
        public void Run(Vector3 viewer, double clock)
        {
            if (_city == null)
            {
                _city = GetComponent<CityStreamer>();
            }
            PlanWorld plan = _city.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            GameObject player = LocalPlayerBody.Find();

            // Where the rider is in their car, before the car moves.
            Vector3 riderAt = default, riderLocal = default;
            bool riding = _ridden != null && player != null && player == _rider && !HangsOnARope(player);
            if (riding)
            {
                riderAt = Ragdoll.PlaceOf(player.transform);
                riderLocal = _ridden.InverseTransformPoint(riderAt);
            }

            _gone.Clear();
            foreach ((int, int) key in _shown.Keys)
            {
                _gone.Add(key);
            }
            MonorailDoors.Shared.ForgetShut(clock);
            for (int l = 0; l < monorail.Lines.Count; l++)
            {
                MonorailLine line = monorail.Lines[l];
                MonorailTimetable timetable = MonorailTimetable.For(monorail, l);
                for (int t = 0; t < timetable.Trains; t++)
                {
                    TrainState state = timetable.At(t, clock);
                    line.BeamAt(state.S, MonorailLine.SideOf(state.Direction), out Vec2 p, out _, out double top);
                    float away = Vector3.Distance(viewer, new Vector3((float)p.X, (float)top, (float)p.Y));
                    bool shown = _shown.TryGetValue((l, t), out Train train);
                    if (away > (shown ? DropBeyond : ShowWithin))
                    {
                        continue;
                    }
                    if (!shown)
                    {
                        _shown[(l, t)] = train = Make(l, t);
                    }
                    _gone.Remove((l, t));
                    Place(line, train, state, clock);
                    HoldForWhoIsInTheWay(player, line, train, timetable, t, clock);
                    if (train.Lit != away < LampsWithin)
                    {
                        train.Lit = !train.Lit;
                        foreach (Light lamp in train.Lamps)
                        {
                            lamp.enabled = train.Lit;
                        }
                    }
                }
            }
            foreach ((int, int) key in _gone)
            {
                Train train = _shown[key];
                _shown.Remove(key);
                if (train == _riddenTrain)
                {
                    _ridden = null;
                    _riddenTrain = null;
                }
                Destroy(train.Root);
            }
            Physics.SyncTransforms();
            PlaceCopies(monorail);
            if (_shown.Count == 0 || player == null)
            {
                _ridden = null;
                _riddenTrain = null;
                Tell(player, clock);
                return;
            }

            // The rider goes where their car went.
            if (riding && _ridden != null)
            {
                Vector3 moved = _ridden.TransformPoint(riderLocal) - riderAt;
                // On the roof a body is swept off by whatever the train passes under: it stays where that is, and the roof goes on
                // from under it.
                if (riderLocal.y <= MonorailCarKit.RoofTop - RoofSlack || !MeetsTheCity(player, moved))
                {
                    Carry(player, moved);
                }
            }
            Board(player);
            Tell(player, clock);
        }

        /// <summary>Has this machine's player say which car it rides, for its copies on the other machines (MonorailRiderSync).</summary>
        private void Tell(GameObject player, double clock)
        {
            if (player == null || !player.TryGetComponent(out MonorailRiderSync rider))
            {
                return;
            }
            int car = _ridden != null && _riddenTrain != null ? System.Array.IndexOf(_riddenTrain.Cars, _ridden) : -1;
            if (car >= 0)
            {
                rider.Ride(_riddenTrain.Line, _riddenTrain.Number, car, clock);
            }
            else
            {
                rider.Leave();
            }
        }

        /// <summary>
        /// Puts every other player's copy that rides where it was IN ITS CAR at the moment it is shown at, in that car as it stands
        /// now. The copy is shown a fifth of a second or so in the past; left where the network has it, it stands that much of the
        /// train's way behind its place (3 m and more at speed). A place the clocks' disagreement would put outside the car is
        /// brought back into it.
        /// </summary>
        private void PlaceCopies(MonorailNetwork monorail)
        {
            IReadOnlyList<MonorailRiderSync> copies = MonorailRiderSync.Copies;
            bool any = false;
            for (int i = copies.Count - 1; i >= 0; i--)
            {
                MonorailRiderSync rider = copies[i];
                if (rider == null || !rider.TryCar(out int l, out int t, out int c, out double then, out Vector3 shownAt, out Quaternion shownTurned))
                {
                    continue;
                }
                if (l >= monorail.Lines.Count || !_shown.TryGetValue((l, t), out Train train) || c >= train.Cars.Length)
                {
                    rider.Unplaced();
                    continue;
                }
                MonorailLine line = monorail.Lines[l];
                CarPose(line, MonorailTimetable.For(monorail, l).At(t, then), c, out Vector3 wasAt, out Quaternion wasTurned);
                Transform car = train.Cars[c], body = rider.transform;
                Vector3 local = InTheCar(Quaternion.Inverse(wasTurned) * (shownAt - wasAt));
                Vector3 placed = car.TransformPoint(local);
                // What the car has moved it by since it was last put there is no motion of its own.
                Vector3 carried = rider.PlacedCar == car ? car.TransformPoint(rider.PlacedLocal) - rider.PlacedAt : placed - shownAt;
                body.SetPositionAndRotation(placed, car.rotation * Quaternion.Inverse(wasTurned) * shownTurned);
                rider.Placed(car, local, placed);
                if (body.TryGetComponent(out PlayerLocomotion locomotion))
                {
                    locomotion.NoteCarried(carried);
                }
                any = true;
            }
            if (any)
            {
                Physics.SyncTransforms();
            }
        }

        /// <summary>A rider's place in its car's frame, brought into the car: between its walls if it is in it, over its roof if on it.</summary>
        public static Vector3 InTheCar(Vector3 local)
        {
            bool onTop = local.y > MonorailCarKit.RoofTop - RoofSlack;
            float halfWide = MonorailCarKit.HalfWidth - (onTop ? 0.0f : CopyOffTheWalls);
            float halfLong = onTop ? MonorailCarKit.HalfLength + (float)MonorailTimetable.CarGap * 0.5f : MonorailCarKit.HalfLength - CopyOffTheWalls;
            return new Vector3(Mathf.Clamp(local.x, -halfWide, halfWide), local.y, Mathf.Clamp(local.z, -halfLong, halfLong));
        }

        /// <summary>A copy brought back into its car stands this far off its walls: a body's own half width.</summary>
        private const float CopyOffTheWalls = 0.45f;

        /// <summary>
        /// Sets a rider down where their car has gone. Told to the body as being carried (PlayerLocomotion.CarriedBy), not moved like a
        /// step of its own: its lean, its feet, a vault or a climb in the car would read the car's 17 m/s as their own sprint, and a
        /// step of the controller's would say the body is off the ground each frame.
        /// </summary>
        private static void Carry(GameObject player, Vector3 moved)
        {
            if (player.TryGetComponent(out PlayerLocomotion locomotion))
            {
                locomotion.CarriedBy(moved);
                return;
            }
            player.transform.position += moved;
            Physics.SyncTransforms();
        }

        /// <summary>On the rope a body is the rope's: moving its root would drag the whole swing along with the train (docs/GRAPPLE_RAGDOLL.md).</summary>
        private static bool HangsOnARope(GameObject player) => player.TryGetComponent(out GrappleSwing swing) && swing.IsRoped;

        /// <summary>Whether a body on a roof, taken <paramref name="moved"/> with it, would be carried into something of the city.</summary>
        private static bool MeetsTheCity(GameObject player, Vector3 moved)
        {
            float far = moved.magnitude;
            if (far < 1e-4f || !player.TryGetComponent(out CharacterController controller))
            {
                return false;
            }
            // (Clear of the roof it stands on by a step's height.)
            float radius = controller.radius * 0.9f, lift = controller.stepOffset + 0.1f;
            Vector3 feet = player.transform.position + controller.center - Vector3.up * (controller.height * 0.5f);
            Vector3 low = feet + Vector3.up * (radius + lift), high = feet + Vector3.up * Mathf.Max(radius + lift, controller.height - radius);
            int count = CityX.Core.Casts.Capsule(low, high, radius, moved / far, ref Swept, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider met = Swept[i].collider;
                // (Nothing that moves is the city: not the train, not this body or another, not what somebody threw.)
                if (met.attachedRigidbody == null && met.GetComponentInParent<CharacterController>() == null)
                {
                    return true;
                }
            }
            return false;
        }

        private static RaycastHit[] Swept = new RaycastHit[16];

        /// <summary>
        /// Whether what is under a body <paramref name="above"/> a train's roof is that roof: whoever stands on a bridge or a floor
        /// over the line is on the city, and no train passing under takes them with it.
        /// </summary>
        private static bool IsOverTheRoof(Vector3 feet, Train train, float above)
        {
            // (A ball, not a line: a body at the roof's very edge still has the roof under its feet.)
            const float From = 0.45f, Ball = 0.3f, Past = 0.5f;
            int count = CityX.Core.Casts.Sphere(feet + Vector3.up * From, Ball, Vector3.down, ref Swept, From + Mathf.Max(0.0f, above) + Past,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float least = float.MaxValue;
            bool roof = false;
            for (int i = 0; i < count; i++)
            {
                Collider met = Swept[i].collider;
                bool ofTheTrain = met.transform.IsChildOf(train.Root.transform);
                // (Another rider, or what one dropped, is not what the body stands on.)
                if (Swept[i].distance < least && (ofTheTrain || (met.attachedRigidbody == null && met.GetComponentInParent<CharacterController>() == null)))
                {
                    least = Swept[i].distance;
                    roof = ofTheTrain;
                }
            }
            return roof;
        }

        /// <summary>
        /// The car this machine's player rides inside (not on its roof), and which train and car of it that is; false where they ride
        /// none, or ride on top.
        /// </summary>
        public bool TryInside(out Transform car, out int line, out int train, out int number)
        {
            car = null;
            line = train = number = -1;
            GameObject player = LocalPlayerBody.Find();
            if (_ridden == null || _riddenTrain == null || player == null)
            {
                return false;
            }
            Vector3 local = _ridden.InverseTransformPoint(player.transform.position);
            if (local.y > MonorailCarKit.RoofTop - RoofSlack)
            {
                return false;
            }
            car = _ridden;
            line = _riddenTrain.Line;
            train = _riddenTrain.Number;
            number = System.Array.IndexOf(_riddenTrain.Cars, _ridden);
            return number >= 0;
        }

        /// <summary>
        /// How far either side of a car's wall a body still stands in its doorway, metres (a doorway's sill is the wall's thickness; a body
        /// is wider), and how far before the doors would start to shut the hold is renewed, seconds: longer than released doors take to slide open, so doors at a platform are held fully open before they would
        /// begin to shut.
        /// </summary>
        public const float InTheDoorway = 0.55f;

        public const double HoldAhead = MonorailTimetable.DoorSeconds + 0.5;

        /// <summary>
        /// DOORS DO NOT SHUT ON SOMEBODY (owner, 2026-12-06: "if im standing in the way blocking the monorail doors from closing then they
        /// wont close until i have moved out the way"): while this machine's player stands in a doorway of a car whose doors there are
        /// open, they are held open, at the platform or released from inside; held as a release is (World.Plan.MonorailDoors), so every
        /// machine of the session sees the same, and only renewed when they would otherwise begin to shut within <see cref="HoldAhead"/>.
        /// A train that leaves its platform does so on time with the doors held open; they shut once the doorway is clear.
        /// </summary>
        private static void HoldForWhoIsInTheWay(GameObject player, MonorailLine line, Train train, MonorailTimetable timetable, int t, double clock)
        {
            if (player == null)
            {
                return;
            }
            Vector3 feet = player.transform.position;
            int beam = MonorailLine.SideOf(train.State.Direction);
            for (int c = 0; c < train.Cars.Length; c++)
            {
                if (!InADoorway(train.Cars[c].InverseTransformPoint(feet), out int side))
                {
                    continue;
                }
                // Open now (or opening), at the platform or released.
                double released = MonorailDoors.Shared.Open(train.Line, train.Number, c, side, clock);
                // (As Place shows them: the platform's side, both at an end station on the one beam.)
                bool platformSide = line.Out(train.State.S) < 0.01 || side == -beam;
                double atPlatform = platformSide ? train.State.Doors : 0.0;
                if (System.Math.Max(released, atPlatform) <= 0.02)
                {
                    return;   // shut: standing against shut doors holds nothing
                }
                double soonReleased = MonorailDoors.Shared.Open(train.Line, train.Number, c, side, clock + HoldAhead);
                double soonAtPlatform = platformSide ? timetable.At(t, clock + HoldAhead).Doors : 0.0;
                if (System.Math.Max(soonReleased, soonAtPlatform) < 1.0)
                {
                    MonorailDoors.Shared.Release(train.Line, train.Number, c, side, clock);
                }
                return;
            }
        }

        /// <summary>
        /// Whether a point of a car's own frame stands in one of its doorways (across its wall there, within <see cref="InTheDoorway"/>
        /// of it, between the jambs, on its floor), and which side's. Public for tests.
        /// </summary>
        public static bool InADoorway(Vector3 local, out int side)
        {
            side = local.x >= 0.0f ? 1 : -1;
            bool across = Mathf.Abs(Mathf.Abs(local.x) - MonorailCarKit.HalfWidth) < InTheDoorway;
            bool between = Mathf.Abs(Mathf.Abs(local.z) - MonorailCarKit.DoorAt) < MonorailCarKit.DoorHalf;
            bool onTheFloor = local.y > MonorailCarKit.Floor - 0.6f && local.y < MonorailCarKit.Floor + 1.2f;
            return across && between && onTheFloor;
        }

        /// <summary>How far open (0 to 1) a car's doors on one side are now: at its platform, or released from inside (for tests).</summary>
        public float DoorsOpen(int line, int train, int car, int side)
        {
            if (!_shown.TryGetValue((line, train), out Train shown))
            {
                return 0.0f;
            }
            Transform leaf = shown.Leaves[car][side < 0 ? 0 : 2];
            return Mathf.Clamp01((Mathf.Abs(leaf.localPosition.z) - MonorailCarKit.DoorAt) / (2.0f * MonorailCarKit.DoorHalf - 0.06f));
        }

        /// <summary>
        /// Whether a point of a car's own frame is where a rider is: in the car, or on its roof, as far along as halfway over the joint
        /// to the next car (a run along the roofs is on one car or the other the whole way), and as high over it as a jump goes.
        /// </summary>
        public static bool IsRidingPlace(Vector3 local)
        {
            return Mathf.Abs(local.x) < MonorailCarKit.HalfWidth + 0.1f
                && Mathf.Abs(local.z) < MonorailCarKit.HalfLength + (float)MonorailTimetable.CarGap * 0.5f + PastTheJoint
                && local.y > MonorailCarKit.Floor - 0.3f && local.y < MonorailCarKit.RoofTop + RideAbove;
        }

        /// <summary>Whether a point of a car's own frame is in the car's way: within its body from the skirts to the roof.</summary>
        public static bool IsInTheWay(Vector3 local)
        {
            // (No wider than the car: whoever stands at a platform's edge is not in its way.)
            return Mathf.Abs(local.x) < MonorailCarKit.HalfWidth + 0.1f && Mathf.Abs(local.z) < MonorailCarKit.HalfLength + 0.3f
                && local.y > -2.9f && local.y < MonorailCarKit.RoofTop;
        }

        /// <summary>
        /// Which car the player rides from now: the one they are in or on, if they were already riding or got there fairly (the train
        /// standing, or from above); a body a moving train runs into is hit instead. A limp body is where its torso is: its root stays where
        /// it went limp, on the roof it has swung off or on the beam it was thrown clear of.
        /// </summary>
        private void Board(GameObject player)
        {
            if (HangsOnARope(player))
            {
                _ridden = null;
                _riddenTrain = null;
                return;
            }
            bool limp = Ragdoll.TryLimpTorso(player.transform, out Vector3 torso);
            Vector3 feet = limp ? torso : player.transform.position;
            Transform car = null;
            Train of = null;
            Vector3 local = default;
            bool place = false;
            foreach (Train train in _shown.Values)
            {
                foreach (Transform candidate in train.Cars)
                {
                    Vector3 here = candidate.InverseTransformPoint(feet);
                    bool riding = IsRidingPlace(here)
                        && (here.y <= MonorailCarKit.RoofTop - RoofSlack || IsOverTheRoof(feet, train, here.y - MonorailCarKit.RoofTop));
                    bool struck = !riding && IsInTheWay(here);
                    // (Of two cars, the one whose riding place it is; of two of those, over a joint, the nearer.)
                    if ((riding || struck) && (car == null || (riding && (!place || Mathf.Abs(here.z) < Mathf.Abs(local.z)))))
                    {
                        car = candidate;
                        of = train;
                        local = here;
                        place = riding;
                    }
                }
            }
            if (car == null)
            {
                _ridden = null;
                _riddenTrain = null;
                return;
            }
            bool wasRiding = _riddenTrain == of;
            bool fairly = of.State.Speed <= BoardSpeed || local.y > MonorailCarKit.RoofTop - RoofSlack;
            if (place && (wasRiding || fairly))
            {
                _ridden = car;
                _riddenTrain = of;
                _rider = player;
                _rode = of;
                _rodeAt = Time.time;
                return;
            }
            _ridden = null;
            _riddenTrain = null;
            // A train hits what it comes at: nobody a step behind the car that has just left them, nor whoever slipped off it.
            bool comesAt = local.z * of.State.Direction > -MonorailCarKit.HalfLength;
            bool slippedOff = of == _rode && player == _rider && Time.time - _rodeAt < NoHitAfterRiding;
            // (Nor one it has just thrown down: a blow is a hit, not a hit for every car that passes.)
            if (of.State.Speed >= HitSpeed && Time.time >= _hitAgainAt && comesAt && !slippedOff && !limp)
            {
                _hitAgainAt = Time.time + HitAgainSeconds;
                Hits++;
                Vector3 going = car.forward * of.State.Direction;
                var vitals = player.GetComponent<PlayerVitals>();
                if (vitals != null)
                {
                    vitals.TakeDamage(HitDamage);
                    vitals.KnockDown(going * ((float)of.State.Speed * 0.9f) + Vector3.up * 5.0f + car.right * (local.x >= 0.0f ? 4.0f : -4.0f));
                }
            }
        }

        private Train Make(int line, int number)
        {
            if (_carMesh == null)
            {
                var buffer = new MeshBuffer();
                _solids.Clear();
                MonorailCarKit.Build(buffer, _solids);
                _carMesh = StoreyDetailStreamer.MeshOf(buffer, "Monorail car");
                buffer.Clear();
                MonorailCarKit.BuildDoorLeaf(buffer);
                _leafMesh = StoreyDetailStreamer.MeshOf(buffer, "Monorail door");
                buffer.Clear();
                MonorailCarKit.BuildGlass(buffer);
                _glassMesh = StoreyDetailStreamer.MeshOf(buffer, "Monorail car glass");
                buffer.Clear();
                _jointSolids.Clear();
                MonorailCarKit.BuildJoint(buffer, _jointSolids);
                _jointMesh = StoreyDetailStreamer.MeshOf(buffer, "Monorail car joint");
            }
            if (_root == null)
            {
                _root = new GameObject("Monorail trains").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            }
            var train = new Train
            {
                Root = new GameObject($"Train {number} of line {line}"),
                Line = line,
                Number = number,
                Cars = new Transform[MonorailTimetable.Cars],
                Leaves = new Transform[MonorailTimetable.Cars][],
            };
            train.Root.transform.SetParent(_root, false);
            for (int c = 0; c < MonorailTimetable.Cars; c++)
            {
                var car = new GameObject($"Car {c}");
                car.layer = gameObject.layer;
                car.transform.SetParent(train.Root.transform, false);
                car.AddComponent<MeshFilter>().sharedMesh = _carMesh;
                car.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
                var body = car.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
                foreach ((Vector3 centre, Vector3 size) in _solids)
                {
                    var box = car.AddComponent<BoxCollider>();
                    box.center = centre;
                    box.size = size;
                }
                // A picture on every third of its advertisement panels, a different third in each car (the rest are plain colours yet).
                _panels.Clear();
                MonorailCarKit.AdvertPanels(_panels);
                for (int p = 0; p < _panels.Count; p++)
                {
                    if ((p + c + number) % PictureEvery != 0)
                    {
                        continue;
                    }
                    (Vector3 middle, int side, float width, float height) = _panels[p];
                    float high = Mathf.Min(height, width / RoofBillboards.PosterAspect), wide = high * RoofBillboards.PosterAspect;
                    AdvertArt.Hang("Advert", car.transform, middle - Vector3.right * (side * 0.004f), Vector3.left * side, wide, high, RoofBillboards.Phizz);
                }
                // The glass in its windows (nothing solid of its own: the walls' boxes are).
                if (_city.DarkGlassMaterial != null)
                {
                    var glass = new GameObject("Glass");
                    glass.layer = gameObject.layer;
                    glass.transform.SetParent(car.transform, false);
                    glass.AddComponent<MeshFilter>().sharedMesh = _glassMesh;
                    var panes = glass.AddComponent<MeshRenderer>();
                    panes.sharedMaterial = _city.DarkGlassMaterial;
                    panes.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // Its doors: two a side, each one leaf that slides along the car's side toward the nearer end.
                train.Leaves[c] = new Transform[4];
                int leaf = 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int end = -1; end <= 1; end += 2)
                    {
                        var door = new GameObject("Door");
                        door.layer = gameObject.layer;
                        door.transform.SetParent(car.transform, false);
                        door.AddComponent<MeshFilter>().sharedMesh = _leafMesh;
                        door.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
                        var solid = door.AddComponent<BoxCollider>();
                        solid.center = _leafMesh.bounds.center;
                        solid.size = _leafMesh.bounds.size;
                        train.Leaves[c][leaf++] = door.transform;
                    }
                }
                // The joint to the car ahead of it.
                if (c < MonorailTimetable.Cars - 1)
                {
                    var joint = new GameObject("Joint");
                    joint.layer = gameObject.layer;
                    joint.transform.SetParent(car.transform, false);
                    joint.AddComponent<MeshFilter>().sharedMesh = _jointMesh;
                    joint.AddComponent<MeshRenderer>().sharedMaterial = _city.StructureMaterial;
                    foreach ((Vector3 centre, Vector3 size) in _jointSolids)
                    {
                        var solid = joint.AddComponent<BoxCollider>();
                        solid.center = centre;
                        solid.size = size;
                    }
                }
                // Its light strip's glow, and the lamps under it.
                if (_city.RoomGlowMaterial != null)
                {
                    GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(strip.GetComponent<Collider>());
                    strip.name = "Light strip";
                    strip.transform.SetParent(car.transform, false);
                    strip.transform.localPosition = new Vector3(0.0f, MonorailCarKit.Floor + MonorailCarKit.InsideHeight - 0.05f, 0.0f);
                    strip.transform.localScale = new Vector3(0.3f, 0.03f, 2.0f * MonorailCarKit.HalfLength - 1.0f);
                    var glow = strip.GetComponent<Renderer>();
                    glow.sharedMaterial = _city.RoomGlowMaterial;
                    glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var block = new MaterialPropertyBlock();
                    block.SetColor(BaseColorId, LampColour * GlowBrightness);
                    glow.SetPropertyBlock(block);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    var lamp = new GameObject("Lamp").AddComponent<Light>();
                    lamp.transform.SetParent(car.transform, false);
                    lamp.transform.localPosition = new Vector3(0.0f, MonorailCarKit.Floor + MonorailCarKit.InsideHeight - 0.4f, end * LampOut);
                    lamp.type = LightType.Point;
                    lamp.color = LampColour;
                    lamp.intensity = LampIntensity;
                    lamp.range = LampRange;
                    lamp.shadows = LightShadows.None;
                    lamp.enabled = false;
                    train.Lamps.Add(lamp);
                }
                train.Cars[c] = car.transform;
            }
            return train;
        }

        /// <summary>
        /// Stands a train's cars on its beam (the right-hand one of the way it is going) where its state has it, its doors as far open as
        /// the state says: those onto its platform, which at an end station, on the one beam, is both sides' (a car faces the way the
        /// line runs, whichever way it is going); and any a rider has released from inside (World.Plan.MonorailDoors), wherever it is.
        /// </summary>
        private static void Place(MonorailLine line, Train train, TrainState state, double clock)
        {
            train.State = state;
            int beam = MonorailLine.SideOf(state.Direction);
            bool oneBeam = line.Out(state.S) < 0.01;
            for (int c = 0; c < train.Cars.Length; c++)
            {
                CarPose(line, state, c, out Vector3 at, out Quaternion turned);
                train.Cars[c].SetPositionAndRotation(at, turned);
                float travel = 2.0f * MonorailCarKit.DoorHalf - 0.06f;
                int leaf = 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    // (The car's right is the line's right: the side of the beam of the trains going on along it.)
                    double opened = System.Math.Max(oneBeam || side == -beam ? state.Doors : 0.0, MonorailDoors.Shared.Open(train.Line, train.Number, c, side, clock));
                    float open = Mathf.SmoothStep(0.0f, 1.0f, (float)opened) * travel;
                    for (int end = -1; end <= 1; end += 2)
                    {
                        train.Leaves[c][leaf++].localPosition = new Vector3(side * (MonorailCarKit.HalfWidth + 0.035f), MonorailCarKit.Floor,
                            end * (MonorailCarKit.DoorAt + open));
                    }
                }
            }
        }

        /// <summary>Where a car of a train stands and which way it faces: on its two bogies, on the beam of the way the train is going.</summary>
        public static void CarPose(MonorailLine line, TrainState state, int c, out Vector3 at, out Quaternion turned)
        {
            int beam = MonorailLine.SideOf(state.Direction);
            double s = System.Math.Min(line.Length - BogieOut, System.Math.Max(BogieOut, MonorailTimetable.CarAt(state.S, c)));
            line.BeamAt(s - BogieOut, beam, out Vec2 p0, out _, out double top0);
            line.BeamAt(s + BogieOut, beam, out Vec2 p1, out _, out double top1);
            var back = new Vector3((float)p0.X, (float)top0, (float)p0.Y);
            var front = new Vector3((float)p1.X, (float)top1, (float)p1.Y);
            at = (back + front) * 0.5f;
            turned = Quaternion.LookRotation(front - back, Vector3.up);
        }

        private void OnDestroy()
        {
            foreach (Train train in _shown.Values)
            {
                if (train.Root != null) Destroy(train.Root);
            }
            _shown.Clear();
            if (_root != null) Destroy(_root.gameObject);
            if (_carMesh != null) Destroy(_carMesh);
            if (_leafMesh != null) Destroy(_leafMesh);
            if (_glassMesh != null) Destroy(_glassMesh);
            if (_jointMesh != null) Destroy(_jointMesh);
        }
    }
}
