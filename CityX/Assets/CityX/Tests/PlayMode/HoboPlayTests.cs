using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The hobos on the real bodies (docs/HOBO.md; owner, 2026-11-24: "make them not hostile until hit they jus walk around. and make it so they
    /// throw a bottle at you if you are distanced from them and they have a bottle in hand ... 3 not broken but empty glass bottles in their
    /// inventory they can throw and are lootable upon death"): beside a player he leaves it alone; hurt, he fights it; each weapon is in his
    /// hand and swung; with the bottle he throws his spares from a distance, a copy of him on another screen carries one fewer too, and what
    /// he has left is found on his body.
    /// </summary>
    public sealed class HoboPlayTests
    {
        private const float Dt = 1.0f / 60.0f;
        private GameObject _ground;
        private GameObject _player;
        private GameObject _hobo;
        private GameObject _copy;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (GameObject made in new[] { _player, _hobo, _copy, _ground })
            {
                if (made != null) Object.Destroy(made);
            }
            foreach (ThrownBottle thrown in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
            {
                Object.Destroy(thrown.gameObject);
            }
        }

        private static GameObject Prefab(string name)
        {
#if UNITY_EDITOR
            string path = $"Assets/CityX/Character/Hobos/{name}.prefab";
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing -- rebuild the scene");
            return prefab;
#else
            return null;
#endif
        }

        private PlayerVitals SetUp(string hobo, float apart)
        {
#if UNITY_EDITOR
            Time.captureFramerate = 60;
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            _ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _player.GetComponent<PlayerInputReader>().enabled = false;
            var vitals = _player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            _hobo = Object.Instantiate(Prefab(hobo), new Vector3(0.0f, 0.05f, apart), Quaternion.LookRotation(Vector3.back));   // facing the player
            _hobo.GetComponent<SwordsmanBrain>().Seed = 20261124;
            _hobo.GetComponent<SwordsmanBrain>().CalmArmedShare = 1.0f;   // in hand from the start (a test of the weapon put away sets 0)
            return vitals;
#else
            return null;
#endif
        }

        private static IEnumerator Run(float seconds, PlayerVitals vitals)
        {
            for (float clock = 0.0f; clock < seconds; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
            }
        }

        /// <summary>
        /// Hit from 10 m while a friend stands 3 m from him, he goes for the one who hit him and stays on them (bug sweep 2026-11-25: he went
        /// for whoever stood nearest).
        /// </summary>
        [UnityTest]
        public IEnumerator HitFromAfarHeGoesForWhoeverHitHimNotTheNearest()
        {
#if UNITY_EDITOR
            PlayerVitals hitter = SetUp("Hobo_1_Machete", 10.0f);
            _player.GetComponent<PlayerInputReader>().enabled = true;   // players he could take on (PlayerBodies)
            _copy = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                new Vector3(1.0f, 0.05f, 7.0f), Quaternion.identity);
            var friend = _copy.GetComponent<PlayerVitals>();
            friend.InfiniteHealth = true;
            yield return null;
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            DamageContext.Strike(_hobo.GetComponent<PlayerVitals>(), 5.0f, _player.transform.position, 0.3f, DamageKind.Physical, 0.0f, null, _player);
            for (float clock = 0.0f; clock < 3.0f; clock += Dt)
            {
                hitter.TickHitstun(Dt);
                friend.TickHitstun(Dt);
                yield return null;
                Assert.AreNotSame(friend, brain.Target, "hit from 10 m, he went for the friend standing 3 m from him");
            }
            Assert.AreSame(hitter, brain.Target, "he did not go for the one who hit him");
#else
            yield break;
#endif
        }

        /// <summary>
        /// His bottle broken to nothing, he stops telling the other screens his weapon is out (told every few seconds so a late arrival sees
        /// it): a player who joined afterwards was shown a fresh bottle in his empty hand (bug sweep 2026-11-25).
        /// </summary>
        [UnityTest]
        public IEnumerator WithHisBottleBrokenToNothingHeStopsTellingOthersItIsOut()
        {
            PlayerVitals vitals = SetUp("Hobo_1_Bottle", 8.0f);
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            brain.CalmArmedShare = 0.0f;   // put away until a fight: told to others when it comes out
            int told = 0;
            _hobo.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) =>
            {
                if (state == PlayerAnimationDriver.WeaponDrawnName) told++;
            };
            yield return null;
            _hobo.GetComponent<PlayerVitals>().TakeDamage(1.0f);   // out for a fight
            yield return Run(SwordsmanBrain.DrawnRepeatSeconds + 1.0f, vitals);
            Assert.IsTrue(brain.WeaponDrawn);
            Assert.Greater(told, 0, "his bottle out, he never told the other screens");

            var carried = _hobo.GetComponent<CarriedLoot>();
            while (carried.Spend(GlassBottleKinds.Classic)) { }   // no other to take out next (HoboGearPlayTests has that)
            var bottle = _hobo.GetComponentInChildren<BottleWeapon>();
            Assert.IsNotNull(bottle, "no bottle in his hand");
            Object.Destroy(bottle.gameObject);   // broken to nothing (BottleWeapon takes itself away so)
            yield return null;
            told = 0;
            yield return Run(SwordsmanBrain.DrawnRepeatSeconds * 2.0f + 1.0f, vitals);
            Assert.AreEqual(0, told, "with nothing left in his hand he still told the other screens his weapon is out");
        }

        /// <summary>Each hobo carries one to three empty bottles, how many rolled when he is spawned (owner, 2026-11-26: "3 max").</summary>
        [UnityTest]
        public IEnumerator EachHoboCarriesOneToThreeBottles()
        {
#if UNITY_EDITOR
            PlayerVitals vitals = SetUp("Hobo_1_Machete", 40.0f);
            var many = new List<GameObject>();
            for (int i = 0; i < 12; i++)
            {
                many.Add(Object.Instantiate(Prefab("Hobo_1_Machete"), new Vector3(-30.0f + i * 5.0f, 0.05f, 60.0f), Quaternion.identity));
            }
            yield return Run(0.2f, vitals);
            var seen = new HashSet<int>();
            foreach (GameObject hobo in many)
            {
                int bottles = hobo.GetComponent<CarriedLoot>().Count(GlassBottleKinds.Classic);
                Assert.That(bottles, Is.InRange(1, 3), $"a hobo carries {bottles} bottles");
                seen.Add(bottles);
                Object.Destroy(hobo);
            }
            Assert.Greater(seen.Count, 1, "every hobo carries the same number of bottles: it is not random");
#else
            yield break;
#endif
        }

        /// <summary>
        /// A hobo with a machete throws his bottles too (owner, 2026-11-26): with someone standing off at a distance in his sight, a bottle in
        /// his hand in place of the machete, thrown, and the machete back in his hand.
        /// </summary>
        [UnityTest]
        public IEnumerator AHoboWithAMacheteThrowsABottleFromADistanceAndHasHisMacheteBack()
        {
            PlayerVitals vitals = SetUp("Hobo_1_Machete", 14.0f);
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            brain.RollsHowManyBottles = false;
            yield return null;
            brain.Target = vitals;   // as when the player has hurt him
            var thrower = _hobo.GetComponent<BottleThrower>();
            bool bottleShown = false;
            for (float clock = 0.0f; clock < 7.0f && brain.BottlesThrown == 0; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
                bottleShown |= thrower.ShowsSpareInHand;
            }
            Assert.GreaterOrEqual(brain.BottlesThrown, 1, "from 14 m the machete hobo threw no bottle");
            Assert.IsTrue(bottleShown, "no bottle was shown in his hand for the throw");
            yield return Run(0.5f, vitals);
            Assert.IsFalse(thrower.ShowsSpareInHand, "the bottle stayed in his hand after the throw");
            var machete = _hobo.GetComponentInChildren<CityX.Items.IEquippableItem>() as Component;
            Assert.IsNotNull(machete, "he has no machete");
            foreach (Renderer drawn in machete.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsTrue(drawn.enabled, "his machete is still hidden after the throw");
            }
            Assert.AreEqual(2, _hobo.GetComponent<CarriedLoot>().Count(GlassBottleKinds.Classic), "the thrown bottle is still carried");
        }

        [UnityTest]
        public IEnumerator HeLeavesYouAloneUntilYouHurtHim()
        {
            PlayerVitals vitals = SetUp("Hobo_1_Machete", 2.0f);
            _player.GetComponent<PlayerInputReader>().enabled = true;   // a player he could take on (PlayerBodies), right beside him
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            int hits = 0;
            vitals.Hit += from => hits++;
            yield return Run(4.0f, vitals);
            Assert.IsNull(brain.Target, "a hobo took on a player who never touched him");
            Assert.AreEqual(0, hits, "a hobo cut a player who never touched him");

            ((IDamageable)_hobo.GetComponent<PlayerVitals>()).ApplyHit(5.0f, _player.transform.position, 0.0f);
            float nearest = float.MaxValue;
            for (float clock = 0.0f; clock < 8.0f; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(_hobo.transform.position, _player.transform.position));
            }
            // He fights as the swordsman does: in to fighting distance, then his guard, circling and cuts as the fight goes (a player who
            // only stands there may be circled a long while: SwordsmanBrain's duel).
            Assert.AreEqual(vitals, brain.Target, "hurt, he did not turn on the one who hurt him");
            Assert.Less(nearest, 4.0f, "hurt, he never came at the one who hurt him");
            Assert.AreNotEqual(DuelistState.Idle, brain.State, "hurt, he does not fight");
            Assert.AreEqual(0, brain.Dashes, "a hobo dashed (owner, 2026-11-26: \"make it so hobos dont have dash\")");
        }

        /// <summary>
        /// Most walk about with nothing in hand and take the weapon out when hit (owner, 2026-11-24: "make it so homeless guys dont usually walk
        /// around with weapon in hand maybe 20 percent of them do. they usually only pull it out when attacked"); a copy of him on another screen
        /// has nothing in hand either until it is told, then holds it too.
        /// </summary>
        [UnityTest]
        public IEnumerator HeTakesHisWeaponOutWhenHitAndSoDoesHisCopy()
        {
            PlayerVitals vitals = SetUp("Hobo_1_Machete", 8.0f);
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            brain.CalmArmedShare = 0.0f;
            _copy = Object.Instantiate(Prefab("Hobo_1_Machete"), new Vector3(30.0f, 0.05f, 0.0f), Quaternion.identity);
            var copy = _copy.GetComponent<SwordsmanBrain>();
            copy.enabled = false;   // another screen's copy
            var copyDriver = _copy.GetComponent<PlayerAnimationDriver>();
            _hobo.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) =>
            {
                if (state == PlayerAnimationDriver.WeaponDrawnName) copyDriver.PlayRemoteState(state, speed, start);
            };
            yield return Run(2.0f, vitals);
            Assert.IsFalse(brain.WeaponDrawn, "he walks about with his machete out");
            Assert.IsTrue(brain.Combat == null || !brain.Combat.IsEquipped, "a machete is in his hand");
            Assert.IsFalse(copy.WeaponDrawn, "his copy walks about with the machete out");
            Assert.IsNull(_hobo.GetComponentInChildren<ISwordBlade>(), "a machete is on him");

            ((IDamageable)_hobo.GetComponent<PlayerVitals>()).ApplyHit(5.0f, _player.transform.position, 0.0f);
            yield return null;
            Assert.IsTrue(brain.WeaponDrawn, "hit, he did not take his machete out");
            Assert.IsTrue(brain.Combat != null && brain.Combat.IsEquipped, "hit, the machete is not in his hand");
            Assert.IsTrue(copy.WeaponDrawn, "his copy was not told he took it out");
            Assert.IsTrue(copy.Combat != null && copy.Combat.IsEquipped, "his copy has no machete in hand");
        }

        /// <summary>
        /// Dressed at random, a hobo in the Brown or Black Coat wears its hood up only if he is brack guy, the bald one (owner, 2026-11-27: "only
        /// the bald guy can have the hood on version of the browncoat or blackcoat (for now because I havent fixed hair clipping yet)").
        /// </summary>
        [UnityTest]
        public IEnumerator OnlyTheBaldHoboWearsAHoodUp([Values("Hobo_3_Pole", "Hobo_4_Pole")] string make)
        {
            PlayerVitals vitals = SetUp(make, 8.0f);
            var outfit = _hobo.GetComponent<RandomOutfit>();
            // A persona that puts him in a hooded coat, the hood up if he may wear it so.
            int seed = 0;
            while (!(System.Array.Exists(RandomOutfit.Choose(outfit.Slots, seed), id => System.Array.IndexOf(RandomOutfit.HoodedCoats, id) >= 0)
                     && RandomOutfit.HoodUpFor(seed, true, new[] { ItemRegistry.BrownCoat })))
            {
                seed++;
            }
            _hobo.GetComponent<NpcPersona>().Settle(seed);
            yield return null;
            var coat = _hobo.GetComponentInChildren<CityX.Wearables.HoodedCoat>();
            Assert.IsNotNull(coat, make + " has no coat on");
            bool bald = make == "Hobo_3_Pole";
            Assert.AreEqual(bald, coat.HoodUp, bald ? "brack guy's hood is down" : "a hobo with hair wears his hood up: it clips");
            Assert.IsNotNull(vitals);
        }

        /// <summary>A hobo with a choice of hair (hobo7, the Asian looks) grows the one his persona rolled, and only that one (owner, 2026-12-02).</summary>
        [UnityTest]
        public IEnumerator AHoboWithAChoiceOfHairGrowsTheOneHeRolled([Values("Hobo_5_Pole", "Hobo_7_Pole", "Hobo_8_Pole", "Hobo_9_Pole", "Hobo_11_Pole")] string make, [Values(0, 1)] int which)
        {
            SetUp(make, 8.0f);
            var rolled = _hobo.GetComponent<RandomHair>();
            string style = rolled.Styles[which];
            int seed = 0;
            while (RandomHair.StyleFor(rolled.Styles, seed) != style)
            {
                seed++;
            }
            _hobo.GetComponent<NpcPersona>().Settle(seed);
            yield return null;
            var hair = _hobo.GetComponentInChildren<CharacterHair>();
            Assert.AreEqual(style, hair.Style);
            Assert.IsNotNull(hair.Worn, "he is bald");
            Assert.AreEqual(1, System.Array.FindAll(_hobo.GetComponentsInChildren<MeshRenderer>(true), r => r.name == CharacterHair.WornName).Length,
                "he wears two heads of hair");
        }

        /// <summary>Brows' hair and beard are both the shade his persona rolled (owner, 2026-12-02).</summary>
        [UnityTest]
        public IEnumerator BrowsHairAndBeardAreTheShadeHeRolled()
        {
            SetUp("Hobo_6_Pole", 8.0f);
            const int seed = 12345;
            Color expected = RandomHair.ColourFor(_hobo.GetComponent<RandomHair>().Colours, seed).Value;
            _hobo.GetComponent<NpcPersona>().Settle(seed);
            yield return null;
            var hair = _hobo.GetComponentInChildren<CharacterHair>();
            Assert.AreEqual(expected, hair.Colour);
            foreach (Transform worn in new[] { hair.Worn, hair.BeardWorn })
            {
                var block = new MaterialPropertyBlock();
                worn.GetComponent<Renderer>().GetPropertyBlock(block, 0);
                Assert.AreEqual(expected.r, block.GetColor("_BaseColor").r, 0.01f, worn.name + " is another shade");
            }

            // His eyebrows with them: the dyed skin is on him, the plain one nowhere, and every Brows of the shade shares it.
            HairPaint painted = _hobo.GetComponent<RandomHair>().Painted;
            Material dyed = painted.Dyed(expected);
            Assert.AreNotEqual(painted.Skin, dyed);
            Assert.AreNotEqual(painted.Skin.mainTexture, dyed.GetTexture("_BaseMap"));
            int wearing = 0;
            foreach (Renderer renderer in _hobo.GetComponentsInChildren<Renderer>(true))
            {
                CollectionAssert.DoesNotContain(renderer.sharedMaterials, painted.Skin, renderer.name + " keeps the dark eyebrows");
                if (System.Array.IndexOf(renderer.sharedMaterials, dyed) >= 0) wearing++;
            }
            Assert.Greater(wearing, 0, "nothing on him wears the dyed skin");
        }

        /// <summary>The dyed skin's eyebrows are the new colour and all the rest of it is as it was (packed as DXT5, the patch came out a garbled band).</summary>
        [Test]
        public void OnlyTheEyebrowsOfADyedSkinChange()
        {
            SetUp("Hobo_6_Pole", 8.0f);
            HairPaint painted = _hobo.GetComponent<RandomHair>().Painted;
            var atlas = (Texture2D)painted.Skin.mainTexture;
            Assert.AreEqual(TextureFormat.DXT1, atlas.format);
            var dyed = new Texture2D(atlas.width, atlas.height, atlas.format, false);
            dyed.LoadRawTextureData(painted.DyedBlocks(Color.white));
            Color32[] before = atlas.GetPixels32(), after = dyed.GetPixels32();
            Object.Destroy(dyed);
            int hair = 0, white = 0, changed = 0;
            for (int i = 0; i < before.Length; i++)
            {
                int x = i % atlas.width - painted.Patch.x, y = i / atlas.width - painted.Patch.y;
                bool inPatch = x >= 0 && y >= 0 && x < painted.Patch.width && y < painted.Patch.height;
                if (inPatch && painted.IsHair[y * painted.Patch.width + x] != 0)
                {
                    hair++;
                    if (after[i].r > 225 && after[i].b > 225) white++;
                }
                else if (Mathf.Abs(after[i].r - before[i].r) + Mathf.Abs(after[i].g - before[i].g) + Mathf.Abs(after[i].b - before[i].b) > 150)
                {
                    changed++;
                }
            }
            Assert.Greater(hair, 2000, "setup: no eyebrows");
            Assert.Greater(white, hair * 0.9f, "the eyebrows are not white");
            Assert.Less(changed, hair * 0.03f, "more of the skin than the eyebrows changed");
        }

        /// <summary>
        /// Beaten, his shirt, coat and trousers are on his body to be taken as his gloves and shoes are (owner, 2026-11-26: "make it so players can
        /// grab the shirt jacket and pants"), and taken, they come off him and go into the bag.
        /// </summary>
        [UnityTest]
        public IEnumerator HisShirtCoatAndTrousersAreLootAndComeOffHim()
        {
            PlayerVitals vitals = SetUp("Hobo_2_Pole", 3.0f);
            // Dressed at random: a persona that gives him a shirt under his coat; his shirt, coat and trousers are what he rolled.
            var outfit = _hobo.GetComponent<RandomOutfit>();
            int seed = 0;
            while (!System.Array.Exists(RandomOutfit.Choose(outfit.Slots, seed), id => id == ItemRegistry.TShirt || id == "black_t_shirt"))
            {
                seed++;
            }
            _hobo.GetComponent<NpcPersona>().Settle(seed);
            yield return null;
            string[] clothes = System.Array.FindAll(outfit.Worn, id => ItemRegistry.TryGet(id, out ItemDefinition item)
                && (item.EquipSlot == EquipSlots.Torso || item.EquipSlot == EquipSlots.Legs));
            Assert.AreEqual(3, clothes.Length, "he does not wear a shirt, a coat and trousers");
            string shoes = System.Array.Find(outfit.Worn, id => ItemRegistry.TryGet(id, out ItemDefinition item) && item.EquipSlot == EquipSlots.Shoes);
            _hobo.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            yield return null;
            var loot = _hobo.GetComponent<CorpseLoot>();
            Assert.IsNotNull(loot.Container, "his body cannot be searched");
            foreach (string id in clothes)
            {
                CollectionAssert.Contains(loot.Container.Items, id, $"his {id} is not on his body to take");
            }
            CollectionAssert.Contains(loot.Container.Items, shoes, "his shoes are no longer listed");

            var inventory = _player.GetComponent<Inventory>();
            if (inventory == null) inventory = _player.AddComponent<Inventory>();
            var searcher = _player.GetComponent<LootSearcher>();
            searcher.Search(loot.Container);
            foreach (string id in clothes)
            {
                searcher.List.Move(IndexIn(searcher.List.Items, id) - searcher.List.Selected);
                Assert.IsTrue(searcher.TakeSelected(), $"his {id} could not be taken");
            }
            searcher.CloseWindow();
            yield return null;
            foreach (string id in clothes)
            {
                Assert.IsTrue(inventory.HasItem(id), $"his {id} did not go into the bag");
                CollectionAssert.DoesNotContain(loot.Container.Items, id, $"his {id} is still listed on his body");
            }
            foreach (CityX.Wearables.SkinnedGarment garment in _hobo.GetComponentsInChildren<CityX.Wearables.SkinnedGarment>())
            {
                Assert.IsFalse(System.Array.IndexOf(clothes, garment.ItemId) >= 0, $"his {garment.ItemId} is still on him");
            }
            Assert.IsNotNull(vitals);
        }

        private static int IndexIn(IReadOnlyList<string> items, string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == id) return i;
            }
            Assert.Fail($"{id} is not in the loot window");
            return -1;
        }

        /// <summary>Each weapon in his hand is swung as the player swings it.</summary>
        [UnityTest]
        public IEnumerator EachWeaponIsInHisHand([Values("Hobo_1_Pole", "Hobo_2_Bottle", "Hobo_1_Chain", "Hobo_2_Machete", "Hobo_1_Plank")] string hobo)
        {
            PlayerVitals vitals = SetUp(hobo, 8.0f);
            yield return null;
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            Assert.IsNotNull(brain.Combat, $"{hobo}'s weapon did not equip");
            Assert.IsTrue(brain.Combat.IsEquipped, $"{hobo}'s weapon did not equip");
            var bottle = _hobo.GetComponentInChildren<BottleWeapon>();
            if (hobo.EndsWith("Bottle"))
            {
                Assert.IsNotNull(bottle, "no bottle in his hand");
                Assert.AreEqual(BottleWeapon.DurabilityState.Broken, bottle.State, "his bottle is not broken");
            }
            Assert.IsNotNull(vitals);
        }

        /// <summary>
        /// Wandering, his legs walk (owner, 2026-11-24: "the hobos dont have their ... walking animations"): while he moves, the walk plays, not
        /// the standing pose half blended in (the stroll used to be under half a walk, and the body glided with its legs nearly still).
        /// </summary>
        [UnityTest]
        public IEnumerator WanderingHisLegsWalk()
        {
            PlayerVitals vitals = SetUp("Hobo_2_Machete", 30.0f);
            Object.Destroy(_player);   // nobody about: he wanders
            var animator = _hobo.GetComponentInChildren<Animator>();
            var body = _hobo.GetComponent<PlayerLocomotion>();
            int moving = 0;
            for (int frame = 0; frame < 600; frame++)
            {
                yield return null;
                if (body.CurrentSpeed < 3.5f || animator.IsInTransition(0))
                {
                    continue;
                }
                float walking = 0.0f;
                foreach (AnimatorClipInfo clip in animator.GetCurrentAnimatorClipInfo(0))
                {
                    if (clip.clip.name.Contains("walk")) walking += clip.weight;
                }
                Assert.Greater(walking, 0.8f, $"moving at {body.CurrentSpeed:0.0} m/s his legs are mostly standing still");
                moving++;
            }
            Assert.Greater(moving, 60, "he never wandered");
            Assert.IsNotNull(vitals);
        }

        /// <summary>
        /// A throw cut short by a knockdown: a copy of him on another screen stops showing the whole bottle in his hand too (bug sweep 2026-11-25:
        /// it showed it until his next throw).
        /// </summary>
        [UnityTest]
        public IEnumerator KnockedDownMidThrowTheCopyLetsGoOfTheSpareToo()
        {
            PlayerVitals vitals = SetUp("Hobo_2_Bottle", 14.0f);
            _copy = Object.Instantiate(Prefab("Hobo_2_Bottle"), new Vector3(30.0f, 0.05f, 0.0f), Quaternion.identity);
            _copy.GetComponent<SwordsmanBrain>().enabled = false;
            var copyDriver = _copy.GetComponent<PlayerAnimationDriver>();
            _hobo.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) =>
            {
                if (state == PlayerAnimationDriver.WeaponDrawnName) copyDriver.PlayRemoteState(state, speed, start);
            };
            yield return null;
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            var copyThrower = _copy.GetComponent<BottleThrower>();
            var copyBottle = _copy.GetComponentInChildren<BottleWeapon>();
            _hobo.GetComponent<BottleThrower>().Fired += evt => copyThrower.PlayRemote(evt);
            brain.Target = vitals;
            for (float clock = 0.0f; clock < 7.0f && !copyBottle.ShowsSpare; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
            }
            Assert.IsTrue(copyBottle.ShowsSpare, "from 14 m he never began a throw");
            _hobo.GetComponent<Ragdoll>().Activate(Vector3.back * 3.0f);   // knocked down before the bottle left
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.AreEqual(0, brain.BottlesThrown, "the bottle left after all");
            Assert.IsFalse(copyBottle.ShowsSpare, "knocked down mid-throw, the copy still shows a whole bottle in his hand");
        }

        /// <summary>
        /// Hurt from a distance, he throws his whole bottles at the player and they hit; a copy of him on another screen carries one fewer each
        /// time, and shows a whole bottle in the hand as it goes. Then, beaten, the ones he has left are on his body.
        /// </summary>
        [UnityTest]
        public IEnumerator FromADistanceHeThrowsHisSpareBottlesAndTheRestAreLoot()
        {
            PlayerVitals vitals = SetUp("Hobo_2_Bottle", 14.0f);
            _hobo.GetComponent<SwordsmanBrain>().RollsHowManyBottles = false;   // all three (how many is rolled is tested apart)
            _copy = Object.Instantiate(Prefab("Hobo_2_Bottle"), new Vector3(30.0f, 0.05f, 0.0f), Quaternion.identity);
            _copy.GetComponent<SwordsmanBrain>().enabled = false;   // another screen's copy: only shown what he does
            var copyDriver = _copy.GetComponent<PlayerAnimationDriver>();
            _hobo.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) =>
            {
                if (state == PlayerAnimationDriver.WeaponDrawnName) copyDriver.PlayRemoteState(state, speed, start);   // as the network tells it
            };
            yield return null;
            var brain = _hobo.GetComponent<SwordsmanBrain>();
            var carried = _hobo.GetComponent<CarriedLoot>();
            var thrower = _hobo.GetComponent<BottleThrower>();
            var copyThrower = _copy.GetComponent<BottleThrower>();
            var copyCarried = _copy.GetComponent<CarriedLoot>();
            var copyBottle = _copy.GetComponentInChildren<BottleWeapon>();
            bool copyShowedWhole = false;
            thrower.Fired += evt =>
            {
                copyThrower.PlayRemote(evt);
                copyShowedWhole |= copyBottle.ShowsSpare;
                // The copy's bottle would fly on the other screen: here it would meet his own in the air.
                foreach (ThrownBottle flying in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
                {
                    if (flying.Harmless) Object.DestroyImmediate(flying.gameObject);
                }
            };
            int hits = 0;
            vitals.Hit += from => hits++;

            brain.Target = vitals;   // as when the player has hurt him
            for (float clock = 0.0f; clock < 7.0f; clock += Dt)
            {
                vitals.TickHitstun(Dt);
                yield return null;
            }
            Assert.GreaterOrEqual(brain.BottlesThrown, 1, "from 14 m he threw no bottle");
            Assert.AreEqual(3 - brain.BottlesThrown, carried.Count(GlassBottleKinds.Classic), "a thrown bottle is still carried");
            Assert.AreEqual(carried.Count(GlassBottleKinds.Classic), copyCarried.Count(GlassBottleKinds.Classic), "the copy carries a thrown bottle still");
            Assert.IsTrue(copyShowedWhole, "the copy never showed a whole bottle in the hand for the throw");
            Assert.IsFalse(copyBottle.ShowsSpare, "the copy's hand still shows the thrown bottle");
            Assert.Greater(hits, 0, "his bottles never hit the player standing still");

            int left = carried.Count(GlassBottleKinds.Classic);
            _hobo.GetComponent<PlayerVitals>().TakeDamage(10000.0f);
            yield return null;
            var loot = _hobo.GetComponent<CorpseLoot>();
            Assert.IsNotNull(loot.Container, "his body cannot be searched");
            Assert.AreEqual("Hobo", loot.Container.Label);
            int listed = loot.Container.Items.FindAll(id => id == GlassBottleKinds.Classic).Count;
            Assert.AreEqual(left, listed, "the bottles he had left are not all on his body");
        }
    }
}
