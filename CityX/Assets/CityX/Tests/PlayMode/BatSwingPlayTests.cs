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
    /// THE BASEBALL BAT'S SWINGS ON THE REAL BODY (owner, 2026-11-27; docs/BAT_SWINGS.md): the clicks go swing, backswing, swing, each stepping the body
    /// forward and landing with the barrel out ahead; both hands hold the handle through every blow, the left lets go after the swing and has it again
    /// by the end; the bat stays out of the head and off the ground; at a sprint the swing takes nothing from the pace; and another player's copy
    /// swings as it is told.
    /// </summary>
    public sealed partial class BatSwingPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private readonly List<Object> _made = new List<Object>();
        private GameObject _body;
        private SwordWeapon _bat;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            _made.Add(ground);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            // (A thrown thing a bat sent back flies on, and lands to lie: not into the next test.)
            foreach (CityX.Weapons.ThrownBottle flying in CityX.Weapons.ThrownBottle.Flying.ToArray())
            {
                if (flying != null) Object.Destroy(flying.gameObject);
            }
            foreach (DroppedItem lying in Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
            {
                Object.Destroy(lying.gameObject);
            }
        }

#if UNITY_EDITOR
        private void MakeBody(bool copy)
        {
            _body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(_body);
            _body.GetComponent<PlayerInputReader>().enabled = false;
            _body.GetComponent<PlayerVitals>().InfiniteStamina = true;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/BaseballBat.prefab");
            Assert.IsNotNull(prefab, "no BaseballBat.prefab -- rebuild the scene");
            _bat = Object.Instantiate(prefab, new Vector3(20.0f, 1.0f, 20.0f), Quaternion.identity).GetComponent<SwordWeapon>();
            _made.Add(_bat.gameObject);
            Assert.IsTrue(_bat.IsBat, "the built bat is not marked a bat: rebuild it (BaseballBatBuilder)");
            if (copy)
            {
                // What NetworkedEquipmentSync does to a copy's item: mounted as a model only, its scripts off.
                _bat.MountCosmetic(_body);
                InertModel.Strip(_bat.gameObject);
            }
            else
            {
                _bat.OnEquip(_body, ItemInstanceData.None);
                _body.GetComponent<SoulsSwordCombat>().HitStopSeconds = 0.0f;
            }
        }

        private IEnumerator Frame(LocomotionInput keys, bool copy = false)
        {
            if (copy)
            {
                _body.GetComponentInChildren<Animator>().SetBool("Grounded", true);   // what NetworkedAnimatorSync hands a copy every tick
            }
            else
            {
                _body.GetComponent<SoulsSwordCombat>().Tick(Dt);
                _body.GetComponent<PlayerVitals>().TickHitstun(Dt);
                _body.GetComponent<PlayerLocomotion>().Tick(keys, Dt);
            }
            yield return null;
        }

        private static LocomotionInput Standing => new LocomotionInput { SwordEquipped = true };

        /// <summary>How far the left fist's middle is from its place on the handle, metres.</summary>
        private float LeftFistOffTheHandle()
        {
            Transform left = _body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
            Vector3 fist = SwordWeapon.FistPoint;
            return Vector3.Distance(left.TransformPoint(new Vector3(-fist.x, fist.y, fist.z)), _bat.transform.TransformPoint(SwordWeapon.DefaultSupportPoint));
        }

        /// <summary>The nearest the bat's barrel is to the middle of the head, metres.</summary>
        private float BarrelFromTheHead()
        {
            Vector3 head = _body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
            float nearest = float.MaxValue;
            for (float along = 0.3f; along <= _bat.BladeLength; along += 0.1f)
            {
                nearest = Mathf.Min(nearest, Vector3.Distance(head, _bat.transform.TransformPoint(new Vector3(0.0f, along, 0.0f))));
            }
            return nearest;
        }
