using CityX.World;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The session's time of day worked out from one anchor (docs/MULTIPLAYER_STATE.md): every machine reading the same shared clock gets the
    /// same hour; the day goes round past midnight; a stopped sky stays put; and /time typed in this scene alone sets the sky at once.
    /// </summary>
    public class SkyAnchorTests
    {
        private const float Cycle = 2040.0f;

        private sealed class Sky : ISkyClock
        {
            public float TimeOfDay { get; set; }
            public float Pace => 1.0f;
            public float CycleSeconds => Cycle;
        }

        private sealed class Relay : ISkyClockRelay
        {
            public float Sent = -1.0f;
            public void Send(float timeOfDay) => Sent = timeOfDay;
        }

        [Test]
        public void TheHourGoesOnFromTheAnchorAtItsPace()
        {
            var anchor = new SkyAnchor { TimeOfDay = 500.0f, At = 1000.0, Pace = 1.0f };
            Assert.AreEqual(500.0f, anchor.TimeOfDayAt(1000.0, Cycle), 1e-3f);
            Assert.AreEqual(530.0f, anchor.TimeOfDayAt(1030.0, Cycle), 1e-3f);
            var fast = new SkyAnchor { TimeOfDay = 500.0f, At = 1000.0, Pace = 4.0f };
            Assert.AreEqual(620.0f, fast.TimeOfDayAt(1030.0, Cycle), 1e-3f);
        }

        [Test]
        public void TheDayGoesRoundPastTheEndOfTheCycle()
        {
            var anchor = new SkyAnchor { TimeOfDay = Cycle - 10.0f, At = 0.0, Pace = 1.0f };
            Assert.AreEqual(5.0f, anchor.TimeOfDayAt(15.0, Cycle), 1e-3f);
            Assert.AreEqual(5.0f, anchor.TimeOfDayAt(15.0 + 3.0 * Cycle, Cycle), 1e-2f, "hours of play later the day still goes round");
        }

        [Test]
        public void AStoppedSkyStaysWhereItIs()
        {
            var anchor = new SkyAnchor { TimeOfDay = 700.0f, At = 50.0, Pace = 0.0f };
            Assert.AreEqual(700.0f, anchor.TimeOfDayAt(5000.0, Cycle), 1e-3f);
        }

        [Test]
        public void AloneTheTimeIsSetStraightAwayAndInASessionItGoesToTheServer()
        {
            ISkyClock clockWas = CurrentTimeOfDay.Clock;
            ISkyClockRelay relayWas = CurrentTimeOfDay.Relay;
            try
            {
                var sky = new Sky { TimeOfDay = 100.0f };
                CurrentTimeOfDay.Clock = sky;
                CurrentTimeOfDay.Relay = null;
                CurrentTimeOfDay.Order(800.0f);
                Assert.AreEqual(800.0f, sky.TimeOfDay, "alone, the time was not set");

                var relay = new Relay();
                CurrentTimeOfDay.Relay = relay;
                CurrentTimeOfDay.Order(1200.0f);
                Assert.AreEqual(1200.0f, relay.Sent, "in a session the time did not go to the server");
                Assert.AreEqual(800.0f, sky.TimeOfDay, "in a session the sky changed before the server said so");
            }
            finally
            {
                CurrentTimeOfDay.Clock = clockWas;
                CurrentTimeOfDay.Relay = relayWas;
            }
        }
    }
}
