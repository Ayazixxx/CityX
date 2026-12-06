using System.Collections;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Not a test: a storey of a building with another volume on its roof whose stairwell lies along the outer wall, in the strip of
    /// roof beside the volume (docs/BUILDING_TYPES.md, step 7): its corridor, and the store between the corridor and the stair.
    /// Written to Logs/CityShots/podium-*.png. Explicit; needs -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class RoofVolumeInteriorCapture
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RenderAPodiumsStorey()
        {
            yield return OfficeInteriorCapture.Render("podium", "PodiumCam",
                (site, plan) =>
                {
                    if (!site.HasRoofObstacle || site.RoofSealed || plan.Stairs.Floors[0] == null || plan.FloorCount < 3)
                    {
                        return false;
                    }
                    Rect stair = plan.Stairs.Floors[0].Bounds;
                    float hx = site.Params.Width * 0.5f, hz = site.Params.Depth * 0.5f;
                    return stair.xMin < -hx + 1.0f || stair.xMax > hx - 1.0f || stair.yMin < -hz + 1.0f || stair.yMax > hz - 1.0f;
                },
                (OfficeInteriorCapture.Typical, RoomType.Corridor, "1-corridor"), (OfficeInteriorCapture.Typical, RoomType.Storage, "2-store"));
        }
    }
}
