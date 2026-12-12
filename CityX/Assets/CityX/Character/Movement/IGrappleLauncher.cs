using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What GrappleSwing needs from the equipped launcher item, without
    /// depending on the Weapons assembly -- same layering reason
    /// IEquippableWeapon exists: Character depends on nothing, Weapons
    /// depends on Character, never the other way round. GrapplingHookItem
    /// (in CityX.Weapons) implements this.
    /// </summary>
    public interface IGrappleLauncher
    {
        /// <summary>
        /// Where a hook fired along the ray catches, and the way the surface it catches in faces. World geometry only (GrapplingHookItem's
        /// "not other characters" rule), and never the wearer's own body.
        /// </summary>
        bool FindAnchor(Vector3 origin, Vector3 direction, float maxRange, out Vector3 anchor, out Vector3 normal);

        void ShowRope(Vector3 anchor);
        void UpdateRope(Vector3 anchor);
        void HideRope();
    }
}
