using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The bow and the crossbow on the real body (docs/ARCHERY.md): the bow rides the back until the left hand takes it, and a click
    /// with it there is remembered until it is up; a full arrow takes its time and hits what the crosshair is on when it
    /// lands, a tap is a weak lob that still comes down on the crosshair within its reach, and past its flat range an arrow falls short;
    /// the hit is confirmed when the arrow lands; the next arrow is fetched before the next draw; letting go of the aim lets the string
    /// down; the archer stands side-on and draws beside the jaw, clear of the head all the way and seen past it from the aiming camera;
    /// the crossbow fires its bolt at once at full power and then spans for two and a half seconds; another player's copy draws with the
    /// archer and looses an arrow of its own.
    /// </summary>
    public sealed class ArcheryPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            public float Taken;
            public int Hits;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Taken += amount;
                Hits++;
                return HitResponse.Landed;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (ArrowProjectile arrow in Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None)) Object.Destroy(arrow.gameObject);
        }

        private GameObject Body(Vector3 at, float yawDegrees = 0.0f)
        {
#if UNITY_EDITOR
            if (_made.Count == 0)
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
                ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
                _made.Add(ground);
            }
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.Euler(0.0f, yawDegrees, 0.0f));
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            var archery = player.GetComponent<Archery>();
            if (archery == null)
            {
                archery = player.AddComponent<Archery>();
            }
            archery.ArrowPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ArcheryBuilderPaths.Arrow);
            Assert.IsNotNull(archery.ArrowPrefab, "no Arrow.prefab -- rebuild the scene");
            return player;
#else
            return null;
#endif
        }

        private T Weapon<T>(string path) where T : Component
        {
#if UNITY_EDITOR
            GameObject model = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path));
            Assert.IsNotNull(model, $"no {path} -- rebuild the scene");
            _made.Add(model);
            return model.GetComponent<T>();
#else
            return null;
