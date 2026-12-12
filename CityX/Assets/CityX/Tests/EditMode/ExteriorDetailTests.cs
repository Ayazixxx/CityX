using System.Collections.Generic;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The small things that make an outside read as a real building: the parapet and plant on a roof, what hangs on a facade, the lights of a
    /// skyline, and the one rule they all obey -- the player is 2.6 m tall, so nothing is hung where a body walks.
    /// </summary>
    public sealed class ExteriorDetailTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        private static IEnumerable<BuildingSite> Sample(int count, System.Func<BuildingSite, bool> keep)
        {
            int n = 0;
            foreach (BuildingSite s in TestSites.NearSpawn(World, 14))
            {
                if (keep(s) && !s.Params.IsSpecial)   // the set pieces (garages, car parks, malls) have their own tests
                {
                    yield return s;
                    if (++n >= count)
                    {
                        yield break;
                    }
                }
            }
        }

        private static void Build(BuildingSite site, bool far, MeshBuffer structures, MeshBuffer concrete, MeshBuffer lit, MeshBuffer dark, out Vector3 origin)
        {
            origin = new Vector3(site.OwnerChunkX * CityLayout.ChunkSize, 0, site.OwnerChunkY * CityLayout.ChunkSize);
            CityMeshBuilder.BuildSite(World, site, origin, structures, concrete, lit, dark, new MeshBuffer(), null, null, new MeshBuffer(), far);
        }

        [Test]
        public void ADoorsCanopyHasAnUnderside()
        {
            // It is walked under and looked up at: built without its bottom face it was see-through from below (owner, 2026-10-09).
            int canopies = 0;
            // (Not under an apartment block's walkway: the walkway is its shelter, ApartmentFrontTests.)
            foreach (BuildingSite site in Sample(40, s => !s.Shell && !s.OnRoof && s.Sides < 3 && !WindowPlan.For(World, s).Storefront
                && !ApartmentFront.For(s, WindowPlan.For(World, s)).Walkway))
            {
                var structures = new MeshBuffer();
                Build(site, false, structures, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), out Vector3 origin);
                float underside = site.BaseHeight + BuildingInterior.DoorHeight(site.Params.Height) + 0.12f;
                bool found = false;
                for (int i = 0; i < structures.Vertices.Count && !found; i++)
                {
                    Vector3 v = structures.Vertices[i] + origin;
                    if (structures.Normals[i].y > -0.99f || Mathf.Abs(v.y - underside) > 0.02f)
                    {
                        continue;
                    }
                    site.WorldToLocal(v.x, v.z, out double lx, out double lz);
                    found = lz > site.Params.Depth * 0.5 + 0.5 && System.Math.Abs(lx) < BuildingInterior.EntranceWidth(site) * 0.5 + 0.8;   // a pair of doors has a wider canopy
                }
                Assert.IsTrue(found, $"building {site.Id}: the canopy over its door has no underside");
                canopies++;
            }
            Assert.Greater(canopies, 10, "need a real sample");
        }

        [Test]
        public void EveryRoofEndsInAParapet()
        {
            int checkedRoofs = 0;
            // (A pitched roof has eaves, not a parapet, and so has a flat roof with eaves, its slab 0.1 m proud of the walls: RoofShapeTests.)
            foreach (BuildingSite site in Sample(40, s => s.Params.Height > 15.0f && !RoofShape.For(s).Pitched && RoofShape.For(s).Kind != RoofKind.FlatEaves))
            {
                var structures = new MeshBuffer();
                Build(site, false, structures, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), out _);
                float roofY = site.BaseHeight + site.Params.Height;
                float top = float.MinValue;
                foreach (Vector3 v in structures.Vertices)
                {
                    top = Mathf.Max(top, v.y);
                }
                Assert.GreaterOrEqual(top, roofY + 1.1f, $"building {site.Id}: nothing stands above its roof, so there is no parapet");
                checkedRoofs++;
            }
            Assert.Greater(checkedRoofs, 20, "need a real sample");
        }

        [Test]
        public void NothingIsHungWhereATallBodyWalks()
        {
            // Outside the building, between knee and head height of a 2.6 m player, the wall buffer holds only the wall's own thickness and
            // detail a few centimetres proud of it: no awning, sign, sill or unit juts far enough out to catch a body walking by.
            int checkedBuildings = 0;
            foreach (BuildingSite site in Sample(60, s => s.Params.Height > 12.0f))
            {
                var structures = new MeshBuffer();
                Build(site, false, structures, new MeshBuffer(), new MeshBuffer(), new MeshBuffer(), out Vector3 origin);
                float low = site.BaseHeight + 0.7f;
                float high = site.BaseHeight + 2.6f;
                // A footbridge's stair down to the street runs along the wall and a pier stands under a landing (Footbridges), and a block's own
                // stair climbs the wall to its roof (RoofStairs): walked on and round, not hung in the way (seed 45678679's building 490 has a
                // street stair 2 m out from its wall).
                var stairs = new List<StreetStair>();
                var piers = new List<Vector2>();
                foreach (Footbridge bridge in Footbridges.For(World, site))
                {
                    if (bridge.Stair != null)
                    {
                        stairs.Add(bridge.Stair);
                    }
                    foreach (Vector3 pier in bridge.Path.Piers)
                    {
                        piers.Add(new Vector2(pier.x, pier.z));
                    }
                }
                RoofStair roofStair = RoofStairs.For(World, site);
                if (roofStair != null)
                {
                    stairs.Add(roofStair.Stair);
                }
                foreach (Vector3 v in structures.Vertices)
                {
                    if (v.y < low || v.y > high)
                    {
                        continue;
                    }
                    var flat = new Vector2(origin.x + v.x, origin.z + v.z);
                    bool walkedOn = false;
                    foreach (StreetStair stair in stairs)
                    {
                        walkedOn |= TestSites.OnStair(stair, flat);
                    }
                    foreach (Vector2 pier in piers)
                    {
                        walkedOn |= (pier - flat).magnitude <= 1.5f;
                    }
                    if (walkedOn)
                    {
                        continue;
                    }
                    site.WorldToLocal(origin.x + v.x, origin.z + v.z, out double lx, out double lz);
                    double out_ = System.Math.Max(System.Math.Abs(lx) - site.Params.Width * 0.5, System.Math.Abs(lz) - site.Params.Depth * 0.5);
                    Assert.Less(out_, 0.32, $"building {site.Id} ({site.Zone} {site.Params.Mass} {site.Params.Width:0.0}x{site.Params.Depth:0.0}x{site.Params.Height:0.0}, storefront {WindowPlan.For(World, site).Storefront}, ac {BuildingLook.For(site, WindowPlan.For(World, site).Style).AcDensity:0.00}): something juts {out_:0.00} m out at {v.y - site.BaseHeight:0.00} m up, in a walking body's way");
                }
                checkedBuildings++;
            }
            Assert.Greater(checkedBuildings, 30, "need a real sample");
        }

        [Test]
        public void AirConditionersHangOnHomesAndNotDowntownOrOnGlass()
        {
            foreach (ZoneKind zone in new[] { ZoneKind.Core, ZoneKind.Industrial })
            {
                for (int i = 0; i < 200; i++)
                {
                    Assert.AreEqual(0.0f, BuildingLook.For(i, zone, BuildingMass.MidRise, FacadeStyle.Punched).AcDensity, $"{zone}");
                }
            }
            for (int i = 0; i < 200; i++)
            {
                Assert.AreEqual(0.0f, BuildingLook.For(i, ZoneKind.Residential, BuildingMass.MidRise, FacadeStyle.Curtain).AcDensity, "a glass tower");
            }
            int homesWithUnits = 0;
            for (int i = 0; i < 200; i++)
            {
                homesWithUnits += BuildingLook.For(i, ZoneKind.OldTown, BuildingMass.MidRise, FacadeStyle.Punched).AcDensity > 0.0f ? 1 : 0;
            }
            Assert.Greater(homesWithUnits, 60, "most old-town homes have some");
        }

        [Test]
        public void NoWindowLightsUpThatNobodySwitchedOn()
        {
            // Owner, 2026-10-09: "random windows turn yellow ... no need for random lights appearing on that weren't switched on". The lit glass
            // (which glows at night) holds nothing but the shop signs at street level: no lit window, no lit crown, near or far.
            int checkedBuildings = 0;
            foreach (BuildingSite site in Sample(80, s => s.Params.Height > 12.0f && !s.OnRoof))
            {
                foreach (bool far in new[] { false, true })
                {
                    var lit = new MeshBuffer();
                    Build(site, far, new MeshBuffer(), new MeshBuffer(), lit, new MeshBuffer(), out _);
                    // A floodlit billboard on the roof (World/Buildings/RoofBillboards, 2026-10-15) lights its own face and lamps at night: over the roof, not a
                    // window (seed 45678679's building 483).
                    bool board = RoofBillboards.For(site).Exists;
                    // And a roof terrace's fire, pool, lanterns and pavilion (World/Buildings/RoofTerrace, 2026-12-10) glow on the roof's deck: what a
                    // terrace is at night, as its pictures are, and no window either.
                    bool terrace = RoofTerraces.KindFor(site) != RoofTerraceKind.None;
                    float roof = site.BaseHeight + site.Params.Height;
                    foreach (Vector3 v in lit.Vertices)
                    {
                        if ((board || terrace) && v.y >= roof - 0.05f) continue;
                        Assert.Less(v.y, site.BaseHeight + 12.0f,
                            $"building {site.Id} ({(far ? "far" : "near")}): something lit {v.y - site.BaseHeight:0.0} m up that no switch turned on");
                    }
                }
                checkedBuildings++;
            }
            Assert.Greater(checkedBuildings, 30, "need a real sample");
        }
    }
}
