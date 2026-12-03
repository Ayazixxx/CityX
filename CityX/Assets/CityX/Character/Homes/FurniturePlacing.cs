using System;
using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// FURNITURE BEING PUT DOWN (docs/HOMES.md): chosen in the bag (the bag's screen calls <see cref="Begin"/>), carried as a ghost before the player,
    /// who goes on walking and fighting; E puts it down, R turns it, Escape stops. The ghost itself is the View's (FurniturePlacer), which asks
    /// <see cref="Aim"/> each frame.
    /// </summary>
    public static class FurniturePlacing
    {
        public const float TurnDegrees = 45.0f;

        /// <summary>How far ahead of the body it is held at the nearest and the furthest, metres.</summary>
        public const float NearestMetres = 1.6f, FurthestMetres = 5.0f;

        public static Inventory Bag { get; private set; }
        public static int Slot { get; private set; }
        public static HomeFurniture What { get; private set; }
        public static float Yaw { get; private set; }
        public static bool Turned { get; private set; }
        public static int EndedOnFrame { get; private set; } = -1;

        public static bool Active => What != null && Bag != null;

        /// <summary>The Escape that stopped it is not also a pause.</summary>
        public static bool HasTheKeys => Active || EndedOnFrame == Time.frameCount;

        public static event Action Changed;

        /// <summary>Starts with the furniture in bag slot <paramref name="slot"/>; false when there is none.</summary>
        public static bool Begin(Inventory bag, int slot)
        {
            HomeFurniture what = bag != null && slot >= 0 && slot < bag.Storage.Length ? HomeFurniture.Find(bag.Storage[slot].ItemId) : null;
            if (what == null)
            {
                return false;
            }
            Bag = bag;
            Slot = slot;
            What = what;
            Yaw = 0.0f;
            Turned = false;
            InteractKey.TakeFor(bag);
            Changed?.Invoke();
            return true;
        }

        public static void Turn()
        {
            Yaw = Mathf.Repeat(Yaw + TurnDegrees, 360.0f);
            Turned = true;
        }

        public static void End()
        {
            if (What == null)
            {
                return;
            }
            InteractKey.GiveBack(Bag);
            Bag = null;
            What = null;
            EndedOnFrame = Time.frameCount;
            Changed?.Invoke();
        }

        /// <summary>The furniture in hand is still the one in the bag slot (dropped, died, sorted away: it is not).</summary>
        public static bool StillThere => Active && Bag.Storage[Slot].ItemId == What.ItemId;

        /// <summary>Where the player points on the floor they stand on.</summary>
        public static Vector3 Aim(Vector3 feet, Vector3 eye, Vector3 look)
        {
            Vector3 ahead = new Vector3(look.x, 0.0f, look.z).normalized;
            float down = eye.y - feet.y;
            float along = look.y < -0.05f ? Vector3.Dot(eye + look * (down / -look.y) - feet, ahead) : FurthestMetres;
            return feet + ahead * Mathf.Clamp(along, NearestMetres, FurthestMetres);
        }
    }
}
