namespace CityX.Weapons
{
    /// <summary>
    /// A summon asked of the server: waited for a while, since nobody says no when it is refused (too many enemies about already), and its mana
    /// owed back when it has not come by then.
    /// </summary>
    public struct SummonWait
    {
        private float _left;
        private float _paid;

        public bool Waiting => _left > 0.0f;

        /// <summary>Asked: it may take <paramref name="seconds"/>, and cost <paramref name="paid"/> mana.</summary>
        public void Begin(float seconds, float paid)
        {
            _left = seconds;
            _paid = paid;
        }

        /// <summary>The wait goes on, or ends because it <paramref name="came"/> or ran out: the mana to give back, which is none unless it ran out now.</summary>
        public float Tick(bool came, float deltaTime)
        {
            if (!Waiting)
            {
                return 0.0f;
            }
            _left = came ? 0.0f : _left - deltaTime;
            return came || Waiting ? 0.0f : _paid;
        }
    }
}
