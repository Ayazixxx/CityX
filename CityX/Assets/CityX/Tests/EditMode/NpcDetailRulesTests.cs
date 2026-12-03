using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// How much of an enemy is worked out (NpcDetailRules; owner, 2026-12-03: "lets do that why not make this game run as smoothly as possible";
    /// docs/CROWD_TEST.md): all of him near a player or fighting one, less far off and off the screen, and no flicker on the line between.
    /// </summary>
    public sealed class NpcDetailRulesTests
    {
        private const float Far = NpcDetailRules.FullWithin + NpcDetailRules.Slack + 1.0f;

        private static CrowdTier Tier(CrowdTier now, float metres, float unseenFor = 0.0f, bool busy = false, bool near = false, bool fightsAPlayer = false) =>
            NpcDetailRules.Tier(now, new NpcDetailRules.Look
            {
                Metres = metres,
                UnseenFor = unseenFor,
                Busy = busy,
                PlayerWithinReach = near,
                FightsAPlayer = fightsAPlayer,
            });

        [Test]
        public void NearTheCameraHeIsInFullAndFarOffLighter()
        {
            Assert.AreEqual(CrowdTier.Full, Tier(CrowdTier.Light, NpcDetailRules.FullWithin));
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Full, Far));
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Light, Far));
        }

        [Test]
        public void WalkingAlongTheLineHeStaysAsHeIs()
        {
            float between = NpcDetailRules.FullWithin + NpcDetailRules.Slack * 0.5f;
            Assert.AreEqual(CrowdTier.Full, Tier(CrowdTier.Full, between), "just past the line he is thinned already: he would flicker along it");
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Light, between), "not yet back within the line he is in full again");
        }

        [Test]
        public void OffTheScreenForAMomentAndCalmNothingOfHimIsPosed()
        {
            Assert.AreEqual(CrowdTier.Unseen, Tier(CrowdTier.Light, Far, NpcDetailRules.UnseenAfter));
            Assert.AreEqual(CrowdTier.Unseen, Tier(CrowdTier.Full, 5.0f, NpcDetailRules.UnseenAfter), "near the camera but behind it, with no player there");
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Light, Far, NpcDetailRules.UnseenAfter * 0.5f), "a camera swinging past him stops him at once");
        }

        [Test]
        public void FightingSomebodyHeKeepsThePoseHisBlowsComeFrom()
        {
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Light, Far, 10.0f, busy: true));
            Assert.AreEqual(CrowdTier.Light, Tier(CrowdTier.Unseen, Far, 10.0f, busy: true), "set on while unseen, he is still left out");
        }

        [Test]
        public void FightingAPlayerOrWithOneInReachHeIsAlwaysInFull()
        {
            foreach (CrowdTier now in new[] { CrowdTier.Full, CrowdTier.Light, CrowdTier.Unseen })
            {
                Assert.AreEqual(CrowdTier.Full, Tier(now, 500.0f, 10.0f, fightsAPlayer: true));
                Assert.AreEqual(CrowdTier.Full, Tier(now, 500.0f, 10.0f, busy: true, fightsAPlayer: true));
                Assert.AreEqual(CrowdTier.Full, Tier(now, 500.0f, 10.0f, near: true));
            }
        }

        [Test]
        public void HisShadowGoesPieceByPieceWithDistanceAndIsWholeWhileHeIsInFull()
        {
            const float small = NpcDetailRules.WholeShadowWithin, all = NpcDetailRules.ShadowWithin, slack = NpcDetailRules.Slack;
            Assert.AreEqual(ShadowShare.Whole, NpcDetailRules.Shadow(ShadowShare.Whole, CrowdTier.Light, small + slack));
            Assert.AreEqual(ShadowShare.BigPieces, NpcDetailRules.Shadow(ShadowShare.Whole, CrowdTier.Light, small + slack + 1.0f));
            Assert.AreEqual(ShadowShare.BigPieces, NpcDetailRules.Shadow(ShadowShare.BigPieces, CrowdTier.Light, small + 1.0f), "given back before the line");
            Assert.AreEqual(ShadowShare.Whole, NpcDetailRules.Shadow(ShadowShare.BigPieces, CrowdTier.Light, small));
            Assert.AreEqual(ShadowShare.BigPieces, NpcDetailRules.Shadow(ShadowShare.BigPieces, CrowdTier.Light, all + slack));
            Assert.AreEqual(ShadowShare.None, NpcDetailRules.Shadow(ShadowShare.BigPieces, CrowdTier.Light, all + slack + 1.0f));
            Assert.AreEqual(ShadowShare.None, NpcDetailRules.Shadow(ShadowShare.None, CrowdTier.Light, all + 1.0f), "given back before the line");
            Assert.AreEqual(ShadowShare.BigPieces, NpcDetailRules.Shadow(ShadowShare.None, CrowdTier.Light, all));
            Assert.AreEqual(ShadowShare.Whole, NpcDetailRules.Shadow(ShadowShare.None, CrowdTier.Full, 500.0f), "fighting a player far off, he casts no shadow");
        }

        [Test]
        public void OnlyUnseenDoesHeSitFramesOutAndNotWhereAnotherPlayerMaySeeHim()
        {
            Assert.AreEqual(1, NpcDetailRules.ThinksEvery(CrowdTier.Full, false));
            Assert.AreEqual(1, NpcDetailRules.ThinksEvery(CrowdTier.Light, false));
            Assert.AreEqual(NpcDetailRules.UnseenThinksEvery, NpcDetailRules.ThinksEvery(CrowdTier.Unseen, false));
            Assert.AreEqual(1, NpcDetailRules.ThinksEvery(CrowdTier.Unseen, true), "on another player's screen he walks in hops");
        }

        [Test]
        public void ThroughASightHeIsAsIfNearer()
        {
            Assert.AreEqual(40.0f, NpcDetailRules.Apparent(40.0f, ThirdPersonCamera.DefaultFieldOfView), 1e-3f);
            Assert.Less(NpcDetailRules.Apparent(40.0f, 10.0f), 10.0f, "looked at through a scope he is worked out as if from afar");
        }
    }
}
