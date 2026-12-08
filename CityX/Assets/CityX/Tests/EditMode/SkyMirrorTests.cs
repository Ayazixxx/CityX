using CityX.View;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE SKY METAL PAINT MIRRORS (owner, 2026-12-08: "can it actually bounce off light ingame or reflect it somehow"): the sky cycle
    /// hands the shaders the dome's own colours, bright by day and next to nothing at night and under the ground; a scene with no cycle
    /// has none set, and a camera with a sky of its own (the creator's) draws without the scene's.
    /// </summary>
    public sealed class SkyMirrorTests
    {
        private static float Brightness(Vector4 colour) => Mathf.Max(colour.x, Mathf.Max(colour.y, colour.z));

        [TearDown]
        public void LeaveNoSky()
        {
            SkyMirror.Clear();
        }

        [Test]
        public void TheCycleGivesMetalTheDaySkyAndNextToNoneOfTheNightOne()
        {
            var go = new GameObject("Cycle");
            try
            {
                var cycle = go.AddComponent<DayNightCycle>();
                SkyCycle.State noon = SkyCycle.At(SkyCycle.DaySeconds * 0.5f);
                cycle.Apply(noon);
                SkyMirror.Sky day = SkyMirror.Drawn;
                Assert.AreEqual(1.0f, day.Horizon.w, "no sky is set by day");
                Assert.AreEqual(noon.DomeTopColour.b * noon.DomeEnergy, day.Top.z, 1e-3f, "metal does not mirror the dome's own blue overhead");
                Assert.Greater(Brightness(day.Horizon), 0.3f);

                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.4f));
                SkyMirror.Sky night = SkyMirror.Drawn;
                Assert.AreEqual(1.0f, night.Horizon.w);
                Assert.Less(Brightness(night.Horizon), 0.05f, "the night sky lights a metal body up in a dark street");
                Assert.Less(Brightness(night.Top), 0.05f);

                DayNightCycle.Underground = 1.0f;
                cycle.Apply(noon);
                Assert.AreEqual(0.0f, Brightness(SkyMirror.Drawn.Horizon), 1e-5f, "metal mirrors the sky down a tunnel");
            }
            finally
            {
                DayNightCycle.Underground = 0.0f;
                Object.DestroyImmediate(go);
            }
            Assert.AreEqual(0.0f, SkyMirror.Drawn.Horizon.w, "the title screen would mirror the city's sky");
        }

        [Test]
        public void ACameraWithItsOwnSkyDrawsWithoutTheScenes()
        {
            SkyMirror.Drawn = SkyMirror.Of(Color.red, Color.blue, 1.0f, 1.0f);
            var go = new GameObject("Camera", typeof(Camera));
            try
            {
                var clear = go.AddComponent<ClearAirCamera>();
                var before = typeof(ClearAirCamera).GetMethod("Before", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var after = typeof(ClearAirCamera).GetMethod("After", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                typeof(ClearAirCamera).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(clear, null);
                object[] drawing = { default(UnityEngine.Rendering.ScriptableRenderContext), go.GetComponent<Camera>() };
                before.Invoke(clear, drawing);
                Assert.AreEqual(0.0f, SkyMirror.Drawn.Horizon.w, "the creator's body mirrors the title's night");
                after.Invoke(clear, drawing);
                Assert.AreEqual(1.0f, SkyMirror.Drawn.Horizon.x, 1e-5f, "the scene's sky was not put back");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
