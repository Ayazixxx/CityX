using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using CityX.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// THE PLASTIVORES (docs/PLASTIVORES.md; owner, 2026-12-08: "humanoids that survived off plastic ... a new species", "a skinny mal
    /// nuirished look", "some hostile some more civilized and you can conversate with ... trade"; 2026-12-09, of plastic things: "bargaining
    /// tools when trading with plastivores"): two makes, thin and plastic-skinned, armed with plastic cutlery; the civilized one talks,
    /// is named from the owner's list and parts with a thing only for a plastic thing; the feral one does neither; both appear out of
    /// doors, and each has its copy for a session.
    /// </summary>
    public sealed class PlastivoreTests
    {
        private static GameObject Prefab(string kind)
        {
            string path = $"Assets/CityX/Character/Plastivores/{PlastivoreKinds.PrefabNameOf(kind)}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing: rebuild the scene");
            return prefab;
        }

        [Test]
        public void APlastivoreTakesATradeOnlyForAsManyPlasticThingsAsHeGives()
        {
            foreach (string plastic in new[]
            {
                ItemRegistry.PlasticFork, ItemRegistry.BrokenPlasticSpoon, ItemRegistry.PlasticBottle, ItemRegistry.PhizzPlasticBottle, ItemRegistry.PlasticBag,
            })
            {
                Assert.IsTrue(ItemRegistry.IsPlastic(plastic), $"{plastic} is not plastic to a Plastivore");
            }
            foreach (string other in new[] { ItemRegistry.ButterKnife, ItemRegistry.PhizzCan, ItemRegistry.PhizzBottle, GlassBottleKinds.Soda, ItemRegistry.TShirt })
            {
                Assert.IsFalse(ItemRegistry.IsPlastic(other), $"{other} is plastic to a Plastivore");
            }
            string used = ItemToken.Write(ItemRegistry.PlasticFork, new ItemInstanceData { HasDurability = true, Durability = 2 });
            var nothing = new List<string>();
            Assert.IsTrue(PlastivoreLines.Takes(new[] { ItemRegistry.ButterKnife }, nothing), "he refuses a gift");
            Assert.IsFalse(PlastivoreLines.Takes(nothing, new[] { ItemRegistry.PhizzCan }), "he gives a thing away for nothing");
            Assert.IsFalse(PlastivoreLines.Takes(new[] { ItemRegistry.ButterKnife }, new[] { ItemRegistry.PhizzCan }), "he trades for what is not plastic");
            Assert.IsTrue(PlastivoreLines.Takes(new[] { ItemRegistry.BrokenPlasticFork }, new[] { ItemRegistry.PhizzCan }));
            Assert.IsTrue(PlastivoreLines.Takes(new[] { used }, new[] { ItemRegistry.PhizzCan }), "a used plastic fork is not plastic to him");
            Assert.IsFalse(PlastivoreLines.Takes(new[] { ItemRegistry.PlasticBottle }, new[] { ItemRegistry.PhizzCan, ItemRegistry.Flashlight }),
                "one plastic thing bought two");
            Assert.IsTrue(PlastivoreLines.Takes(new[] { ItemRegistry.PlasticBottle, ItemRegistry.PlasticBag }, new[] { ItemRegistry.PhizzCan, ItemRegistry.Flashlight }));
        }

        [Test]
        public void BothMakesAreThinPlasticSkinnedAndArmedWithPlasticCutlery()
        {
            Assert.AreEqual(2, PlastivoreKinds.All.Length);
            Material shared = null;
            foreach (string kind in PlastivoreKinds.All)
            {
                GameObject prefab = Prefab(kind);
                bool feral = kind == PlastivoreKinds.Feral;
                Assert.IsNotNull(prefab.GetComponent<GauntSkin>(), $"{kind} is not thin");
                var brain = prefab.GetComponent<SwordsmanBrain>();
                Assert.IsNotNull(brain);
                Assert.AreEqual(!feral, brain.PeacefulUntilHurt, $"{kind}: who he goes for");
                Assert.IsTrue(ItemRegistry.IsPlastic(brain.BladeItemId), $"{kind} fights with {brain.BladeItemId}");
                Assert.IsNotNull(ItemRegistry.BrokenOf(brain.BladeItemId), $"{kind}'s weapon does not snap");
                Assert.IsTrue(MeleeRanking.IsWeapon(brain.BladeItemId), "plastic cutlery is no weapon to one who carries things: he would not fight with it");

                // Nothing he carries is a stronger weapon than the one in his hand, or he would fight with that.
                var carried = prefab.GetComponent<CarriedLoot>();
                Assert.IsNotNull(carried, $"{kind} carries nothing");
                foreach (string token in carried.Items)
                {
                    int place = MeleeRanking.PlaceOf(ItemToken.IdOf(token));
                    Assert.IsTrue(place < 0 || place >= MeleeRanking.PlaceOf(ItemRegistry.PlasticKnife), $"{kind} carries {token}, a stronger weapon than plastic");
                }

                // His skin: the stand-in look's paint, and its finish with it.
                Renderer skin = BodySurface.Renderers(prefab.transform).Find(r => r.name == BodySurface.SkinName);
                Material material = skin.sharedMaterial;
                Assert.IsNotNull(material.GetTexture(PaintFinish.MapProperty), $"{kind}'s skin has no finish: it is not plastic");
                Assert.AreEqual(PaintFinish.Lit, material.GetFloat(PaintFinish.OnProperty));
                Assert.IsTrue(material.IsKeywordEnabled(SpeciesBody.ScalesKeyword), $"{kind}'s bones do not show");
                Assert.AreSame(Resources.Load<Texture2D>("Species/PlastivoreBones"), material.GetTexture(SpeciesBody.ScalesProperty));
                Assert.AreEqual(CharacterHair.IdkNeedsWork, prefab.GetComponent<CharacterHair>()?.Style, $"{kind} has lost the look's hair: rebuild the scene, not this prefab alone");
                shared ??= material;
                Assert.AreSame(shared, material, "the two makes do not share one skin");

                var talk = prefab.GetComponent<NpcTalk>();
                if (feral)
                {
                    Assert.IsNull(talk, "the feral one talks");
                }
                else
                {
                    Assert.IsNotNull(talk, "the civilized one does not talk");
                    Assert.AreEqual(NpcTalk.Folk.Plastivore, talk.Kind);
                    Assert.AreEqual(HoboNames.List.Plastivore, talk.Names);
                    Assert.AreEqual("Plastivore", talk.DisplayName);
                    Assert.IsTrue(brain.StreetFolk);
                }

                var networked = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/Plastivores/Networked{PlastivoreKinds.PrefabNameOf(kind)}.prefab");
                Assert.IsNotNull(networked, $"{kind} has no copy for a session: other players would not see him");
                Assert.IsNotNull(networked.GetComponent<NetworkedEnemy>());
            }
        }

        [Test]
        public void TheyAppearOutOfDoorsAmongTheOthersAndOneInThreeIsFeral()
        {
            var families = new Dictionary<MobFamily, int>();
            const int rolls = 1000;
            for (int i = 0; i < rolls; i++)
            {
                MobFamily family = MobHabitats.FamilyFor(MobHabitat.Outdoors, (i + 0.5f) / rolls);
                families.TryGetValue(family, out int count);
                families[family] = count + 1;
                Assert.AreNotEqual(MobFamily.Plastivore, MobHabitats.FamilyFor(MobHabitat.Indoors, (i + 0.5f) / rolls));
            }
            Assert.AreEqual(MobHabitats.PlastivoreShare, families[MobFamily.Plastivore] / (float)rolls, 0.01f);
            Assert.AreEqual(MobHabitats.HoboShare, families[MobFamily.Hobo] / (float)rolls, 0.01f, "the hobos' share changed");
            Assert.AreEqual(MobHabitats.MonsterShare, families[MobFamily.Monster] / (float)rolls, 0.01f, "the monsters' share changed");
            Assert.Greater(families[MobFamily.Ghost], rolls / 8, "hardly a ghost is left");

            int feral = 0;
            for (int i = 0; i < rolls; i++)
            {
                string kind = PlastivoreKinds.Pick((i + 0.5f) / rolls);
                Assert.IsTrue(PlastivoreKinds.IsPlastivore(kind));
                if (kind == PlastivoreKinds.Feral) feral++;
            }
            Assert.AreEqual(PlastivoreKinds.FeralShare, feral / (float)rolls, 0.01f);
            Assert.IsFalse(PlastivoreKinds.IsPlastivore(HoboKinds.Any));
        }
    }
}
