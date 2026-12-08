using CityX.Items;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WearablesEditor
{
    /// <summary>
    /// Builds the Mesh Shirt (owner, 2026-12-07; docs/MESH_SHIRT.md): the T-Shirt's mesh (built first) in netting painted by
    /// <see cref="ShirtNetting"/>, see-through between its threads. It hides none of the body, which shows through it, and lies on the ground
    /// as the T-Shirt's folded model.
    /// </summary>
    public static class MeshShirtBuilder
    {
        public const string PrefabPath = "Assets/CityX/Wearables/MeshShirt.prefab";
        public const string TexturePath = "Assets/CityX/Wearables/MeshShirt.png";
        private const string MaterialPath = "Assets/CityX/Wearables/MeshShirt.mat";

        /// <summary>
        /// The shirt folded on the ground: its texture as solid cloth. Folded, the netting's layers lie over each other and the folded model's
        /// own inside shows between them, a tangle of lines.
        /// </summary>
        private const string FoldedMaterialPath = "Assets/CityX/Wearables/MeshShirtFolded.mat";

        /// <summary>The threads: 4.5 cm apart each way and 6 mm wide on this 2.6 m body (about 3.5 cm and 5 mm on a person), near black.</summary>
        public const float CellMetres = 0.045f;
        public const float ThreadMetres = 0.006f;
        public static readonly Color32 Thread = new Color32(24, 24, 27, 255);

        /// <summary>The bands: dark grey, the collar's as wide as the T-Shirt's own crew neck band, the cuffs' and the hem's a little narrower.</summary>
        public static readonly Color32 Band = new Color32(58, 58, 66, 255);
        public const float CollarReach = 0.035f;
        public const float HemReach = 0.025f;

        /// <summary>
        /// The sheer cloth between the threads: the bands' dark grey, 25% see-through (owner, 2026-12-07: "it is completely clear make it
        /// like 70%", then "i meant 30% transparency", then "75% solid 25% see throgu").
        /// </summary>
        private const string SheerMaterialPath = "Assets/CityX/Wearables/MeshShirtSheer.mat";
        public const float SheerOpacity = 0.75f;

        private const float FabricSmoothness = 0.1f;

        [MenuItem("CityX/Rebuild Mesh Shirt")]
        public static GameObject Build()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(TShirtBuilder.MeshPath);
            if (mesh == null)
            {
                Debug.LogError($"CityX: no T-Shirt mesh at {TShirtBuilder.MeshPath} -- build the T-Shirt first.");
                return null;
            }
            ShirtPrintBaker.Write(Netting(mesh).Paint(mesh, ShirtPrintBaker.TextureSize), TexturePath, seeThrough: true);
            Material material = BlenderGarmentMesh.CutoutMaterial(MaterialPath, TexturePath, FabricSmoothness);
            Color sheer = Band;
            sheer.a = SheerOpacity;
            Material sheerMaterial = BlenderGarmentMesh.SheerMaterial(SheerMaterialPath, sheer, FabricSmoothness);
            GameObject saved = SkinnedGarmentBuilder.BuildPrefabFromMesh<MeshShirt>(mesh, material, PrefabPath, "MeshShirt", 1.0f, 0.0f, 0.0f,
                shirt => shirt.Sheer = sheerMaterial,
                AssetDatabase.LoadAssetAtPath<Mesh>(TShirtBuilder.FoldedMeshPath),
                BlenderGarmentMesh.TexturedMaterial(FoldedMaterialPath, TexturePath, FabricSmoothness));
            if (saved != null)
            {
                Debug.Log($"CityX: MeshShirt written to {PrefabPath}");
            }
            return saved;
        }

        /// <summary>The Mesh Shirt's netting on <paramref name="shirt"/>'s texture, at the size its cloth lies on it.</summary>
        public static ShirtNetting Netting(Mesh shirt)
        {
            ShirtPrintBaker.FitSide(shirt, true, out _, out float front);
            ShirtPrintBaker.FitSide(shirt, false, out _, out float back);
            return new ShirtNetting
            {
                CellMetres = CellMetres,
                ThreadMetres = ThreadMetres,
                TexelsPerMetre = 0.5f * (front + back) * ShirtPrintBaker.TextureSize,
                Thread = Thread,
                Band = Band,
                Between = Band,
                CollarReach = CollarReach,
                HemReach = HemReach,
            };
        }
    }
}
