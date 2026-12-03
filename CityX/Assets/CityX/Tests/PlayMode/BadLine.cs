using FishNet.Managing;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A BAD LINE between a test's machines for as long as it lives (docs/MULTIPLAYER_MOVEMENT.md, "A bad line"): a packet takes some 75 ms to the
    /// server and as long again from it, 20 ms more or less from one moment to the next; one unreliable packet in twenty is lost and a few come
    /// out of order; and now and then a reliable one has to be sent again, which holds up everything sent after it.
    /// </summary>
    internal sealed class BadLine : MonoBehaviour
    {
        private const int HopMilliseconds = 75, JitterMilliseconds = 20, ResendMilliseconds = 75;
        private const double LostShare = 0.05, OutOfOrderShare = 0.02;
        private const float ChangeSeconds = 0.05f;

        private readonly System.Random _chance = new System.Random(1);   // its own: the game's is left as it is
        private NetworkManager[] _machines;
        private float _next;

        /// <summary>Between these from now on. Once they have joined: it is the play that is tested, not the joining.</summary>
        public static GameObject Between(params NetworkManager[] machines)
        {
            var line = new GameObject("Bad line").AddComponent<BadLine>();
            line._machines = machines;
            line.Vary();
            foreach (NetworkManager machine in machines)
            {
                var simulator = machine.TransportManager.LatencySimulator;
                simulator.SetPacketLoss(LostShare);
                simulator.SetOutOfOrder(OutOfOrderShare);
                simulator.SetEnabled(true);
            }
            return line.gameObject;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _next)
            {
                Vary();
            }
        }

        private void Vary()
        {
            _next = Time.unscaledTime + ChangeSeconds;
            foreach (NetworkManager machine in _machines)
            {
                if (machine != null)
                {
                    int latency = HopMilliseconds + _chance.Next(-JitterMilliseconds, JitterMilliseconds + 1);
                    machine.TransportManager.LatencySimulator.SetLatency(_chance.NextDouble() < LostShare ? latency + ResendMilliseconds : latency);
                }
            }
        }
    }
}
