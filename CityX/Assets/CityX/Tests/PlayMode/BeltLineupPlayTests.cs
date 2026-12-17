using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The figures of the character list's row on the belt (<see cref="BeltLineup"/>), on a stage of their own: each on the stage's layer
    /// (the stage's camera sees nothing else), dressed, its hair its colour, idling with its soles still, silent, with nothing to collide;
    /// carried by the belt; a deleted one's place left empty.
    /// </summary>
    public sealed class BeltLineupPlayTests
    {
        private const int StageLayer = 1;   // not Default: a figure left on the prefab's own layer would be missed
        private GameObject _stage;
        private BeltLineup _lineup;
        private ConveyorBelt _belt;

        [SetUp]
        public void MakeTheStage()
        {
            _stage = new GameObject("Stage") { layer = StageLayer };
            var belt = new GameObject("Belt") { layer = StageLayer };
            belt.transform.SetParent(_stage.transform, false);
            _belt = belt.AddComponent<ConveyorBelt>();
            _lineup = _stage.AddComponent<BeltLineup>();
            _lineup.Belt = _belt;
#if UNITY_EDITOR
            _lineup.BodyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab");
#endif
        }

        [TearDown]
        public void TakeTheStageDown()
        {
            Object.Destroy(_stage);
        }

        private static CharacterSave Character(string name) => CharacterSave.Create(name, new Color(0.3f, 0.4f, 0.5f));

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AFigureStandsOnTheStagesLayerAliveWithItsArmsDownAndItsSolesStill()
        {
            Time.captureFramerate = 60;
            _lineup.Show(new List<CharacterSave> { Character("Ayaz") });
            GameObject figure = _lineup.FigureAt(0);
            Assert.IsNotNull(figure, "the middle character has no figure");
            foreach (Transform part in figure.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(StageLayer, part.gameObject.layer, $"{part.name} is off the stage's layer, where its camera would never see it");
            }
            yield return Frames(10);

            Animator animator = figure.GetComponentInChildren<Animator>();
            Assert.IsTrue(animator.enabled, "the figure is held still, not idling");
            Assert.Less(animator.GetBoneTransform(HumanBodyBones.LeftHand).position.y,
                animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position.y - 0.3f, "its arms are out, not down at its sides");
            Assert.IsNotNull(figure.GetComponent<LineupFigure>().Feet, "its feet were never set down");
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Vector3 leftAt = left.position, rightAt = right.position;
            float drift = 0.0f;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                drift = Mathf.Max(drift, Mathf.Max(Vector3.Distance(leftAt, left.position), Vector3.Distance(rightAt, right.position)));
            }
            Assert.Less(drift, 0.02f, "its feet glide over the belt as it idles");
        }

        /// <summary>A figure is to be looked at: PlayerAudio starts its looping city air inside Instantiate, so its source must go too.</summary>
        [UnityTest]
        public IEnumerator NoSoundColliderOrPhysicsSurvivesOnAFigure()
        {
            _lineup.Show(new List<CharacterSave> { Character("Ayaz") });
            yield return null;
            GameObject figure = _lineup.FigureAt(0);
            Assert.IsEmpty(figure.GetComponentsInChildren<AudioSource>(true), "a figure carries a sound");
            Assert.IsEmpty(figure.GetComponentsInChildren<Rigidbody>(true), "a figure carries a ragdoll body");
            Assert.IsEmpty(figure.GetComponentsInChildren<CharacterController>(true));
            Assert.IsNull(figure.GetComponentInChildren<CharacterIdentity>(true), "a figure could count play time or save");
        }

        /// <summary>
        /// Back at the title with the last game's character still about: a figure woke as that character and, taken apart, saved it as it had been
        /// played, over what the list's pencil had changed since.
        /// </summary>
        [UnityTest]
        public IEnumerator AFigureDoesNotSaveTheCharacterLastPlayed()
        {
            CharacterSave played = Character("Ayaz");
            CharacterFile stored = LocalServer.Database.For(PlayerKey.Local);
            stored.Add(played);
            PlaySession.Begin(played, isNew: false);
            try
            {
                CharacterSave redrawn = JsonUtility.FromJson<CharacterSave>(JsonUtility.ToJson(played));
                redrawn.HairStyle = CharacterHair.Hyde;
                stored.Update(redrawn);
                _lineup.Show(new List<CharacterSave> { redrawn });
                Assert.IsNull(CharacterIdentity.Ours, "a figure in the list is the character being played");
                yield return Frames(3);
                Assert.AreEqual(CharacterHair.Hyde, stored.Load().Find(c => c.Id == played.Id).HairStyle, "the redrawn look was written over");
            }
            finally
            {
                PlaySession.Clear();
                stored.Delete(played.Id);
            }
        }

        /// <summary>A saved character's clothes are on their figure (not a weapon), on the stage's layer.</summary>
        [UnityTest]
        public IEnumerator ACharactersClothesAreOnTheirFigure()
        {
            CharacterSave save = Character("Ayaz");
            save.Wearing = new List<string> { ItemRegistry.RedCamoTShirt, ItemRegistry.KnightHelmet, ItemRegistry.Pistol };
#if UNITY_EDITOR
            _lineup.ClothingPrefabs = new[]
            {
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.RedCamoTShirt,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/RedCamoTShirt.prefab"),
                },
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.KnightHelmet,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/KnightHelmet.prefab"),
                },
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.Pistol,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Weapons/Pistol.prefab"),
                },
            };
