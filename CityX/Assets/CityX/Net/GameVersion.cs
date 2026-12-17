using FishNet.Broadcast;

namespace CityX.Net
{
    /// <summary>
    /// Which copies of the game can play together (docs/MULTIPLAYER_STATE.md, "The same version"). Raise <see cref="Number"/> whenever what is sent
    /// changes, or the city both sides build for themselves: GameVersionTests says when, and what to write.
    /// </summary>
    public static class GameVersion
    {
        public const int Number = 3;   // 1 is every copy from before this check: it says nothing
    }

    /// <summary>
    /// Each side's version, said as soon as there is a connection. NEVER CHANGE ITS SHAPE OR ITS NAME: it is the one message every version, older and
    /// newer, must be able to read.
    /// </summary>
    public struct VersionHello : IBroadcast
    {
        public int Number;
    }
}
