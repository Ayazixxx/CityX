using FishNet;
using FishNet.Managing;

namespace CityX.Character
{
    /// <summary>
    /// THE SESSION'S NETWORK MANAGER, OR NULL WITHOUT ONE, ASKED QUIETLY. FishNet's InstanceFinder, asked where there is none (playing alone), writes
    /// "NetworkManager not found" to the log every time; a dozen components ask every frame, which cost over a millisecond of each and made most of the game's garbage (docs/PERFORMANCE.md, 2026-12-02).
    /// </summary>
    public static class RunningSession
    {
        public static NetworkManager Manager => NetworkManager.Instances.Count > 0 ? InstanceFinder.NetworkManager : null;
    }
}
