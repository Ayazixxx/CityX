using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// How many asks the server answers from each client (bug sweep 2026-11-25, 8: "no limit on requests"): a bucket of <see cref="Burst"/> asks
    /// for each, filling again at <see cref="PerSecond"/>. A design asked for can be over a megabyte, so a client asking without end would have
    /// the server send without end. A player joining a full hub asks for every printed shirt there at once, so the bucket starts full and big.
    /// </summary>
    public sealed class RequestBudget
    {
        public readonly int Burst;
        public readonly float PerSecond;

        private readonly Dictionary<int, (float Left, float At)> _clients = new Dictionary<int, (float Left, float At)>();

        public RequestBudget(int burst, float perSecond)
        {
            Burst = burst;
            PerSecond = perSecond;
        }

        /// <summary>Whether client <paramref name="clientId"/>'s ask at <paramref name="now"/> (seconds) is answered; an answered ask spends one.</summary>
        public bool Allow(int clientId, float now)
        {
            float left = Burst;
            if (_clients.TryGetValue(clientId, out (float Left, float At) was))
            {
                left = System.Math.Min(Burst, was.Left + System.Math.Max(0.0f, now - was.At) * PerSecond);
            }
            bool allowed = left >= 1.0f;
            _clients[clientId] = (allowed ? left - 1.0f : left, now);
            return allowed;
        }

        public void Clear() => _clients.Clear();
    }
}
