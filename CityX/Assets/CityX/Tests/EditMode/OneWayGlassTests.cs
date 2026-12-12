using System.Globalization;
using System.Text.RegularExpressions;
using CityX.Character;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A window is one way by day (owner, 2026-12-11: "maybe make the windows less see through?, or have some type of 1 way glass effect"):
    /// each pane's face toward the street is marked (SurfaceLook.StreetSide) and its face toward the room is not, the glass closes that
    /// face before the room behind it stops being made, and it only does so while the day-night cycle says it is day. What it looks like
    /// is rendered by StoreyFurnitureCapture, which needs a graphics device.
    /// </summary>
    public sealed class OneWayGlassTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        [Test]
        public void TheStreetSideMarkLeavesTheRestOfAPanesLookAlone()
        {
            Color32 room = SurfaceLook.PackGlass(3, 2, 0.5f, true);
            Color32 street = SurfaceLook.StreetSide(room);
            Assert.IsFalse(SurfaceLook.IsStreetSide(room), "a pane is marked before anybody marked it");
            Assert.IsTrue(SurfaceLook.IsStreetSide(street));
            Assert.AreEqual(room.r, street.r, "the mark changed whether the glass is clear");
            Assert.AreEqual(room.b, street.b, "the mark changed the glass's tint or its light");
            Assert.AreEqual(room.a, street.a, "the mark changed the blind");
        }

        [Test]
        public void EachClearWindowIsMarkedOnTheFaceThatLooksAwayFromItsBuildingAndOnNoOther()
        {
            int marked = 0, outward = 0, unmarked = 0, buildings = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(World, 12))
            {
                if (InteriorPlan.For(site) == null)
                {
                    continue;
                }
                var origin = new Vector3(site.OwnerChunkX * CityLayout.ChunkSize, 0, site.OwnerChunkY * CityLayout.ChunkSize);
                var centre = new Vector3((float)site.CentreX - origin.x, 0.0f, (float)site.CentreZ - origin.z);
                foreach (bool lit in new[] { false, true })
                {
                    var glass = new MeshBuffer();
                    CityMeshBuilder.BuildSite(World, site, origin, new MeshBuffer(), new MeshBuffer(), lit ? glass : new MeshBuffer(),
                        lit ? new MeshBuffer() : glass, new MeshBuffer(), null, null, new MeshBuffer(), false);
                    for (int v = 0; v < glass.Vertices.Count; v++)
                    {
                        Color32 look = glass.Colors[v];
                        // Clear glass only: not an unstyled pane, nor a floodlit face (a light past the eight real ones), whose bytes are a paint.
                        if (look.r != 255 || look.b == 255 || (look.b & 0x0F) >= 8)
                        {
                            continue;
                        }
                        if (!SurfaceLook.IsStreetSide(look))
                        {
                            unmarked++;
                            continue;
                        }
                        marked++;
                        Vector3 outFromCentre = glass.Vertices[v] - centre;
                        outFromCentre.y = 0.0f;
                        if (Vector3.Dot(glass.Normals[v], outFromCentre) > 0.0f) outward++;
                    }
                }
                if (++buildings >= 12)
                {
                    break;
                }
            }
            Assert.Greater(marked, 400, "few windows have a street side");
            Assert.GreaterOrEqual(unmarked, marked, "a pane has a street side and no room side");
            // (All but the few on a wall that faces its own building: a court's, the inside of an L.)
            Assert.Greater(outward, marked * 0.95f, "panes are marked on the face toward their room");
        }

        [Test]
        public void TheGlassClosesBeforeTheRoomBehindItStopsBeingMadeAndOnlyByDay()
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "CityX/View/Shaders/GlassForwardPass.hlsl"));
            float from = Define(text, "CITYX_GLASS_ONE_WAY_FROM"), full = Define(text, "CITYX_GLASS_ONE_WAY_FULL");
            float riseFrom = Define(text, "CITYX_GLASS_ONE_WAY_RISE_FROM"), riseFull = Define(text, "CITYX_GLASS_ONE_WAY_RISE_FULL");
            float alpha = Define(text, "CITYX_GLASS_ONE_WAY_ALPHA");
            Assert.Less(from, full);
            Assert.Less(riseFrom, riseFull);
            // A storey's walls and furniture are built for a viewer within BuildWithin of its building: a pane nearer than that is nearer its building still.
            Assert.LessOrEqual(full, StoreyDetailRules.BuildWithin, "the glass is still open where the room behind it is not made: it is seen to come and go");
            Assert.Greater(from, 15.0f, "the glass closes on somebody standing across the street from it");
            Assert.Greater(riseFrom, BodyRig.StandingHeight * 2.0f, "the glass closes on the windows of the floor somebody stands in front of");
            StringAssert.Contains("saturate(_CityXDaylight)", text, "the glass is one way whatever the hour: a lit room is not seen from the street at night");
            StringAssert.Contains("streetSide", text, "the glass is one way from both sides: nobody in a room sees out");
#if UNITY_EDITOR
            foreach (string name in new[] { "CityGlassDark", "CityGlassLit" })
            {
                var glass = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/CityX/View/Materials/{name}.mat");
                Assert.IsNotNull(glass, $"no {name}.mat");
                Assert.Greater(alpha, glass.GetFloat("_ClearAlpha") + 0.3f, $"{name}: one way, the glass lets as much of the room through as clear glass does");
            }
#endif
        }

        [Test]
        public void TheCycleTellsTheGlassHowMuchOfTheDayItIs()
        {
            var go = new GameObject("Cycle");
            var sunObject = new GameObject("Sun");
            var dome = new Material(Shader.Find("CityX/ProceduralSky"));
            Color oldFog = RenderSettings.fogColor;
            Color oldAmbient = RenderSettings.ambientLight;
            float oldReflection = RenderSettings.reflectionIntensity;
            var oldAmbientMode = RenderSettings.ambientMode;
            try
            {
                var cycle = go.AddComponent<DayNightCycle>();
                cycle.SkyDome = dome;
                cycle.Sun = sunObject.AddComponent<Light>();
                cycle.Sun.type = LightType.Directional;

                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds * 0.5f));
                Assert.AreEqual(1.0f, Shader.GetGlobalFloat("_CityXDaylight"), 1e-4f, "at noon the glass is not told it is day");
                cycle.Apply(SkyCycle.At(SkyCycle.DaySeconds + SkyCycle.NightSeconds * 0.5f));
                Assert.AreEqual(0.0f, Shader.GetGlobalFloat("_CityXDaylight"), 1e-4f, "at midnight the glass is told it is day: a lit room is hidden from the street");
            }
            finally
            {
                RenderSettings.fogColor = oldFog;
                RenderSettings.ambientMode = oldAmbientMode;
                RenderSettings.ambientLight = oldAmbient;
                RenderSettings.reflectionIntensity = oldReflection;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(sunObject);
                Object.DestroyImmediate(dome);
                Shader.SetGlobalFloat("_CityXDaylight", 0.0f);
                Shader.SetGlobalFloat("_CityXIndoorShade", 0.0f);
                Shader.SetGlobalFloat("_CityXUnderground", 0.0f);
                Shader.SetGlobalVector("_CityXDarkTrace", Vector4.zero);
            }
        }

        private static float Define(string text, string name)
        {
            Match define = Regex.Match(text, $@"#define {name} ([0-9.]+)");
            Assert.IsTrue(define.Success, $"GlassForwardPass.hlsl no longer says {name}");
            return float.Parse(define.Groups[1].Value, CultureInfo.InvariantCulture);
        }
    }
}
