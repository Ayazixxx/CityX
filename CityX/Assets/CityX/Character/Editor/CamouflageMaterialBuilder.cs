using CityX.Character;
using UnityEditor;
using UnityEngine;

namespace CityX.CharacterEditor
{
    /// <summary>
    /// The camouflage's material (CamouflageLook), an asset in Resources so that a player build keeps its shader. Rebuilt with the scene
    /// (CityMassingSceneBuilder).
    /// </summary>
    public static class CamouflageMaterialBuilder
    {
        public static void Build()
        {
            Shader shader = Shader.Find(CamouflageLook.ShaderName);
            if (shader == null)
            {
                Debug.LogError($"CityX: no {CamouflageLook.ShaderName} shader");
                return;
            }
            string path = $"{FireMaterialsBuilder.Folder}/{CamouflageLook.MaterialName}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
            {
                AssetDatabase.CreateAsset(new Material(shader), path);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