#endif
        }

        private Dummy Target(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            go.transform.localScale = new Vector3(0.8f, 1.3f, 0.8f);
            // A primitive is born at the origin, inside the archer: synced now, or the controller's next move is shoved out of it (0.79 m, measured).
            Physics.SyncTransforms();
            _made.Add(go);
            return go.AddComponent<Dummy>();
        }

        /// <summary>The shot's origin and way, as the camera would give them: from the chest straight ahead.</summary>
        private static Vector3 Origin(GameObject player) => player.transform.position + Vector3.up * 1.6f + player.transform.forward * 0.3f;

        /// <summary>Holds the bow's click (or not), aiming (or not), for <paramref name="seconds"/>, ticking the body.</summary>
        private static IEnumerator Hold(GameObject player, BowWeapon bow, bool held, bool aiming, float seconds)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                bow.Draw(held, Origin(player), player.transform.forward, aiming, player, Step);
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y, Aiming = aiming }, Step);
                yield return null;
            }
        }

        private static IEnumerator Frames(GameObject player, float seconds)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                locomotion.Tick(new LocomotionInput { YawDegrees = player.transform.eulerAngles.y }, Step);
                yield return null;
            }
        }

        /// <summary>Lets go of the click and waits, at most <paramref name="seconds"/>, for <paramref name="until"/>.</summary>
        private static IEnumerator Wait(GameObject player, BowWeapon bow, bool aiming, float seconds, System.Func<bool> until)
        {
            for (float t = 0.0f; t < seconds && !until(); t += Step)
            {
                yield return Hold(player, bow, false, aiming, Step);
            }
        }

        private static ArrowProjectile Flying() =>
            System.Array.Find(Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None), a => !a.Cosmetic && a.CurrentPhase == ArrowProjectile.Phase.Falling);

        /// <summary>
        /// Hanzo's arrow (owner, 2026-12-06): a real thing from the string on. A full draw's is across 40 m in a third of a second, and hits
        /// what the crosshair was on, for full damage, when it gets there and not before.
        /// </summary>
        [UnityTest]
        public IEnumerator AFullArrowTakesItsTimeAndHitsWhatTheCrosshairIsOnWhenItLands()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            Dummy far = Target(new Vector3(0.0f, 1.6f, 40.0f));
            Vector3 stood = player.transform.position;
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, ArcheryRules.FullDrawSeconds + 0.1f);
            Assert.AreEqual(1.0f, bow.DrawShare, 1e-3f, "not fully drawn after three quarters of a second");
            Vector3 mark = Origin(player) + player.transform.forward * 39.3f;
            yield return Hold(player, bow, false, true, Step);
            Assert.AreEqual(0, far.Hits, "the arrow hit 40 m away the moment it was loosed");
            ArrowProjectile arrow = Flying();
            Assert.IsNotNull(arrow, "no arrow in the air");
            float flown = 0.0f;
            for (; flown < 2.0f && far.Hits == 0; flown += Step)
            {
                yield return Hold(player, bow, false, true, Step);
            }
            Assert.AreEqual(1, far.Hits, "a full draw did not hit the body 40 m ahead");
            Assert.That(flown, Is.InRange(0.15f, 0.45f), $"a full arrow took {flown:F2} s over 40 m");
            Assert.AreEqual(ArcheryRules.FullDamage, far.Taken, 0.5f);
            Assert.AreEqual(ArrowProjectile.Phase.Stuck, arrow.CurrentPhase);
            Assert.AreEqual(far.transform, arrow.StuckTo, "the arrow is not stuck in the body it hit");
            Vector3 head = arrow.transform.position + arrow.transform.forward * arrow.Length;
            Assert.Less(Vector3.Distance(head, mark), 0.5f, "the arrow did not land where the crosshair was");
            Assert.Less(Vector3.Distance(player.transform.position, stood), 0.15f, "the body moved while aiming and drawing with no movement input");
        }

        /// <summary>A tap is the least draw: a slow lob for the least damage, which still comes down on what the crosshair is on within its reach.</summary>
        [UnityTest]
        public IEnumerator ATapIsAWeakLobThatStillComesDownOnTheCrosshairWithinItsReach()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            Dummy near = Target(new Vector3(0.0f, 1.6f, 10.0f));
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, 0.03f);
            yield return Hold(player, bow, false, true, Step);
            ArrowProjectile arrow = Flying();
            Assert.IsNotNull(arrow, "a tap loosed no arrow");
            float flown = 0.0f;
            for (; flown < 2.0f && near.Hits == 0; flown += Step)
            {
                yield return Hold(player, bow, false, true, Step);
            }
            Assert.AreEqual(1, near.Hits, "a tap did not hit the body 10 m ahead");
            Assert.AreEqual(ArcheryRules.TapDamage, near.Taken, 0.5f, "a tap is the least draw's damage");
            Assert.Greater(flown, 0.2f, "a tap's arrow is as quick as a full draw's");
            Vector3 head = arrow.transform.position + arrow.transform.forward * arrow.Length;
            Assert.AreEqual(1.6f, head.y, 0.45f, "the lob did not come down at the crosshair's height");
        }

        /// <summary>
        /// The bow rides the back until it is wanted (owner, 2026-12-06: "make it so the bow is on his back and he grabs it when you hold
        /// right click or hold click, or just press click"): behind the trunk, the hand empty and open. The aim has the left hand reach
        /// back to its grip before it leaves the back, close on it and bring it round, an arrow on its string by then; the aim let go, it
        /// goes back where it rode.
        /// </summary>
        [UnityTest]
        public IEnumerator TheBowRidesTheBackUntilTheLeftHandTakesItForTheAim()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Animator animator = player.GetComponentInChildren<Animator>();
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine), leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            yield return Hold(player, bow, false, false, 0.4f);
            Assert.AreEqual(spine, bow.transform.parent, "the bow does not hang from the spine");
            Vector3 rodeAt = bow.transform.localPosition;
            Quaternion rode = bow.transform.localRotation;
            float torso = FusedBodyShape.TorsoRadius * locomotion.WorldHeight / BodyRig.StandingHeight;
            foreach ((string what, Vector3 point) in new[] { ("grip", bow.transform.position), ("top tip", bow.TopTip.position), ("bottom tip", bow.BottomTip.position) })
            {
                Assert.Greater(Vector3.Dot(spine.position - point, player.transform.forward), torso, $"the bow's {what} is not behind the back");
            }
            Assert.Greater(Vector3.Distance(leftHand.position, bow.transform.position), 0.3f, "the hand is on the bow with nothing held");
            Assert.Less(locomotion.LeftGrip, 0.1f, "the empty bow hand is a fist");
            Assert.IsFalse(bow.NockedArrow.gameObject.activeSelf, "an arrow is on the string of the bow on the back");

            float reached = float.MaxValue;
            float took = 0.0f;
            for (; took < 1.0f && !locomotion.BowTaken; took += Step)
            {
                yield return Hold(player, bow, false, true, Step);
                if (Vector3.Distance(bow.transform.localPosition, rodeAt) < 0.005f)
                {
                    reached = Mathf.Min(reached, Vector3.Distance(leftHand.position, bow.transform.position));
                }
            }
            Assert.IsTrue(locomotion.BowTaken, "aiming did not take the bow off the back");
            Assert.That(took, Is.InRange(PlayerLocomotion.BowTakeSeconds - 0.05f, PlayerLocomotion.BowTakeSeconds + 0.1f), $"taking the bow took {took:F2} s");
            Assert.Less(reached, 0.2f, $"the bow left the back with the hand {reached:F2} m from its grip");
            yield return Hold(player, bow, false, true, 0.2f);
            Assert.Less(Vector3.Distance(leftHand.position, bow.transform.position), 0.15f, "the bow is not in the bow hand");
            Assert.Greater(locomotion.LeftGrip, 0.9f, "the bow hand is not closed on the grip");
            Assert.IsTrue(bow.NockedArrow.gameObject.activeSelf, "taken, the bow has no arrow on its string");
            Assert.Less(Vector3.Distance(bow.NockedArrow.position, locomotion.BowNock), 0.02f, "the arrow is not in the string hand");

            yield return Hold(player, bow, false, false, PlayerLocomotion.BowTakeSeconds + 0.4f);
            Assert.Less(locomotion.BowRaise, 0.01f, "the bow stayed up with nothing held");
            Assert.Less(Vector3.Distance(bow.transform.localPosition, rodeAt), 1e-3f, "the bow was not put back where it rides");
            Assert.Less(Quaternion.Angle(bow.transform.localRotation, rode), 0.5f, "the bow was put back askew");
            Assert.Less(locomotion.LeftGrip, 0.1f, "the hand stayed a fist after putting the bow back");
        }

        /// <summary>
        /// A click with the bow on the back takes it: held, the draw starts once it is up; a tap let go before then is remembered, and
        /// looses the least draw from the string the moment the bow is up, never from the back.
        /// </summary>
        [UnityTest]
        public IEnumerator AClickWithTheBowOnTheBackTakesItAndATapIsLoosedOnceItIsUp()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            int loosed = 0;
            bool upAtTheLoose = true;
            bow.ShotResolved += shot =>
            {
                if (shot.Fired)
                {
                    loosed++;
                    upAtTheLoose &= locomotion.BowTaken;
                }
            };
            yield return Hold(player, bow, false, false, 0.3f);

            yield return Hold(player, bow, true, false, PlayerLocomotion.BowTakeSeconds * 0.5f);
            Assert.IsTrue(bow.Raised, "the click did not bring the bow off the back");
            Assert.IsFalse(bow.IsDrawing, "the bow is drawn while it is still coming off the back");
            for (float t = 0.0f; t < 0.6f && !bow.IsDrawing; t += Step)
            {
                yield return Hold(player, bow, true, false, Step);
            }
            Assert.IsTrue(bow.IsDrawing && locomotion.BowTaken, "the held click did not start the draw once the bow was up");
            yield return Hold(player, bow, false, false, Step);
            Assert.AreEqual(1, loosed, "letting go did not loose");

            yield return Hold(player, bow, false, false, BowWeapon.AfterLooseSeconds + PlayerLocomotion.BowTakeSeconds + 0.4f);
            Assert.Less(locomotion.BowRaise, 0.01f, "the bow did not go back on the back after the shot");
            foreach (ArrowProjectile old in Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            yield return Hold(player, bow, true, false, 2.0f * Step);
            yield return Hold(player, bow, false, false, Step);
            Assert.AreEqual(1, loosed, "an arrow left the bow while it was on the back");
            float waited = 0.0f;
            for (; waited < 1.0f && loosed < 2; waited += Step)
            {
                yield return Hold(player, bow, false, false, Step);
            }
            Assert.AreEqual(2, loosed, "a tap with the bow on the back was forgotten");
            Assert.IsTrue(upAtTheLoose, "an arrow was loosed before the bow was up");
            Assert.Less(waited, PlayerLocomotion.BowTakeSeconds + 0.1f, $"the tap's arrow went {waited:F2} s after the bow could have been up");
            ArrowProjectile arrow = Flying();
            Assert.IsNotNull(arrow, "the tap's arrow is not in the air");
            Assert.Greater(Vector3.Dot(arrow.transform.position - player.transform.position, player.transform.forward), 0.2f, "the tap's arrow did not leave from in front of the archer");
        }

        [UnityTest]
        public IEnumerator PastItsFlatRangeTheArrowFallsShortAndLandsInTheGround()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            Dummy far = Target(new Vector3(0.0f, 1.6f, 40.0f));
            yield return Hold(player, bow, false, true, 0.5f);
            // A tap at it: loosed for 12 m, the arrow comes down well short of 40.
            yield return Hold(player, bow, true, true, 0.03f);
            yield return Hold(player, bow, false, true, Step);
            ArrowProjectile arrow = Flying();
            Assert.IsNotNull(arrow, "no arrow in the air");
            yield return Wait(player, bow, true, ArcheryRules.FallSeconds, () => arrow == null || arrow.CurrentPhase == ArrowProjectile.Phase.Stuck);
            Assert.IsNotNull(arrow, "the arrow vanished instead of landing");
            Assert.AreEqual(ArrowProjectile.Phase.Stuck, arrow.CurrentPhase, "the arrow never landed");
            Assert.Less(arrow.transform.position.y, 1.0f, "it did not come down");
            Assert.Greater(arrow.transform.position.z, ArcheryRules.TapFlatRange - 1.0f, "it landed before its flat range ended");
            Assert.Less(arrow.transform.position.z, 39.0f, "it carried to the far body as if it never fell");
            Assert.AreEqual(0, far.Hits);
        }

        /// <summary>The loose thumps the camera and confirms nothing; the hit is confirmed when the arrow lands, with no second thump.</summary>
        [UnityTest]
        public IEnumerator TheHitIsConfirmedWhenTheArrowLandsNotWhenItIsLoosed()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            Target(new Vector3(0.0f, 1.6f, 30.0f));
            var shots = new List<GunShot>();
            bow.ShotResolved += shots.Add;
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, ArcheryRules.FullDrawSeconds + 0.1f);
            yield return Hold(player, bow, false, true, Step);
            Assert.AreEqual(1, shots.Count, "the loose was not told");
            Assert.IsTrue(shots[0].Fired && !shots[0].Arrived && !shots[0].HitDamageable, "the loose claimed a hit before its arrow had flown");
            Assert.Greater(shots[0].RecoilPitchDegrees, 0.0f, "a full draw's loose does not thump the camera");
            yield return Wait(player, bow, true, 2.0f, () => shots.Count > 1);
            Assert.AreEqual(2, shots.Count, "the arrow's landing was not told");
            Assert.IsTrue(shots[1].Arrived && !shots[1].Fired, "the landing was told as another shot");
            Assert.IsTrue(shots[1].HitDamageable, "the landing in a body was not confirmed");
            Assert.AreEqual(0.0f, shots[1].RecoilPitchDegrees, "the landing kicked the camera");
        }

        /// <summary>
        /// The arrow is on the string before the click, so a draw is all pull; after a loose the archer fetches the next from the quiver by
        /// himself, and a click held through that starts the next draw the moment it is on the string.
        /// </summary>
        [UnityTest]
        public IEnumerator TheNextArrowIsFetchedToTheStringBeforeTheNextDraw()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return Hold(player, bow, false, true, 0.5f);
            Assert.IsTrue(bow.NockedArrow.gameObject.activeSelf, "aimed, there is no arrow on the string");
            yield return Hold(player, bow, true, true, 0.1f);
            Assert.Greater(locomotion.BowPull, 0.2f, "a tenth of a second into the draw the string has hardly moved: the draw is not all pull");

            yield return Hold(player, bow, true, true, ArcheryRules.FullDrawSeconds);
            yield return Hold(player, bow, false, true, Step);
            yield return Hold(player, bow, true, true, 0.1f);
            Assert.IsFalse(bow.IsDrawing, "the next draw started before the next arrow was fetched");
            Assert.IsFalse(bow.NockedArrow.gameObject.activeSelf, "the loosed arrow is still on the string");
            yield return Hold(player, bow, true, true, ArcheryRules.RenockSeconds * 0.5f);
            Assert.IsTrue(bow.NockedArrow.gameObject.activeSelf, "the hand has been to the quiver and has no arrow");
            yield return Hold(player, bow, true, true, ArcheryRules.RenockSeconds * 0.5f);
            Assert.IsTrue(bow.IsDrawing, "the held click did not start the next draw once the arrow was on the string");
        }

        /// <summary>
        /// Red Dead's way out of a draw: the aim let go with the click still held lets the string down, and no shot goes when the click is
        /// let go after. Both let go together is a shot.
        /// </summary>
        [UnityTest]
        public IEnumerator LettingGoOfTheAimWithTheClickHeldLetsTheStringDownWithNoShot()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            int loosed = 0;
            bow.ShotResolved += shot => loosed += shot.Fired ? 1 : 0;
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, 0.5f);
            yield return Hold(player, bow, true, false, BowWeapon.LetDownSeconds + 0.1f);
            Assert.IsFalse(bow.IsDrawing, "the string was not let down");
            yield return Hold(player, bow, true, false, 0.3f);
            Assert.IsFalse(bow.IsDrawing, "the click still held drew the bow again by itself");
            yield return Hold(player, bow, false, false, 0.2f);
            Assert.AreEqual(0, loosed, "a let-down draw loosed its arrow");
            Assert.IsTrue(bow.NockedArrow == null || Flying() == null, "an arrow is in the air");

            // Both buttons let go together (the aim a few frames first): the shot goes.
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, 0.5f);
            yield return Hold(player, bow, true, false, 0.05f);
            yield return Hold(player, bow, false, false, Step);
            Assert.AreEqual(1, loosed, "letting go of both buttons together did not loose");

            // Drawn from the hip (no aim at all), letting go looses.
            yield return Hold(player, bow, false, false, ArcheryRules.RenockSeconds + 0.4f);
            yield return Hold(player, bow, true, false, 0.4f);
            Assert.IsTrue(bow.IsDrawing && bow.Raised, "the bow does not draw from the hip");
            yield return Hold(player, bow, false, false, Step);
            Assert.AreEqual(2, loosed, "a draw from the hip did not loose");
            Assert.IsTrue(bow.Raised, "the bow came down the moment it loosed: the next arrow is fetched with it up");
        }

        /// <summary>
        /// The archer's stance (docs/ARCHERY.md): side-on, the bow arm out and all but straight, the string hand drawn to outside the right
        /// jaw with its elbow behind the arrow, the arrow lying along the aim from that hand to past the bow; and through the whole of it --
        /// the aim, the draw, the loose, the reach to the quiver and the arrow brought back -- neither hand nor the arrow goes into the head
        /// (it was drawn into the face from a square-on chest).
        /// </summary>
        [UnityTest]
        public IEnumerator TheArcherStandsSideOnAndDrawsBesideTheJawClearOfTheHeadAllTheWay()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Animator animator = player.GetComponentInChildren<Animator>();
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand), rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            float headRadius = FusedBodyShape.HeadRadius * locomotion.WorldHeight / BodyRig.StandingHeight;
            Vector3 aim = player.transform.forward, right = player.transform.right;
            float nearest = float.MaxValue;
            string nearestWhat = "";

            void Clear(string moment)
            {
                foreach ((string what, float distance) in new[]
                {
                    ("the string hand", Vector3.Distance(rightHand.position, head.position)),
                    ("the arrow's nock", Vector3.Distance(locomotion.BowNock, head.position)),
                    ("the bow hand", Vector3.Distance(leftHand.position, head.position)),
                    ("the bow arm", DismemberRules.DistanceToSegment(head.position, leftElbow.position, leftHand.position)),
                    ("the arrow", bow.NockedArrow.gameObject.activeSelf
                        ? DismemberRules.DistanceToSegment(head.position, bow.NockedArrow.position, bow.NockedArrow.position + bow.NockedArrow.forward * ArcheryRules.ArrowLength)
                        : float.MaxValue),
                })
                {
                    if (distance < nearest)
                    {
                        nearest = distance;
                        nearestWhat = $"{what} {moment}";
                    }
                }
            }

            IEnumerator Through(bool held, bool aiming, float seconds, string moment)
            {
                for (float t = 0.0f; t < seconds; t += Step)
                {
                    yield return Hold(player, bow, held, aiming, Step);
                    if (locomotion.BowRaise > 0.99f)
                    {
                        Clear(moment);
                    }
                }
            }

            yield return Hold(player, bow, false, false, 0.3f);
            Assert.Less(locomotion.BowRaise, 0.01f, "the bow is up with nothing held");
            yield return Through(false, true, 0.5f, "aimed");
            Assert.Greater(locomotion.BowRaise, 0.99f, "aiming did not bring the bow up");
            Assert.Greater(Vector3.Dot(bow.transform.forward, aim), 0.98f, "the bow does not point the way the body aims");
            float cant = Vector3.Angle(bow.transform.up, Vector3.up);
            Assert.AreEqual(PlayerLocomotion.BowCantDegrees, cant, 2.0f, "the bow is not canted in the fist");
            Assert.Greater(Vector3.Dot(bow.transform.up, right), 0.0f, "the bow's top limb leans in toward the head");
            float aimedAhead = Vector3.Dot(leftHand.position - head.position, aim);

            yield return Through(true, true, ArcheryRules.FullDrawSeconds + 0.4f, "drawing");
            Assert.Greater(locomotion.BowDraw, 0.99f, "the draw did not reach full");
            Assert.Greater(Vector3.Dot(leftShoulder.position - rightShoulder.position, aim), 0.4f, "the archer is not side-on: the left shoulder does not lead");
            Assert.Greater(Vector3.Angle(leftShoulder.position - leftElbow.position, leftHand.position - leftElbow.position), 140.0f, "the bow arm is crooked at full draw");
            Assert.Greater(Vector3.Dot(leftHand.position - head.position, aim), aimedAhead + 0.15f, "the bow is not pushed out as the string comes back");
            Vector3 nock = locomotion.BowNock;
            Assert.Greater(Vector3.Dot(nock - head.position, right), headRadius, "the arrow is not drawn to outside the head");
            Assert.Less(Vector3.Distance(nock, head.position), headRadius * 1.6f, "the string hand is not drawn to the jaw");
            Assert.Less(Vector3.Dot(rightElbow.position - rightHand.position, aim), -0.15f, "the string arm's elbow is not behind the arrow");
            Assert.IsTrue(bow.NockedArrow.gameObject.activeSelf, "no arrow on the string at full draw");
            Assert.Less(Vector3.Distance(bow.NockedArrow.position, nock), 0.02f, "the arrow's nock is not in the string hand's hook");
            Assert.Greater(Vector3.Dot(bow.NockedArrow.forward, aim), 0.995f, "the drawn arrow does not lie along the aim");
            float pastTheBow = Vector3.Dot(bow.NockedArrow.position + bow.NockedArrow.forward * ArcheryRules.ArrowLength - bow.transform.position, aim);
            Assert.That(pastTheBow, Is.InRange(0.02f, 0.2f), $"at full draw the arrow's head is {pastTheBow:F2} m past the bow");
            Vector3 stringMiddle = bow.transform.TransformPoint(bow.String.GetPosition(1));
            Assert.Less(Vector3.Distance(stringMiddle, nock), 0.02f, "the string is not drawn to the hand");

            yield return Through(false, true, ArcheryRules.RenockSeconds + 0.3f, "after the loose");
            Assert.Less(Vector3.Distance(bow.transform.TransformPoint(bow.String.GetPosition(1)), bow.transform.TransformPoint(bow.RestPoint)), 0.02f, "the string did not go home");
            Assert.IsTrue(bow.NockedArrow.gameObject.activeSelf, "the next arrow is not on the string");
            Assert.Greater(nearest, headRadius + 0.02f, $"{nearestWhat} is in the head ({nearest:F2} m from its middle, its radius {headRadius:F2})");
        }

        /// <summary>
        /// Seen from the game's own camera aimed in, as the player sees it: at full draw the bow's grip and limbs and the string hand all
        /// show past the head (from a square-on chest the head hid the bow and the whole draw).
        /// </summary>
        [UnityTest]
        public IEnumerator FromTheAimingCameraTheBowAndTheStringHandShowPastTheHead()
        {
            GameObject player = Body(Vector3.zero);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            var cameraObject = new GameObject("AimCam");
            _made.Add(cameraObject);
            cameraObject.AddComponent<Camera>();
            var rig = cameraObject.AddComponent<ThirdPersonCamera>();
            rig.Target = player.transform;
            rig.Yaw = player.transform.eulerAngles.y;
            rig.IsAiming = true;
            yield return Hold(player, bow, false, true, 0.5f);
            yield return Hold(player, bow, true, true, ArcheryRules.FullDrawSeconds + 0.6f);

            Animator animator = player.GetComponentInChildren<Animator>();
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head), rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            float headRadius = FusedBodyShape.HeadRadius * player.GetComponent<PlayerLocomotion>().WorldHeight / BodyRig.StandingHeight;
            Vector3 eye = cameraObject.transform.position;
            float headAcross = Mathf.Asin(Mathf.Clamp01(headRadius / Vector3.Distance(eye, head.position))) * Mathf.Rad2Deg;
            foreach ((string what, Vector3 point) in new[]
            {
                ("the string hand", rightHand.position), ("the arrow's nock", player.GetComponent<PlayerLocomotion>().BowNock),
                ("the bow's grip", bow.transform.position), ("the bow's top tip", bow.TopTip.position), ("the bow's bottom tip", bow.BottomTip.position),
            })
            {
                float off = Vector3.Angle(point - eye, head.position - eye);
                Assert.Greater(off, headAcross + 1.0f, $"{what} is seen over the head from the aiming camera ({off:F1} degrees off its middle, the head {headAcross:F1} across)");
            }
        }

        /// <summary>Where the game's camera sits: behind the body, above it and off to its right (docs, the Saints Row framing).</summary>
        private static Vector3 Camera(GameObject player) =>
            player.transform.position + Vector3.up * 3.2f - player.transform.forward * 5.0f + player.transform.right * 0.87f;

        /// <summary>
        /// The bolt and the arrow are shown leaving the weapon, not the camera (owner, 2026-10-29: "the crossbow trail and bolt ... come from
        /// behind the camera instead of from the tip of the crossbow"; "check if its doing the same thing" of the bow).
        /// </summary>
        [UnityTest]
        public IEnumerator TheBoltLeavesTheCrossbowsTipAndTheArrowTheBowNotTheCamera()
        {
            GameObject player = Body(new Vector3(0.0f, 0.05f, 0.0f));
            var crossbow = Weapon<PistolWeapon>(ArcheryBuilderPaths.Crossbow);
            crossbow.OnEquip(player, ItemInstanceData.None);
            Target(new Vector3(0.0f, 1.6f, 30.0f));
            yield return Frames(player, 0.6f);
            Vector3 eye = Camera(player);
            Assert.IsTrue(crossbow.Fire(eye, (new Vector3(0.0f, 1.6f, 30.0f) - eye).normalized, true, player), "the loaded crossbow did not fire");
            ArrowProjectile bolt = Object.FindFirstObjectByType<ArrowProjectile>();
            Assert.IsNotNull(bolt, "no bolt was shown");
            Vector3 tip = crossbow.transform.TransformPoint(crossbow.Profile.MuzzleLocal);
            Assert.Less(Vector3.Distance(bolt.transform.position, tip), 0.2f, "the bolt did not leave the crossbow's tip");
            Object.Destroy(bolt.gameObject);
            crossbow.OnUnequip(player);
            yield return null;

            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(player, ItemInstanceData.None);
            yield return Hold(player, bow, true, true, ArcheryRules.FullDrawSeconds + 0.2f);
            Vector3 hand = player.GetComponent<PlayerLocomotion>().BowNock;
            bow.Draw(false, Camera(player), player.transform.forward, true, player, Step);
            ArrowProjectile arrow = Object.FindFirstObjectByType<ArrowProjectile>();
            Assert.IsNotNull(arrow, "no arrow was loosed");
            Assert.Less(Vector3.Distance(arrow.transform.position, hand), 0.3f, "the arrow did not leave the bow's string");
            Assert.Greater(Vector3.Distance(arrow.transform.position, Camera(player)), 3.0f, "the arrow left the camera");
        }

        [UnityTest]
        public IEnumerator TheCrossbowFiresItsBoltAtOnceAtFullPowerThenSpansForTwoAndAHalfSeconds()
        {
            // On the ground, not in it: a gun's shot spreads in the air, and a body spawned level with the ground reads as airborne.
            GameObject player = Body(new Vector3(0.0f, 0.05f, 0.0f));
            var crossbow = Weapon<PistolWeapon>(ArcheryBuilderPaths.Crossbow);
            crossbow.OnEquip(player, ItemInstanceData.None);
            Dummy far = Target(new Vector3(0.0f, 1.6f, 50.0f));
            yield return Frames(player, 0.6f);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Assert.IsTrue(locomotion.IsGrounded, "setup: the archer is not on the ground (an airborne shot spreads)");
            Assert.IsTrue(crossbow.Fire(Origin(player), player.transform.forward, true, player), "the loaded crossbow did not fire");
            Assert.AreEqual(1, far.Hits, "the bolt did not hit the body 50 m ahead at once");
            Assert.AreEqual(ArcheryRules.BoltDamage, far.Taken, 0.5f);
            yield return null;
            Assert.IsTrue(crossbow.IsReloading, "it did not start spanning after its shot");
            yield return Frames(player, 1.0f);
            Assert.IsFalse(crossbow.Fire(Origin(player), player.transform.forward, true, player), "it fired while still being spanned");
            Assert.AreEqual(1, far.Hits);
            yield return Frames(player, ArcheryRules.CrossbowReloadSeconds);
            Assert.IsFalse(crossbow.IsReloading, "still spanning after its time");
            Assert.IsTrue(crossbow.Fire(Origin(player), player.transform.forward, true, player), "spanned, it did not fire again");
            Assert.AreEqual(2, far.Hits);
            ArrowProjectile[] arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(arrows.Length, 1, "no bolt was shown");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyDrawsWithTheArcherAndLoosesAnArrowOfItsOwn()
        {
            GameObject archer = Body(Vector3.zero);
            GameObject copy = Body(new Vector3(20.0f, 0.0f, 0.0f), 90.0f);
            BowWeapon bow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            bow.OnEquip(archer, ItemInstanceData.None);
            BowWeapon copyBow = Weapon<BowWeapon>(ArcheryBuilderPaths.Bow);
            copyBow.MountCosmetic(copy);
            var archery = archer.GetComponent<Archery>();
            var copyArchery = copy.GetComponent<Archery>();
            archery.Fired += copyArchery.PlayRemote;
            var copyLocomotion = copy.GetComponent<PlayerLocomotion>();

            Transform copySpine = copy.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Spine);
            Transform copyLeftHand = copy.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
            yield return Hold(archer, bow, false, false, 0.2f);
            Assert.AreEqual(copySpine, copyBow.transform.parent, "the copy's bow does not ride its back");
            Assert.Greater(Vector3.Dot(copySpine.position - copyBow.transform.position, copy.transform.forward), 0.2f, "the copy's bow is not behind its back");

            yield return Hold(archer, bow, true, true, 0.8f);
            Assert.Greater(copyLocomotion.BowRaise, 0.9f, "the copy's bow is not up");
            Assert.Less(Vector3.Distance(copyLeftHand.position, copyBow.transform.position), 0.15f, "the copy has not taken its bow off its back");
            Assert.Greater(copyLocomotion.BowDraw, 0.3f, "the copy is not drawing with the archer");
            Assert.IsTrue(copyBow.NockedArrow.gameObject.activeSelf, "the copy's bow has no arrow on its string");
            yield return Hold(archer, bow, false, true, 0.1f);
            Assert.IsFalse(copyBow.NockedArrow.gameObject.activeSelf, "the copy's arrow is still on its string after the loose");
            ArrowProjectile[] arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None);
            Assert.IsTrue(System.Array.Exists(arrows, a => a.Cosmetic), "the copy loosed no arrow of its own");
            Assert.IsTrue(System.Array.Exists(arrows, a => !a.Cosmetic), "the archer's own arrow is missing");
            // The archer's bow stays up while the next arrow is fetched, then comes down; the copy's with it.
            yield return Hold(archer, bow, false, false, BowWeapon.AfterLooseSeconds + Archery.RemoteGraceSeconds + 0.5f);
            Assert.Less(copyLocomotion.BowRaise, 0.1f, "the copy's bow did not come down with the archer's");
            Assert.Greater(Vector3.Dot(copySpine.position - copyBow.transform.position, copy.transform.forward), 0.2f, "the copy's bow did not go back on its back");
            archery.Fired -= copyArchery.PlayRemote;
        }
    }

    /// <summary>Where the archery prefabs are (ArcheryBuilder is editor-only; a PlayMode test cannot name it).</summary>
    internal static class ArcheryBuilderPaths
    {
        public const string Bow = "Assets/CityX/Weapons/Bow.prefab";
        public const string Arrow = "Assets/CityX/Weapons/Arrow.prefab";
        public const string Crossbow = "Assets/CityX/Weapons/Crossbow.prefab";
    }
}