#endif
            _lineup.Show(new List<CharacterSave> { save });
            yield return null;

            GameObject figure = _lineup.FigureAt(0);
            var clothes = figure.GetComponent<CityX.Wearables.SkinnedGarmentCombiner>();
            Assert.IsNotNull(clothes, "the figure wears nothing");
            Assert.IsTrue(clothes.IsShowing(ItemRegistry.RedCamoTShirt), "the figure is not wearing the T-shirt");
            var helmet = figure.GetComponentInChildren<CityX.Wearables.KnightHelmet>(true);
            Assert.IsNotNull(helmet, "the figure is not wearing the helmet");
            Assert.AreEqual(figure.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head), helmet.transform.parent, "the helmet is not on the head");
            Assert.IsNull(figure.GetComponentInChildren<CityX.Weapons.PistolWeapon>(true), "a weapon was put on as clothes");
            foreach (Renderer renderer in figure.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(StageLayer, renderer.gameObject.layer, $"{renderer.name} is off the stage's layer");
            }
        }

        /// <summary>
        /// A figure in three garments has them made one mesh once, when the last is on: put on one after another with nothing said, each
        /// made a mesh of what was on so far (and cut the skin under it again), and a row of twenty did that for every figure.
        /// </summary>
        [UnityTest]
        public IEnumerator AFigureDressedInSeveralThingsHasThemCombinedOnce()
        {
            CharacterSave save = Character("Dressed");
            save.Wearing = new List<string> { ItemRegistry.RedStripedTShirt, ItemRegistry.MaroonJeans, ItemRegistry.BrownCoat };
#if UNITY_EDITOR
            _lineup.ClothingPrefabs = new[]
            {
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.RedStripedTShirt,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/RedStripedTShirt.prefab"),
                },
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.MaroonJeans,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/MaroonJeans.prefab"),
                },
                new Inventory.ItemPrefabEntry
                {
                    ItemId = ItemRegistry.BrownCoat,
                    Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Wearables/BrownCoat.prefab"),
                },
            };
