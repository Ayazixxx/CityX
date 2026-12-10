using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.View;
using CityX.Weapons;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The hobos (docs/HOBO.md; owner, 2026-11-24): either of the owner's two hobo characters with a metal pole, a broken glass bottle, a chain or a
    /// machete, at random; calm until hit; with the bottle, three whole ones to throw and to be found on him. Their makes, the roll that picks
    /// one, the lob of a throw, where they appear, and the prefabs as built.
    /// </summary>
    public sealed class HoboTests
    {
        [Test]
        public void EveryLookComesWithEveryWeapon()
        {
            Assert.AreEqual(55, HoboKinds.All.Length);
            CollectionAssert.AllItemsAreUnique(HoboKinds.All);
            CollectionAssert.Contains(HoboKinds.All, "hobo_1_pole");
            CollectionAssert.Contains(HoboKinds.All, "hobo_2_plank");
            Assert.AreEqual("Hobo_2_Bottle", HoboKinds.PrefabNameOf(1, 1));
        }

        [Test]
        public void TheRollPicksEveryHoboAsOftenAsAnyOther()
        {
            var counts = new Dictionary<string, int>();
            int rolls = 500 * HoboKinds.All.Length;   // a whole number of rolls for each
            for (int i = 0; i < rolls; i++)
            {
                string kind = HoboKinds.Pick((i + 0.5f) / rolls);
                counts.TryGetValue(kind, out int count);
                counts[kind] = count + 1;
            }
            foreach (string kind in HoboKinds.All)
            {
                Assert.AreEqual(rolls / HoboKinds.All.Length, counts[kind], kind);
            }
            Assert.AreEqual(HoboKinds.All[HoboKinds.All.Length - 1], HoboKinds.Pick(1.0f), "a roll of 1 is still a hobo");
            StringAssert.EndsWith("_chain", HoboKinds.PickWith("chain", 0.7f));
            Assert.IsNull(HoboKinds.PickWith("spoon", 0.5f));
            Assert.IsTrue(HoboKinds.IsHobo("hobo") && HoboKinds.IsHobo("hobo_1_bottle") && !HoboKinds.IsHobo("swordsman"));
        }

        [Test]
        public void AFallenHoboIsCalledHobo()
        {
            var body = new GameObject("NetworkedHobo_2_Chain(Clone)");
            try
            {
                Assert.AreEqual("Hobo", CorpseLoot.NameOf(body));
                body.name = "Swordsman(Clone)";
                Assert.AreEqual("Swordsman", CorpseLoot.NameOf(body));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        /// <summary>The throw comes down on its mark, near or far, above or below the hand.</summary>
        [TestCase(8.0f, 0.0f)]
        [TestCase(20.0f, -1.0f)]
        [TestCase(14.0f, 3.0f)]
        public void ALobbedBottleLandsOnItsMark(float across, float up)
        {
            const float speed = BottleWeapon.ThrowSpeedConst, gravity = 9.81f;
            var from = new Vector3(1.0f, 2.0f, -3.0f);
            Vector3 to = from + new Vector3(across * 0.6f, up, across * 0.8f);
            Vector3 velocity = BottleLob.Velocity(from, to, speed, gravity);
            Assert.AreEqual(speed, velocity.magnitude, 1e-3f);
            var flat = new Vector3(velocity.x, 0.0f, velocity.z);
            float seconds = across / flat.magnitude;
            Vector3 landed = from + velocity * seconds + Vector3.down * (0.5f * gravity * seconds * seconds);
            Assert.Less(Vector3.Distance(landed, to), 0.05f, $"landed at {landed}, aimed at {to}");
            Assert.Less(velocity.y / flat.magnitude, 1.0f, "the flatter arc, not the high one");
        }

        [Test]
        public void HobosAppearOutOfDoors()
        {
            Assert.AreEqual(MobFamily.Monster, MobHabitats.FamilyFor(MobHabitat.Outdoors, MobHabitats.MonsterShare - 0.01f));
            Assert.AreEqual(MobFamily.Hobo, MobHabitats.FamilyFor(MobHabitat.Outdoors, MobHabitats.MonsterShare + 0.01f));
            // (After the hobos the Plastivores, then the ghosts: docs/PLASTIVORES.md.)
            Assert.AreEqual(MobFamily.Ghost, MobHabitats.FamilyFor(MobHabitat.Outdoors, MobHabitats.MonsterShare + MobHabitats.HoboShare + MobHabitats.PlastivoreShare + 0.01f));
            Assert.AreEqual(MobFamily.Humanoid, MobHabitats.FamilyFor(MobHabitat.Indoors, 0.5f), "indoors stays the humanoids'");
            for (int i = 0; i < 20; i++)
            {
                CollectionAssert.Contains(HoboKinds.All, MobSpawnRules.KindFor(MobFamily.Hobo, i / 20.0f));
            }
        }

#if UNITY_EDITOR
        private static GameObject Prefab(int look, int weapon)
        {
            string path = CityX.WeaponsEditor.HoboBuilder.PrefabPath(look, weapon);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing -- rebuild the scene");
            return prefab;
        }

        /// <summary>hobo7, hobo9 and the three Asian looks have the hairstyles the owner gave them (2026-12-02), their own among them, each as likely; every other look keeps its own.</summary>
        [Test]
        public void EachLookHasTheHairstylesItWasGiven()
        {
            var given = new Dictionary<int, string[]>
            {
                [4] = new[] { CharacterHair.Hair1, CharacterHair.Dreads },
                [6] = new[] { CharacterHair.SpikeX, CharacterHair.KickHair, CharacterHair.ShaneHair },
                [7] = new[] { CharacterHair.IdkNeedsWork, CharacterHair.KickHair, CharacterHair.ShaneHair },
                [8] = new[] { CharacterHair.Hair1, CharacterHair.ShaneHair, CharacterHair.Hyde, CharacterHair.KickHair },
                [10] = new[] { CharacterHair.IdkNeedsWork, CharacterHair.KickHair, CharacterHair.ShaneHair, CharacterHair.SpikeX, CharacterHair.Dreads, CharacterHair.Hyde },
            };
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                string[] expected = given.TryGetValue(look, out string[] styles) ? styles : new string[0];
                if (expected.Length > 0)
                {
                    Assert.AreEqual(expected[0], Prefab(look, 0).GetComponentInChildren<CharacterHair>().Style, "his own hairstyle is not among his");
                }
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    GameObject prefab = Prefab(look, weapon);
                    var hair = prefab.GetComponent<RandomHair>();
                    CollectionAssert.AreEqual(expected, hair != null ? hair.Styles : new string[0], prefab.name);
                }
            }
            foreach (string[] styles in given.Values)
            {
                foreach (string style in styles)
                {
                    int had = 0;
                    for (int seed = 0; seed < 4000; seed++)
                    {
                        if (RandomHair.StyleFor(styles, seed) == style) had++;
                    }
                    Assert.AreEqual(1.0f / styles.Length, had / 4000.0f, 0.04f, $"{style} is not as likely as the others");
                }
            }
            Assert.IsNull(RandomHair.StyleFor(new string[0], 5));
        }

        /// <summary>Brows' hair is anywhere from the dark grey of his save to white (owner, 2026-12-02); every other look keeps its own colour.</summary>
        [Test]
        public void BrowsHairIsRolledFromDarkGreyToWhite()
        {
            const int brows = 5;
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    GameObject prefab = Prefab(look, weapon);
                    var hair = prefab.GetComponent<RandomHair>();
                    Assert.AreEqual(look == brows ? 2 : 0, hair != null ? hair.Colours.Length : 0, prefab.name);
                    Assert.AreEqual(look == brows, hair != null && hair.Painted != null, prefab.name + "'s eyebrows");
                }
            }
            Color[] colours = Prefab(brows, 0).GetComponent<RandomHair>().Colours;
            Assert.AreEqual(Prefab(brows, 0).GetComponentInChildren<CharacterHair>().Colour, colours[0], "the gradient does not start at his own grey");
            Assert.AreEqual(Color.white, colours[1]);
            var quarters = new int[4];
            for (int seed = 0; seed < 4000; seed++)
            {
                Color colour = RandomHair.ColourFor(colours, seed).Value;
                Assert.AreEqual(colour.r, colour.g, 1e-4f, "not a grey");
                Assert.That(colour.r, Is.InRange(colours[0].r - 1e-4f, 1.0001f));
                quarters[Mathf.Min(3, (int)(Mathf.InverseLerp(colours[0].r, 1.0f, colour.r) * 4.0f))]++;
            }
            foreach (int quarter in quarters) Assert.That(quarter, Is.InRange(700, 1300), "some shades are likelier than others");
            Assert.IsNull(RandomHair.ColourFor(new Color[0], 5));
        }

        /// <summary>The paint of exactly the hair's colour is found, in a patch of whole blocks, and nothing else.</summary>
        [Test]
        public void PaintInTheHairsColourIsFound()
        {
            var hair = new Color32(72, 72, 72, 255);
            var texels = new Color32[16 * 16];
            texels[5 * 16 + 6] = hair;
            texels[9 * 16 + 10] = hair;
            texels[9 * 16 + 11] = new Color32(71, 72, 72, 255);
            var paint = ScriptableObject.CreateInstance<HairPaint>();
            Assert.IsTrue(paint.Find(texels, 16, hair));
            Assert.AreEqual(new RectInt(4, 4, 8, 8), paint.Patch);
            Assert.AreEqual(2, System.Array.FindAll(paint.IsHair, b => b != 0).Length);
            Assert.AreEqual(1, paint.IsHair[1 * 8 + 2]);
            Assert.IsFalse(paint.Find(texels, 16, new Color32(1, 2, 3, 255)));
            Object.DestroyImmediate(paint);
        }

        /// <summary>A gradient of more than two colours passes through each, evenly spaced (RandomHair is for any NPC).</summary>
        [Test]
        public void AHairGradientPassesThroughEachOfItsColours()
        {
            var colours = new[] { Color.black, Color.red, Color.white };
            Assert.AreEqual(Color.black, RandomHair.Along(colours, 0.0f));
            Assert.AreEqual(Color.red, RandomHair.Along(colours, 0.5f));
            Assert.AreEqual(Color.white, RandomHair.Along(colours, 1.0f));
            Assert.AreEqual(Color.red, RandomHair.Along(new[] { Color.red }, 0.7f), "one colour is that colour");
        }

        /// <summary>Each is calm until hurt, with its weapon; with the bottle, the bottle broken, three whole ones carried and the throw shared.</summary>
        [Test]
        public void EachHoboCarriesItsWeapon()
        {
            var weapons = new Dictionary<string, string>
            {
                ["pole"] = ItemRegistry.BoStaff, ["bottle"] = GlassBottleKinds.Classic, ["chain"] = ItemRegistry.Chain, ["machete"] = ItemRegistry.Machete, ["plank"] = ItemRegistry.WoodPlank,
            };
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    GameObject prefab = Prefab(look, weapon);
                    var brain = prefab.GetComponent<SwordsmanBrain>();
                    Assert.IsNotNull(brain, prefab.name);
                    Assert.IsTrue(brain.PeacefulUntilHurt, $"{prefab.name} is hostile from the start");
                    Assert.AreEqual(HoboKinds.CalmArmedShare, brain.CalmArmedShare, $"{prefab.name} does not keep his weapon put away like most hobos");
                    // Dressed at random now (RandomOutfit): the hood may go up on the bald look alone (owner, 2026-11-27).
                    Assert.IsFalse(brain.HoodUp, $"{prefab.name}'s hood is always up");
                    Assert.AreEqual(look == 2, prefab.GetComponent<RandomOutfit>().MayHoodUp, $"{prefab.name}'s hood");
                    Assert.AreEqual(weapons[HoboKinds.Weapons[weapon]], brain.BladeItemId, prefab.name);
                    Assert.IsNotNull(brain.SwordPrefab, prefab.name);
                    Assert.IsNotNull(brain.SwordPrefab.GetComponent<ISwordBlade>(), $"{prefab.name}'s weapon is not swung");
                    bool bottle = HoboKinds.Weapons[weapon] == "bottle";
                    if (bottle)
                    {
                        Assert.AreEqual((int)BottleWeapon.DurabilityState.Broken, brain.BladeDurability, "the bottle in his hand is not broken");
                    }
                    // Every hobo carries empty bottles, one to three rolled at spawn, and throws them (owner, 2026-11-26); none dashes.
                    var carried = prefab.GetComponent<CarriedLoot>();
                    Assert.IsNotNull(carried, $"{prefab.name} carries no bottles");
                    Assert.AreEqual(3, carried.Count(GlassBottleKinds.Classic), $"{prefab.name}'s make does not carry three whole bottles to roll from");
                    Assert.IsTrue(brain.RollsHowManyBottles, $"{prefab.name} does not roll how many bottles he carries");
                    var thrower = prefab.GetComponent<BottleThrower>();
                    Assert.IsNotNull(thrower, $"{prefab.name}'s throws are not shown to other players");
                    int index = System.Array.IndexOf(BottleThrower.Throwables, GlassBottleKinds.Classic);
                    Assert.IsNotNull(thrower.ThrownPrefabs[index], $"{prefab.name} has nothing to throw");
                    Assert.IsFalse(brain.CanDash, $"{prefab.name} dashes (owner, 2026-11-26: \"make it so hobos dont have dash\")");
                    string networked = $"{CityX.WeaponsEditor.HoboBuilder.Folder}/Networked{prefab.name}.prefab";
                    Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(networked), $"{networked} is missing: not in sessions");
                }
            }
        }

        /// <summary>Each wears the beard of the owner's character (owner, 2026-11-24: "the hobos dont have their beards").</summary>
        [Test]
        public void EachLookWearsItsBeard()
        {
            string[] beards = { CharacterHair.SpikyBeard, CharacterHair.FullBeard, CharacterHair.SpikyBeard, CharacterHair.FullBeard, CharacterHair.None, CharacterHair.SpikyBeard,
                CharacterHair.None, CharacterHair.CircleBeard, CharacterHair.None, CharacterHair.None, CharacterHair.SpikyBeard };   // hobo7 and hobo8 clean-shaven, Brows and hobo9 spiky; asian1 and asian3 clean-shaven, Asian2 a circle beard
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    var hair = Prefab(look, weapon).GetComponent<CharacterHair>();
                    Assert.IsNotNull(hair, "no hair on the hobo");
                    Assert.AreEqual(beards[look], hair.Beard, $"{Prefab(look, weapon).name} has the wrong beard");
                    Assert.IsNull(hair.BeardWorn, "a beard built into the prefab would stay on beside the one grown at spawn");
                }
            }
        }

        /// <summary>
        /// Every hobo dresses at random from what the owner's hobo characters wear (owner, 2026-11-27: "make their outfits randomized ... from a
        /// selection of all the different clothing items the various hobos have equipped now"): hobo2's parka and khakis, Hobo's parka and black
        /// jeans, brack guy's Brown Coat over a black T-shirt and grey jeans, hobo4's black coat; each of them, and nothing else, for every look.
        /// </summary>
        [Test]
        public void EveryHoboDressesFromAllTheHobosClothes()
        {
            string[][] outfits =
            {
                new[] { "green_fur_hooded_parka", "black_jeans", "bw_sneakers", "black_fingerless_gloves" },
                new[] { "green_fur_hooded_parka", "khakis", "black_sneakers", "black_fingerless_gloves", "t_shirt" },
                new[] { "brown_coat", "black_fingerless_gloves", "black_sneakers", "black_t_shirt", "grey_jeans" },   // brack guy (owner, 2026-11-24)
                new[] { "black_coat", "black_fingerless_gloves", "black_jeans", "black_sneakers" },   // hobo4 (owner, 2026-11-27)
            };
            var all = new HashSet<string>();
            foreach (string[] outfit in outfits)
            {
                all.UnionWith(outfit);
            }
            all.UnionWith(new[] { HoodieColourways.GreyItemId, HoodieColourways.BlackItemId, HoodieColourways.BrownItemId });   // in the rotation, the white not (owner, 2026-12-01)
            all.UnionWith(new[] { ItemRegistry.GBSneakers, ItemRegistry.GreySneakers });   // the new sneakers too (owner, 2026-12-01)
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                var choices = new HashSet<string>(Prefab(look, 0).GetComponent<RandomOutfit>().ItemIds);
                CollectionAssert.AreEquivalent(all, choices, $"look {HoboKinds.Looks[look]} does not pick from all the hobos' clothes");
            }
        }
#endif
    }
}
