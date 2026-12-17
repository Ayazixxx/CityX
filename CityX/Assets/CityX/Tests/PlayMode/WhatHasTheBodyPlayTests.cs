using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.UI;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// WHAT HAS THE BODY, AND WHAT HAPPENS WHEN IT LETS GO: a wall, a ledge, a vault, a ladder, a seat, flight gear, a menu, the frost and
    /// the ragdoll each take the frame from the input reader. The player's own prefab on a flat floor, its reader running.
    /// </summary>
    public sealed class WhatHasTheBodyPlayTests : InputTestFixture
    {
        private const float Step = 1.0f / SteadyFrameTime.FramesPerSecond;

        private const float WallFace = 0.7f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keys;
        private GameObject _player;
        private PlayerInputReader _reader;
        private PlayerVitals _vitals;
        private PlayerLocomotion _locomotion;
        private CharacterController _controller;
        private Ragdoll _ragdoll;

        public override void Setup()
        {
            base.Setup();
            _keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        [TearDown]
        public void TearDownScene()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            Ladders.Clear();
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ThrownLimpItLetsGoAndTheStandingCapsuleStaysOff([Values("wall", "wall run", "ledge", "vault", "ladder")] string hold)
        {
            yield return Stage(hold == "wall run" ? 3.0f : 0.05f);
            System.Func<bool> held = Take(hold);
            yield return Frames(3);
            Assert.IsTrue(held(), $"setup: the {hold} has not got the body");

            _vitals.KnockDown(new Vector3(0.0f, 2.0f, -3.0f));
            Assert.IsTrue(_ragdoll.IsLimp, "setup: the knockdown did not throw the body");
            Assert.IsFalse(held(), $"lying limp, the body still has hold of the {hold}: it is taken back there once it is up");
            yield return Frames(2);
            Assert.IsFalse(_controller.enabled, "the standing capsule was switched on round the limp body");
        }

        [UnityTest]
        public IEnumerator KilledInAFallItComesBackToLifeWhereItLiesNotWhereItWasHit()
        {
            yield return Stage(30.0f);
            _vitals.KnockDown(new Vector3(3.0f, 0.0f, 0.0f));
            yield return Frames(600, () => _ragdoll.Torso.transform.position.y < 1.0f);
            _vitals.TakeDamage(100000.0f);
            Assert.IsTrue(_vitals.IsDead && _ragdoll.IsLimp, "setup: not dead on the ground");
            Vector3 lies = _ragdoll.Torso.transform.position;

            _vitals.Revive();
            Vector3 stands = _player.transform.position;
            Assert.Less(Vector3.Distance(stands, lies), 1.2f, $"it lay at {lies} and came back to life at {stands}");
            yield return Frames(60);
            Assert.AreEqual(_vitals.MaxHealth, _vitals.Health, 0.01f, "it was hurt again by coming back to life");
        }

        [UnityTest]
        public IEnumerator ALimpBodyIsFollowedByItsTorso()
        {
            yield return Stage(20.0f);
            Vector3 target = _player.transform.position;
            _vitals.KnockDown(new Vector3(8.0f, 0.0f, 0.0f));
            yield return Frames(60);
            Vector3 torso = _ragdoll.Torso.transform.position;
            Assert.Greater(Vector3.Distance(torso, target), 4.0f, "setup: the body has not gone anywhere");

            Assert.Less(Vector3.Distance(ThirdPersonCamera.AimPoint(_player.transform), torso), 1.0f, "the locked-on camera looks elsewhere");
            Assert.Less(Vector3.Distance(DamageDealt.PointOn(_vitals), torso), 1.0f, "a blow's number is shown elsewhere");
            var waypoint = new GameObject("Waypoint").AddComponent<MapWaypoint>();
            _made.Add(waypoint.gameObject);
            waypoint.Player = _player.transform;
            waypoint.Set(new Vector2(torso.x, torso.z));
            Assert.Less(waypoint.StraightMetres, 1.0f, "the map has the player where it went limp");
        }

        [UnityTest]
        public IEnumerator WhatIsFallenToAWallOrALadderIsNotChargedBelowIt()
        {
            yield return Stage(0.05f);
            _vitals.TickFallDamage(false, 60.0f);   // fallen from there
            PlayerLadder ladder = OnTheLadder();
            yield return Frames(40);
            ladder.LetGo(Vector3.zero);
            yield return Frames(30);
            Assert.IsTrue(_locomotion.IsGrounded, "setup: not back on the floor");
            Assert.AreEqual(_vitals.MaxHealth, _vitals.Health, 0.01f, "the fall the ladder ended was charged at its foot");
        }

        [UnityTest]
        public IEnumerator WithAMenuOpenItHoversAndGlidesOn()
        {
            yield return Stage(12.0f);
            IFlightGear gear = FlyOnAJetpack();
            var chute = new TickedChute();
            _reader.EquippedParachute = chute;
            yield return Frames(2);
            float height = _player.transform.position.y;
            _reader.Hold(_player);
            int ticked = chute.Ticks;
            yield return Frames(90);
            Assert.IsTrue(gear.IsFlying, "the flight ended as the menu opened");
            Assert.AreEqual(height, _player.transform.position.y, 0.5f, "the hovering body dropped with the menu open");
            Assert.GreaterOrEqual(chute.Ticks, ticked + 89, "a frame without its tick folds the canopy");
            _reader.Release(_player);
        }

        [UnityTest]
        public IEnumerator WithAMenuOpenItStaysOnItsLadderOrItsWall([Values("ladder", "wall run")] string hold)
        {
            yield return Stage(3.0f);
            System.Func<bool> held = Take(hold);
            yield return Frames(40);
            Assert.IsTrue(held(), $"setup: the {hold} has not got the body");
            Vector3 at = _player.transform.position;
            _reader.Hold(_player);
            yield return Frames(60);
            Assert.IsTrue(held(), $"the {hold} let go as the menu opened");
            Assert.Less(Vector3.Distance(at, _player.transform.position), 0.05f, "the body was moved with the menu open");
            _reader.Release(_player);
        }

        [UnityTest]
        public IEnumerator OnALadderOrASeatTheFlightIsOver([Values("ladder", "seat")] string hold)
        {
            yield return Stage(3.0f);
            IFlightGear gear = FlyOnAJetpack();
            yield return Frames(3);
            Assert.IsTrue(gear.IsFlying, "setup: it does not fly");
            if (hold == "seat")
            {
                Assert.IsTrue(_player.GetComponent<PlayerSitting>().Sit(new Vector3(3.0f, 0.6f, 0.0f), Vector3.back), "setup: it did not sit down");
            }
            else
            {
                OnTheLadder();
            }
            yield return Frames(3);
            Assert.IsFalse(gear.IsFlying, $"on a {hold} the flame and the engine go on");
            Assert.IsFalse(_player.GetComponentInChildren<Animator>().GetBool("JetpackThrusting"), $"on a {hold} the body keeps the flight's pose");
        }

        [UnityTest]
        public IEnumerator WhoeverSitsDownRests()
        {
            yield return Stage(0.05f);
            Assert.IsTrue(_vitals.TrySpendMana(_vitals.MaxMana * 0.5f), "setup: no mana to spend");
            Assert.IsTrue(_vitals.TryDodge(), "setup: it did not dodge");
            Assert.IsTrue(_player.GetComponent<PlayerSitting>().Sit(new Vector3(3.0f, 0.6f, 0.0f), Vector3.back), "setup: it did not sit down");
            float mana = _vitals.Mana, stamina = _vitals.Stamina;
            yield return Frames(120);
            Assert.Greater(_vitals.Mana, mana, "no mana comes back on a seat");
            Assert.Greater(_vitals.Stamina, stamina, "no breath comes back on a seat");
            Assert.AreEqual(0.0f, _vitals.InvulnerableRemaining, "sat down in the middle of a dodge it cannot be hurt at all");
        }

        [UnityTest]
        public IEnumerator PutSomewhereElseFromASeatItStaysThere()
        {
            yield return Stage(0.05f);
            var sitting = _player.GetComponent<PlayerSitting>();
            Assert.IsTrue(sitting.Sit(new Vector3(3.0f, 0.6f, 0.0f), Vector3.back), "setup: it did not sit down");
            yield return Frames(3);
            _reader.HaveTheBodyLetGo();
            Assert.IsFalse(sitting.IsSeated, "the seat still has it");
            Put(new Vector3(-20.0f, 0.05f, 0.0f));
            yield return Frames(2);
            Press(_keys.wKey);
            yield return Frames(10);
            Release(_keys.wKey);
            Assert.Less(_player.transform.position.x, -15.0f, "the first step took it back beside the seat");
        }

        [UnityTest]
        public IEnumerator FrozenSolidAPlayerDoesNotJumpAndDoesAgainOnceThawed()
        {
            yield return Stage(0.05f);
            _player.GetComponent<Chill>().Add(1.0f);
            Assert.IsFalse(_reader.TakesKeys, "a frozen body takes the keys");
            float highest = 0.0f;
            yield return JumpAndWatch(y => highest = Mathf.Max(highest, y));
            Assert.Less(highest, 0.3f, "a frozen body jumped");

            yield return Frames(Mathf.CeilToInt(FrostRules.FreezeSeconds / Step));
            Assert.IsTrue(_reader.TakesKeys, "the freeze is over and the keys are still taken");
            yield return JumpAndWatch(y => highest = Mathf.Max(highest, y));
            Assert.Greater(highest, 0.4f, "thawed, it does not jump");
        }

        private IEnumerator JumpAndWatch(System.Action<float> height)
        {
            Press(_keys.spaceKey);
            yield return Frames(2);
            Release(_keys.spaceKey);
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                height(_player.transform.position.y);
            }
        }

        /// <summary>Puts the body in the hands of something, and gives back the question whether it still has it.</summary>
        private System.Func<bool> Take(string hold)
        {
            switch (hold)
            {
                case "wall":
                    var climbing = _player.GetComponent<PlayerClimbing>();
                    Assert.IsTrue(climbing.TryStart(GrabIntent.AlreadyHeld(), true, 100.0f), "setup: the wall was not grabbed");
                    return () => climbing.IsClimbing;
                case "wall run":
                    var stick = _player.GetComponent<WallStick>();
                    Assert.IsTrue(stick.TryStart(GrabIntent.AlreadyHeld(), true, false, 100.0f), "setup: the wall was not clung to");
                    return () => stick.IsSticking;
                case "ledge":
                    var over = _player.GetComponent<PlayerClimbing>();
                    over.MantleOnto(new LedgeProbe.Ledge
                    {
                        Lip = new Vector3(0.0f, 2.5f, WallFace), Stand = new Vector3(0.0f, 2.5f, WallFace + 0.6f), Height = 2.5f, Normal = Vector3.back,
                    });
                    return () => over.IsToppingOut;
                case "vault":
                    var vaulting = _player.GetComponent<PlayerVaulting>();
                    vaulting.Begin(new VaultProbe.Vault
                    {
                        NearEdge = new Vector3(0.0f, 1.2f, WallFace), FarEdge = new Vector3(0.0f, 1.2f, WallFace + 0.3f), Land = new Vector3(0.0f, 0.0f, 2.0f),
                        Height = 1.2f, Normal = Vector3.back,
                    });
                    return () => vaulting.IsVaulting;
                default:
                    PlayerLadder ladder = OnTheLadder();
                    return () => ladder.IsOn;
            }
        }

        private PlayerLadder OnTheLadder()
        {
            var ladder = new Ladder { Foot = new Vector3(0.0f, 0.0f, WallFace - Ladders.OffWall), Normal = Vector3.back, Height = 12.0f, TopOpen = false };
            Ladders.Place(ladder);
            var on = _player.GetComponent<PlayerLadder>();
            on.GetOn(ladder, false);
            Assert.IsTrue(on.IsOn, "setup: not on the ladder");
            return on;
        }

        /// <summary>A jetpack put on, and taken off with: from the next frame the reader ticks it with whatever keys are down.</summary>
        private IFlightGear FlyOnAJetpack()
        {
            GameObject pack = Prefab("Assets/CityX/Weapons/Jetpack.prefab", Vector3.zero);
            pack.GetComponent<IEquippableItem>().OnEquip(_player, ItemInstanceData.None);
            _reader.EquippedFlightGear.Tick(new FlightInput { ThrustHeld = true, Airborne = true }, Step);
            return _reader.EquippedFlightGear;
        }

        /// <summary>A floor, a tall wall just ahead, and the player that high over the floor, facing the wall.</summary>
        private IEnumerator Stage(float height)
        {
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(200.0f, 1.0f, 200.0f));
            Box(new Vector3(0.0f, 10.0f, WallFace + 2.0f), new Vector3(14.0f, 20.0f, 4.0f));
            _player = Body(new Vector3(0.0f, height, 0.0f));
            _reader = _player.GetComponent<PlayerInputReader>();
            _vitals = _player.GetComponent<PlayerVitals>();
            _locomotion = _player.GetComponent<PlayerLocomotion>();
            _controller = _player.GetComponent<CharacterController>();
            _ragdoll = _player.GetComponent<Ragdoll>();
            yield return null;
            yield return null;
        }

        private void Box(Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = at;
            box.transform.localScale = size;
            _made.Add(box);
            Physics.SyncTransforms();
        }

        /// <summary>The player with the ladder and the sitting PlayerAbilityWiring gives the game's bodies, there before it wakes: the reader looks for them then.</summary>
        private GameObject Body(Vector3 at)
        {
            var asleep = new GameObject("Asleep");
            asleep.SetActive(false);
            _made.Add(asleep);
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.identity, asleep.transform);
            _made.Add(body);
            if (body.GetComponent<PlayerSitting>() == null) body.AddComponent<PlayerSitting>();
            if (body.GetComponent<PlayerLadder>() == null) body.AddComponent<PlayerLadder>();
            body.transform.SetParent(null);
            return body;
        }

        private GameObject Prefab(string path, Vector3 at)
        {
            GameObject made = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), at, Quaternion.identity);
            _made.Add(made);
            return made;
        }

        private void Put(Vector3 at)
        {
            _controller.enabled = false;
            _player.transform.position = at;
            _controller.enabled = true;
            Physics.SyncTransforms();
        }

        private static IEnumerator Frames(int count, System.Func<bool> until = null)
        {
            for (int i = 0; i < count && (until == null || !until()); i++)
            {
                yield return null;
            }
        }

        /// <summary>A parachute that counts the frames it is ticked.</summary>
        private sealed class TickedChute : IParachute
        {
            public int Ticks { get; private set; }

            public bool DrivesBody => false;

            public void Tick(bool spacePressed, Vector2 move, float deltaTime) => Ticks++;
        }
#endif
    }
}
