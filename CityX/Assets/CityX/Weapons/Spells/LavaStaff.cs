using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>The lava staff (docs/STAFFS.md): held, a pour of lava that burns whoever it is held on and sets them alight, with no shove (LavaJetCaster).</summary>
    public sealed class LavaStaff : StaffItem
    {
        protected override IStaffCaster CasterOn(GameObject body) => body != null ? body.GetComponent<LavaJetCaster>() : null;
    }
}
