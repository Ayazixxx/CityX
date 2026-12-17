using System.Collections;
using System.IO;
using System.Linq;
using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>Reports (docs/REPORTS.md) between two real players: picked off the pause menu's pages, kept by the server as folders.</summary>
    public sealed partial class NetworkedPlayerStateSyncPlayTests
    {
        private string _reports;

        /// <summary>The server's and player A's report relays, and A's report pages with what A has met so far.</summary>
        private IEnumerator StartReporting(System.Action<ReportPanelView> ready)
        {
            _reports = Path.Combine(Path.GetTempPath(), "cityx_reports_" + System.Guid.NewGuid().ToString("N"));
            var atServer = new GameObject("Reports at the server").AddComponent<ReportNetwork>();
            atServer.Manager = _server;
            atServer.Folder = _reports;
            var atA = new GameObject("Reports at A").AddComponent<ReportNetwork>();
            atA.Manager = _clients[0];
            var pages = new GameObject("Report pages", typeof(RectTransform), typeof(Canvas));
            var witness = pages.AddComponent<ReportWitness>();
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(pages.transform, false);
            panel.SetActive(false);
            var view = panel.AddComponent<ReportPanelView>();
            view.Witness = witness;
            for (int i = 0; i < 10; i++)
            {
                yield return null;   // each relay finds its session
            }
            witness.LookRound(_aOnA.gameObject, Time.unscaledTimeAsDouble);
            view.Open();
            ready(view);
        }

        private void StopReporting(ReportPanelView view)
        {
            foreach (ReportNetwork relay in Object.FindObjectsByType<ReportNetwork>(FindObjectsSortMode.None))
            {
                Object.Destroy(relay.gameObject);
            }
            Object.Destroy(view.transform.parent.gameObject);
            if (Directory.Exists(_reports))
            {
                Directory.Delete(_reports, true);
            }
        }

        private static IEnumerator Answered(ReportPanelView view)
        {
            float start = Time.realtimeSinceStartup;
            while (view.ShownPage != "done" && Time.realtimeSinceStartup - start < 10.0f)
            {
                yield return null;
            }
            Assert.AreEqual("done", view.ShownPage, "the server never answered the report");
        }

        [UnityTest]
        public IEnumerator APlayerReportedForCheatingIsKeptByTheServerWithTheirWordsAndOnlyOnceInTenMinutes()
        {
#if UNITY_EDITOR
            yield return StartTwoPlayers();
            ReportPanelView view = null;
            yield return StartReporting(made => view = made);

            Assert.AreEqual("what", view.ShownPage);
            view.ChoosePlayers();
            Assert.AreEqual("who", view.ShownPage);
            string listed = view.Listed.FirstOrDefault();
            Assert.IsNotNull(listed, "player A has not met player B, who stands beside them");
            StringAssert.StartsWith(BodyNames.Of(_bOnA), listed);
            view.Pick(0);
            Assert.AreEqual("why", view.ShownPage);
            view.PickReason(1);
            view.Explain("He hit me from across the street.");
            view.Send();
            yield return Answered(view);
            StringAssert.StartsWith("SENT", view.Answer);
            string[] kept = Directory.GetDirectories(_reports);
            Assert.AreEqual(1, kept.Length);
            string text = File.ReadAllText(Path.Combine(kept[0], "report.txt"));
            StringAssert.Contains("HITTING FROM TOO FAR OR TOO HARD", text);
            StringAssert.Contains("He hit me from across the street.", text);
            StringAssert.Contains($"connection {_bOnB.OwnerId}", text, "the server names who is reported itself");
            StringAssert.Contains($"connection {_aOnA.OwnerId}", text, "the server names who reports itself");

            view.Back();
            view.ChoosePlayers();
            view.Pick(0);
            view.PickReason(0);
            view.Send();
            yield return Answered(view);
            StringAssert.Contains("TEN MINUTES", view.Answer);
            Assert.AreEqual(1, Directory.GetDirectories(_reports).Length, "a second report of the same player so soon is not kept");
            StopReporting(view);
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AGraffitiReportedAsIllegalPornographyIsKeptFirstWithThePictureItself()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;   // (a piece put up outside the city has no paint material)
            yield return StartTwoPlayers();
            Vector3 wall = _aOnA.transform.position + Vector3.forward * 5.0f;
            var paint = new GraffitiCanvas();
            paint.Clear();
            paint.Stroke(new Vector2(40.0f, 128.0f), new Vector2(216.0f, 128.0f), 10.0f, Color.red);
            GraffitiWall.Put(new GraffitiPiece { Id = GraffitiWall.IdFor(wall, Vector3.back), Centre = wall, Normal = Vector3.back, Size = GraffitiWall.PieceSize, Paint = paint.Encode() });
            ReportPanelView view = null;
            yield return StartReporting(made => view = made);

            view.ChoosePictures();
            StringAssert.StartsWith("graffiti", view.Listed.FirstOrDefault() ?? "nothing", "the graffiti beside player A is not listed");
            view.Pick(0);
            Assert.IsFalse(view.ShowsClearly, "the picture is shown blurred until the player asks");
            view.ToggleClear();
            Assert.IsTrue(view.ShowsClearly);
            view.PickReason(3);
            view.Send();
            yield return Answered(view);
            StringAssert.StartsWith("SENT", view.Answer);
            string folder = Directory.GetDirectories(_reports).Single();
            StringAssert.StartsWith(Core.ReportBook.GravestMark, Path.GetFileName(folder));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "graffiti.png")), "the reported picture is not kept with the report");
            StringAssert.Contains("ILLEGAL PORNOGRAPHY", File.ReadAllText(Path.Combine(folder, "report.txt")));
            int piece = GraffitiWall.IdFor(wall, Vector3.back);
            Assert.IsFalse(GraffitiWall.Find(piece).gameObject.activeSelf, "the reporter still sees the picture they reported");
            Assert.IsTrue(Core.HiddenPictures.Has(Core.HiddenPictures.Graffiti(piece)));
            paint.Stroke(new Vector2(128.0f, 40.0f), new Vector2(128.0f, 216.0f), 10.0f, Color.blue);
            GraffitiWall.Put(new GraffitiPiece { Id = piece, Centre = wall, Normal = Vector3.back, Size = GraffitiWall.PieceSize, Paint = paint.Encode() });
            Assert.IsTrue(GraffitiWall.Find(piece).gameObject.activeSelf, "a piece painted over the reported one is hidden too");
            Core.HiddenPictures.Clear();
            GraffitiWall.Clear();
            StopReporting(view);
#else
            yield break;
#endif
        }
    }
}
