using CityX.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CityX.ViewEditor
{
    /// <summary>
    /// Puts the red outlines of whoever is seen through walls (<see cref="SeenThroughWallsFeature"/>) on the PC and mobile renderers, with their
    /// material. Run by CityMassingSceneBuilder.Build every rebuild.
    /// </summary>
    public static class SeenThroughWallsSetup
    {
        public const string MaterialPath = "Assets/CityX/View/Materials/CityXSeenThroughWalls.mat";
        public const string FeatureName = "CityXSeenThroughWalls";

        public static void EnsureFeature()
        {
            Material material = FullScreenPassSetup.EnsureMaterial("CityX/SeenThroughWalls", MaterialPath, FeatureName);
            foreach (string path in FullScreenPassSetup.RendererPaths)
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (material == null || data == null)
                {
                    Debug.LogError($"CityX: renderer {path} or the see-through-walls material is missing");
                    continue;
                }
                SeenThroughWallsFeature feature = FullScreenPassSetup.EnsureFeature<SeenThroughWallsFeature>(data, FeatureName);
                feature.SetActive(true);
                feature.Material = material;
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
