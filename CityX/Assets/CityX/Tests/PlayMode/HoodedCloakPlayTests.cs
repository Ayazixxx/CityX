using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The brown Hooded Cloak on the real body (docs/BROWN_CLOAK.md; owner, 2026-12-17: "once you have remade the cloak make sure its functional for
    /// player animations without body clipping through"): no leg through the cloth walking, running, crouched, jumping or climbing, the same on
    /// another player's copy, and nothing of it left on the body when it comes off.
    /// </summary>
    public sealed class HoodedCloakPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private const int SkirtPoints = 5 * RobeSkirt.Columns;

        private readonly List<Object> _made = new List<Object>();
        private GameObject _player;
        private PlayerLocomotion _locomotion;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
        }

#if UNITY_EDITOR
        private T Made<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static GameObject Prefab(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/{path}.prefab");

        private void Stage()
        {
            Time.captureFramerate = 60;
            GameObject ground = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            _player = Made(Object.Instantiate(Prefab("Character/Player"), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _locomotion = _player.GetComponent<PlayerLocomotion>();
            Physics.SyncTransforms();
        }

        private SkinnedGarment Cloak() => Made(Object.Instantiate(Prefab("Wearables/HoodedCloak"))).GetComponent<SkinnedGarment>();

        private SkinnedMeshRenderer Clothes() => TransformSearch.FindDeep(_player.transform, "CombinedGarmentSkin").GetComponent<SkinnedMeshRenderer>();

        private Transform Hips() => _player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);

        private int PointsOnTheBody()
        {
            int points = 0;
            foreach (Transform child in Hips())
            {
                if (child.name.StartsWith("robe")) points++;
            }
            return points;
        }

        private IEnumerator Hold(LocomotionInput input, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _locomotion.Tick(input, Step);
                yield return null;
            }
        }
#endif

        private static readonly (string name, LocomotionInput input, int frames)[] Moves =
        {
            ("standing", default, 40),
            ("walking", new LocomotionInput { Move = Vector2.up }, 90),
            ("sprinting", new LocomotionInput { Move = Vector2.up, Sprint = true }, 120),
            ("walking backwards", new LocomotionInput { Move = Vector2.down }, 90),
            ("to the side", new LocomotionInput { Move = Vector2.right }, 90),
            ("crouched", new LocomotionInput { Crouch = true }, 60),
            ("crouched, walking", new LocomotionInput { Move = Vector2.up, Crouch = true }, 120),
            ("standing up again", default, 40),
            ("jumping", new LocomotionInput { Jump = true }, 1),
            ("in the air and landing", default, 80),
        };

        [UnityTest]
        public IEnumerator NoLegComesThroughOnTheMove()
        {
#if UNITY_EDITOR
            Stage();
            Cloak().OnEquip(_player, ItemInstanceData.None);
            yield return Hold(default, 30);
            var legs = new LegsInCloth(_player.GetComponentInChildren<Animator>(), Clothes());
            Mesh baked = Made(new Mesh());
            var through = new List<string>();
            foreach ((string name, LocomotionInput input, int frames) in Moves)
            {
                int run = 0, longest = 0;
                float deepest = float.MinValue;
                string where = "";
                for (int frame = 0; frame < frames; frame++)
                {
                    yield return Hold(input, 1);
                    float inside = legs.Deepest(baked, out string piece, out _);
                    run = inside > LegsInCloth.Give ? run + 1 : 0;
                    longest = Mathf.Max(longest, run);
                    if (inside > deepest) (deepest, where) = (inside, $"{piece}, frame {frame}");
                }
                if (longest > LegsInCloth.Flicker) through.Add($"{name}: {longest} frames running, {deepest * 100.0f:F1} cm into the {where}");
            }
            Assert.IsEmpty(through, "a leg came through the cloak: " + string.Join("; ", through));
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator NoLegComesThroughClimbing()
        {
#if UNITY_EDITOR
            Stage();
            GameObject wall = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(0.0f, 20.0f, 2.0f);
            wall.transform.localScale = new Vector3(20.0f, 40.0f, 2.0f);
            _player.transform.position = new Vector3(0.0f, 0.05f, 0.3f);
            Physics.SyncTransforms();
            Cloak().OnEquip(_player, ItemInstanceData.None);
            var climbing = _player.GetComponent<PlayerClimbing>();
            var vitals = _player.GetComponent<PlayerVitals>();
            vitals.InfiniteStamina = true;
            yield return null;
            yield return null;
            Assert.IsTrue(climbing.TryStart(GrabIntent.AlreadyHeld(), true, 100.0f));
            var legs = new LegsInCloth(_player.GetComponentInChildren<Animator>(), Clothes());
            Mesh baked = Made(new Mesh());
            int run = 0, longest = 0;
            float deepest = float.MinValue;
            string where = "";
            for (int frame = 0; frame < 160; frame++)
            {
                climbing.Tick(false, true, false, vitals, Step);
                yield return null;
                if (frame < 30) continue;   // the mount
                float inside = legs.Deepest(baked, out string piece, out _);
                run = inside > LegsInCloth.Give ? run + 1 : 0;
                longest = Mathf.Max(longest, run);
                if (inside > deepest) (deepest, where) = (inside, $"{piece}, frame {frame}");
            }
            Assert.LessOrEqual(longest, LegsInCloth.Flicker, $"a leg came through the cloak climbing: {deepest * 100.0f:F1} cm into the {where}");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator OnAnotherPlayersCopyItHangsRoundTheLegsTooNearAndFarOff()
        {
#if UNITY_EDITOR
            Stage();
            Cloak().MountCosmetic(_player);
            yield return Hold(default, 30);
            Assert.AreEqual(SkirtPoints, PointsOnTheBody(), "a copy's cloak has no skirt of its own");
            Transform ahead = TransformSearch.FindDeep(Hips(), "robe" + 3 * RobeSkirt.Columns);
            foreach (CrowdTier tier in new[] { CrowdTier.Full, CrowdTier.Light })
            {
                foreach (ICrowdDetailed part in _player.GetComponentsInChildren<ICrowdDetailed>(true)) part.ShowAt(tier);
                yield return Hold(default, 60);
                float still = Hips().InverseTransformPoint(ahead.position).z, most = 0.0f;
                for (int frame = 0; frame < 90; frame++)
                {
                    yield return Hold(new LocomotionInput { Move = Vector2.up, Sprint = true }, 1);
                    most = Mathf.Max(most, Mathf.Abs(Hips().InverseTransformPoint(ahead.position).z - still));
                }
                Assert.Greater(most, 0.05f, $"the cloak's front stays still over running legs ({tier})");
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator HairIsTuckedAwayUnderTheHoodOnTheWearerAndOnAnotherPlayersCopy([Values] bool copy)
        {
#if UNITY_EDITOR
            Stage();
            yield return null;
            CharacterHair hair = _player.AddComponent<CharacterHair>();
            SkinnedGarment cloak = Cloak();
            if (copy) cloak.MountCosmetic(_player);
            else cloak.OnEquip(_player, ItemInstanceData.None);
            Assert.IsTrue(hair.IsCovered, "the hair comes out through the hood");
            if (copy) cloak.UnmountCosmetic(_player);
            else cloak.OnUnequip(_player);
            Assert.IsFalse(hair.IsCovered, "the cloak came off and the hair did not come back");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator PutOnAndOffAndOnAgainThereIsOneSkirtOnTheBody()
        {
#if UNITY_EDITOR
            Stage();
            for (int time = 0; time < 3; time++)
            {
                SkinnedGarment cloak = Cloak();
                cloak.OnEquip(_player, ItemInstanceData.None);
                yield return Hold(default, 2);
                Assert.AreEqual(SkirtPoints, PointsOnTheBody());
                cloak.OnUnequip(_player);
                yield return Hold(default, 2);
                Assert.Zero(PointsOnTheBody(), "the cloak came off and left its skirt's bones on the body");
            }
#else
            yield break;
#endif
        }
    }
}
