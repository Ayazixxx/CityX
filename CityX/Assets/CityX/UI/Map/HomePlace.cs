using CityX.Character;
using CityX.Core;
using CityX.World;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>Where the player's own room is, for the maps (docs/HOMES.md): looked up in the plan once a home.</summary>
    public static class HomePlace
    {
        private static CityWorld _world;
        private static RoomKey _key;
        private static bool _known;
        private static Vector2 _place;

        /// <summary>World (x, z) of the middle of the room; false with none.</summary>
        public static bool TryGet(out Vector2 place)
        {
            place = default;
            HomeSave home = Homes.Mine;
            if (home == null)
            {
                return false;
            }
            CityWorld world = CurrentWorld.Instance;
            RoomKey key = HomeBook.KeyOf(home);
            if (!_known || _world != world || !_key.Equals(key))
            {
                HomeRoom room = HomeRoom.Of(world, key);
                if (room == null)
                {
                    return false;
                }
                Vector3 at = room.ToWorld(room.Inside.center);
                _place = new Vector2(at.x, at.z);
                _world = world;
                _key = key;
                _known = true;
            }
            place = _place;
            return true;
        }
    }
}
