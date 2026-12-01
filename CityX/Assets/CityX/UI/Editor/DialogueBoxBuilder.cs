using CityX.UI;
using UnityEditor;
using UnityEngine;

namespace CityX.UIEditor
{
    /// <summary>
    /// Builds the dialogue box prefab: the box's logic and its <see cref="DialogueFrame"/>, which draws itself in code when the game wakes it
    /// (the same look a hobo's talk has, TalkWindowView), so nothing of the layout is kept in the prefab.
    /// </summary>
    public static class DialogueBoxBuilder
    {
        private const string PrefabPath = "Assets/CityX/UI/DialogueBox.prefab";

        [MenuItem("CityX/Rebuild Dialogue Box")]
        public static GameObject Build()
        {
            var root = new GameObject("DialogueBox");
            try
            {
                DialogueBox box = root.AddComponent<DialogueBox>();
                var frame = new GameObject("Frame");
                frame.transform.SetParent(root.transform, false);
                box.Frame = frame.AddComponent<DialogueFrame>();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: dialogue box written to {PrefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
