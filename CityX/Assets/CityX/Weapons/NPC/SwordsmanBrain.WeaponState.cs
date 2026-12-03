using CityX.Items;

namespace CityX.Weapons
{
    /// <summary>
    /// The state of the weapon in his hand, compared before it is written out as text for his list (TickArming, ItemToken): written out every frame it
    /// was text thrown away every frame, for every one of them armed.
    /// </summary>
    public sealed partial class SwordsmanBrain
    {
        private string _stateSeenOf, _weaponSeen;
        private ItemInstanceData _stateSeen;

        /// <summary>It is another weapon, in another state, or stands in his list by another entry, than when this was last asked.</summary>
        private bool HasChanged(in ItemInstanceData state)
        {
            if (_stateSeenOf == BladeItemId && ReferenceEquals(_weaponSeen, _weapon) && state.IsSameAs(_stateSeen))
            {
                return false;
            }
            _stateSeenOf = BladeItemId;
            _weaponSeen = _weapon;
            _stateSeen = state;
            return true;
        }
    }
}
