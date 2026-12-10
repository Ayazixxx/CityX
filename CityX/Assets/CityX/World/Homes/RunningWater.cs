using System;
using System.Collections.Generic;

namespace CityX.World
{
    /// <summary>A piece of furniture with water to run: the room it stands in and its number there (HomeThing.Piece).</summary>
    public readonly struct TapKey : IEquatable<TapKey>
    {
        public readonly RoomKey Room;
        public readonly int Piece;

        public TapKey(RoomKey room, int piece)
        {
            Room = room;
            Piece = piece;
        }

        public bool Equals(TapKey other) => Room.Equals(other.Room) && Piece == other.Piece;
        public override bool Equals(object obj) => obj is TapKey other && Equals(other);
        public override int GetHashCode() => unchecked((Room.GetHashCode() * 486187739) ^ Piece);
        public override string ToString() => $"{Room} piece {Piece}";
    }

    /// <summary>
    /// WHICH SHOWERS ARE RUNNING: shared by everyone in a session, as the light switches are (RunningWaterNetwork keeps every machine's
    /// copy the same). Pure state and an event; View.ShowerSpray shows it.
    /// </summary>
    public static class RunningWater
    {
        private static readonly HashSet<TapKey> On = new HashSet<TapKey>();

        /// <summary>A shower was turned on or off (by anyone, on any machine). Raised on the main thread.</summary>
        public static event Action<TapKey, bool> Changed;

        /// <summary>When a session is running, a turn of the tap goes through this so every machine hears of it; null in singleplayer.</summary>
        public static IRunningWaterRelay Relay;

        public static bool IsOn(TapKey key) => On.Contains(key);

        /// <summary>What the player does at a shower: turns it on, or off (through the session when there is one).</summary>
        public static void Turn(TapKey key)
        {
            bool now = !IsOn(key);
            Set(key, now);
            Relay?.Send(key, now);
        }

        /// <summary>Sets a shower (a turn here, or one heard from another machine). Raises <see cref="Changed"/> when it changed.</summary>
        public static void Set(TapKey key, bool on)
        {
            if (on ? On.Add(key) : On.Remove(key))
            {
                Changed?.Invoke(key, on);
            }
        }

        /// <summary>Every shower running (what a player joining a session is told).</summary>
        public static List<TapKey> AllOn() => new List<TapKey>(On);

        public static void Clear()
        {
            var was = new List<TapKey>(On);
            On.Clear();
            foreach (TapKey key in was)
            {
                Changed?.Invoke(key, false);
            }
        }
    }

    /// <summary>Carries a turn of a tap to the other machines in a session (RunningWaterNetwork).</summary>
    public interface IRunningWaterRelay
    {
        void Send(TapKey key, bool on);
    }
}
