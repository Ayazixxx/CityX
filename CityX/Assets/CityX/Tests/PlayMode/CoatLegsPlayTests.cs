using System.Collections;
using System.Collections.Generic;
using System.Text;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A long coat's skirt stays outside the legs through every melee weapon's swings (owner, 2026-11-21: "when swinging with pretty much any melee
    /// weapon the knee clips through the jacket", then "do what you can with minimal or preferably no alteration to the animations", "make it look
    /// good ingame"). The real game scene and the real player, a long coat worn (the parka), every melee weapon equipped in turn
    /// and swung by the mouse as a player would: light swings standing and walking, and a held heavy one. No part of the coat may be inside a thigh's
    /// lower half or a shin, through its outer cloth (where a leg would be seen through it), by more than the cloth's give for longer than a flicker.
    /// </summary>
    [TestFixture(ItemRegistry.GreenFurHoodedParka)]
    public sealed class CoatLegsPlayTests : InputTestFixture
    {
        private readonly string _coat;

        public CoatLegsPlayTests(string coatItemId)
        {
            _coat = coatItemId;
        }

        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        private Scene _scene;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator NoKneeOrShinComesThroughTheCoatInAnyMeleeSwing()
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
            GameObject player = input.gameObject;
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (int i = 0; i < 600 && !locomotion.IsGrounded; i++)
            {
                yield return null;
            }
            ClearFloor.Under(player, _scene);
            yield return null;
            for (int i = 0; i < 120 && !locomotion.IsGrounded; i++)
            {
                yield return null;
            }
            Time.captureFramerate = 60;
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            vitals.InfiniteStamina = true;
            var inventory = player.GetComponent<Inventory>();
            Assert.IsTrue(inventory.EquipItemId(_coat, player), $"the {_coat} could not be put on");
            yield return null;
            Animator body = player.GetComponentInChildren<Animator>();
            var worn = TransformSearch.FindDeep(player.transform, "CombinedGarmentSkin").GetComponent<SkinnedMeshRenderer>();
            var legs = new LegsInCloth(body, worn);
            var baked = new Mesh();

            var weapons = new List<string> { null };   // the fists first
            var ids = new List<string>(ItemRegistry.Ids);
            ids.Sort(System.StringComparer.Ordinal);
            foreach (string id in ids)
            {
                GameObject prefab = inventory.PrefabForItem(id);
                if (prefab != null && (prefab.GetComponent<ISwordBlade>() != null || prefab.GetComponent<BottleWeapon>() != null))   // (every blade, and the chain)
                {
                    weapons.Add(id);
                }
            }

            // Every weapon is swung from the same place: walked on from wherever the last one left the body, a weapon's turn came at a kerb or a
            // wall one day and on open ground the next (the bat's swings stopping the walk moved the bo staff's turn onto a step: a leg lifted for
            // that is no swing's doing).
            Vector3 startedAt = player.transform.position;
            Quaternion startedFacing = player.transform.rotation;
            var capsule = player.GetComponent<CharacterController>();
            var report = new StringBuilder();
            var through = new List<string>();
            float worstStanding = float.MinValue;
            try
            {
                worstStanding = legs.Deepest(baked, out _, out _);
                foreach (string weapon in weapons)
                {
                    if (weapon != null && !inventory.EquipItemId(weapon, player))
                    {
                        through.Add($"{weapon}: could not be equipped");
                        continue;
                    }
                    capsule.enabled = false;
                    player.transform.SetPositionAndRotation(startedAt, startedFacing);
                    capsule.enabled = true;
                    yield return Frames(10);
                    float deepest = float.MinValue;
                    string where = "", doing = "";
                    int watched = 0, clipping = 0, run = 0, longest = 0;

                    IEnumerator Watch(string what, int frames)
                    {
                        for (int f = 0; f < frames; f++)
                        {
                            yield return null;
                            float d = legs.Deepest(baked, out string piece, out int vertex);
                            watched++;
                            run = d > LegsInCloth.Give ? run + 1 : 0;
                            clipping += run > 0 ? 1 : 0;
                            longest = Mathf.Max(longest, run);
                            if (d > deepest)
                            {
                                deepest = d;
                                BoneWeight w = worn.sharedMesh.boneWeights[vertex];
                                Transform hip = body.GetBoneTransform(piece.StartsWith("left") ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                                Transform knee = body.GetBoneTransform(piece.StartsWith("left") ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                                Vector3 kneeFromHip = player.transform.InverseTransformDirection(knee.position - hip.position);
                                where = $"{piece}, the coat's point at {worn.sharedMesh.vertices[vertex]:F2} (bones {w.boneIndex0}:{w.weight0:F2} {w.boneIndex1}:{w.weight1:F2} {w.boneIndex2}:{w.weight2:F2}), knee from hip {kneeFromHip:F2}, frame {f}";
                                doing = what;
                            }
                        }
                    }

                    for (int swing = 0; swing < 4; swing++)
                    {
                        Press(_mouse.leftButton);
                        yield return Watch("light swings", 2);
                        Release(_mouse.leftButton);
                        yield return Watch("light swings", 20);
                    }
                    yield return Watch("light swings", 40);
                    Press(_mouse.leftButton);
                    yield return Watch("a held heavy swing", 45);
                    Release(_mouse.leftButton);
                    yield return Watch("a held heavy swing", 70);
                    Press(_keyboard.wKey);
                    for (int swing = 0; swing < 3; swing++)
                    {
                        Press(_mouse.leftButton);
                        yield return Watch("light swings walking", 2);
                        Release(_mouse.leftButton);
                        yield return Watch("light swings walking", 22);
                    }
                    Release(_keyboard.wKey);
                    yield return Watch("light swings walking", 40);

                    string name = weapon ?? "fists";
                    report.AppendLine($"  {name}: through in {clipping} of {watched} frames, at most {longest} running; {deepest * 100.0f:0.0} cm into the {where} at the deepest ({doing})");
                    if (longest > LegsInCloth.Flicker)
                    {
                        through.Add($"{name}: {longest} frames running, {deepest * 100.0f:0.0} cm into the {where} at the deepest ({doing})");
                    }
                    if (weapon != null)
                    {
                        string slot = inventory.EquippedItemId(Inventory.PrimarySlot) == weapon ? Inventory.PrimarySlot : Inventory.SecondarySlot;
                        if (inventory.UnequipToSlot(slot, player))
                        {
                            inventory.RemoveFromStorage(weapon, 1, out _);
                        }
                        else
                        {
                            inventory.ClearEquipSlotWithoutReturning(slot);
                        }
                    }
                    var ragdoll = player.GetComponent<Ragdoll>();
                    for (int i = 0; i < 400 && ragdoll != null && ragdoll.IsLimp; i++)
                    {
                        yield return null;
                    }
                }
            }
            finally
            {
                Object.Destroy(baked);
            }
            Debug.Log($"{_coat} and legs, standing: {worstStanding * 100.0f:0.0} cm at the deepest; through {weapons.Count} melee weapons:\n{report}");
            Assert.Greater(weapons.Count, 5, "too few melee weapons were found to swing");
            Assert.IsEmpty(through, "a leg came through the coat: " + string.Join("; ", through));
#else
            Assert.Ignore("needs the editor to load the scene.");
            yield break;
#endif
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
