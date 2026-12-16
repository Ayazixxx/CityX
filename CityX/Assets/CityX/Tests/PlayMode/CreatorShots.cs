using System.Collections;
using CityX.Character;
using CityX.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityX.Tests
{
    /// <summary>What the captures of the title's character creator share: opening it as a player finds it, and a picture with its panel drawn in.</summary>
    internal static class CreatorShots
    {
        /// <summary>The title scene with the creator open, its curtain up and the body close; its scene is the caller's to unload.</summary>
        public static IEnumerator Open(System.Action<Scene, CharacterCreator, Canvas> got)
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            Scene title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var stage = Object.FindFirstObjectByType<TitleStage>();
            for (int i = 0; i < 20000 && (!stage.Placed || stage.Curtain.alpha > 0.0f); i++) yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            creator.EaseIntoPaintingView(1.0f);
            creator.Camera.aspect = (float)BuildingShapeCapture.ShotWidth / BuildingShapeCapture.ShotHeight;
            got(title, creator, Object.FindFirstObjectByType<CreatorTabs>().GetComponentInParent<Canvas>().rootCanvas);
        }

        /// <summary>A camera's picture with the creator's panel drawn into it.</summary>
        public static void Shoot(string name, Camera camera, Canvas canvas)
        {
            RenderMode modeWas = canvas.renderMode;
            Transform[] drawn = canvas.GetComponentsInChildren<Transform>(true);
            var layersWere = new int[drawn.Length];
            for (int i = 0; i < drawn.Length; i++)
            {
                layersWere[i] = drawn[i].gameObject.layer;
                drawn[i].gameObject.layer = camera.gameObject.layer;
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1.0f;
            Canvas.ForceUpdateCanvases();
            foreach (FacePlacing placing in canvas.GetComponentsInChildren<FacePlacing>()) placing.Follow();   // (the canvas has another size in the picture)
            Canvas.ForceUpdateCanvases();
            Vector3 place = camera.transform.position;
            Quaternion turn = camera.transform.rotation;
            BuildingShapeCapture.Shoot(camera, BuildingShapeCapture.ShotsFolder, name, place, place + turn * Vector3.forward);
            camera.transform.SetPositionAndRotation(place, turn);
            for (int i = 0; i < drawn.Length; i++)
            {
                drawn[i].gameObject.layer = layersWere[i];
            }
            canvas.renderMode = modeWas;
        }
    }
}
