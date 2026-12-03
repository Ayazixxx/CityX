using FishNet.Connection;
using FishNet.Object;

namespace CityX.Character
{
    /// <summary>
    /// How much of a body's movement and animation the server passes on to a player, by how far off that player is (docs/MULTIPLAYER_MOVEMENT.md,
    /// "Far bodies"): all of it near by, every other word further off, every fourth beyond that. A body there is a few dozen pixels high, and the
    /// playback fills in what is left out; a word that changes something (coming to rest, a flag) is passed on to everyone.
    /// </summary>
    public static class RelayPace
    {
        /// <summary>Up to here a player is told everything, and up to here half of it, metres.</summary>
        public const float FullMetres = 30.0f;
        public const float HalfMetres = 60.0f;

        /// <summary>One word in how many goes to a player <paramref name="sqrMetres"/> off (squared).</summary>
        public static int OneIn(float sqrMetres) =>
            sqrMetres <= FullMetres * FullMetres ? 1 : sqrMetres <= HalfMetres * HalfMetres ? 2 : 4;

        /// <summary>One word in how many of <paramref name="body"/>'s goes to <paramref name="listener"/>: all to one with no body yet, and to a host's own machine.</summary>
        public static int OneIn(NetworkBehaviour body, NetworkConnection listener)
        {
            NetworkObject theirs = listener.IsLocalClient ? null : listener.FirstObject;
            return theirs == null ? 1 : OneIn((theirs.transform.position - body.transform.position).sqrMagnitude);
        }

        /// <summary>The same for the player furthest from <paramref name="body"/> of those who see it: what passes for them passes for all.</summary>
        public static int Fewest(NetworkBehaviour body)
        {
            int fewest = 1;
            foreach (NetworkConnection listener in body.Observers)
            {
                fewest = System.Math.Max(fewest, OneIn(body, listener));
            }
            return fewest;
        }

        /// <summary>
        /// Whether a word said at <paramref name="time"/>, the one before it at <paramref name="before"/> (the owner's clock), is the first in its
        /// turn, with one turn for every <paramref name="oneIn"/> of the <paramref name="perSecond"/> said at most: an owner whose game runs
        /// slower, and says fewer, loses none by it.
        /// </summary>
        public static bool Passes(int oneIn, double before, double time, float perSecond)
        {
            double turnsPerSecond = perSecond / oneIn;
            return oneIn <= 1 || System.Math.Floor(time * turnsPerSecond) > System.Math.Floor(before * turnsPerSecond);
        }
    }
}
