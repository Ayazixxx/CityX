using System.Collections.Generic;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Roof terraces (World/Buildings/RoofTerrace; owner, 2026-12-10, with pictures of a planted terrace, a lounge round a fire table and a bar beside a
    /// pool: "make all of these roof types and building shapes possible to occur"): which roofs are terraces, and that whatever the roof
    /// and whatever is already on it, a terrace's pieces stand whole on clear deck and in nothing.
    /// </summary>
    public sealed class RoofTerraceTests
    {
        private const int Seed = CitySeed.Default;

        private static CityWorld _world;
        private static CityWorld World => _world ?? (_world = new CityWorld(Seed));

        private static readonly RoofTerraceKind[] Furnished = { RoofTerraceKind.Garden, RoofTerraceKind.FireLounge, RoofTerraceKind.PoolLounge };

        private static int Count(RoofTerrace terrace, TerraceThing thing)
        {
            int count = 0;
            foreach (TerracePiece piece in terrace.Pieces)
            {
                if (piece.Thing == thing) count++;
            }
            return count;
        }

        /// <summary>Every piece whole inside the terrace's rectangle, that rectangle inside the deck and clear of what was taken, no two pieces in each other.</summary>
        private static void AssertSound(RoofTerrace terrace, Rect deck, List<Rect> taken, string what)
        {
            Rect area = terrace.Area;
            Assert.IsTrue(area.xMin >= deck.xMin + RoofTerraces.Margin - 1e-3f && area.xMax <= deck.xMax - RoofTerraces.Margin + 1e-3f
                && area.yMin >= deck.yMin + RoofTerraces.Margin - 1e-3f && area.yMax <= deck.yMax - RoofTerraces.Margin + 1e-3f, $"{what}: the terrace reaches the parapet");
            foreach (Rect t in taken)
            {
                bool apart = area.xMax <= t.xMin + 1e-3f || area.xMin >= t.xMax - 1e-3f || area.yMax <= t.yMin + 1e-3f || area.yMin >= t.yMax - 1e-3f;
                Assert.IsTrue(t.width <= 0.0f || apart, $"{what}: the terrace {area} is laid over {t}, which the roof had already");
            }
            for (int i = 0; i < terrace.Pieces.Count; i++)
            {
                Rect g = terrace.Pieces[i].Ground;
                Assert.IsTrue(g.xMin >= area.xMin - 1e-3f && g.xMax <= area.xMax + 1e-3f && g.yMin >= area.yMin - 1e-3f && g.yMax <= area.yMax + 1e-3f,
                    $"{what}: a {terrace.Pieces[i].Thing} hangs off the terrace");
                for (int j = 0; j < i; j++)
                {
                    Rect o = terrace.Pieces[j].Ground;
                    bool apart = g.xMax <= o.xMin + 0.02f || g.xMin >= o.xMax - 0.02f || g.yMax <= o.yMin + 0.02f || g.yMin >= o.yMax - 0.02f;
                    Assert.IsTrue(apart, $"{what}: a {terrace.Pieces[i].Thing} stands in a {terrace.Pieces[j].Thing}");
                }
            }
        }

        [Test]
        public void EachKindIsFurnishedAsItsPictureIs()
        {
            Rect deck = Rect.MinMaxRect(-14.0f, -8.0f, 14.0f, 8.0f);
            var taken = new List<Rect> { Rect.MinMaxRect(-14.0f, 4.0f, -10.0f, 8.0f) };   // the stair's hatch, in a corner

            RoofTerrace garden = RoofTerraces.Layout(RoofTerraceKind.Garden, 1234, deck, taken);
            Assert.IsNotNull(garden);
            AssertSound(garden, deck, taken, "garden");
            Assert.AreEqual(1, Count(garden, TerraceThing.Pavilion), "a garden terrace this size has its pavilion");
            Assert.Greater(Count(garden, TerraceThing.PlantBed), 3, "beds of planting along its edges");
            Assert.Greater(Count(garden, TerraceThing.Sofa) + Count(garden, TerraceThing.CafeTable) + Count(garden, TerraceThing.RoundBench), 1, "somewhere to sit");

            RoofTerrace fire = RoofTerraces.Layout(RoofTerraceKind.FireLounge, 1234, deck, taken);
            AssertSound(fire, deck, taken, "fire lounge");
            Assert.AreEqual(1, Count(fire, TerraceThing.FireTable), "the lounge is round its fire table");
            Assert.Greater(Count(fire, TerraceThing.Sofa), 1, "sofas along the fire");
            Assert.AreEqual(0, Count(fire, TerraceThing.Pool));

            RoofTerrace pool = RoofTerraces.Layout(RoofTerraceKind.PoolLounge, 1234, deck, taken);
            AssertSound(pool, deck, taken, "pool lounge");
            Assert.AreEqual(1, Count(pool, TerraceThing.Pool), "the lounge is beside its pool");
            Assert.Greater(Count(pool, TerraceThing.Lantern), 3, "lanterns down both sides of the water");

            RoofTerrace green = RoofTerraces.Layout(RoofTerraceKind.GreenRoof, 1234, deck, taken);
            Assert.IsNotNull(green);
            Assert.AreEqual(0, green.Pieces.Count, "a green roof is only its mat");

            Assert.IsNull(RoofTerraces.Layout(RoofTerraceKind.None, 1234, deck, taken));
            Assert.IsNull(RoofTerraces.Layout(RoofTerraceKind.Garden, 1234, Rect.MinMaxRect(0.0f, 0.0f, 6.0f, 5.0f), new List<Rect>()), "a roof too small to furnish");
        }

        /// <summary>Whatever the roof's size and whatever stands on it already, on every seed: nothing overlaps, nothing hangs off, nothing is laid over what was there.</summary>
        [Test]
        public void OnAnyRoofItsPiecesStandWholeOnClearDeck()
        {
            int laid = 0, pavilions = 0;
            for (int seed = 1; seed <= 400; seed++)
            {
                var rng = new DeterministicRandom(seed);
                float halfX = (float)rng.Range(4.0, 30.0), halfZ = (float)rng.Range(4.0, 22.0);
                Rect deck = Rect.MinMaxRect(-halfX, -halfZ, halfX, halfZ);
                var taken = new List<Rect>();
                int things = rng.Below(4);
                for (int k = 0; k < things; k++)
                {
                    float w = (float)rng.Range(1.5, halfX), d = (float)rng.Range(1.5, halfZ);
                    float x = (float)rng.Range(-halfX, halfX - w), z = (float)rng.Range(-halfZ, halfZ - d);
                    taken.Add(Rect.MinMaxRect(x, z, x + w, z + d));
                }
                taken.Add(Rect.zero);   // (a roof with no billboard hands in an empty one)
                foreach (RoofTerraceKind kind in Furnished)
                {
                    RoofTerrace terrace = RoofTerraces.Layout(kind, seed * 7919, deck, taken);
                    if (terrace == null)
                    {
                        continue;
                    }
                    laid++;
                    pavilions += Count(terrace, TerraceThing.Pavilion);
                    AssertSound(terrace, deck, taken, $"seed {seed}, {kind}, deck {halfX * 2.0f:F1} x {halfZ * 2.0f:F1}");
                    Assert.Greater(terrace.Pieces.Count, 0, $"seed {seed}, {kind}: a terrace with nothing on it");
                }
            }
            Assert.Greater(laid, 300, "too few roofs took a terrace to check");
            Assert.Greater(pavilions, 50, "too few had room for a pavilion");
        }

        [Test]
        public void TheBiggestClearRectangleKeepsOffWhatIsTaken()
        {
            Rect whole = Rect.MinMaxRect(0.0f, 0.0f, 20.0f, 10.0f);
            Assert.AreEqual(whole, RoofTerraces.LargestClear(whole, new List<Rect>()));
            // A block in the middle of one end: the rest of the roof beside it.
            Rect beside = RoofTerraces.LargestClear(whole, new List<Rect> { Rect.MinMaxRect(0.0f, 3.0f, 6.0f, 7.0f) });
            Assert.AreEqual(Rect.MinMaxRect(6.0f, 0.0f, 20.0f, 10.0f), beside);
            // A tower standing back from the front only: the strip before it.
            Rect strip = RoofTerraces.LargestClear(whole, new List<Rect> { Rect.MinMaxRect(-1.0f, 4.0f, 21.0f, 11.0f) });
            Assert.AreEqual(Rect.MinMaxRect(0.0f, 0.0f, 20.0f, 4.0f), strip);
        }

        /// <summary>In the city: terraces only on flat roofs behind a parapet of ordinary buildings, every kind among them, more downtown than among the homes, and most where a block stands back.</summary>
        [Test]
        public void SomeFlatRoofsAreTerracesMostWhereABlockStandsBack()
        {
            var byKind = new Dictionary<RoofTerraceKind, int>();
            int roofs = 0, terraces = 0, setbacks = 0, setbackTerraces = 0, plain = 0, plainTerraces = 0;
            foreach (BuildingSite site in TestSites.NearSpawn(World, 60))
            {
                if (!site.Exists)
                {
                    continue;
                }
                RoofTerraceKind kind = RoofTerraces.KindFor(site);
                bool could = !site.Params.IsSpecial && !site.Shell && site.Sides < 3 && !site.RoofSealed && site.Params.Mass != BuildingMass.Warehouse
                    && RoofShape.For(site).HasParapet && !TowerTop.For(site).Exists && RoofTerraces.ShareOf(site.Zone) > 0.0;
                if (kind != RoofTerraceKind.None)
                {
                    Assert.IsTrue(could, $"building {site.Id} ({site.Zone}): a terrace on a roof that cannot have one");
                    byKind[kind] = (byKind.TryGetValue(kind, out int n) ? n : 0) + 1;
                    terraces++;
                }
                if (!could)
                {
                    continue;
                }
                roofs++;
                if (site.HasRoofObstacle)
                {
                    setbacks++;
                    if (kind != RoofTerraceKind.None) setbackTerraces++;
                }
                else
                {
                    plain++;
                    if (kind != RoofTerraceKind.None) plainTerraces++;
                }
            }
            Debug.Log($"[RoofTerraces] {terraces} of {roofs} roofs that could; where a block stands back {setbackTerraces} of {setbacks}, elsewhere {plainTerraces} of {plain}; " +
                $"garden {Of(byKind, RoofTerraceKind.Garden)}, fire {Of(byKind, RoofTerraceKind.FireLounge)}, pool {Of(byKind, RoofTerraceKind.PoolLounge)}, " +
                $"green {Of(byKind, RoofTerraceKind.GreenRoof)}");
            Assert.Greater(terraces, 40, "need terraces to check");
            foreach (RoofTerraceKind kind in new[] { RoofTerraceKind.Garden, RoofTerraceKind.FireLounge, RoofTerraceKind.PoolLounge, RoofTerraceKind.GreenRoof })
            {
                Assert.Greater(Of(byKind, kind), 0, $"no {kind} in the city");
            }
            Assert.Less(terraces, roofs * 0.5f, "most roofs are terraces: the plant's roofs are the city's");
            Assert.Greater(setbackTerraces / (float)Mathf.Max(1, setbacks), plainTerraces / (float)Mathf.Max(1, plain), "a roof a block stands back on is likelier a terrace");
        }

        private static int Of(Dictionary<RoofTerraceKind, int> byKind, RoofTerraceKind kind) => byKind.TryGetValue(kind, out int n) ? n : 0;
    }
}
