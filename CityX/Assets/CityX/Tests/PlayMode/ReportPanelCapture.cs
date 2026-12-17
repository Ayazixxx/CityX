using System.Collections;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// Renders the pause menu's report pages over the real city (docs/REPORTS.md), with three players and a graffiti piece met: the pause
    /// menu, WHAT, WHO, WHICH PICTURE, WHY and the answer. Writes report-*.png to CityX/Logs/CityShots.
    /// </summary>
    [Explicit("renders pictures, needs -Graphics")]
    public sealed class ReportPanelCapture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";

        [UnityTest]
        public IEnumerator RenderTheReportPages()
        {
            CaptureGuard.NeedsGraphics();
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 90; i++)
            {
                yield return null;   // the city streams in round the player and the camera settles behind them
            }
            var menu = Object.FindFirstObjectByType<PauseMenuView>();
            Assert.IsNotNull(menu, "no pause menu in the scene");
            Camera camera = Camera.main;
            var canvas = menu.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;   // drawn by the camera, so a render of it shows the menu over the city
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 0.05f;
            CityX.View.CityHaze.Clear();
            string folder = BuildingShapeCapture.ShotsFolder;

            GameObject me = LocalPlayerBody.Find();
            Assert.IsNotNull(me, "no player in the scene");
            Vector3 wall = me.transform.position + me.transform.forward * 6.0f;
            var paint = new GraffitiCanvas();
            paint.Clear();
            paint.Stroke(new Vector2(40.0f, 90.0f), new Vector2(216.0f, 170.0f), 14.0f, new Color(0.9f, 0.2f, 0.6f));
            paint.Stroke(new Vector2(40.0f, 170.0f), new Vector2(216.0f, 90.0f), 14.0f, new Color(0.2f, 0.7f, 0.9f));
            GraffitiWall.Put(new GraffitiPiece { Id = GraffitiWall.IdFor(wall, Vector3.back), Centre = wall, Normal = Vector3.back, Size = GraffitiWall.PieceSize, Paint = paint.Encode() });
            var witness = menu.GetComponent<ReportWitness>();
            double now = Time.unscaledTimeAsDouble;
            witness.Met.See(ReportKind.Cheating, "Rook", 7, null, 12.0f, now);
            witness.Met.See(ReportKind.Cheating, "Vesper", 9, null, 31.0f, now);
            witness.Met.See(ReportKind.Cheating, "Mo", 11, null, 70.0f, now - 300.0);
            witness.Met.See(ReportKind.Graffiti, string.Empty, -1, GraffitiWall.IdFor(wall, Vector3.back).ToString(), 6.0f, now);

            menu.Open();
            yield return null;
            Shoot(camera, folder, "report-0-pause");
            menu.ShowReport();
            for (int i = 0; i < 3; i++) yield return null;
            Shoot(camera, folder, "report-1-what");
            menu.ReportPanel.ChoosePlayers();
            yield return null;
            Shoot(camera, folder, "report-2-who");
            menu.ReportPanel.Pick(0);
            menu.ReportPanel.PickReason(1);
            menu.ReportPanel.Explain("He hit me from across the street, three times in a second.");
            yield return null;
            Shoot(camera, folder, "report-3-why");
            menu.ReportPanel.Back();
            menu.ReportPanel.Back();
            menu.ReportPanel.ChoosePictures();
            yield return null;
            Shoot(camera, folder, "report-4-pictures");
            menu.ReportPanel.Pick(0);
            menu.ReportPanel.PickReason(3);
            yield return null;
            Shoot(camera, folder, "report-5-picture-why");
            menu.ReportPanel.ToggleClear();
            yield return null;
            Shoot(camera, folder, "report-6-picture-shown");
            menu.Close();
            GraffitiWall.Clear();
            HiddenPictures.Clear();
#else
            yield break;
#endif
        }

        private static void Shoot(Camera camera, string folder, string name)
        {
            Transform eye = camera.transform;
            BuildingShapeCapture.Shoot(camera, folder, name, eye.position, eye.position + eye.forward);
        }
    }
}
