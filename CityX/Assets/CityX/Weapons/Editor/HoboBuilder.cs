using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the hobos (docs/HOBO.md; owner, 2026-11-24: "make an enemy called hobo and it spawns as either the character i made named hobo2 ...
    /// and then the other type that can spawn is just hobo ... make it so they spawn with either a metal pole, broken glass bottle. or a chain,
    /// or a machete as their weapon"; "also make wood plank one of the weapons hobos can spawn with". "its random which one and which skin they get. make them not hostile until hit they jus walk around"): the
    /// swordsman's make (DuelistBuilder) in each of the owner's two hobo characters (their saves copied to NpcLooks/Hobo.json and Hobo2.json),
    /// once with each weapon (HoboKinds): fifteen prefabs, Character/Hobos/Hobo_1_Pole ... Hobo_3_Plank. With the broken bottle he also
    /// carries three whole empty ones, which he throws and which are found on his body. Run after the player rig, the weapons and the clothes.
    /// </summary>
    public static class HoboBuilder
    {
        public const string Folder = "Assets/CityX/Character/Hobos";

        /// <summary>
        /// Each look's save, in HoboKinds.Looks' order: the owner's "Hobo", "hobo2", "brack guy", "hobo4", then "hobo7" and "Brows" (owner,
        /// 2026-12-01: "add the characters i made \"hobo7\" and \"brows\" as possible hobo skins"), then "asian1", "Asian2" and "asian3" (owner,
        /// 2026-12-01: "make the asian1 asian2 and asian3 characters i made able to spawn as hobos"), then "hobo8" (owner, 2026-12-02: "make the hobo8 character i made one of the possible white hobos") and "hobo9" ("add the hobo9 character i just made as a white hobo in the rotation").
        /// </summary>
        public static readonly string[] LookPaths =
        {
            "Assets/CityX/Character/NpcLooks/Hobo.json",
            "Assets/CityX/Character/NpcLooks/Hobo2.json",
            "Assets/CityX/Character/NpcLooks/BrackGuy.json",
            "Assets/CityX/Character/NpcLooks/Hobo4.json",
            "Assets/CityX/Character/NpcLooks/Hobo7.json",
            "Assets/CityX/Character/NpcLooks/Brows.json",
            "Assets/CityX/Character/NpcLooks/Asian1.json",
            "Assets/CityX/Character/NpcLooks/Asian2.json",
            "Assets/CityX/Character/NpcLooks/Asian3.json",
            "Assets/CityX/Character/NpcLooks/Hobo8.json",
            "Assets/CityX/Character/NpcLooks/Hobo9.json",
        };

        /// <summary>
        /// The looks whose clothes the random outfits are drawn from: the first four. hobo7, Brows, the three Asian looks, hobo8 and hobo9 were asked for as skins only;
        /// they wear nothing, and drawn from, they would send every hobo out without a shirt, a coat or shoes at times.
        /// </summary>
        public const int OutfitLooks = 4;

        public static string[] OutfitLookPaths
        {
            get
            {
                var paths = new string[OutfitLooks];
                System.Array.Copy(LookPaths, paths, OutfitLooks);
                return paths;
            }
        }

        /// <summary>Each look's hood, in the same order: brack guy's up (owner, 2026-11-24: "make him wearing a brown coat ... and put the hood on").</summary>
        public static readonly bool[] LookHoodUp = { false, false, true, false, false, false, false, false, false, false, false };

        /// <summary>
        /// Each look's names, in the same order (owner, 2026-12-01: "make the white names raffled for the white hobos and the black names for the black
        /// ones"): "Hobo" white, "hobo2", "brack guy", "hobo4" and "hobo7" black, "Brows" white, "asian1", "Asian2" and "asian3" from the Asian names, "hobo8" and "hobo9" white.
        /// </summary>
        public static readonly HoboNames.List[] LookNames = { HoboNames.List.White, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.White,
            HoboNames.List.Asian, HoboNames.List.Asian, HoboNames.List.Asian, HoboNames.List.White, HoboNames.List.White };

        /// <summary>
        /// The hairstyles a look is given one of, its save's own among them: hobo7 the bob or the dreads (owner, 2026-12-02: "make hobo7 have the
        /// dreads hairstyle in his rotation for hairstyles"), asian3 his bob or the Shane hair (owner, 2026-12-02: "make it so asian3 can
        /// spawn with either the hairstyle it has now or the new one i applied to asian3"). Empty: the save's own alone.
        /// </summary>
        public static string[] HairStylesOf(int look)
        {
            // Each one's own first, then those added (the Asian looks' kick, Shane and hyde hair: owner, 2026-12-02).
            switch (System.IO.Path.GetFileNameWithoutExtension(LookPaths[look]))
            {
                case "Hobo7": return new[] { CharacterHair.Hair1, CharacterHair.Dreads };
                case "Asian1": return new[] { CharacterHair.SpikeX, CharacterHair.KickHair, CharacterHair.ShaneHair };
                case "Asian2": return new[] { CharacterHair.IdkNeedsWork, CharacterHair.KickHair, CharacterHair.ShaneHair };
                case "Asian3": return new[] { CharacterHair.Hair1, CharacterHair.ShaneHair, CharacterHair.Hyde, CharacterHair.KickHair };
                case "Hobo9":   // owner, 2026-12-02: "make his hairstyle selection these: kick, shane, spikes, idk, dreads, hyde"
                    return new[] { CharacterHair.IdkNeedsWork, CharacterHair.KickHair, CharacterHair.ShaneHair, CharacterHair.SpikeX, CharacterHair.Dreads, CharacterHair.Hyde };
                default: return new string[0];
            }
        }

        /// <summary>
        /// The gradient a look's hair colour is rolled from: Brows from the dark grey he was saved with to white (owner, 2026-12-02: "make the brows
        /// hobo's hair spawn at a random color from a gradient scale of the dark grey it is now, all the way to white"). Empty: the save's own alone.
        /// </summary>
        public static Color[] HairColoursOf(int look) =>
            LookPaths[look].EndsWith("/Brows.json") ? new[] { DuelistBuilder.Look(LookPaths[look]).HairColour, Color.white } : new Color[0];

        /// <summary>The bottle: the plain glass one, broken (BottleWeapon.DurabilityState.Broken).</summary>
        public const string Bottle = GlassBottleKinds.Classic;

        /// <summary>How many whole empty bottles a hobo with a broken one carries (owner: "3 not broken but empty glass bottles").</summary>
        public const int SpareBottles = 3;

        /// <summary>Less than the swordsman's 80: a street fight, not a duelist (mine).</summary>
        public const int XpReward = 40;

        /// <summary>A skin if a look is missing: weathered.</summary>
        public static readonly Color Weathered = new Color(0.62f, 0.5f, 0.4f);

        /// <summary>A look with no hair (brack guy): the only one a coat's hood goes up on, until hair no longer clips through hoods (the owner).</summary>
        public static bool IsBald(string lookPath)
        {
            CharacterSave look = DuelistBuilder.Look(lookPath);
            return look != null && (string.IsNullOrEmpty(look.HairStyle) || look.HairStyle == "none");
        }

        public static string PrefabPath(int look, int weapon) => $"{Folder}/{HoboKinds.PrefabNameOf(look, weapon)}.prefab";

        /// <summary>Each weapon of HoboKinds.Weapons: its prefab and item.</summary>
        private static (string Prefab, string ItemId) WeaponOf(string weapon)
        {
            switch (weapon)
            {
                case "pole": return (BoStaffBuilder.PrefabPath, ItemRegistry.BoStaff);
                case "bottle": return (GlassBottleKinds.PrefabPath(Bottle), Bottle);
                case "chain": return (ChainBuilder.PrefabPath, ItemRegistry.Chain);
                case "plank": return (WoodPlankBuilder.PrefabPath, ItemRegistry.WoodPlank);
                default: return (MacheteBuilder.PrefabPath, ItemRegistry.Machete);
            }
        }

        [MenuItem("CityX/Rebuild Hobos")]
        public static GameObject[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Character", "Hobos");
            }
            var built = new GameObject[HoboKinds.All.Length];
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    built[look * HoboKinds.Weapons.Length + weapon] = Build(look, weapon);
                }
            }
            return built;
        }

        public static GameObject Build(int look, int weapon)
        {
            (string prefab, string itemId) = WeaponOf(HoboKinds.Weapons[weapon]);
            bool bottle = itemId == Bottle;
            var carried = new string[SpareBottles];   // every hobo: 1 to 3 of them, rolled when he is spawned (owner, 2026-11-26)
            for (int i = 0; i < carried.Length; i++)
            {
                carried[i] = Bottle;
            }
            return DuelistBuilder.Build(new DuelistBuilder.Recipe
            {
                Name = HoboKinds.PrefabNameOf(look, weapon),
                PrefabPath = PrefabPath(look, weapon),
                LookPath = LookPaths[look],
                BladePrefabPath = prefab,
                BladeItemId = itemId,
                BladeDurability = bottle ? (int)CityX.Weapons.BottleWeapon.DurabilityState.Broken : -1,
                Style = DuelistStyleKind.Swordsman,
                FallbackSkin = Weathered,
                XpReward = XpReward,
                SkinName = $"Hobo{HoboKinds.Looks[look]}Skin",   // one painted skin a look, shared by its four
                PeacefulUntilHurt = true,
                StreetFolk = true,
                CanDash = false,   // owner, 2026-11-26: "make it so hobos dont have dash"
                RollsHowManyBottles = true,
                CalmArmedShare = HoboKinds.CalmArmedShare,
                HoodUp = LookHoodUp[look],
                Carried = carried,
                // Owner, 2026-11-27: every hobo dressed at random from all the hobos' clothes, his own skin under them; the hood up only on the
                // bald one; and he talks and trades (docs/HOBO_TALK.md).
                OutfitFromLookPaths = OutfitLookPaths,
                MayHoodUp = IsBald(LookPaths[look]),
                HairStyles = HairStylesOf(look),
                HairColours = HairColoursOf(look),
                DyesHairPaint = LookPaths[look].EndsWith("/Brows.json"),   // owner, 2026-12-02: "can you make the eyebrows change with it"
                TalksAs = "Hobo",
                Names = LookNames[look],
            });
        }
    }
}
