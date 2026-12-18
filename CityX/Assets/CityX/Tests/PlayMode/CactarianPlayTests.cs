using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The Cactarian worn (docs/SPECIES.md; owner, 2026-12-17): spines all round the head and none under an eye or a mouth put on it, none through a
    /// hat or a hood, the body's hidden under clothes as the skin is, and all of it gone again on going back to human.
    /// </summary>
    public sealed class CactarianPlayTests
    {
        private GameObject _player;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            yield return null;
        }

#if UNITY_EDITOR
        private SkinnedMeshRenderer SpawnACactarian()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            SpeciesBody.Wear(_player, Species.Cactarian);
            return BodySurface.Skin(_player.transform);
        }

        private T PutOn<T>(string prefab) where T : MonoBehaviour, Items.IEquippableItem
        {
            var worn = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{prefab}.prefab")).GetComponent<T>();
            Assert.IsNotNull(worn, $"{prefab} is not what this test wears");
            worn.OnEquip(_player, Items.ItemInstanceData.None);
            return worn;
        }

        [UnityTest]
        public IEnumerator TheHeadHasSpinesAllRoundItPaintedWithTheBodyAndGoingBackToHumanTakesThemOff()
        {
            SpawnACactarian();
            yield return null;
            HeadSpines spines = HeadSpines.On(_player);
            Assert.IsNotNull(spines);
            Assert.Greater(HeadSpines.All, 80);
            Assert.AreEqual(HeadSpines.All, spines.Standing, "with no face on it, the pattern goes all round the head");
            Transform drawn = TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName);
            Assert.IsNotNull(drawn);
            Assert.IsTrue(BodySurface.Is(drawn.GetComponent<Renderer>()), "the head's spines are not painted with the body");
            foreach (Renderer thin in new Renderer[] { drawn.GetComponent<Renderer>(), SpeciesBody.On(_player).Parts })
            {
                Assert.IsFalse(thin.sharedMaterial.GetShaderPassEnabled("DepthNormals"), $"{thin.name}: the game's black lines would be drawn round every spine");
            }

            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.IsNull(TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName), "a human kept the head's spines");
            Assert.IsNull(SpeciesBody.On(_player).Parts, "a human kept the body's spines");
        }

        [UnityTest]
        public IEnumerator AnEyeAndAMouthTakeAwayTheSpinesTheyLieOverAndTakenOffGiveThemBack()
        {
            SpawnACactarian();
            HeadSpines spines = HeadSpines.On(_player);
            FaceParts.Wear(_player, new FaceLook { Eyes = Eyes.Round });
            yield return null;
            int underEyes = HeadSpines.All - spines.Standing;
            Assert.Greater(underEyes, 0, "spines stand in the eyes");
            Assert.Less(underEyes, HeadSpines.All / 4, "two eyes cleared a quarter of the head");
            MeshRenderer head = BodySurface.Head(_player.transform);
            Mesh left = TransformSearch.FindDeep(_player.transform, BodySurface.HeadPartsName).GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = left.vertices;
            int eyes = 0;
            foreach (MeshFilter eye in head.GetComponentsInChildren<MeshFilter>())
            {
                if (eye.gameObject.name != FaceEyes.EyesName) continue;
                eyes++;
                Vector3 middle = head.transform.InverseTransformPoint(eye.GetComponent<Renderer>().bounds.center);
                foreach (int corner in left.triangles)
                {
                    Assert.Greater((points[corner] - middle).magnitude, 0.015f, "a spine stands in the middle of an eye");
                }
            }
            Assert.AreEqual(2, eyes);

            FaceParts.Wear(_player, new FaceLook { Eyes = Eyes.Round, Mouth = Mouths.Slit });
            yield return null;
            Assert.GreaterOrEqual(HeadSpines.All - spines.Standing, underEyes, "a mouth gave spines back");

            FaceParts.Wear(_player, new FaceLook());
            yield return null;
            Assert.AreEqual(HeadSpines.All, spines.Standing, "the face came off and its spines did not come back");
        }

        [UnityTest]
        public IEnumerator NoSpinesComeThroughAHelmetAHoodOrAShirtAndTakenOffTheyAreBack()
        {
            SkinnedMeshRenderer skin = SpawnACactarian();
            HeadSpines spines = HeadSpines.On(_player);
            SkinnedMeshRenderer onTheBody = SpeciesBody.On(_player).Parts;
            long whole = onTheBody.sharedMesh.GetIndexCount(0);

            var helmet = PutOn<HeadWearable>("KnightHelmet");
            yield return null;
            Assert.Less(spines.Standing, HeadSpines.All / 3, "spines stand through a closed helmet");
            helmet.OnUnequip(_player);
            yield return null;
            yield return null;
            Assert.AreEqual(HeadSpines.All, spines.Standing, "the helmet came off and the head's spines did not come back");

            var cloak = PutOn<HoodedCloak>("HoodedCloak");
            yield return null;
            Assert.AreEqual(0, spines.Standing, "spines stand through the hood");
            cloak.OnUnequip(_player);
            yield return null;
            yield return null;
            Assert.AreEqual(HeadSpines.All, spines.Standing);

            var shirt = PutOn<SkinnedGarment>("TShirt");
            yield return null;
            Assert.Less(onTheBody.sharedMesh.GetIndexCount(0), whole * 0.8f, "the spines under the shirt are still drawn");
            Assert.Greater(onTheBody.sharedMesh.GetIndexCount(0), whole * 0.3f, "the shirt hid the spines of the legs as well");
            shirt.OnUnequip(_player);
            yield return null;
            Assert.AreEqual(whole, onTheBody.sharedMesh.GetIndexCount(0), "the shirt came off and the body's spines did not come back");
            Assert.IsNotNull(skin);
        }

        /// <summary>A hat put on while the body is still human keeps the spines under it away when the body becomes a Cactarian (the look and what is worn arrive in either order).</summary>
        [UnityTest]
        public IEnumerator AHelmetPutOnFirstStillCoversTheSpinesTheBodyIsGivenAfterwards()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            PutOn<HeadWearable>("KnightHelmet");
            yield return null;
            SpeciesBody.Wear(_player, Species.Cactarian);
            yield return null;
            Assert.Less(HeadSpines.On(_player).Standing, HeadSpines.All / 3);
        }
#endif
    }
}
