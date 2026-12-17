using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>Reports (docs/REPORTS.md): the owner's reasons, the server's folders and limits, and what a player has met lately.</summary>
    public sealed class ReportTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "cityx_report_tests_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        [Test]
        public void ThePictureReasonsAreTheOwnersInTheirOrderAndOnlyIllegalPornographyIsTheGravest()
        {
            CollectionAssert.AreEqual(new[] { "PORNOGRAPHY", "REAL GORE", "DOXXING", "ILLEGAL PORNOGRAPHY" }, ReportReasons.Picture);
            for (int i = 0; i < ReportReasons.Picture.Length; i++)
            {
                Assert.AreEqual(i == 3, ReportReasons.IsGravest(ReportKind.Shirt, i));
                Assert.AreEqual(i == 3, ReportReasons.IsGravest(ReportKind.Graffiti, i));
            }
            for (int i = 0; i < ReportReasons.Cheating.Length; i++)
            {
                Assert.IsFalse(ReportReasons.IsGravest(ReportKind.Cheating, i), "no cheating is the gravest");
            }
            Assert.IsFalse(ReportReasons.IsValid(ReportKind.Shirt, 4));
            Assert.IsFalse(ReportReasons.IsValid((ReportKind)7, 0));
            Assert.IsFalse(ReportReasons.IsValid(ReportKind.Cheating, -1));
        }

        [Test]
        public void TheirWordsAreKeptShortWithLineBreaksAndWithoutOtherControlLetters()
        {
            Assert.AreEqual("he flew\nover the bank", ReportBook.Clean("  he\u0007 flew\nover the bank\u001b  "));
            Assert.AreEqual(ReportBook.MostExplanationLetters, ReportBook.Clean(new string('a', 5000)).Length);
            Assert.AreEqual(string.Empty, ReportBook.Clean(null));
        }

        [Test]
        public void TheSameThingIsReportedOnceInTenMinutesByTheSamePlayer()
        {
            var book = new ReportBook(_root);
            Assert.IsTrue(book.Allow("ann", "bob", 0.0));
            Assert.IsFalse(book.Allow("ann", "bob", 599.0), "again within ten minutes");
            Assert.IsTrue(book.Allow("ann", "carl", 10.0), "somebody else");
            Assert.IsTrue(book.Allow("dee", "bob", 10.0), "by somebody else");
            Assert.IsTrue(book.Allow("ann", "bob", 601.0), "ten minutes on");
        }

        [Test]
        public void AReportIsAFolderWithItsTextScreenshotAndPictureAndTheGravestSortFirst()
        {
            var book = new ReportBook(_root);
            var at = new DateTime(2026, 12, 17, 14, 30, 5);
            var cheating = new Report { Kind = ReportKind.Cheating, Reason = 0, At = at, By = "Ann (character a1)", About = "Bob (character b2)", Explanation = "he flew" };
            byte[] jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 };
            string first = book.Keep(cheating, jpeg, null);
            StringAssert.Contains("MOVING TOO FAST OR FLYING", File.ReadAllText(Path.Combine(first, "report.txt")));
            StringAssert.Contains("Bob (character b2)", File.ReadAllText(Path.Combine(first, "report.txt")));
            StringAssert.Contains("he flew", File.ReadAllText(Path.Combine(first, "report.txt")));
            Assert.IsTrue(File.Exists(Path.Combine(first, "screenshot.jpg")));

            var picture = new Report { Kind = ReportKind.Graffiti, Reason = 3, At = at, By = "Ann", PictureId = "graffiti 4", MadeBy = "Carl" };
            string second = book.Keep(picture, new byte[] { 1, 2, 3, 4 }, new[] { new KeyValuePair<string, byte[]>("graffiti", new byte[] { 9 }) });
            Assert.IsFalse(File.Exists(Path.Combine(second, "screenshot.jpg")), "what is not a JPEG is not kept as one");
            Assert.IsTrue(File.Exists(Path.Combine(second, "graffiti.png")));
            StringAssert.Contains("Carl", File.ReadAllText(Path.Combine(second, "report.txt")));
            Assert.AreEqual(Path.GetFileName(second), Directory.GetDirectories(_root).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).First(),
                "illegal pornography is listed first");

            string third = book.Keep(cheating, null, null);
            Assert.AreNotEqual(first, third, "a second report in the same second is a folder of its own");
        }

        [Test]
        public void AFolderNameHoldsNothingAFileNameCannot()
        {
            var report = new Report { Kind = ReportKind.Cheating, Reason = 1, At = DateTime.Now, About = "a/b:c*d?\"e<f>g|h" };
            string name = ReportBook.FolderName(report);
            Assert.AreEqual(-1, name.IndexOfAny(Path.GetInvalidFileNameChars()), name);
        }

        [Test]
        public void WhatWasMetIsListedInFrontThenHereNowNearestThenMostLatelySeenAndForgottenAfterTwentyMinutes()
        {
            var met = new ThingsMet();
            met.BeginLooking();
            met.See(ReportKind.Cheating, "Far", 1, null, 80.0f, 0.0);
            met.See(ReportKind.Cheating, "Gone", 2, null, 5.0f, 0.0);
            met.See(ReportKind.Graffiti, string.Empty, -1, "40", 10.0f, 0.0);
            met.BeginLooking();
            met.See(ReportKind.Cheating, "Far", 1, null, 80.0f, 100.0);
            met.See(ReportKind.Cheating, "Near", 3, null, 8.0f, 100.0);
            met.See(ReportKind.Cheating, "Aimed", 4, null, 50.0f, 100.0);

            CollectionAssert.AreEqual(new[] { "Aimed", "Near", "Far", "Gone" }, met.Lately(false, 100.0, frontBody: 4).Select(m => m.Name).ToArray());
            Assert.AreEqual("IN FRONT OF YOU, 50 m", ThingsMet.WhenSeen(met.Lately(false, 100.0, 4)[0], 100.0));
            Assert.AreEqual("seen a minute ago", ThingsMet.WhenSeen(met.Lately(false, 100.0)[3], 100.0));
            Assert.AreEqual(1, met.Lately(true, 100.0).Count, "the graffiti is listed with the pictures, not the players");
            Assert.AreEqual(3, met.Lately(false, 100.0 + ThingsMet.LatelySeconds - 50.0).Count, "what was seen twenty minutes ago is forgotten");
        }

        [Test]
        public void AReportedPictureIsHiddenOnceAndWhateverShowsPicturesIsTold()
        {
            HiddenPictures.Clear();
            int told = 0;
            System.Action count = () => told++;
            HiddenPictures.Changed += count;
            HiddenPictures.Hide(HiddenPictures.Shirt("abc"));
            HiddenPictures.Hide(HiddenPictures.Shirt("abc"));
            HiddenPictures.Changed -= count;
            Assert.AreEqual(1, told, "hidden twice is told once");
            Assert.IsTrue(HiddenPictures.Has(HiddenPictures.Shirt("abc")));
            Assert.IsFalse(HiddenPictures.Has(HiddenPictures.Graffiti(4)));
            HiddenPictures.Clear();
        }

        [Test]
        public void NoMoreThanEightAreListed()
        {
            var met = new ThingsMet();
            for (int i = 0; i < 20; i++)
            {
                met.See(ReportKind.Cheating, "P" + i, i, null, i, 0.0);
            }
            Assert.AreEqual(ThingsMet.MostListed, met.Lately(false, 0.0).Count);
        }
    }
}
