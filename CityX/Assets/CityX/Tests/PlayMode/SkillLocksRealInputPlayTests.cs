using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE SKILLS, FROM THE REAL KEYS IN THE REAL SCENE (owner, 2026-10-14). The number keys cast whatever is in their slot of the bar, once it is
    /// learnt; Dash, Climb, Recovery and Super Jump work only once learnt (vaulting always does); a brand new character has vaulting only.
    /// </summary>
    public sealed class SkillLocksRealInputPlayTests : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private Scene _scene;
        private Keyboard _keyboard;
        private GameObject _wall;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            if (_wall != null) Object.Destroy(_wall);
            foreach (IceShardProjectile shard in Object.FindObjectsByType<IceShardProjectile>(FindObjectsSortMode.None))
            {
                Object.Destroy(shard.gameObject);
            }
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float elapsed = 0.0f; elapsed < seconds; elapsed += Time.deltaTime)
            {
                yield return null;
            }
        }

        /// <summary>Loads the city, finds its own player (not one left over from another test) and waits for it to land.</summary>
        private IEnumerator Stage(System.Action<PlayerInputReader> done)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            PlayerInputReader input = null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (input == null) input = root.GetComponentInChildren<PlayerInputReader>(true);
            }
            Assert.IsNotNull(input, "no player in the real scene");
            var locomotion = input.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
            {
                yield return null;
            }
            Assert.IsTrue(locomotion.IsGrounded, "setup failed -- the real player never settled on the ground");
            yield return Wait(0.3f);
            done(input);
#else
            yield break;
