using System.Collections.Generic;
using CityX.Character;
using CityX.CharacterEditor;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// A blade-fighting enemy (SwordsmanBrain) wearing one of the owner's characters: the player's own body (<see cref="EnemyBody"/>), the character's
    /// paint, hair and clothes, the blade to equip at spawn and the style it fights in. The character's save is copied into the project
    /// (Character/NpcLooks/*.json) so the enemy never depends on one machine's saves. SwordsmanBuilder (the Knight) and CrazyGuyBuilder (guycrazy).
    /// </summary>
    public static class DuelistBuilder
    {
        public sealed class Recipe
        {
            public string Name;
            public string PrefabPath;
            public string LookPath;
            public string BladePrefabPath;

            /// <summary>Worn on top of what the character wears (the swordsman's Knight Helmet).</summary>
            public string[] ExtraWearingPaths = new string[0];

            public DuelistStyleKind Style;

            /// <summary>The skin if the look is missing or has no paint.</summary>
            public Color FallbackSkin;

            public int XpReward = 80;

            /// <summary>The painted skin's name, when several enemies share one look (the hobos); empty for Name + "Skin".</summary>
            public string SkinName = "";

            /// <summary>Which item the blade is (dropped when he falls); empty to read it off a sword.</summary>
            public string BladeItemId = "";

            /// <summary>The blade's state when he is spawned (a broken glass bottle: 1); below 0 as it comes.</summary>
            public int BladeDurability = -1;

            /// <summary>Takes no one on until he is hurt (a hobo).</summary>
            public bool PeacefulUntilHurt;

            /// <summary>Walks the pavements and takes trouble in the street as a hobo does (SwordsmanBrain.StreetFolk).</summary>
            public bool StreetFolk;

            /// <summary>Dashes out of the way (not a hobo: SwordsmanBrain.CanDash).</summary>
            public bool CanDash = true;

            /// <summary>Carries from one up to all of <see cref="Carried"/>'s bottles, rolled at spawn (a hobo).</summary>
            public bool RollsHowManyBottles;

            /// <summary>The share spawned with the weapon in hand; the rest take it out when the fight starts (SwordsmanBrain.CalmArmedShare).</summary>
            public float CalmArmedShare = 1.0f;

            /// <summary>A hooded coat in the look is worn with its hood up.</summary>
            public bool HoodUp;

            /// <summary>What he carries besides (a hobo's three spare bottles, which he throws): lootable from his body.</summary>
            public string[] Carried = new string[0];

            /// <summary>
            /// Dressed at random from what all these looks wear, a slot at a time (RandomOutfit), instead of in his own look's clothes; empty to
            /// wear his own. His skin, hair and beard stay his look's.
            /// </summary>
            public string[] OutfitFromLookPaths = new string[0];

            /// <summary>Dressed at random, he may wear a coat's hood up (the bald look only: the owner).</summary>
            public bool MayHoodUp;

            /// <summary>The hairstyles he may have (RandomHair.Styles); empty for his look's own.</summary>
            public string[] HairStyles = new string[0];

            /// <summary>The gradient his hair colour is rolled from (RandomHair.Colours); empty for his look's own.</summary>
            public Color[] HairColours = new Color[0];

            /// <summary>What is painted on his skin in exactly his hair's colour (his eyebrows) is dyed with it (HairPaint).</summary>
            public bool DyesHairPaint;

            /// <summary>Talks and trades when a player taps E on him (NpcTalk), under this name; empty for none.</summary>
            public string TalksAs = "";

            /// <summary>The names he is called by in place of <see cref="TalksAs"/>, one picked for each of him (HoboNames).</summary>
            public HoboNames.List Names = HoboNames.List.None;
        }

        public static GameObject Build(Recipe recipe)
        {
            var blade = AssetDatabase.LoadAssetAtPath<GameObject>(recipe.BladePrefabPath);
            if (blade == null)
            {
                Debug.LogError($"CityX: build {recipe.BladePrefabPath} before {recipe.Name}.");
                return null;
            }
            GameObject root = EnemyBody.FromPlayer(recipe.Name);
            if (root == null)
            {
                return null;
            }
            try
            {
                CharacterSave look = Look(recipe.LookPath);
                string skinName = !string.IsNullOrEmpty(recipe.SkinName) ? recipe.SkinName : recipe.Name + "Skin";
                Material skin = look != null ? PaintedSkin(look, skinName) : null;
                if (skin == null)
                {
                    skin = CharacterSkin.Ensure(skinName, recipe.FallbackSkin);
                }
                EnemyBody.Reskin(root, skin);   // (the hair goes on in the scene builder, which alone reaches HairAssets: WearTheLooksHair)

                // A bullet his guard turns aside flies off at the players, as a player's does at the enemies (BulletRicochet).
                root.AddComponent<BulletRicochet>();
                var brain = root.AddComponent<SwordsmanBrain>();
                brain.SwordPrefab = blade;
                brain.Style = recipe.Style;
                brain.XpReward = recipe.XpReward;
                brain.Wearing = Wearing(look, recipe.ExtraWearingPaths);
                brain.BladeItemId = recipe.BladeItemId;
                brain.BladeDurability = recipe.BladeDurability;
                brain.PeacefulUntilHurt = recipe.PeacefulUntilHurt;
                brain.StreetFolk = recipe.StreetFolk;
                brain.CanDash = recipe.CanDash;
                brain.RollsHowManyBottles = recipe.RollsHowManyBottles;
                brain.CalmArmedShare = recipe.CalmArmedShare;
                brain.HoodUp = recipe.HoodUp;
                if (recipe.Carried.Length > 0)
                {
                    root.AddComponent<CarriedLoot>().Items = new List<string>(recipe.Carried);
                }
                if (recipe.OutfitFromLookPaths.Length > 0)
                {
                    brain.Wearing = new GameObject[0];
                    brain.HoodUp = false;
                    AddRandomOutfit(root, recipe.OutfitFromLookPaths, recipe.MayHoodUp);
                }
                if (recipe.HairStyles.Length > 0 || recipe.HairColours.Length > 0)
                {
                    var hair = root.AddComponent<RandomHair>();   // (brings his NpcPersona if he has none yet)
                    hair.Styles = recipe.HairStyles;
                    hair.Colours = recipe.HairColours;
                    hair.Painted = recipe.DyesHairPaint ? EnsureHairPaint(look, skin, skinName) : null;
                }
                if (!string.IsNullOrEmpty(recipe.TalksAs))
                {
                    if (root.GetComponent<NpcPersona>() == null)
                    {
                        root.AddComponent<NpcPersona>();
                    }
                    var talk = root.AddComponent<NpcTalk>();
                    talk.DisplayName = recipe.TalksAs;
                    talk.Names = recipe.Names;
                }
                if (blade.GetComponent<BottleWeapon>() != null || recipe.Carried.Length > 0)
                {
                    PlayerAbilityWiring.AddBottleThrower(root);   // a bottle's moves, throws and breaking, here and on every other screen
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, recipe.PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: {recipe.Name} written to {recipe.PrefabPath} ({brain.Wearing.Length} pieces worn)");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// The slots a random outfit picks from (RandomOutfit): each slot's items from every look's clothes (a coat a slot of its own, over the
        /// shirt), with going without as a choice where some look does.
        /// </summary>
        internal static void AddRandomOutfit(GameObject root, string[] lookPaths, bool mayHoodUp)
        {
            var slots = new List<string>();
            var options = new Dictionary<string, List<string>>();
            var looks = new List<CharacterSave>();
            foreach (string path in lookPaths)
            {
                CharacterSave look = Look(path);
                if (look?.Wearing != null)
                {
                    looks.Add(look);
                }
            }
            foreach (CharacterSave look in looks)
            {
                foreach (string id in look.Wearing)
                {
                    string slot = OutfitSlotOf(id);
                    if (slot == null)
                    {
                        continue;
                    }
                    if (!options.ContainsKey(slot))
                    {
                        slots.Add(slot);
                        options[slot] = new List<string>();
                    }
                    if (!options[slot].Contains(id))
                    {
                        options[slot].Add(id);
                    }
                }
            }
            foreach (string slot in slots)
            {
                if (looks.Exists(look => !look.Wearing.Exists(id => OutfitSlotOf(id) == slot)))
                {
                    options[slot].Add(string.Empty);   // some hobo goes without
                }
            }
            foreach (string id in AlsoInTheRotation())
            {
                string slot = OutfitSlotOf(id);
                if (slot != null && options.ContainsKey(slot) && !options[slot].Contains(id))
                {
                    options[slot].Add(id);
                }
            }
            Inventory.ItemPrefabEntry[] clothes = NetworkedPlayerWiring.ItemPrefabEntries(definition => definition.IsWearable);
            var ids = new List<string>();
            var prefabs = new List<GameObject>();
            foreach (string slot in slots)
            {
                foreach (string id in options[slot])
                {
                    GameObject prefab = string.IsNullOrEmpty(id) ? null : System.Array.Find(clothes, entry => entry.ItemId == id).Prefab;
                    if (prefab != null && !ids.Contains(id))
                    {
                        ids.Add(id);
                        prefabs.Add(prefab);
                    }
                }
            }
            if (root.GetComponent<NpcPersona>() == null)
            {
                root.AddComponent<NpcPersona>();
            }
            var outfit = root.AddComponent<RandomOutfit>();
            outfit.Slots = slots.ConvertAll(slot => new RandomOutfit.Slot { Key = slot, Options = options[slot].ToArray() }).ToArray();
            outfit.ItemIds = ids.ToArray();
            outfit.Prefabs = prefabs.ToArray();
            outfit.MayHoodUp = mayHoodUp;
        }

        /// <summary>
        /// Clothes no hobo look wears that a random outfit may pick all the same, each in its own slot: every hoodie but the white (owner,
        /// 2026-12-01: "make it so hoodies are in the rotation for items hobos can spawn wearing, all the colorways except white").
        /// </summary>
        internal static IEnumerable<string> AlsoInTheRotation()
        {
            foreach (ItemColourway hoodie in HoodieColourways.All)
            {
                if (hoodie.ItemId != HoodieColourways.WhiteItemId)
                {
                    yield return hoodie.ItemId;
                }
            }
            // Owner, 2026-12-01, of each new colour of the sneakers: "throw it in the rotation for the hobos shoes", "apart of the possible hobo clothing".
            yield return ItemRegistry.GBSneakers;
            yield return ItemRegistry.GreySneakers;
        }

        /// <summary>The slot an item is worn in for a random outfit: a coat its own (over the shirt); null for no wearable.</summary>
        internal static string OutfitSlotOf(string itemId)
        {
            if (!ItemRegistry.TryGet(itemId, out ItemDefinition definition) || string.IsNullOrEmpty(definition.EquipSlot))
            {
                return null;
            }
            return ItemRegistry.IsCoat(itemId) ? "coat" : definition.EquipSlot;
        }

        /// <summary>An owner's character copied out of their save, or null (with a warning) when it is not in the project.</summary>
        public static CharacterSave Look(string path)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (json == null)
            {
                Debug.LogWarning($"CityX: no {path} -- the enemy keeps a plain skin.");
                return null;
            }
            return JsonUtility.FromJson<CharacterSave>(json.text);
        }

        /// <summary>The character's clothes as item prefabs (each as an Inventory would show it), then the extras.</summary>
        internal static GameObject[] Wearing(CharacterSave look, string[] extraPaths)
        {
            var worn = new List<GameObject>();
            if (look?.Wearing != null)
            {
                Inventory.ItemPrefabEntry[] clothes = NetworkedPlayerWiring.ItemPrefabEntries(definition => definition.IsWearable);
                foreach (string id in look.Wearing)
                {
                    GameObject prefab = System.Array.Find(clothes, entry => entry.ItemId == id).Prefab;
                    if (prefab != null)
                    {
                        worn.Add(prefab);
                    }
                    else
                    {
                        Debug.LogWarning($"CityX: the look wears '{id}', which has no prefab: left off.");
                    }
                }
            }
            foreach (string path in extraPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    worn.Add(prefab);
                }
            }
            return worn.ToArray();
        }

        /// <summary>
        /// The character's paint on the body, as CharacterIdentity.Apply puts it on the player, baked into a material asset. Compressed (DXT1,
        /// an eighth of the raw size): he is only ever worn, never painted. Null when the character has no paint.
        /// </summary>
        /// <summary>Saves where <paramref name="look"/>'s paint is in its hair's colour, beside the skin; null where none is.</summary>
        private static HairPaint EnsureHairPaint(CharacterSave look, Material skin, string skinName)
        {
            var paint = new BodyPaint(look.Skin);
            if (!paint.Decode(look.GetPaint()))
            {
                return null;
            }
            string path = $"{CharacterSkin.Directory}/{skinName}HairPaint.asset";
            var saved = AssetDatabase.LoadAssetAtPath<HairPaint>(path);
            if (saved == null)
            {
                saved = ScriptableObject.CreateInstance<HairPaint>();
                AssetDatabase.CreateAsset(saved, path);
            }
            saved.Skin = skin;
            bool any = saved.Find(paint.Atlas.GetPixels32(), paint.Atlas.width, look.HairColour);
            Object.DestroyImmediate(paint.Atlas);
            EditorUtility.SetDirty(saved);
            if (!any)
            {
                Debug.LogWarning($"CityX: nothing on {skinName} is painted in its hair's colour: no eyebrows to dye");
                return null;
            }
            return saved;
        }

        internal static Material PaintedSkin(CharacterSave look, string materialName)
        {
            byte[] painted = look.GetPaint();
            var paint = new BodyPaint(look.Skin);
            if (painted == null || !paint.Decode(painted))
            {
                return null;
            }
            paint.Apply();
            EditorUtility.CompressTexture(paint.Atlas, TextureFormat.DXT1, TextureCompressionQuality.Best);
            Texture2D finish = paint.HasFinish ? paint.Finish : null;
            if (finish != null)
            {
                EditorUtility.CompressTexture(finish, TextureFormat.DXT5, TextureCompressionQuality.Best);   // (four materials: its alpha is one)
            }
            return CharacterSkin.EnsurePainted(materialName, paint.Atlas, finish);
        }
    }
}