#endif

        [UnityTest]
        public IEnumerator TheClicksGoSwingBackswingSwingEachSteppingForwardWithBothHandsOnTheHandle()
        {
#if UNITY_EDITOR
            MakeBody(false);
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var poser = _body.GetComponent<SwordPoseDriver>();
            for (int i = 0; i < 60; i++)
            {
                yield return Frame(Standing);
            }
            var thrown = new List<string>();
            var startedAt = new List<float>();
            var stoodAt = new List<float>();
            string last = null;
            var aheadIn = new Dictionary<int, Vector3>();
            float nearestTheHead = float.MaxValue, lowest = float.MaxValue;
            for (int f = 0; f < 150; f++)
            {
                if (f * Dt < 1.5f)
                {
                    combat.RequestLight(0.0f);   // the click mashed
                }
                yield return Frame(Standing);
                string attack = combat.CurrentAttack?.Animation;
                if (combat.Phase == SoulsPhase.Startup && attack != last)
                {
                    thrown.Add(attack);
                    startedAt.Add(f * Dt);
                    stoodAt.Add(_body.transform.position.z);
                }
                last = combat.Phase == SoulsPhase.Idle ? null : attack;
                if (poser.IsStriking && poser.ClipWeight > 0.99f)
                {
                    Assert.IsTrue(_body.GetComponent<PlayerLocomotion>().BakedPoseWeight > 0.9f, "the swing's clip is not on the body");
                    SwordStrikes.StrikeTiming timing = SwordStrikes.TimingOf(poser.Kind);
                    float seconds = poser.Progress * timing.Total;
                    // Both hands from the coil through the blow: after the swing the left hand lets go, and takes hold again as the next winds up
                    // (BatSwingTests measures the clips themselves).
                    if (seconds >= timing.WindUp && seconds <= timing.Contact)
                    {
                        Assert.Less(LeftFistOffTheHandle(), 0.04f, $"{poser.Kind} at {seconds:0.00} s: the left fist is off the handle");
                    }
                    // (The barrel turns some 75 degrees a frame as it lands: where it is furthest ahead in the blade's live window is the blow.)
                    if (poser.BladeIsLive)
                    {
                        Vector3 barrel = _body.transform.InverseTransformPoint(_bat.BladeTipWorld);
                        if (!aheadIn.TryGetValue(thrown.Count, out Vector3 best) || barrel.z > best.z)
                        {
                            aheadIn[thrown.Count] = barrel;
                        }
                    }
                    nearestTheHead = Mathf.Min(nearestTheHead, BarrelFromTheHead());
                    lowest = Mathf.Min(lowest, _bat.BladeTipWorld.y);
                }
            }
            TestContext.WriteLine($"thrown: {string.Join(", ", thrown)} at {string.Join(", ", startedAt.ConvertAll(t => t.ToString("0.00")))} s; stood at z {string.Join(", ", stoodAt.ConvertAll(z => z.ToString("0.00")))}; " +
                                  $"the barrel's end at each blow {string.Join(", ", new List<Vector3>(aheadIn.Values).ConvertAll(v => v.ToString("0.00")))}, {nearestTheHead:0.00} m from the head's middle at the nearest, {lowest:0.00} m off the ground at the lowest");
            Assert.GreaterOrEqual(thrown.Count, 3, "mashing the click did not chain three swings");
            Assert.AreEqual(SwordStrikes.BatSwingName, thrown[0]);
            Assert.AreEqual(SwordStrikes.BatBackswingName, thrown[1]);
            Assert.AreEqual(SwordStrikes.BatSwingName, thrown[2], "the chain does not go back and forth");
            Assert.AreEqual(0.62f, startedAt[1] - startedAt[0], 0.08f, "a blow about every 0.6 s, as the recording's");
            Assert.Greater(stoodAt[1] - stoodAt[0], 0.4f, "the swing did not step the body forward");
            Assert.Greater(stoodAt[2] - stoodAt[1], 0.5f, "the backswing did not step the body forward");
            for (int swing = 1; swing <= 3; swing++)
            {
                Assert.IsTrue(aheadIn.ContainsKey(swing), $"swing {swing} never went live");
                Assert.Greater(aheadIn[swing].z, 1.6f, $"swing {swing}: the barrel never came out ahead");
                Assert.Less(Mathf.Abs(aheadIn[swing].x), 1.0f, $"swing {swing}: the barrel is off to the side as it comes through the front");
            }
            Assert.Greater(nearestTheHead, FusedBodyShape.HeadRadius, "the bat went through the head");
            Assert.Greater(lowest, 0.1f, "the bat went into the ground");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AfterOneSwingTheBatHangsInTheRightHandAloneThenBothHandsCarryItAgain()
        {
#if UNITY_EDITOR
            MakeBody(false);
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var poser = _body.GetComponent<SwordPoseDriver>();
            for (int i = 0; i < 60; i++)
            {
                yield return Frame(Standing);
            }
            float carriedOff = LeftFistOffTheHandle();
            combat.RequestLight(0.0f);
            float furthestOff = 0.0f, lowest = float.MaxValue;
            bool hungOnTheRight = false;
            for (int f = 0; f < 120; f++)
            {
                yield return Frame(Standing);
                if (!poser.IsStriking)
                {
                    continue;
                }
                float off = LeftFistOffTheHandle();
                furthestOff = Mathf.Max(furthestOff, off);
                lowest = Mathf.Min(lowest, _bat.BladeTipWorld.y);
                Vector3 line = _body.transform.InverseTransformDirection(_bat.transform.up);
                Vector3 root = _body.transform.InverseTransformPoint(_bat.transform.position);
                hungOnTheRight |= off > 0.3f && root.x > 0.3f && line.y < -0.2f;
            }
            Assert.Greater(furthestOff, 0.4f, "the left hand never let go after the swing (the recording's holds the bat in one hand for a bit)");
            Assert.IsTrue(hungOnTheRight, "the bat never hung low on the right in the right hand alone");
            Assert.Greater(lowest, 0.1f, "hanging, the bat went into the ground");
            for (int i = 0; i < 40; i++)
            {
                yield return Frame(Standing);
            }
            Assert.IsFalse(poser.IsStriking);
            Assert.Less(LeftFistOffTheHandle(), carriedOff + 0.03f, "both hands do not carry the bat again after the swing");
#else
            yield break;
#endif
        }

        /// <summary>
        /// Owner, 2026-11-28 ("the clicking swing while moving feels bad", "do what you think would be best"): a swing out of a sprint steps the body in
        /// about two metres and plants it, at a stand as the blow is over; then the keys have it again and, held, the run goes on.
        /// </summary>
        [UnityTest]
        public IEnumerator SwungAtASprintTheSwingStepsInAndPlantsAndTheRunGoesOnAfterWhenAsked()
        {
#if UNITY_EDITOR
            MakeBody(false);
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var poser = _body.GetComponent<SwordPoseDriver>();
            var locomotion = _body.GetComponent<PlayerLocomotion>();
            LocomotionInput running = Standing;
            running.Move = Vector2.up;
            running.Sprint = true;
            // (PlayerInputReader takes the keys off a body the swing has: here the test does.)
            LocomotionInput Keys() => combat.TakesTheBody ? Standing : running;
            for (int i = 0; i < 90; i++)
            {
                yield return Frame(Keys());
            }
            combat.RequestLight(0.0f);
            Vector3 began = _body.transform.position, last = began;
            float wentWhileTaken = 0.0f, lastTaken = 0.0f, fastestTaken = 0.0f, fastestAfter = 0.0f, takenSeconds = 0.0f;
            bool taken = false, freed = false;
            for (int f = 0; f < 110; f++)
            {
                yield return Frame(Keys());
                float pace = Vector3.Distance(_body.transform.position, last) / Dt;
                last = _body.transform.position;
                if (combat.TakesTheBody)
                {
                    taken = true;
                    Assert.IsFalse(freed, "the swing took the body a second time with no click");
                    wentWhileTaken = _body.transform.position.z - began.z;
                    lastTaken = pace;
                    takenSeconds += Dt;
                    fastestTaken = Mathf.Max(fastestTaken, pace);
                    Assert.AreEqual(SwordStrikeKind.BatSwingRun, poser.Kind, "at a sprint the bat does not open with its swing, striding");
                    if (poser.Progress > 0.25f)
                    {
                        Assert.Greater(poser.ClipLegs, 0.95f, "the swing does not have the legs: they run on under it");
                    }
                }
                else if (taken)
                {
                    freed = true;
                    fastestAfter = Mathf.Max(fastestAfter, pace);
                }
            }
            TestContext.WriteLine($"taken {takenSeconds:0.00} s: went {wentWhileTaken:0.00} m, pace {fastestTaken:0.0} down to {lastTaken:0.0} m/s; after, up to {fastestAfter:0.0} m/s");
            Assert.IsTrue(taken, "the swing never took the body");
            // The same step every time, braked from the sprint to a stand by the end of the blow: no boost, and not run on through.
            Assert.That(wentWhileTaken, Is.InRange(1.7f, 2.5f), "out of a sprint the swing does not step the body in about two metres");
            Assert.Less(fastestTaken, locomotion.SprintSpeed * 1.1f, "the swing threw the body forward faster than it came in");
            Assert.Less(lastTaken, 2.0f, "the body was still running on as the blow ended: it is to plant");
            Assert.That(takenSeconds, Is.InRange(0.35f, 0.50f), "the keys do not have the body again as the blow is over");
            Assert.IsTrue(freed, "the swing never gave the body back");
            Assert.Greater(fastestAfter, locomotion.SprintSpeed * 0.95f, "with the keys still held, the run did not go on after the swing");
#else
            yield break;
#endif
        }
        [UnityTest]
        public IEnumerator AnotherPlayersCopySwingsItWhenToldTheSwingsName()
        {
#if UNITY_EDITOR
            MakeBody(true);
            var poser = _body.GetComponent<SwordPoseDriver>();
            for (int i = 0; i < 50; i++)
            {
                yield return Frame(default, true);
            }
            foreach ((string name, SwordStrikeKind kind) in new[] { (SwordStrikes.BatSwingName, SwordStrikeKind.BatSwing), (SwordStrikes.BatBackswingName, SwordStrikeKind.BatBackswing) })
            {
                _body.GetComponent<PlayerAnimationDriver>().PlayRemoteState(name);
                bool struck = false;
                float furthestAhead = 0.0f, mostBehind = 0.0f;
                for (int i = 0; i < 150 && (poser.IsStriking || i < 3); i++)
                {
                    yield return Frame(default, true);
                    if (poser.IsStriking)
                    {
                        struck = true;
                        Assert.AreEqual(kind, poser.Kind);
                        Vector3 barrel = _body.transform.InverseTransformPoint(_bat.BladeTipWorld);
                        furthestAhead = Mathf.Max(furthestAhead, barrel.z);
                        mostBehind = Mathf.Min(mostBehind, barrel.z);
                    }
                }
                Assert.IsTrue(struck, "the copy did not play " + name);
                Assert.Greater(furthestAhead, 1.6f, "the copy's barrel never came through the front in " + name);
                Assert.Less(mostBehind, -0.5f, "the copy never coiled the bat back behind it in " + name);
            }
#else
            yield break;
#endif
        }
    }
}
