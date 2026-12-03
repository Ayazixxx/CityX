using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Holds every frame until 1/60 s of real time has gone by, so that the steady test clock (SteadyFrameTime) keeps pace with the real one for
    /// what runs on real time: FishNet's ticks then come once every two frames, as they do in the game, not once every twentieth.
    /// Application.targetFrameRate does nothing in a batch-mode run.
    /// </summary>
    public sealed class RealTimeFramePacer : MonoBehaviour
    {
        /// <summary>A frame held up longer than this by something else starts the pace again from itself, rather than being caught up on.</summary>
        private const double MostBehindSeconds = 0.1;

        private double _next;

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (_next <= 0.0 || now - _next > MostBehindSeconds)
            {
                _next = now;
            }
            while (Time.realtimeSinceStartupAsDouble < _next)
            {
            }
            _next += 1.0 / SteadyFrameTime.FramesPerSecond;
        }
    }
}