#endif
        }

        /// <summary>Makes the body a brand new character's: vaulting, and the points given.</summary>
        private static PlayerSkills MakeNew(PlayerInputReader input, int points)
        {
            PlayerSkills skills = input.GetComponent<PlayerSkills>();
            Assert.IsNotNull(skills, "the player has no skills");
            skills.Load(CharacterSave.Create("New", Color.white));
            skills.SetPoints(points);
            Assert.IsFalse(skills.Knows(SkillCatalog.Climb));
            return skills;
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANewCharactersKeysCastOnlyWhatIsLearntAndOnTheBar()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 1);
            var rage = input.GetComponent<BloodrageAbility>();

            yield return Tap(_keyboard.digit8Key);
            Assert.IsFalse(rage.IsActive, "8 cast Bloodrage for a character who never learnt it");
            yield return Tap(_keyboard.digit1Key);
            Assert.IsFalse(rage.IsActive);

            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.Bloodrage));
            Assert.AreEqual(0, skills.Bar.SlotOf(SkillCatalog.Bloodrage), "learnt, it went to the first empty slot");
            yield return Tap(_keyboard.digit8Key);
            Assert.IsFalse(rage.IsActive, "8 is empty: the old key means nothing now");
            yield return Tap(_keyboard.digit1Key);
            Assert.IsTrue(rage.IsActive, "1 holds Bloodrage now");
        }

        [UnityTest]
        public IEnumerator ASpellMovedToKeyZeroCastsFromThere()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = input.GetComponent<PlayerSkills>();
            skills.LearnEverything();
            skills.Bar.Load(SkillCatalog.DefaultBar);
            Assert.AreEqual(2, skills.Bar.SlotOf(SkillCatalog.IceShards), "setup: the ice shards on 3, as always");
            var caster = input.GetComponent<IceShardCaster>();
            Assert.IsNotNull(caster, "the player has no ice shards -- rebuild the scene");

            Assert.IsTrue(skills.PutOnBar(9, SkillCatalog.IceShards));
            yield return Tap(_keyboard.digit3Key);
            yield return Wait(0.2f);
            Assert.AreEqual(0, caster.ShotsFired, "3 no longer holds the ice shards");

            yield return Tap(_keyboard.digit0Key);
            Assert.IsTrue(caster.IsVolleying || caster.ShotsFired > 0, "0 should cast the ice shards now");
        }

        [UnityTest]
        public IEnumerator DashingNeedsTheDashSkill()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 0);
            var locomotion = input.GetComponent<PlayerLocomotion>();

            yield return Tap(_keyboard.leftShiftKey);
            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsFalse(locomotion.IsDashing, "a double tap of Shift dashed without Dash learnt");
            Release(_keyboard.leftShiftKey);
            yield return Wait(0.5f);

            skills.SetPoints(1);
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.Dash));
            yield return Tap(_keyboard.leftShiftKey);
            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsTrue(locomotion.IsDashing, "a double tap of Shift should dash once Dash is learnt");
            Release(_keyboard.leftShiftKey);
            var vitals = input.GetComponent<PlayerVitals>();
            Assert.AreEqual(vitals.MaxStamina - PlayerVitals.DodgeStamina, vitals.Stamina, 1.0f, "an empty-handed dodge costs what one with a sword does");
            Assert.Greater(vitals.InvulnerableRemaining, PlayerLocomotion.DashSeconds + 0.1f, "and keeps the body as safe");
        }

        /// <summary>
        /// Owner, 2026-12-16: "make jumping more forgiving". Space a moment after the ground has gone from under the feet still jumps, and Space just before
        /// landing jumps on landing; with Super Jump, whose jump goes when Space is let go, too.
        /// </summary>
        [UnityTest]
        public IEnumerator SpaceJustPastAnEdgeOrJustBeforeLandingStillJumps([Values(false, true)] bool superJump)
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 2);
            if (superJump)
            {
                Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.DoubleJump));
                Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.SuperJump));
            }
            var locomotion = input.GetComponent<PlayerLocomotion>();
            var controller = input.GetComponent<CharacterController>();
            int doubles = 0;
            locomotion.DoubleJumped += () => doubles++;
            const float High = 2.5f;

            IEnumerator StandOnABlockAndTakeItAway()
            {
                Vector3 ground = input.transform.position;
                _wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _wall.transform.position = ground + Vector3.up * (High - 0.5f);
                _wall.transform.localScale = new Vector3(3.0f, 1.0f, 3.0f);
                controller.enabled = false;
                input.transform.position = ground + Vector3.up * (High + 0.05f);
                controller.enabled = true;
                Physics.SyncTransforms();
                yield return Wait(0.4f);
                Assert.IsTrue(locomotion.IsGrounded, "setup: not standing on the block");
                Object.Destroy(_wall);
                yield return null;
            }

            yield return StandOnABlockAndTakeItAway();
            for (int i = 0; i < 100 && locomotion.IsGrounded; i++) yield return null;
            yield return Wait(JumpGrace.LateSeconds * 0.4f);
            Assert.IsFalse(locomotion.IsGrounded, "setup: still standing");
            yield return Tap(_keyboard.spaceKey);
            Assert.Greater(locomotion.VerticalVelocity, 3.0f, "a jump just past the edge is lost");
            Assert.AreEqual(0, doubles, "it took the jump the body has in the air");
            for (int i = 0; i < 4000 && !locomotion.IsGrounded; i++) yield return null;
            yield return Wait(0.3f);

            if (superJump)
            {
                yield break;   // (with Double Jump learnt, which comes before it, Space in the air is that at once)
            }
            float floor = input.transform.position.y;
            yield return StandOnABlockAndTakeItAway();
            for (int i = 0; i < 4000 && input.transform.position.y - floor > -locomotion.VerticalVelocity * JumpGrace.EarlySeconds * 0.6f; i++) yield return null;
            Assert.IsFalse(locomotion.IsGrounded, "setup: down already");
            yield return Tap(_keyboard.spaceKey);
            Assert.Less(locomotion.VerticalVelocity, 0.0f, "setup: it jumped in the air");
            float rose = 0.0f;
            for (float waited = 0.0f; waited < 0.4f; waited += Time.deltaTime)
            {
                rose = Mathf.Max(rose, locomotion.VerticalVelocity);
                yield return null;
            }
            Assert.Greater(rose, 3.0f, "a jump pressed just before landing is lost");
        }

        [UnityTest]
        public IEnumerator ClimbingAWallNeedsTheClimbSkill()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 0);
            var climbing = input.GetComponent<PlayerClimbing>();

            // A tall wall just ahead of where the camera looks, so W walks straight at it.
            Camera camera = Camera.main;
            Vector3 ahead = camera != null ? camera.transform.forward : input.transform.forward;
            ahead.y = 0.0f;
            ahead.Normalize();
            _wall = new GameObject("TestWall");
            _wall.transform.position = input.transform.position + ahead * 1.7f + Vector3.up * 14.0f;
            _wall.transform.rotation = Quaternion.LookRotation(ahead);
            _wall.AddComponent<BoxCollider>().size = new Vector3(14.0f, 30.0f, 1.0f);
            Physics.SyncTransforms();

            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.spaceKey);
            yield return Wait(0.8f);
            Assert.IsFalse(climbing.IsClimbing, "held Space at a wall climbed it without Climb learnt");
            Release(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.wKey);
            yield return Wait(1.0f);

            skills.SetPoints(1);
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.Climb));
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.spaceKey);
            for (float t = 0.0f; t < 1.2f && !climbing.IsClimbing; t += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(climbing.IsClimbing, "held Space at a wall should grab it once Climb is learnt");
            Release(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.wKey);
        }

        [UnityTest]
        public IEnumerator HoldingSpaceChargesASuperJumpOnlyOnceItIsLearnt()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 0);
            var locomotion = input.GetComponent<PlayerLocomotion>();
            Animator animator = input.GetComponentInChildren<Animator>();

            float plainRise = 0.0f;
            yield return HeldJump(locomotion, animator, rise => plainRise = rise, expectCharging: false);
            Assert.Greater(plainRise, 0.3f, "setup: an ordinary jump should leave the ground");
            for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
            {
                yield return null;
            }
            yield return Wait(0.5f);

            skills.SetPoints(2);
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.DoubleJump), "Super Jump comes after Double Jump");
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.SuperJump));
            var vitals = input.GetComponent<PlayerVitals>();
            float healthBefore = vitals.Health;
            float chargedRise = 0.0f;
            yield return HeldJump(locomotion, animator, rise => chargedRise = rise, expectCharging: true);
            Debug.Log($"CityX super jump: plain jump rose {plainRise:0.00} m, a full charge {chargedRise:0.00} m");
            Assert.Greater(chargedRise, plainRise * 3.0f, "a full charge should go far higher than an ordinary jump");
            Assert.Greater(chargedRise, PlayerVitals.SafeFallDistance, "setup: the leap should rise past the safe fall for the next check to mean anything");
            for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
            {
                yield return null;
            }
            yield return Wait(0.3f);
            Assert.AreEqual(healthBefore, vitals.Health, 0.01f, "landing a super jump back on the street it left should not hurt");
        }

        /// <summary>
        /// DOUBLE JUMP (owner, 2026-11-27: "add double jump to the movement skill tree"): Space again in the air jumps once more, only once it is
        /// learnt, once a time off the ground, and landing gives it back. Real keys in the real city.
        /// </summary>
        [UnityTest]
        public IEnumerator SpaceInTheAirJumpsAgainOnlyOnceDoubleJumpIsLearntAndOnceATimeOffTheGround()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 2);
            var locomotion = input.GetComponent<PlayerLocomotion>();
            int doubles = 0;
            locomotion.DoubleJumped += () => doubles++;

            // Up, and Space again on the way up: the rise it makes, and whether it jumped again.
            IEnumerator JumpTwice(System.Action<float> rose)
            {
                for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
                {
                    yield return null;
                }
                yield return Wait(0.3f);
                float ground = locomotion.transform.position.y, top = ground;
                yield return Tap(_keyboard.spaceKey);
                for (int i = 0; i < 18; i++)
                {
                    top = Mathf.Max(top, locomotion.transform.position.y);
                    yield return null;
                }
                Assert.IsFalse(locomotion.IsGrounded, "setup: the first jump did not leave the ground");
                yield return Tap(_keyboard.spaceKey);
                yield return Tap(_keyboard.spaceKey);   // a third press is not a third jump
                for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
                {
                    top = Mathf.Max(top, locomotion.transform.position.y);
                    yield return null;
                }
                rose(top - ground);
            }

            float plain = 0.0f;
            yield return JumpTwice(r => plain = r);
            Assert.AreEqual(0, doubles, "Space in the air jumped again before Double Jump was learnt");

            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.Dash), "Double Jump comes after Dash");
            Assert.AreEqual(SkillBook.Refusal.None, skills.TryLearn(SkillCatalog.DoubleJump));
            float twice = 0.0f;
            yield return JumpTwice(r => twice = r);
            Debug.Log($"CityX double jump: one jump rose {plain:0.00} m, a double jump {twice:0.00} m");
            Assert.AreEqual(1, doubles, "Space in the air did not jump again exactly once");
            Assert.Greater(twice, plain * 1.5f, "the second jump did not take the body much higher");

            // Landed, it has its air jump back.
            yield return JumpTwice(r => twice = r);
            Assert.AreEqual(2, doubles, "landing did not give the air jump back");
        }

        /// <summary>
        /// RECOVERY (owner, 2026-11-08, Saints Row IV's; part of everyone's moves since 2026-11-28: "space to recover after ragdolled for a sec should be
        /// apart of the base moveset"): thrown into the air, Space flips the body back onto its feet once it has been down a second, nothing learnt;
        /// sooner, Space does nothing to a body that is still flying.
        /// </summary>
        [UnityTest]
        public IEnumerator SpaceFlipsAThrownBodyBackOntoItsFeetOnceItHasBeenDownASecondWithNothingLearnt()
        {
            PlayerInputReader input = null;
            yield return Stage(i => input = i);
            PlayerSkills skills = MakeNew(input, 0);
            var vitals = input.GetComponent<PlayerVitals>();
            var ragdoll = input.GetComponent<Ragdoll>();
            var locomotion = input.GetComponent<PlayerLocomotion>();

            vitals.KnockDown(new Vector3(0.0f, 9.0f, 3.0f));
            Assert.IsTrue(ragdoll.IsLimp, "setup: not thrown");
            yield return Wait(0.3f);
            yield return Tap(_keyboard.spaceKey);
            Assert.IsTrue(ragdoll.IsLimp && !ragdoll.IsRecovering, "Space flipped a thrown body up before it had been down a second");
            yield return Wait(Ragdoll.RecoverAfterSeconds);
            Assert.IsTrue(ragdoll.IsLimp, "setup: up again before the second was out");
            Press(_keyboard.spaceKey);
            yield return null;
            Assert.IsTrue(ragdoll.IsRecovering, "down a second, Space did not flip the body back up (nothing learnt: everyone has it)");
            Release(_keyboard.spaceKey);
            for (float t = 0.0f; t < 4.0f && (ragdoll.IsLimp || !locomotion.IsGrounded); t += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsFalse(ragdoll.IsLimp, "the flip never handed the body back");
            Assert.IsTrue(locomotion.IsGrounded, "it never landed");
            Animator animator = input.GetComponentInChildren<Animator>();
            float headOverFeet = animator.GetBoneTransform(HumanBodyBones.Head).position.y - input.transform.position.y;
            Assert.Greater(headOverFeet, 1.6f, "it should land on its feet, upright");
        }

        /// <summary>Holds Space for longer than a full charge, lets go, and reports how far the body rose.</summary>
        private IEnumerator HeldJump(PlayerLocomotion locomotion, Animator animator, System.Action<float> rose, bool expectCharging)
        {
            float startY = locomotion.transform.position.y;
            float topY = startY;
            Press(_keyboard.spaceKey);
            bool charged = false;
            for (float t = 0.0f; t < PlayerInputReader.ChargedJumpMaxHoldSeconds + 0.2f; t += Time.deltaTime)
            {
                yield return null;
                charged |= animator.GetBool("ChargingJump");
                topY = Mathf.Max(topY, locomotion.transform.position.y);
            }
            Assert.AreEqual(expectCharging, charged, expectCharging ? "holding Space should crouch to charge" : "Space charged without Super Jump learnt");
            Release(_keyboard.spaceKey);
            for (float t = 0.0f; t < 3.5f; t += Time.deltaTime)
            {
                yield return null;
                topY = Mathf.Max(topY, locomotion.transform.position.y);
            }
            rose(topY - startY);
        }
    }
}
