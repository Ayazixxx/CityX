using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>The venom staff (docs/STAFFS.md): held, a jet of purple venom that hurts and poisons whoever it comes down on, with no shove (VenomJetCaster).</summary>
    public sealed class VenomStaff : StaffItem
    {
        protected override IStaffCaster CasterOn(GameObject body) => body != null ? body.GetComponent<VenomJetCaster>() : null;
    }
}