#endif
            int before = CityX.Wearables.GarmentSets.Count;
            _lineup.Show(new List<CharacterSave> { save });
            yield return null;

            var clothes = _lineup.FigureAt(0).GetComponent<CityX.Wearables.SkinnedGarmentCombiner>();
            Assert.IsNotNull(clothes, "the figure wears nothing");
            Assert.IsTrue(clothes.IsShowing(ItemRegistry.RedStripedTShirt) && clothes.IsShowing(ItemRegistry.MaroonJeans), "setup: the figure is not dressed");
            Assert.IsNotNull(clothes.CombinedMesh, "the clothes were never made a mesh");
            Assert.AreEqual(1, CityX.Wearables.GarmentSets.Count - before, "the clothes were made a mesh more than once on the way to being dressed");
        }

        /// <summary>The list opened and shut leaves nothing of its figures' skins behind: a texture made for a body does not go with the body by itself.</summary>
        [UnityTest]
        public IEnumerator ARowPutAwayTakesItsPaintedSkinsWithIt()
        {
            var paint = new BodyPaint(new Color(0.5f, 0.3f, 0.2f));
            CharacterSave save = Character("Painted");
            save.SetPaint(paint.Encode());
            _lineup.Show(new List<CharacterSave> { save });
            yield return null;
            Material worn = BodySurface.Skin(_lineup.FigureAt(0).transform).sharedMaterial;
            Texture atlas = worn.mainTexture;
            Assert.IsNotNull(atlas, "setup: the figure has no paint");

            _lineup.Clear();
            yield return null;
            Assert.IsTrue(atlas == null, "the painted skin is still in memory");
            Assert.IsTrue(worn == null, "its material is still in memory");
        }

        /// <summary>A saved character's hair colour is on the hair of their figure, not the default.</summary>
        [UnityTest]
        public IEnumerator ACharactersHairColourShowsOnTheirFigure()
        {
#if UNITY_EDITOR
            _lineup.HairStyleMeshes = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CityX/Character/Hair/Hair1Mesh.asset") };
            _lineup.HairMaterialAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CityX/Character/Materials/Hair.mat");
#endif
            var blue = new Color(0.2f, 0.4f, 0.85f);
            CharacterSave save = Character("Ayaz");
            save.HairStyle = CharacterHair.Hair1;
            save.HairColour = blue;
            _lineup.Show(new List<CharacterSave> { save });
            yield return null;

            var hair = _lineup.FigureAt(0).GetComponent<CharacterHair>();
            Assert.IsNotNull(hair, "the figure has no hair");
            Assert.IsNotNull(hair.Worn, "the figure is not wearing the character's hairstyle");
            var block = new MaterialPropertyBlock();
            hair.Worn.GetComponent<MeshRenderer>().GetPropertyBlock(block, 0);
            Color worn = block.GetColor("_BaseColor");
            Assert.AreEqual(blue.b, worn.b, 0.001f, "the figure's hair is not the character's colour");
            Assert.AreEqual(blue.r, worn.r, 0.001f);
        }

        /// <summary>The next character stands on the screen's right (the stage's -X: its cameras look back along -Z), and the row rides the belt.</summary>
        [UnityTest]
        public IEnumerator TheNextStandsOnTheRightAndTheRowRidesTheBelt()
        {
            _lineup.Origin = _belt.Travel;
            _lineup.Show(new List<CharacterSave> { Character("A"), Character("B"), Character("C"), Character("D") });
            yield return Frames(4);   // the ones out of sight, one a frame
            for (int slot = 0; slot < 4; slot++)
            {
                Assert.IsNotNull(_lineup.FigureAt(slot), $"slot {slot} was never made");
                Assert.AreEqual(-slot * _lineup.Spacing, _lineup.FigureAt(slot).transform.localPosition.x, 1e-4f, $"slot {slot} is not in its place");
            }
            _belt.Travel += 1.5f;
            yield return null;
            Assert.AreEqual(-1.5f, _lineup.FigureAt(0).transform.localPosition.x, 1e-4f, "the row did not ride the belt to the right");
            Assert.AreEqual(_lineup.Spacing + 1.5f, _lineup.Along(1), 1e-4f, "the next one does not ride along with the first");
        }

        /// <summary>
        /// A long row (owner, 2026-12-02: "improve framerate on character select screen"): every figure is made, but those more than a place past
        /// the screen's edge sleep, and wake to idle again, feet down, as the belt brings them near.
        /// </summary>
        [UnityTest]
        public IEnumerator FiguresFarOutOfSightSleepAndWakeAsTheyComeNear()
        {
            _lineup.Origin = _belt.Travel;
            var row = new List<CharacterSave>();
            for (int i = 0; i < 12; i++) row.Add(Character("R" + i));
            _lineup.Show(row);
            yield return Frames(14);
            int far = -1;
            for (int slot = 0; slot < row.Count; slot++)
            {
                GameObject figure = _lineup.FigureAt(slot);
                Assert.IsNotNull(figure, $"slot {slot} was never made");
                Assert.AreEqual(_lineup.KeptGoing(_lineup.Along(slot)), figure.activeSelf, $"slot {slot}");
                if (!figure.activeSelf && far < 0) far = slot;
            }
            Assert.IsTrue(_lineup.FigureAt(0).activeSelf, "the one in the middle sleeps");
            Assert.Greater(far, 0, "nobody out of sight sleeps: twelve in a row all idle");

            _belt.Travel -= _lineup.Along(far);   // the sleeper rides into the middle
            yield return Frames(6);
            GameObject woken = _lineup.FigureAt(far);
            Assert.IsTrue(woken.activeSelf, "a figure brought into the middle still sleeps");
            Assert.IsNotNull(woken.GetComponent<LineupFigure>().Feet, "a woken figure did not settle and set its feet down");
            Assert.IsFalse(_lineup.FigureAt(0).activeSelf, "the first, carried far out of sight, still idles");
        }

        /// <summary>
        /// While a new body is brought in (owner, 2026-12-11: "the frames often drops as its rolling the blank playermodel into frame") the
        /// figures of the row that nobody sees are not made: each is a frame of 50 to 150 ms in the middle of the ride. One that comes
        /// into sight still is, and the row stood again is made whole.
        /// </summary>
        [UnityTest]
        public IEnumerator WhileANewBodyIsBroughtInOnlyAFigureThatComesIntoSightIsMade()
        {
            _lineup.Origin = _belt.Travel;
            var row = new List<CharacterSave>();
            for (int i = 0; i < 12; i++) row.Add(Character("R" + i));
            _lineup.Show(row);
            _lineup.OnlyInSight = true;
            yield return Frames(14);
            int unseen = -1;
            for (int slot = 0; slot < row.Count; slot++)
            {
                if (_lineup.InSight(_lineup.Along(slot)))
                {
                    Assert.IsNotNull(_lineup.FigureAt(slot), $"slot {slot}, in sight, was not made");
                }
                else
                {
                    Assert.IsTrue(_lineup.FigureAt(slot) == null, $"slot {slot} was made out of sight while a new body was on its way in");
                    if (unseen < 0) unseen = slot;
                }
            }
            Assert.Greater(unseen, 0, "the whole row of twelve is in sight");

            _belt.Travel -= _lineup.Along(unseen);   // it rides into the middle
            yield return Frames(3);
            Assert.IsNotNull(_lineup.FigureAt(unseen), "a figure that came into sight was not made");

            _lineup.Show(row);
            Assert.IsFalse(_lineup.OnlyInSight, "the row stood again is still held back");
            yield return Frames(14);
            for (int slot = 0; slot < row.Count; slot++)
            {
                Assert.IsNotNull(_lineup.FigureAt(slot), $"slot {slot} of the row stood again was never made");
            }
        }

        /// <summary>A deleted character's figure goes and its spot stays empty; nobody else moves.</summary>
        [UnityTest]
        public IEnumerator EmptyingASlotTakesOnlyItsFigure()
        {
            _lineup.Origin = _belt.Travel;
            _lineup.Show(new List<CharacterSave> { Character("A"), Character("B"), Character("C") });
            yield return Frames(3);
            float third = _lineup.FigureAt(2).transform.localPosition.x;
            _lineup.Empty(1);
            yield return null;
            Assert.IsTrue(_lineup.FigureAt(1) == null, "the deleted character still stands there");
            Assert.AreEqual(3, _lineup.Count, "the row closed up: everybody past the gap would jump");
            Assert.AreEqual(third, _lineup.FigureAt(2).transform.localPosition.x, 1e-4f);

            _lineup.ClearLeftOf(0.5f * _lineup.Spacing);
            yield return null;
            Assert.IsTrue(_lineup.FigureAt(0) == null, "the one left of the line was kept");
            Assert.IsNotNull(_lineup.FigureAt(2), "one right of the line went too");
        }
    }
}
