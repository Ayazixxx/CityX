using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The bow's and the crossbow's rules (docs/ARCHERY.md): what the draw buys, an arrow's flight onto what the crosshair is on, what a bolt
    /// is, and the crossbow's profile.
    /// </summary>
    public sealed class ArcheryTests
    {
        [Test]
        public void TheDrawBuysRangeDamageAndSpeedUpToFull()
        {
            Assert.AreEqual(ArcheryRules.TapFlatRange, ArcheryRules.FlatRangeFor(0.0f), 1e-4f, "a tap is the least draw");
            Assert.AreEqual(ArcheryRules.TapFlatRange, ArcheryRules.FlatRangeFor(ArcheryRules.MinDraw), 1e-4f);
            Assert.AreEqual(ArcheryRules.FullFlatRange, ArcheryRules.FlatRangeFor(1.0f), 1e-4f);
            Assert.AreEqual(ArcheryRules.FullFlatRange, ArcheryRules.FlatRangeFor(3.0f), 1e-4f, "past full is full");
            Assert.Less(ArcheryRules.FlatRangeFor(0.5f), ArcheryRules.FullFlatRange);
            Assert.Greater(ArcheryRules.FlatRangeFor(0.5f), ArcheryRules.TapFlatRange);
            Assert.AreEqual(ArcheryRules.TapDamage, ArcheryRules.DamageFor(0.0f), 1e-4f);
            Assert.AreEqual(ArcheryRules.FullDamage, ArcheryRules.DamageFor(1.0f), 1e-4f);
            Assert.AreEqual(ArcheryRules.FullSpeed, ArcheryRules.SpeedFor(1.0f), 1e-4f);
            Assert.Greater(ArcheryRules.SpeedFor(1.0f), ArcheryRules.SpeedFor(0.2f), "a fuller draw flies faster, and so flatter");
        }

        /// <summary>Hanzo's bow (owner, 2026-12-06): full in three quarters of a second, all of it the pull; the next arrow comes to the string by itself.</summary>
        [Test]
        public void TheDrawIsHanzosAndTheNextArrowComesToTheStringByItself()
        {
            DrawnProfile bow = DrawnProfile.Bow;
            Assert.AreEqual(0.75f, bow.FullDrawSeconds, 1e-4f);
            Assert.IsTrue(bow.TrueFlight, "an arrow is a real thing from the string on");
            Assert.IsFalse(DrawnProfile.Slingshot.TrueFlight, "a pebble's hit is still decided at the loose");
            Assert.Greater(bow.ReloadSeconds, 0.3f);
            Assert.Less(bow.ReloadSeconds, bow.FullDrawSeconds, "fetching an arrow is quicker than drawing it");
            Assert.Less(20.0f / bow.SpeedFor(1.0f), 0.2f, "a full arrow is across twenty metres before a runner has gone a stride");
        }

        /// <summary>
        /// The arrow leaves the bow, beside the head, and comes down on what the crosshair is on, from a tap's reach to a full draw's: the
        /// loose is tilted up by exactly what the arrow falls on the way.
        /// </summary>
        [Test]
        public void AnArrowComesDownOnItsMarkAtEveryDrawAndHeight([Values(0.0f, 0.5f, 1.0f)] float draw, [Values(-6.0f, 0.0f, 9.0f)] float height)
        {
            var nock = new Vector3(0.45f, 2.15f, 0.1f);
            float speed = ArcheryRules.SpeedFor(draw);
            var mark = new Vector3(-0.4f, 2.15f + height, ArcheryRules.FlatRangeFor(draw));
            Vector3 velocity = ArrowFlight.Through(nock, mark, speed);
            Assert.AreEqual(speed, velocity.magnitude, 1e-2f);
            Vector3 across = new Vector3(mark.x - nock.x, 0.0f, mark.z - nock.z);
            float seconds = across.magnitude / new Vector3(velocity.x, 0.0f, velocity.z).magnitude;
            Assert.Less(Vector3.Distance(ArrowFlight.At(nock, velocity, seconds), mark), 0.02f, "it comes down through the mark");
            Assert.Less(Vector3.Angle(velocity, mark - nock), 12.0f, "the low arc, not a mortar's");
        }

        [Test]
        public void TheMarkIsWhatTheCrosshairIsOnWithinTheFlatRangeAndTheEndOfItPast()
        {
            Vector3 eye = new Vector3(0.9f, 2.6f, -3.0f), look = Vector3.forward, nock = new Vector3(0.45f, 2.15f, 0.1f);
            float flat = ArcheryRules.FlatRangeFor(1.0f);
            Assert.AreEqual(eye + look * 23.0f, ArrowFlight.Mark(eye, look, nock, flat, 23.0f), "what the crosshair is on");
            Vector3 end = eye + look * (3.1f + flat);
            Assert.Less(Vector3.Distance(end, ArrowFlight.Mark(eye, look, nock, flat, 400.0f)), 1e-3f, "further than the flat range: the end of it, so the arrow falls short");
            Assert.Less(Vector3.Distance(end, ArrowFlight.Mark(eye, look, nock, flat, null)), 1e-3f, "the sky: the same");
            // Loosed for the end of its flat range, a full arrow is well under a mark as far again.
            Vector3 velocity = ArrowFlight.Through(nock, end, ArcheryRules.SpeedFor(1.0f));
            Vector3 far = eye + look * (3.1f + 2.0f * flat);
            float seconds = (far.z - nock.z) / velocity.z;
            Assert.Less(ArrowFlight.At(nock, velocity, seconds).y, far.y - 1.0f, "past the flat range it falls short: a long shot is aimed above its mark");
        }

        [Test]
        public void AMarkOutOfReachIsShotAtAsHighAsCarriesFurthest()
        {
            Vector3 velocity = ArrowFlight.Through(Vector3.zero, new Vector3(0.0f, 0.0f, 5000.0f), 30.0f);
            Assert.AreEqual(45.0f, Vector3.Angle(velocity, Vector3.forward), 0.01f);
            Assert.AreEqual(Vector3.up * 30.0f, ArrowFlight.Through(Vector3.zero, Vector3.up * 0.2f, 30.0f), "an arm's length away it is shot at straight");
        }

        /// <summary>
        /// The bow on the back (owner, 2026-12-06: "make it so the bow is on his back and he grabs it"), by the body's own measures: flat
        /// behind the trunk, its grip where the left hand reaches it behind the waist, its limbs clear of the head, its string straight
        /// between the tips of its one curve.
        /// </summary>
        [Test]
        public void TheBowOnTheBackLiesBehindTheTrunkWithItsGripInTheLeftHandsReachAndClearOfTheHead()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Bow.prefab");
            Assert.IsNotNull(prefab, "no Bow.prefab -- rebuild the scene");
            var bow = prefab.GetComponent<BowWeapon>();
            Assert.AreEqual(BowWeapon.StringRest.z, bow.TopTip.localPosition.z, 1e-4f, "the string does not run straight between the tips");
            Assert.AreEqual(BowWeapon.StringRest.z, bow.BottomTip.localPosition.z, 1e-4f);
            Assert.Less(BowWeapon.StringRest.z, -0.2f, "the bow has no depth to its curve: the grip is all but on the string");

            BackCarry carry = BowWeapon.OnTheBack;
            var spine = new Vector3(0.0f, Mathf.Lerp(BodyRig.HipY, BodyRig.ShoulderY, BodyRig.SpineT), 0.0f);
            Vector3 On(Vector3 local) => spine + carry.Grip + carry.Turn * local;
            Vector3 grip = On(Vector3.zero);
            var leftShoulder = new Vector3(-BodyRig.ShoulderX, BodyRig.ShoulderY, 0.0f);
            Assert.Less(Vector3.Distance(grip, leftShoulder), BodyRig.ArmLength * BodyRig.WristT, "the grip on the back is out of the left hand's reach");
            Assert.Less(grip.x, 0.0f, "the grip is not on the left hand's side of the back");
            var head = new Vector3(0.0f, BodyRig.HeadCentreY, 0.0f);
            foreach ((string what, Vector3 point) in new[]
            {
                ("grip", grip), ("top tip", On(bow.TopTip.localPosition)), ("bottom tip", On(bow.BottomTip.localPosition)), ("string", On(BowWeapon.StringRest)),
            })
            {
                Assert.Less(point.z, -FusedBodyShape.TorsoRadius - 0.03f, $"the bow's {what} is in the back");
                Assert.Greater(Vector3.Distance(point, head), FusedBodyShape.HeadRadius + 0.1f, $"the bow's {what} is in the head");
                Assert.Greater(point.y, 0.5f, $"the bow's {what} drags by the feet");
            }
            Assert.Less(On(bow.TopTip.localPosition).x, 0.0f, "the top limb is not over the left shoulder");
        }

        [Test]
        public void ABoltHitsHarderAndFurtherThanAFullArrowAndTakesLongerToReload()
        {
            Assert.Greater(ArcheryRules.BoltDamage, ArcheryRules.FullDamage);
            Assert.Greater(ArcheryRules.BoltFlatRange, ArcheryRules.FullFlatRange);
            Assert.Greater(ArcheryRules.CrossbowReloadSeconds, ArcheryRules.FullDrawSeconds * 2.0f, "the crossbow pays for its damage in reload time");
            Assert.Greater(ArcheryRules.FullDamage, FirearmProfile.AK47().Damage, "a full arrow is worth more than an AK round for a second's draw");
        }

        [Test]
        public void TheCrossbowIsARifleWithOneBoltThatSpansItselfAndThrowsNoBrass()
        {
            FirearmProfile crossbow = FirearmProfile.Crossbow();
            Assert.IsTrue(crossbow.IsRifle, "it is held and aimed as a rifle");
            Assert.AreEqual(1, crossbow.MagazineSize);
            Assert.IsFalse(crossbow.Automatic);
            Assert.IsTrue(crossbow.ReloadsAfterEveryShot);
            Assert.AreEqual(ArcheryRules.CrossbowReloadSeconds, crossbow.EmptyReloadSeconds, 1e-4f, "every reload is from empty");
            Assert.AreEqual(0.0f, crossbow.CasingLength, "a crossbow ejects no casing");
            Assert.AreEqual(ArcheryRules.BoltFallSpeed, crossbow.ArrowFallSpeed, 1e-4f, "its shot is an arrow that falls past the range");
            Assert.AreEqual(ArcheryRules.BoltDamage, crossbow.Damage, 1e-4f);
            Assert.AreEqual(ArcheryRules.BoltFlatRange, crossbow.Range, 1e-4f);
            Assert.IsEmpty(crossbow.MotionResource, "no baked reload: a timer spans it");
            Assert.AreEqual(0.0f, FirearmProfile.AK47().ArrowFallSpeed, "a gun's shot is a bullet");
        }
    }
}
