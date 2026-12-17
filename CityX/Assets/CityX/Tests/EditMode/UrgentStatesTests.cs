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
                HitImpactEffects.NameFor(HitDirection.Left, true), HoboHurtNews.NameFor(true, HoboHurtNews.Nobody), HoboHurtNews.NameFor(false, 3),
                PlayerAnimationDriver.TalkOverName, PlayerAnimationDriver.TalkAgainName,
            })
            {
                Assert.IsTrue(UrgentStates.Has(name), $"'{name}' waits for the body: a player would see it late");
            }
        }

        /// <summary>A hobo hurt is announced with the player who did it, when it is known.</summary>
        [Test]
        public void AHoboHurtIsReadBackWithWhoDidIt()
        {
            foreach (int striker in new[] { HoboHurtNews.Nobody, 0, 12 })
            {
                foreach (bool byGun in new[] { true, false })
                {
                    Assert.IsTrue(HoboHurtNews.TryParse(HoboHurtNews.NameFor(byGun, striker), out bool gunRead, out int strikerRead));
                    Assert.AreEqual(byGun, gunRead);
                    Assert.AreEqual(striker, strikerRead);
                }
            }
            foreach (string other in new[] { "hobo_struck:", "hobo_struck:-4", "hobo_struck:x", "hobo_strucked", "weapon_drawn", "", null })
            {
                Assert.IsFalse(HoboHurtNews.TryParse(other, out _, out _), $"'{other}' was read as a hobo hurt");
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
