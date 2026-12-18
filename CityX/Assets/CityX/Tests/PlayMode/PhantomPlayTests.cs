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
    /// The Phantom worn (docs/SPECIES.md; owner, 2026-12-17): a tail of wisps where the legs were, drawn by the body's own shader in its own paint,
    /// solid and black-lined where it leaves the trunk and see-through where it thins away, swung on its own bones; trousers and shoes worn and not drawn while there are no legs for them; and all of it gone on going back to human.
    /// </summary>
    public sealed class PhantomPlayTests
    {
        private GameObject _player;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            yield return null;
        }

#if UNITY_EDITOR
        private SkinnedMeshRenderer SpawnThePlayer()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            return BodySurface.Skin(_player.transform);
        }

        private T PutOn<T>(string prefab) where T : MonoBehaviour, IEquippableItem
        {
            var worn = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Wearables/{prefab}.prefab")).GetComponent<T>();
            Assert.IsNotNull(worn, $"{prefab} is not what this test wears");
            worn.OnEquip(_player, ItemInstanceData.None);
            return worn;
        }

        private static bool Wisps(Renderer surface) => surface.sharedMaterial.IsKeywordEnabled(SpeciesBody.WispKeyword);

        [UnityTest]
        public IEnumerator ItHasATailOfWispsForLegsInTheBodysOwnPaintAndGoingBackToHumanGivesTheLegsBack()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            Mesh built = skin.sharedMesh;
            int bones = _player.GetComponentsInChildren<Transform>(true).Length;
            SpeciesBody.Wear(_player, Species.Phantom);
            yield return null;

            Assert.AreEqual(Species.Phantom, SpeciesBody.Of(_player));
            Assert.AreNotSame(built, skin.sharedMesh, "a Phantom is drawn with a human's legs");
            Assert.AreEqual(built.GetIndexCount(0), skin.sharedMesh.GetIndexCount(0), "clothes hide the skin triangle by triangle, by number");
            SkinnedMeshRenderer tail = SpeciesBody.On(_player).Parts;
            Assert.IsNotNull(tail, "a Phantom has no tail");
            Assert.IsTrue(BodySurface.Is(tail), "the tail is not painted with the body");
            Assert.IsNotNull(tail.GetComponent<TailSway>(), "nothing swings the tail");
            Assert.AreEqual(8, tail.bones.Length - 2, "the tail's own bones, beside the hips and the spine");
            Assert.IsTrue(Wisps(tail), "the tail is not waved and thinned away (CityXWisp.hlsl)");
            Assert.Less(tail.sharedMaterial.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent, "the tail's solid part is not drawn with the body: it would have none of the game's black lines");
            Assert.IsTrue(tail.sharedMaterial.GetShaderPassEnabled("DepthNormals"), "the game's black lines stop at the waist (owner: \"no celshade outline on the bottom half\")");
            var thinning = TransformSearch.FindDeep(_player.transform, BodySurface.ThinningName).GetComponent<SkinnedMeshRenderer>();
            Assert.IsTrue(Wisps(thinning) && BodySurface.Is(thinning), "what thins away is not the tail, painted with the body");
            Assert.AreSame(tail.sharedMesh, thinning.sharedMesh);
            CollectionAssert.AreEqual(tail.bones, thinning.bones, "what thins away does not swing with the tail");
            Assert.GreaterOrEqual(thinning.sharedMaterial.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent, "the tail does not fade away (owner: \"shouldnt it like fade away into transparency?\")");
            Assert.IsFalse(thinning.sharedMaterial.GetShaderPassEnabled("DepthNormals"), "black lines are drawn round what is not there");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, thinning.shadowCastingMode, "the tail throws two shadows");
            Assert.IsFalse(Wisps(skin), "the body itself is cut away in streaks");
            Assert.IsFalse(Wisps(BodySurface.Head(_player.transform)), "the head is cut away in streaks");
            Assert.IsFalse(skin.sharedMaterial.IsKeywordEnabled(SpeciesBody.ScalesKeyword), "a Phantom has something under its paint");

            // Painted, the tail wears the body's paint and is still a tail of wisps.
            var paint = new BodyPaint(CharacterCreator.EraseColour);
            paint.StandOn(SpeciesPaint.Of(Species.Phantom));
            Assert.IsTrue(_player.GetComponent<CharacterIdentity>().WearPaint(paint.Encode()));
            yield return null;
            Assert.AreSame(skin.sharedMaterial.GetTexture("_BaseMap"), tail.sharedMaterial.GetTexture("_BaseMap"), "the tail does not wear the body's paint");
            Assert.AreSame(skin.sharedMaterial.GetTexture("_BaseMap"), thinning.sharedMaterial.GetTexture("_BaseMap"), "what thins away does not wear the body's paint");
            Assert.IsTrue(Wisps(tail) && Wisps(thinning), "painting the body made its tail a plain one");
            Assert.GreaterOrEqual(thinning.sharedMaterial.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent, "painting the body made its tail solid to its tip");
            Assert.IsFalse(Wisps(skin));

            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.AreSame(built, skin.sharedMesh, "going back to human did not give the legs back");
            Assert.IsNull(SpeciesBody.On(_player).Parts, "a human kept the tail");
            Assert.AreEqual(bones, _player.GetComponentsInChildren<Transform>(true).Length, "something of the tail was left hanging on the body");
        }

        [UnityTest]
        public IEnumerator TrousersAndShoesAreWornAndNotDrawnWhileItHasNoLegsWhicheverCameFirst()
        {
            SkinnedMeshRenderer skin = SpawnThePlayer();
            SpeciesBody.Wear(_player, Species.Phantom);
            var jeans = PutOn<SkinnedGarment>("BlueJeans");
            var shoes = PutOn<Shoes>("BWSneakers");
            var shirt = PutOn<SkinnedGarment>("TShirt");
            yield return null;
            var combiner = _player.GetComponent<SkinnedGarmentCombiner>();
            Assert.IsTrue(combiner.IsShowing(shirt.ItemId), "a Phantom's shirt is not drawn");
            Assert.IsFalse(combiner.IsShowing(jeans.ItemId), "trousers are drawn on a tail of wisps");
            Assert.IsFalse(shoes.Left.gameObject.activeInHierarchy || shoes.Right.gameObject.activeInHierarchy, "shoes are drawn where there are no feet");
            Assert.IsTrue(((IWornItem)jeans).IsWorn && ((IWornItem)shoes).IsWorn, "what is not drawn is still worn");

            // The body under them becomes one with legs (another player's copy is told what it is and what it wears in no fixed order).
            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            long bare = skin.sharedMesh.GetIndexCount(0);
            Assert.IsTrue(combiner.IsShowing(jeans.ItemId), "trousers put on a Phantom are not drawn once it has legs");
            Assert.IsTrue(combiner.IsShowing(shirt.ItemId));
            Assert.IsTrue(shoes.Left.gameObject.activeInHierarchy && shoes.Right.gameObject.activeInHierarchy, "shoes put on a Phantom are not drawn once it has feet");
            Assert.Less(bare, BodySurface.Skin(_player.transform).GetComponent<SpeciesBody>().Built.GetIndexCount(0), "the legs under the trousers are drawn through them");

            SpeciesBody.Wear(_player, Species.Phantom);
            yield return null;
            Assert.IsFalse(combiner.IsShowing(jeans.ItemId), "trousers stayed on a body that lost its legs");
            Assert.IsTrue(combiner.IsShowing(shirt.ItemId));
            Assert.IsFalse(shoes.Left.gameObject.activeInHierarchy || shoes.Right.gameObject.activeInHierarchy);

            string trousers = jeans.ItemId;
            jeans.OnUnequip(_player);
            shoes.OnUnequip(_player);
            shirt.OnUnequip(_player);
            yield return null;
            SpeciesBody.Wear(_player, Species.Human);
            yield return null;
            Assert.IsFalse(combiner.IsShowing(trousers), "trousers taken off came back with the legs");
        }

        /// <summary>Without graphics nothing is ever seen, and the tail is only posed while it is: this poses it by hand.</summary>
        [UnityTest]
        public IEnumerator TheTailHangsUnderTheHipsAndStaysOffTheFloor()
        {
            SpawnThePlayer();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            floor.transform.localScale = new Vector3(20.0f, 1.0f, 20.0f);
            SpeciesBody.Wear(_player, Species.Phantom);
            SkinnedMeshRenderer tail = SpeciesBody.On(_player).Parts;
            var sway = tail.GetComponent<TailSway>();
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            sway.Pose();
            Transform hips = sway.Root.parent;
            Transform tip = tail.bones[tail.bones.Length - 1];
            Assert.AreEqual("hips", hips.name);
            Assert.Less(tip.position.y, hips.position.y, "the tail does not hang");
            Assert.Greater(tip.position.y, floor.transform.position.y + 0.5f + 0.1f, "the tail's end is on the floor: a Phantom floats");
            Assert.Less(_player.transform.InverseTransformPoint(tip.position).z, -0.3f, "the tail does not sweep back behind the body");
            Object.Destroy(floor);
        }
#endif
    }
}
