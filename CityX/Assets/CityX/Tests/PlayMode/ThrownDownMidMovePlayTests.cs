using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Thrown to the ground in the middle of a sword move, the move is over. The spin, Octaslash's dash and the stab dash went on without the body: lying
    /// there limp it dealt the rest of their blows, and it stood up still rooted, or flying, by what was left of them.
    /// </summary>
    public sealed class ThrownDownMidMovePlayTests
    {
        private const float Dt = 1.0f / 60.0f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private GameObject _player;
        private PlayerVitals _vitals;
        private PlayerLocomotion _locomotion;
        private MeleeAttacker _melee;
        private Ragdoll _ragdoll;

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator TheSpinIsOver()
        {
            yield return WithASword();
            yield return ThrownDown(() => _melee.TrySpinAttack(), () => _melee.IsSpinTurning, () => _melee.IsSpinAttacking);
        }

        [UnityTest]
        public IEnumerator OctaslashsDashIsOver()
        {
            yield return WithASword();
            var octaslash = _player.AddComponent<OctaslashAbility>();
            yield return ThrownDown(() => octaslash.TryStart(Vector3.forward) && octaslash.Release(), () => octaslash.IsDashing, () => octaslash.IsActive);
        }

        [UnityTest]
        public IEnumerator TheStabDashsLungeIsOver()
        {
            yield return WithASword();
            var stab = _player.AddComponent<StabDashAbility>();
            yield return ThrownDown(() => stab.TryStart(Vector3.forward), () => stab.IsActive && !stab.IsWindingUp, () => stab.IsActive);
        }

        private IEnumerator WithASword()
        {
#if UNITY_EDITOR
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _made.Add(ground);
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(_player);
            _player.GetComponent<PlayerInputReader>().enabled = false;   // stepped here
            _vitals = _player.GetComponent<PlayerVitals>();
            _locomotion = _player.GetComponent<PlayerLocomotion>();
            _melee = _player.GetComponent<MeleeAttacker>();
            _ragdoll = _player.GetComponent<Ragdoll>();
            GameObject sword = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/SpikeSword.prefab"),
                new Vector3(20.0f, 0.5f, 20.0f), Quaternion.identity);
            _made.Add(sword);
            sword.GetComponent<SwordWeapon>().OnEquip(_player, CityX.Items.ItemInstanceData.None);
            yield return Frames(20);
#else
            Assert.Ignore("needs the editor to load the prefabs.");
            yield break;
#endif
        }

        /// <summary>Starts a move, throws the body down once it is <paramref name="underWay"/> (past what a stagger cuts short), and looks three frames on.</summary>
        private IEnumerator ThrownDown(System.Func<bool> start, System.Func<bool> underWay, System.Func<bool> goesOn)
        {
            Assert.IsTrue(start(), "setup: the move was refused");
            yield return Frames(60, underWay);
            Assert.IsTrue(underWay(), "setup: the move never got under way");

            _vitals.KnockDown(new Vector3(0.0f, 2.0f, 3.0f));
            Assert.IsTrue(_ragdoll.IsLimp, "setup: the knockdown did not throw the body");
            yield return Frames(3);
            Assert.IsFalse(goesOn(), "lying limp, the body is still in the move");
            Assert.IsFalse(_locomotion.HasForcedVelocity || _locomotion.MovementRooted, "the move still has hold of the body's movement");
        }

        /// <summary>Frames as the input reader runs them: the blows' clock always, the body's step only while it is on its feet.</summary>
        private IEnumerator Frames(int count, System.Func<bool> until = null)
        {
            for (int i = 0; i < count && (until == null || !until()); i++)
            {
                _melee.Tick(Dt);
                if (!_ragdoll.IsLimp)
                {
                    _locomotion.Tick(new LocomotionInput { SwordEquipped = true }, Dt);
                }
                yield return null;
            }
        }
    }
}
