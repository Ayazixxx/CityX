using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The small rules behind how a gun feels (owner, 2026-12-14: "make the bullet trails look better and just do what you can to improve the
    /// gunplay as a whole"; docs/FIREARMS.md).
    /// </summary>
    public sealed class GunplayTests
    {
        /// <summary>A gun that is always this long from its next shot.</summary>
        private sealed class StubGun : IEquippableGun, IFiresAtARate
        {
            public float FireCooldownRemaining { get; set; }
            public bool IsAutomatic { get; set; }
            public bool IsReloading => false;
            public event System.Action<GunShot> ShotResolved { add { } remove { } }
            public bool Fire(Vector3 origin, Vector3 direction, bool aiming, GameObject wielder) => true;
            public void TryReload() { }
            public string GetAmmoText() => "";
            public bool IsBarrelBlocked(Vector3 origin, Vector3 direction, GameObject wielder) => false;
            public void AimTrace(Vector3 origin, Vector3 direction, GameObject wielder, out Vector3 point, out bool barrelBlocked)
            {
                point = origin;
                barrelBlocked = false;
            }
        }

        private static readonly ControlState Press = new ControlState { Pressed = true, Held = true };
        private static readonly ControlState Nothing = default;

        [Test]
        public void APressAMomentTooEarlyFiresAsSoonAsTheGunCanAndOnlyOnce()
        {
            var trigger = new GunTrigger();
            var gun = new StubGun { FireCooldownRemaining = 0.05f };
            Assert.IsFalse(trigger.Pulls(gun, Press), "it fired between shots");
            gun.FireCooldownRemaining = 0.02f;
            Assert.IsFalse(trigger.Pulls(gun, Nothing), "it fired between shots");
            gun.FireCooldownRemaining = 0.0f;
            Assert.IsTrue(trigger.Pulls(gun, Nothing), "the early press was lost");
            Assert.IsFalse(trigger.Pulls(gun, Nothing), "one press fired twice");
        }

        [Test]
        public void APressFarTooEarlyIsNotKeptAndAPressOnAReadyGunFiresAtOnce()
        {
            var trigger = new GunTrigger();
            var gun = new StubGun { FireCooldownRemaining = 0.6f };
            trigger.Pulls(gun, Press);   // (the gun refuses this one itself)
            gun.FireCooldownRemaining = 0.0f;
            Assert.IsFalse(trigger.Pulls(gun, Nothing), "a press half a second early fired a shot of its own later on");
            Assert.IsTrue(trigger.Pulls(gun, Press));
        }

        [Test]
        public void AnAutomaticFiresForAsLongAsTheButtonIsHeld()
        {
            var trigger = new GunTrigger();
            var gun = new StubGun { IsAutomatic = true, FireCooldownRemaining = 0.05f };
            Assert.IsTrue(trigger.Pulls(gun, new ControlState { Held = true }));
            Assert.IsFalse(trigger.Pulls(gun, Nothing));
        }

        [Test]
        public void ATrailShowsWholeThenItsTailRunsToTheHit()
        {
            Assert.AreEqual(0.0f, BulletTracer.TailAt(0.0f), "the first frame does not show the whole path");
            Assert.AreEqual(0.0f, BulletTracer.TailAt(BulletTracer.WholeSeconds));
            Assert.AreEqual(1.0f, BulletTracer.TailAt(BulletTracer.LifetimeSeconds), 1e-4f, "it goes out with its tail still on the way");
            float before = 0.0f;
            for (float t = BulletTracer.WholeSeconds + 0.01f; t <= BulletTracer.LifetimeSeconds; t += 0.01f)
            {
                Assert.Greater(BulletTracer.TailAt(t), before, "the tail does not move on");
                before = BulletTracer.TailAt(t);
            }
        }

        [Test]
        public void TheLastFifthOfAMagazineRingsHigherAndHigher()
        {
            Assert.AreEqual(0.0f, GunFeel.LastRoundsPitch(20, 30), "two thirds full and it rings");
            Assert.AreEqual(0.0f, GunFeel.LastRoundsPitch(6, 30));
            float pitch = 0.0f;
            for (int left = 5; left >= 0; left--)
            {
                Assert.Greater(GunFeel.LastRoundsPitch(left, 30), pitch, $"{left} left does not ring higher than the one before");
                pitch = GunFeel.LastRoundsPitch(left, 30);
            }
            Assert.AreEqual(0.0f, GunFeel.LastRoundsPitch(0, 1), "a gun of one round rings on every shot");
        }

        [Test]
        public void AShotIsHeardGoingPastAHeadItMissesNotOneItHitsNorTheGunBesideIt()
        {
            var head = new Vector3(0.0f, 2.2f, 0.0f);
            Assert.IsTrue(ShotSounds.PassesNear(new Vector3(1.0f, 2.2f, -20.0f), new Vector3(1.0f, 2.2f, 20.0f), head, out Vector3 nearest));
            Assert.AreEqual(1.0f, nearest.x, 1e-3f);
            Assert.AreEqual(0.0f, nearest.z, 1e-3f);
            Assert.IsFalse(ShotSounds.PassesNear(new Vector3(5.0f, 2.2f, -20.0f), new Vector3(5.0f, 2.2f, 20.0f), head, out _), "five metres off");
            Assert.IsFalse(ShotSounds.PassesNear(new Vector3(0.2f, 2.2f, -20.0f), new Vector3(0.0f, 1.8f, -0.3f), head, out _), "it hit him");
            Assert.IsFalse(ShotSounds.PassesNear(new Vector3(0.5f, 2.0f, 0.5f), new Vector3(0.5f, 2.0f, 30.0f), head, out _), "his own gun, or one at his ear");
        }

        [Test]
        public void AHeadIsHitWhereTheLineGoesThroughItAndNotBesideItOrBehind()
        {
            var head = new Vector3(0.0f, 2.2f, 10.0f);
            Assert.IsTrue(Headshot.Meets(new Vector3(0.0f, 2.2f, 0.0f), Vector3.forward, head, 0.35f, out float distance));
            Assert.AreEqual(9.65f, distance, 1e-3f);
            Assert.IsTrue(Headshot.Meets(new Vector3(0.33f, 2.2f, 0.0f), Vector3.forward, head, 0.35f, out _), "the edge of it");
            Assert.IsFalse(Headshot.Meets(new Vector3(0.37f, 2.2f, 0.0f), Vector3.forward, head, 0.35f, out _), "past its edge");
            Assert.IsFalse(Headshot.Meets(new Vector3(0.0f, 1.5f, 0.0f), Vector3.forward, head, 0.35f, out _), "the chest");
            Assert.IsFalse(Headshot.Meets(new Vector3(0.0f, 2.2f, 20.0f), Vector3.forward, head, 0.35f, out _), "behind the shooter");
        }

        [Test]
        public void EveryGunHasAFlameAndOnlyTheOnesWithPowderDo()
        {
            Assert.Greater(FirearmProfile.Glock().FlameMetres, 0.0f);
            Assert.Greater(FirearmProfile.AK47().FlameMetres, FirearmProfile.Glock().FlameMetres);
            Assert.Greater(FirearmProfile.Shotgun().FlameMetres, FirearmProfile.AK47().FlameMetres);
            Assert.AreEqual(0.0f, FirearmProfile.Crossbow().FlameMetres, "a crossbow breathes fire");
            Assert.IsNull(FirearmProfile.AK47().LaserLight, "an AK fires light");
        }

        [Test]
        public void TheLaserGunsFireLightAndKickLessThanTheGunsTheyAreHeldLike()
        {
            FirearmProfile pistol = FirearmProfile.LaserPistol(), rifle = FirearmProfile.LaserRifle();
            foreach ((FirearmProfile laser, FirearmProfile like) in new[] { (pistol, FirearmProfile.Glock()), (rifle, FirearmProfile.AK47()) })
            {
                Assert.IsTrue(laser.IsLaser);
                Assert.IsNotNull(laser.LaserLight);
                Assert.AreEqual(0.0f, laser.CasingLength, $"{laser.DisplayName} throws out a brass case");
                Assert.AreEqual(like.Kind, laser.Kind);
                Assert.AreEqual(like.MotionResource, laser.MotionResource);
                Assert.AreEqual(like.HoldPosition, laser.HoldPosition, $"{laser.DisplayName} is not held where its reload holds it");
                Assert.Greater(laser.MagazineSize, like.MagazineSize);
                Assert.Less(laser.RecoilFor(0).y, like.RecoilFor(1).y);
                Assert.AreNotEqual(like.ItemId, laser.ItemId);
            }
            Assert.IsFalse(pistol.Automatic);
            Assert.IsTrue(rifle.Automatic, "the laser rifle is not an automatic");
            Assert.Less(rifle.Damage * rifle.FireRatePerSecond, FirearmProfile.AK47().Damage * FirearmProfile.AK47().FireRatePerSecond, "it out-guns the AK-47 and never kicks");
        }
    }
}
