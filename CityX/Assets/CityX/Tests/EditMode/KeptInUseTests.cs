using System.Collections.Generic;
using CityX.Core;
using CityX.World;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// What is kept in bounds is not thrown out while it is in use (CityX.Core.KeptInUse), and the footbridges are kept that way: the
    /// bridges of the buildings round the player are still at hand however many other buildings' have been worked out since. Kept by
    /// "clear the lot when it is full", they went each time it filled, and the next blow on a wall worked out every building near it
    /// again on the game's own thread (30 to 46 ms of a frame: WindowSprayFramePlayTests late in a full run).
    /// </summary>
    public sealed class KeptInUseTests
    {
        private const int AgeSize = 100;

        [Test]
        public void WhatIsAskedForStaysHoweverMuchElseIsKept()
        {
            var kept = new KeptInUse<int, string>(AgeSize);
            kept.Keep(-1, "in use");
            for (int i = 0; i < AgeSize * 20; i++)
            {
                kept.Keep(i, "passing");
                if (i % (AgeSize / 2) == 0)
                {
                    Assert.IsTrue(kept.TryGetValue(-1, out string still), $"what is in use was thrown out after {i} others");
                    Assert.AreEqual("in use", still);
                }
            }
        }

        [Test]
        public void WhatNobodyAsksForGoesAndNoMoreThanTwoAgesAreKept()
        {
            var kept = new KeptInUse<int, int>(AgeSize);
            kept.Keep(-1, 7);
            for (int i = 0; i < AgeSize * 20; i++)
            {
                kept.Keep(i, i);
                Assert.LessOrEqual(kept.Count, AgeSize * 2, "more is kept than two ages hold");
            }
            Assert.IsFalse(kept.TryGetValue(-1, out _), "what nobody asked for through twenty ages is still kept");
            Assert.IsTrue(kept.TryGetValue(AgeSize * 20 - 1, out int last), "the newest is not kept");
            Assert.AreEqual(AgeSize * 20 - 1, last);
        }

        [Test]
        public void KeptAgainItHasItsNewValueAndClearedItHasNothing()
        {
            var kept = new KeptInUse<string, int>(AgeSize);
            kept.Keep("a", 1);
            kept.Keep("a", 2);
            Assert.IsTrue(kept.TryGetValue("a", out int value));
            Assert.AreEqual(2, value);
            Assert.AreEqual(1, kept.Count);
            kept.Clear();
            Assert.IsFalse(kept.TryGetValue("a", out _));
            Assert.AreEqual(0, kept.Count);
        }

        /// <summary>
        /// The real footbridges: some buildings with bridges, asked for now and then as the game asks for the ones round the player,
        /// while more buildings than the limit are worked out. Each time they are asked for, their bridges are still at hand
        /// (Footbridges.Cached), not to be worked out again.
        /// </summary>
        [Test]
        public void TheBridgesOfBuildingsInUseAreStillAtHandAfterMoreThanTheLimitOfOthers()
        {
            var world = new CityWorld(CitySeed.Default);
            Footbridges.Reset();
            try
            {
                var near = new List<BuildingSite>();
                int asked = 0, rounds = 0;
                for (int id = 0; id < world.BuildingCount && asked < Footbridges.CacheLimit * 2 + 500; id++)
                {
                    BuildingSite site = world.Building(id);
                    if (!Footbridges.Eligible(site))
                    {
                        continue;
                    }
                    bool has = Footbridges.For(world, site).Length > 0;
                    asked++;
                    if (has && near.Count < 40 && asked < 500)
                    {
                        near.Add(site);
                    }
                    if (asked % 500 == 0)
                    {
                        rounds++;
                        foreach (BuildingSite inUse in near)
                        {
                            Assert.Greater(Footbridges.Cached(inUse).Length, 0,
                                $"the bridges of building {inUse.Id}, asked for all along, were thrown out by the time {asked} buildings were worked out");
                            Footbridges.For(world, inUse);
                        }
                    }
                }
                Assert.Greater(asked, Footbridges.CacheLimit + 500, "setup: the city has too few buildings to fill what is kept");
                Assert.Greater(near.Count, 10, "setup: few buildings with bridges");
                Assert.Greater(rounds, Footbridges.CacheLimit / 500, "setup: they were not asked for past the limit");
            }
            finally
            {
                Footbridges.Reset();
            }
        }
    }
}
