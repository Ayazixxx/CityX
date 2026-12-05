using System;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>What of a lift a player's hand is at.</summary>
    public enum LiftSpot
    {
        /// <summary>The button on a landing.</summary>
        CallButton,

        /// <summary>A landing's shut doors: a dead lift's can be forced apart.</summary>
        Doors,

        /// <summary>The panel in the cabin.</summary>
        Panel,
    }

    /// <summary>
    /// E (or the gamepad's left face button) at a lift (World.Lifts, docs/BUILDING_TYPES.md "Elevators"): the button on a landing calls
    /// the cabin, the panel in the cabin shows the storeys to pick from (UI.LiftPanelView listens), and where the building has no power
    /// the landing's doors are forced apart instead, onto the shaft. One of these in the scene (on the CityStreamer): what the player's
    /// hand is at is found from the plan, named under the crosshair and worked with E like any other thing looked at (HoverTarget).
    /// A monorail station's lift (LiftPlan.ForStation) has two storeys only, so its panel asks nothing: E sends it to the other one.
    /// </summary>
    public sealed class LiftInteractor : HoverTarget
    {
        /// <summary>How far from a button the player may stand (level), and how far above or below their own hand's height it may be.</summary>
        public const float HandReach = 2.4f;

        public const float ReachUpDown = 1.6f;

        /// <summary>How high up a doorway its doors are taken hold of.</summary>
        private const float DoorHoldHeight = 1.5f;

        /// <summary>The cabin's panel was pressed in a lift with power: the lift, and the storey the cabin is at.</summary>
        public static event Action<LiftPlan, int> PanelOpened;

        /// <summary>The last thing done at a lift (for tests).</summary>
        public LiftSpot LastSpot { get; private set; }

        public bool LastWorked { get; private set; }

        private LiftPlan _lift;
        private int _floor;
        private LiftSpot _spot;
        private Vector3 _at;
        private bool _found;

        public override Vector3 Centre => _at;

        public override string Label => _spot == LiftSpot.Doors ? "Lift doors" : "Lift";

        public override string Keys
        {
            get
            {
                if (_spot == LiftSpot.Doors) return "[E] Force them open";
                if (_lift == null || !_lift.Powered) return "No power";
                if (_spot == LiftSpot.Panel && _lift.Floors == 2) return _floor == 0 ? "[E] Up" : "[E] Down";
                return _spot == LiftSpot.Panel ? "[E] Pick a floor" : "[E] Call";
            }
        }

        public override float ReachMetres => HandReach + 1.0f;

        public override float LookDot => 0.7f;

        public override bool Available => _found;

        public override void Use(GameObject player)
        {
            if (_found)
            {
                Press(_lift, _floor, _spot, _at);
            }
        }

        private void Update()
        {
            _found = false;
            GameObject body = LocalPlayerBody.Find();
            CityWorld world = CurrentWorld.Instance;
            if (body == null || world == null)
            {
                return;
            }
            Transform player = body.transform;
            Camera camera = Camera.main;
            Vector3 look = camera != null ? camera.transform.forward : player.forward;
            Vector3 eye = camera != null ? camera.transform.position : player.position + Vector3.up * 2.2f;
            _found = TryFind(world, player.position, eye, look, out _lift, out _floor, out _spot, out _at);
        }

        /// <summary>Does what pressing E at <paramref name="spot"/> does. Public for tests.</summary>
        public void Press(LiftPlan lift, int floor, LiftSpot spot, Vector3 at)
        {
            bool power = lift.Powered;
            LastSpot = spot;
            LastWorked = false;
            switch (spot)
            {
                case LiftSpot.Panel:
                    if (power && lift.Floors == 2)
                    {
                        LastWorked = Choose(lift, 1 - floor);   // two storeys: there is nothing to pick
                    }
                    else if (power)
                    {
                        LastWorked = true;
                        PanelOpened?.Invoke(lift, floor);
                    }
                    break;
                case LiftSpot.CallButton:
                    if (power)
                    {
                        LastWorked = Lifts.Shared.Use(lift, floor, LiftAsk.Call, Time.time);
                    }
                    break;
                default:
                    if (!power && Lifts.Shared.Use(lift, floor, LiftAsk.Pry, Time.time))
                    {
                        LastWorked = true;
                        Homes.Say("You force the doors apart.");
                    }
                    break;
            }
            if (spot != LiftSpot.Doors)
            {
                PositionalSound.Play(SwitchClick.Clip, at, 0.7f, power ? 1.0f : SwitchClick.OffPitch, 0.0f, 12.0f);
                if (!power)
                {
                    Homes.Say("The lift has no power.");
                }
            }
        }

        /// <summary>What picking a storey on the cabin's panel does: the cabin goes there.</summary>
        public static bool Choose(LiftPlan lift, int floor)
        {
            // The storey it stands at: its doors open again.
            return Lifts.Shared.Use(lift, floor, floor == Lifts.Shared.FloorOf(lift) ? LiftAsk.Call : LiftAsk.Send, Time.time);
        }

        /// <summary>Where a point of a lift's own frame (its building's) is in the world.</summary>
        public static Vector3 InWorld(LiftPlan lift, Vector3 local)
        {
            lift.LocalToWorld(local.x, local.z, out double x, out double z);
            return new Vector3((float)x, local.y, (float)z);
        }

        /// <summary>
        /// What of a lift a player at <paramref name="feet"/>, looking along <paramref name="look"/>, has their hand at: in the cabin
        /// its panel; on a landing the call button, or the shut doors of a lift with no power; of those in reach and in front, the one
        /// nearest the crosshair. Pure apart from the plan lookup and the lifts' state.
        /// </summary>
        public static bool TryFind(CityWorld world, Vector3 feet, Vector3 eye, Vector3 look, out LiftPlan lift, out int floor, out LiftSpot spot,
            out Vector3 at)
        {
            lift = null;
            floor = 0;
            spot = LiftSpot.CallButton;
            at = default;
            if (world.TryBuildingAt(feet + Vector3.up * 0.5f, out BuildingSite site, 0.5))
            {
                lift = LiftPlan.For(site);
            }
            // (No building's lift here: a monorail station's, which stands on its own.)
            lift ??= LiftPlan.StationLiftAt(world.Plan, feet);
            if (lift == null)
            {
                return false;
            }
            floor = lift.Station < 0 ? RoomLighting.StoreyAt(lift.Site, lift.Interior, feet.y) : lift.NearestFloor(feet.y);
            float best = float.MaxValue;
            bool found = false;
            if (lift.IsRiding(floor, feet) && Lifts.Shared.FloorOf(lift) == floor)
            {
                Consider(InWorld(lift, lift.Panel(floor)), LiftSpot.Panel, feet, eye, look, ref best, ref spot, ref at, ref found);
                return found;
            }
            Consider(InWorld(lift, lift.CallButton(floor)), LiftSpot.CallButton, feet, eye, look, ref best, ref spot, ref at, ref found);
            if (!lift.Powered && !Lifts.Shared.IsPried(lift.Id, floor))
            {
                Vector2 middle = lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, 0.0f);
                var doors = new Vector3(middle.x, lift.FloorY(floor) + DoorHoldHeight, middle.y);
                Consider(InWorld(lift, doors), LiftSpot.Doors, feet, eye, look, ref best, ref spot, ref at, ref found);
            }
            return found;
        }

        private static void Consider(Vector3 point, LiftSpot what, Vector3 feet, Vector3 eye, Vector3 look, ref float best, ref LiftSpot spot,
            ref Vector3 at, ref bool found)
        {
            if (Mathf.Abs(point.y - (feet.y + LiftPlan.ButtonHeight)) > ReachUpDown
                || new Vector2(point.x - feet.x, point.z - feet.z).magnitude > HandReach || !BuildingDoor.IsLookingToward(eye, look, point))
            {
                return;
            }
            Vector3 to = point - eye;
            float degrees = to.sqrMagnitude < 1e-6f ? 0.0f : Vector3.Angle(look, to);
            if (degrees < best)
            {
                best = degrees;
                spot = what;
                at = point;
                found = true;
            }
        }
    }
}
