namespace CityX.Character
{
    /// <summary>
    /// The name a hobo hurt is announced to other machines by (PlayerAnimationDriver.AnnounceState): with a gun or otherwise, and which player did
    /// it, so the hobos those machines run turn on that one and not on whoever stands nearest (docs/HOBO.md).
    /// </summary>
    public static class HoboHurtNews
    {
        /// <summary>Not a player's doing, or not known whose.</summary>
        public const int Nobody = -1;

        private const char Separator = ':';

        public static string NameFor(bool byGun, int strikerClientId)
        {
            string name = byGun ? PlayerAnimationDriver.HoboShotName : PlayerAnimationDriver.HoboStruckName;
            return strikerClientId == Nobody ? name : name + Separator + strikerClientId;
        }

        /// <summary>Reads the name back; false for any other announced name.</summary>
        public static bool TryParse(string stateName, out bool byGun, out int strikerClientId)
        {
            strikerClientId = Nobody;
            byGun = IsNamed(stateName, PlayerAnimationDriver.HoboShotName);
            if (!byGun && !IsNamed(stateName, PlayerAnimationDriver.HoboStruckName))
            {
                return false;
            }
            int at = stateName.IndexOf(Separator);
            return at < 0 || (int.TryParse(stateName.Substring(at + 1), out strikerClientId) && strikerClientId >= 0);
        }

        private static bool IsNamed(string stateName, string name) => stateName != null && stateName.StartsWith(name, System.StringComparison.Ordinal)
            && (stateName.Length == name.Length || stateName[name.Length] == Separator);
    }
}
