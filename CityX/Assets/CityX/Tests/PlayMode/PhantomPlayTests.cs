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
            Assert.AreEqual(2, thinning.sharedMaterials.Length);
            Assert.AreEqual("CityX/WispDepth", thinning.sharedMaterials[1].shader.name, "where the tail is seen through, its far side and its tongues behind show through what is in front (owner: \"theres a visible line\")");
            TailMist mist = _player.GetComponentInChildren<TailMist>();
            Assert.IsNotNull(mist, "no mist comes off the tail (owner: \"the wraith's bottom looks better\")");
            Assert.IsTrue(mist.transform.IsChildOf(tail.GetComponent<TailSway>().Root), "the mist does not come off the tail as it swings");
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

        /// <summary>
        /// A Phantom floats (owner, 2026-12-18: "get rid of the running animation and footsteps make it float"; Hover): going along, its legs'
        /// blend stays at the idle while its own pace is known, no foot comes down and no step is heard, it hangs over the floor, and it leans
        /// into its speed further than a body with legs. Made human again, it walks and is heard.
        /// </summary>
        [UnityTest]
        public IEnumerator ItFloatsWithNoWalkAndNoFootstepsAndAsAHumanAgainItWalks()
        {
            Time.captureFramerate = 60;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            floor.transform.localScale = new Vector3(400.0f, 1.0f, 400.0f);
            Physics.SyncTransforms();
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, -50.0f), Quaternion.identity);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerVitals>().InfiniteStamina = true;
            var body = _player.GetComponent<PlayerLocomotion>();
            var audio = _player.GetComponent<PlayerAudio>();
            Animator animator = _player.GetComponentInChildren<Animator>();
            int landed = 0;
            body.FootLanded += foot => landed++;
            var sprint = new LocomotionInput { Move = Vector2.up, Sprint = true };
            System.Func<IEnumerator> go = () => Go(body, audio, sprint, 150);

            SpeciesBody.Wear(_player, Species.Phantom);
            Assert.IsFalse(body.HasLegs, "a Phantom has legs to walk on");
            float lowest = float.MaxValue, mostBlend = 0.0f;
            for (int i = 0; i < 150; i++)
            {
                yield return Go(body, audio, sprint, 1);
                mostBlend = Mathf.Max(mostBlend, Mathf.Abs(animator.GetFloat("MoveZ")), Mathf.Abs(animator.GetFloat("MoveX")));
                lowest = i >= 10 ? Mathf.Min(lowest, animator.transform.localPosition.y) : lowest;
            }
            float floating = body.LeanDegrees;
            Assert.Less(mostBlend, 0.01f, "a Phantom going along plays the walk or the run (owner: \"get rid of the running animation\")");
            Assert.Greater(body.OwnGroundSpeed, 0.8f * body.SprintSpeed, "its own pace is lost (a sword attack fits round it)");
            Assert.AreEqual(0, landed, "a Phantom's feet come down");
            Assert.AreEqual(0, audio.StepsSounded, "a Phantom's footsteps are heard (owner: \"get rid of footsteps noises\")");
            Assert.Greater(lowest, Hover.LiftMetres - Hover.BobMetres - 0.01f, "it does not float over the floor");

            SpeciesBody.Wear(_player, Species.Human);
            Assert.IsTrue(body.HasLegs);
            yield return go();
            Assert.Greater(animator.GetFloat("MoveZ"), 0.8f * body.SprintSpeed, "made human again, it does not run");
            Assert.Greater(landed, 4, "made human again, its feet do not come down");
            Assert.Greater(audio.StepsSounded, 4, "made human again, its footsteps are not heard");
            Assert.Greater(floating, body.LeanDegrees + 0.5f * Hover.LeanDegrees, "a Phantom does not lean into its speed as it swoops along");
            Object.Destroy(floor);
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        /// <summary>Frames of the player's own body, driven as PlayerInputReader drives it.</summary>
        private static IEnumerator Go(PlayerLocomotion body, PlayerAudio audio, LocomotionInput input, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                body.Tick(input, 1.0f / 60.0f);
                audio.UpdateFootsteps(body.CurrentSpeed > 0.01f, body.IsGrounded, body.IsSprinting);
                yield return null;
            }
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
