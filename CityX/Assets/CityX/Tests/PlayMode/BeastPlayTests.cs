using System.Collections;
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
    /// The Beast worn (docs/SPECIES.md; owner, 2026-12-17): a coat of fur on the body and round the head, black-lined at its ragged edge, none
    /// under clothes or a hat, and all of it gone on going back to human.
    /// </summary>
    public sealed class BeastPlayTests
    {
        private GameObject _player;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            yield return null;
        }

#if UNITY_EDITOR
        private SkinnedMeshRenderer SpawnABeast()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            SpeciesBody.Wear(_player, Species.Beast);
            return BodySurface.Skin(_player.transform);
        }

        private T PutOn<T>(string prefab) where T : MonoBehaviour, IEquippableItem
        {
            var worn = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{prefab}.prefab")).GetComponent<T>();
            Assert.IsNotNull(worn, $"{prefab} is not what this test wears");
            worn.OnEquip(_player, ItemInstanceData.None);
            return worn;
        }

        [UnityTest]
        public IEnumerator ItHasACoatOnItsBodyAndRoundItsHeadWithTheGamesLinesAndTheFleeceUnderItsPaint()
        {
            SkinnedMeshRenderer skin = SpawnABeast();
            yield return null;
            SkinnedMeshRenderer coat = SpeciesBody.On(_player).Parts;
            Assert.IsNotNull(coat, "a Beast has no fur");
            HeadSpines head = HeadSpines.On(_player);
            Assert.IsNotNull(head);
            Assert.Greater(head.All, 200);
            Assert.AreEqual(head.All, head.Standing, "with nothing on the head, all its fur is there");
            Transform drawn = TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName);
            foreach (Renderer furred in new Renderer[] { coat, drawn.GetComponent<Renderer>() })
            {
                Assert.IsTrue(BodySurface.Is(furred), $"{furred.name} is not painted with the body");
                Assert.IsTrue(furred.sharedMaterial.GetShaderPassEnabled("DepthNormals"), $"{furred.name}: the coat's ragged edge has none of the game's black lines");
            }
            Assert.IsTrue(skin.sharedMaterial.IsKeywordEnabled(SpeciesBody.ScalesKeyword), "the fleece is not under the paint");
            Assert.AreEqual("BeastSkin", skin.sharedMaterial.GetTexture(SpeciesBody.ScalesProperty).name);

            SpeciesBody.Wear(_player, Species.Cactarian);
            yield return null;
            Assert.Less(HeadSpines.On(_player).All, 200, "a Cactarian kept a Beast's head of fur");
            Assert.IsFalse(TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName).GetComponent<Renderer>().sharedMaterial.GetShaderPassEnabled("DepthNormals"), "a Cactarian's spines kept the lines of a Beast's fur");
            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.IsNull(TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName), "a human kept the head's fur");
            Assert.IsNull(SpeciesBody.On(_player).Parts, "a human kept the coat");
        }

        [UnityTest]
        public IEnumerator ClothesAndAHatHideTheFurUnderThemAndTakenOffGiveItBack()
        {
            SpawnABeast();
            SkinnedMeshRenderer coat = SpeciesBody.On(_player).Parts;
            HeadSpines head = HeadSpines.On(_player);
            yield return null;
            long whole = coat.sharedMesh.GetIndexCount(0);
            var shirt = PutOn<SkinnedGarment>("TShirt");
            yield return null;
            Assert.Less(coat.sharedMesh.GetIndexCount(0), whole, "the fur under a shirt is drawn through it");
            Assert.Greater(coat.sharedMesh.GetIndexCount(0), 0, "a shirt took the fur off the arms and the legs");
            shirt.OnUnequip(_player);
            yield return null;
            Assert.AreEqual(whole, coat.sharedMesh.GetIndexCount(0), "the shirt came off and the fur under it did not come back");

            var helmet = PutOn<HeadWearable>("KnightHelmet");
            yield return null;
            Assert.Less(head.Standing, head.All / 3, "fur stands through a closed helmet");
            helmet.OnUnequip(_player);
            yield return null;
            Assert.AreEqual(head.All, head.Standing, "the helmet came off and the head's fur did not come back");
        }
#endif
    }
}
