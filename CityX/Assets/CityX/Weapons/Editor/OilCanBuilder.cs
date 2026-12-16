using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>Builds the oil can (docs/SPECIES.md): the PHIZZ can's model and bare metal (PhizzCanBuilder, built first), painted red, with OIL on it front and back.</summary>
    public static class OilCanBuilder
    {
        private const string Folder = PhizzCanBuilder.Folder;
        public const string PrefabPath = Folder + "/oil_can.prefab";
        private const string EmptyPrefabPath = Folder + "/oil_can_empty.prefab";

        /// <summary>OIL and a drop of it, drawn by SourceArt/OilCan/oil_label.ps1.</summary>
        public const string LabelPath = Folder + "/OilCanLabel.png";

        private static readonly Color Red = new Color(0.62f, 0.10f, 0.08f);
        private const float RedMetallic = 0.2f, RedSmoothness = 0.6f;

        [MenuItem("CityX/Rebuild Oil Can")]
        public static void BuildFromMenu() => Build();

        public static GameObject Build()
        {
            var look = new PhizzCanBuilder.Look
            {
                Body = HeldModelBaker.LitMaterial($"{Folder}/oil_can_body.mat", Red, RedMetallic, RedSmoothness),
                Silver = Metal("ends"),
                Tab = Metal("tab"),
                Hole = Metal("hole"),
                Print = BottleBuilder.PrintMaterial($"{Folder}/oil_can_print.mat", LabelPath),
            };
            GameObject empty = PhizzCanBuilder.SaveCan("oil_can_empty", EmptyPrefabPath, look, PhizzCanBuilder.MakeEmpty);
            GameObject saved = PhizzCanBuilder.SaveCan("oil_can", PrefabPath, look, root => PhizzCanBuilder.MakeDrinkable<OilCan>(root, empty));
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static Material Metal(string part) => AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/phizz_can_{part}.mat");
    }
}
