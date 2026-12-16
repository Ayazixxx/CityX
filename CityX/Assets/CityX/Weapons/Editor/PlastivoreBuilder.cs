using CityX.Character;
using CityX.CharacterEditor;
using CityX.Core;
using CityX.Items;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the Plastivores (docs/PLASTIVORES.md; owner, 2026-12-08: "humanoids that survived off plastic and genetically evolved to
    /// become a new species", "a skinny mal nuirished look", "different types of Plastivores some hostile some more civilized"): the
    /// swordsman's make (DuelistBuilder) in their stand-in look (pink plastic skin, plain white eyes: PlastivoreLookBuilder) on the
    /// starved body (GauntSkin), fighting with plastic cutlery, which snaps, and then their fists.
    ///
    /// THE CIVILIZED ONE minds his own business on the street as a hobo does, talks (stand-in lines: PlastivoreLines) and trades a thing
    /// for a plastic thing. THE FERAL ONE goes for anybody he sees. What each carries is a stand-in too. Run after the player rig and the
    /// plastic cutlery. Their hair goes on in the scene builder (CityMassingSceneBuilder.WearTheLooksHair): built alone they come out bald.
    /// </summary>
    public static class PlastivoreBuilder
    {
        public const string Folder = NetworkedEnemyBuilder.PlastivoresFolder;

        public static string PrefabPath(string kind) => $"{Folder}/{PlastivoreKinds.PrefabNameOf(kind)}.prefab";

        /// <summary>The one painted skin both makes share.</summary>
        public const string SkinName = "PlastivoreSkin";

        /// <summary>Less than a hobo's 40 for the civilized one (he hardly fights); a hobo's for the feral (mine).</summary>
        public const int CivilXp = 25, FeralXp = 40;

        /// <summary>
        /// What the civilized one has besides the plastic knife he fights with: more cutlery (the next comes out as one snaps), and what
        /// he has no use for, to trade away. Nothing in it is a stronger weapon than his knife: he would fight with that instead.
        /// </summary>
        public static readonly string[] CivilCarries =
        {
            ItemRegistry.PlasticFork, ItemRegistry.PlasticSpoon, ItemRegistry.PhizzCan, ItemRegistry.PhizzCan, ItemRegistry.Flashlight,
        };

        /// <summary>What the feral one has besides the plastic knife in his hand: the rest of the set.</summary>
        public static readonly string[] FeralCarries = { ItemRegistry.PlasticFork, ItemRegistry.PlasticSpoon };

        [MenuItem("CityX/Rebuild Plastivores")]
        public static GameObject[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Character", "Plastivores");
            }
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(PlastivoreLookBuilder.LookPath) == null)
            {
                PlastivoreLookBuilder.Build();
            }
            return new[] { Build(PlastivoreKinds.Civil), Build(PlastivoreKinds.Feral) };
        }

        public static GameObject Build(string kind)
        {
            bool feral = kind == PlastivoreKinds.Feral;
            // The strongest of the set in his hand (MeleeRanking), as one who carries things fights with the strongest he has.
            const string weapon = ItemRegistry.PlasticKnife;
            GameObject built = DuelistBuilder.Build(new DuelistBuilder.Recipe
            {
                Name = PlastivoreKinds.PrefabNameOf(kind),
                PrefabPath = PrefabPath(kind),
                LookPath = PlastivoreLookBuilder.LookPath,
                BladePrefabPath = PlasticCutleryBuilder.PrefabPath(weapon),
                BladeItemId = weapon,
                Style = DuelistStyleKind.Knife,
                FallbackSkin = PlastivoreLookBuilder.Pink,
                XpReward = feral ? FeralXp : CivilXp,
                SkinName = SkinName,
                PeacefulUntilHurt = !feral,
                StreetFolk = !feral,
                CanDash = false,
                CalmArmedShare = feral ? 1.0f : 0.0f,   // the civilized one's knife is put away until he is in a fight
                Carried = feral ? FeralCarries : CivilCarries,
                TalksAs = feral ? "" : "Plastivore",
                Names = feral ? HoboNames.List.None : HoboNames.List.Plastivore,
            });
            if (built == null)
            {
                return null;
            }
            // Its bones showing, and a Plastivore's lines and rule of trade: what the swordsman's make has no word for.
            using (var edited = new PrefabUtility.EditPrefabContentsScope(PrefabPath(kind)))
            {
                GameObject root = edited.prefabContentsRoot;
                Material painted = BodySurface.Skin(root.transform).sharedMaterial;
                SpeciesBody.ShowScales(painted, Species.Plastivore);
                EditorUtility.SetDirty(painted);
                if (root.GetComponent<GauntSkin>() == null)
                {
                    root.AddComponent<GauntSkin>();
                }
                if (root.TryGetComponent(out NpcTalk talk))
                {
                    talk.Kind = NpcTalk.Folk.Plastivore;
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(kind));
        }
    }
}
