using CityX.Character;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// E (or the gamepad's left face button) at a monorail car's doors from inside (owner, 2026-12-04: "make it so i can press E to open
    /// the doors on the monorail cars from the inside while its moving"): the car's doors on that side slide open, stand open a few
    /// seconds and shut by themselves (World.Plan.MonorailDoors), for every player in the session. One of these in the scene (on the
    /// CityStreamer): the doors the rider's hand is at are found from the car they ride and the way they look, named under the
    /// crosshair and worked with E like any other thing looked at (HoverTarget).
    /// </summary>
    public sealed class MonorailDoorInteractor : HoverTarget
    {
        /// <summary>How far from a doorway's middle (level) the rider may stand, and how high up it its doors are taken hold of.</summary>
        public const float HandReach = 2.6f, HoldHeight = 1.4f;

        /// <summary>How squarely at the car's side the rider must look (the cosine-like share of the look across the car).</summary>
        private const float AcrossTheCar = 0.35f;

        private MonorailTrains _trains;
        private bool _found;
        private int _line, _train, _car, _side;
        private Vector3 _at;

        /// <summary>The last doors E was pressed at (for tests): their line, train, car and side, and whether they were released.</summary>
        public (int Line, int Train, int Car, int Side) LastDoors { get; private set; } = (-1, -1, -1, 0);

        public bool LastWorked { get; private set; }

        public override Vector3 Centre => _at;

        public override string Label => "Train doors";

        public override string Keys => _trains != null && _trains.DoorsOpen(_line, _train, _car, _side) > 0.95f ? "[E] Keep open" : "[E] Open";

        public override float ReachMetres => HandReach + 1.0f;

        public override float LookDot => 0.5f;

        public override bool Available => _found;

        public static MonorailDoorInteractor Of(CityStreamer city)
        {
            return city.TryGetComponent(out MonorailDoorInteractor found) ? found : city.gameObject.AddComponent<MonorailDoorInteractor>();
        }

        public override void Use(GameObject player)
        {
            if (_found)
            {
                Press(_line, _train, _car, _side, _at);
            }
        }

        /// <summary>Does what E at a car's doors does. Public for tests.</summary>
        public void Press(int line, int train, int car, int side, Vector3 at)
        {
            LastDoors = (line, train, car, side);
            LastWorked = MonorailDoors.Shared.Release(line, train, car, side, SignalClock.Seconds);
            if (LastWorked)
            {
                PositionalSound.Play(SwitchClick.Clip, at, 0.7f, 0.8f, 0.0f, 12.0f);
            }
        }

        private void Update()
        {
            _found = false;
            if (_trains == null && !TryGetComponent(out _trains))
            {
                return;
            }
            GameObject body = LocalPlayerBody.Find();
            if (body == null)
            {
                return;
            }
            Camera camera = Camera.main;
            Vector3 look = camera != null ? camera.transform.forward : body.transform.forward;
            _found = TryFind(_trains, body.transform.position, look, out _line, out _train, out _car, out _side, out _at);
        }

        /// <summary>
        /// The doors a rider standing at <paramref name="feet"/> and looking along <paramref name="look"/> has their hand at: the car
        /// they ride inside, the side they look at, the doorway of that side nearest them. Public for tests.
        /// </summary>
        public static bool TryFind(MonorailTrains trains, Vector3 feet, Vector3 look, out int line, out int train, out int car, out int side, out Vector3 at)
        {
            side = 0;
            at = default;
            if (!trains.TryInside(out Transform cabin, out line, out train, out car))
            {
                return false;
            }
            Vector3 here = cabin.InverseTransformPoint(feet), across = cabin.InverseTransformDirection(look);
            if (Mathf.Abs(across.x) < AcrossTheCar)
            {
                return false;   // looking along the car, not at a side of it
            }
            side = across.x > 0.0f ? 1 : -1;
            float doorway = here.z >= 0.0f ? MonorailCarKit.DoorAt : -MonorailCarKit.DoorAt;
            var middle = new Vector3(side * MonorailCarKit.HalfWidth, MonorailCarKit.Floor + HoldHeight, doorway);
            if (new Vector2(middle.x - here.x, middle.z - here.z).magnitude > HandReach)
            {
                return false;
            }
            at = cabin.TransformPoint(middle);
            return true;
        }
    }
}
