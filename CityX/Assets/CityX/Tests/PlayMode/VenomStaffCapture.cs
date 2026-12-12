using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: renders the venom staff's jet (docs/STAFFS.md) to Logs/CityShots/venom-arc-*.png, from the side and from behind the
    /// shoulder, aimed level and 20, 45 and 70 degrees up. Explicit; run by name with -Graphics:
    /// ./tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.VenomStaffCapture
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class VenomStaffCapture
    {
        [UnityTest]
        public IEnumerator RenderTheArc()
        {
            yield return LavaStaffCapture.RenderArc(CityX.Items.ItemRegistry.VenomStaff, "venom-arc");
        }
    }
}
