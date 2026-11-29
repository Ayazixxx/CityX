using System;

namespace CityX.World
{
    /// <summary>The sky's clock on this machine (CityX.View's DayNightCycle in the game).</summary>
    public interface ISkyClock
    {
        /// <summary>Seconds into the cycle of a day and a night.</summary>
        float TimeOfDay { get; set; }

        /// <summary>Seconds of the cycle that go by in a second; 0 with the sky stopped.</summary>
        float Pace { get; }

        /// <summary>How long a day and a night last.</summary>
        float CycleSeconds { get; }
    }

    /// <summary>Takes a new time of day to every machine in a session (CityX.Character's NetworkedTimeOfDay).</summary>
    public interface ISkyClockRelay
    {
        void Send(float timeOfDay);
    }

    /// <summary>
    /// A time of day pinned to a moment of a clock everyone shares (a session's seconds): from it any machine works out the time of day at any
    /// moment, so nothing need be sent while the sky simply goes on.
    /// </summary>
    public struct SkyAnchor
    {
        public float TimeOfDay;

        /// <summary>The shared clock's seconds when it was <see cref="TimeOfDay"/>.</summary>
        public double At;

        public float Pace;

        /// <summary>The time of day at <paramref name="now"/> on the shared clock, in a cycle of <paramref name="cycleSeconds"/>.</summary>
        public float TimeOfDayAt(double now, float cycleSeconds)
        {
            double t = TimeOfDay + (now - At) * Pace;
            if (cycleSeconds > 0.0f)
            {
                t -= Math.Floor(t / cycleSeconds) * cycleSeconds;
            }
            return (float)t;
        }
    }

    /// <summary>
    /// The time of day of the running game, as a plain static holder like <see cref="CurrentWeather"/>: the sky publishes its clock while it
    /// exists, and in a session the relay takes a change of time to the server, which sets it for everyone.
    /// </summary>
    public static class CurrentTimeOfDay
    {
        /// <summary>This machine's sky clock, or null in a scene without one.</summary>
        public static ISkyClock Clock;

        /// <summary>The way to every machine, while in a session.</summary>
        public static ISkyClockRelay Relay;

        /// <summary>Sets the time of day: through the server in a session, so it changes for everyone; straight away alone.</summary>
        public static void Order(float timeOfDay)
        {
            if (Relay != null)
            {
                Relay.Send(timeOfDay);
            }
            else if (Clock != null)
            {
                Clock.TimeOfDay = timeOfDay;
            }
        }
    }
}
