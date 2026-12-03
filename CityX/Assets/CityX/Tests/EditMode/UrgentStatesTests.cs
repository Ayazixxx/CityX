using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// Which of the things another player's body does are shown as soon as they are heard of, and which wait until the body is shown where they were
    /// done (docs/MULTIPLAYER_MOVEMENT.md, "In step").
    /// </summary>
    public sealed class UrgentStatesTests
    {
        [Test]
        public void WhatAPlayerAnswersOrIsAnsweredByIsShownAtOnce()
        {
            foreach (string name in new[]
            {
                AttackGlint.StateName, BlockDeflectEffect.StateName, BlockDeflectEffect.ClashStateName, SwordStrikes.DeflectName(1), SwordStrikes.ParryName,
                FistGuard.HitName, FistGuard.ParryName, HitReactions.NameFor(HitDirection.Front, false), HitReactions.NameFor(HitDirection.Back, true),
                HitImpactEffects.NameFor(HitDirection.Left, true), PlayerAnimationDriver.HoboShotName, PlayerAnimationDriver.HoboStruckName,
                PlayerAnimationDriver.TalkOverName, PlayerAnimationDriver.TalkAgainName,
            })
            {
                Assert.IsTrue(UrgentStates.Has(name), $"'{name}' waits for the body: a player would see it late");
            }
        }

        [Test]
        public void WhatBelongsToWhereTheBodyIsWaits()
        {
            foreach (string name in new[]
            {
                FistStrikes.RightStraightName, FistStrikes.UppercutName, FistGuard.RaiseName, FistGuard.LowerName, SwordStrikes.Cut2HName, SwordStrikes.Finisher1HName,
                SwordStrikes.Guard1HName, SwordStrikes.Rebound1HName, SwordStrikes.BatSwingName, SwordStrikes.ChainLashName, GunReload.TacticalName,
                GunReload.FireName, PlayerAnimationDriver.GroundSlamName, PlayerAnimationDriver.ClawSwipeName, PlayerAnimationDriver.WeaponDrawnName,
                PlayerAnimationDriver.UpperEmptyStateName, "NoSuchState", "", null,
            })
            {
                Assert.IsFalse(UrgentStates.Has(name), $"'{name}' is shown before the body has got to where it was done");
            }
        }
    }
}
