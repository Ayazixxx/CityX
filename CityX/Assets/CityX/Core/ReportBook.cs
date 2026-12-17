using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CityX.Core
{
    /// <summary>
    /// ONE PLAYER'S REPORT as the server keeps it (docs/REPORTS.md). Who sent it, who is reported and who made the picture are the server's
    /// own word (the character each connection plays), never the sender's.
    /// </summary>
    public sealed class Report
    {
        public ReportKind Kind;
        public int Reason;
        public string Explanation = string.Empty;
        public DateTime At;

        public string By = string.Empty;
        public string ByWhere = string.Empty;

        /// <summary>The player reported for cheating, the wearer of a reported shirt.</summary>
        public string About = string.Empty;
        public string AboutWhere = string.Empty;

        /// <summary>A shirt's design id or a graffiti piece's number.</summary>
        public string PictureId = string.Empty;

        /// <summary>Who put the picture on the server: the first to upload a design, the last to paint the piece.</summary>
        public string MadeBy = string.Empty;
    }

    /// <summary>
    /// THE SERVER'S REPORTS ON DISK (docs/REPORTS.md): each a folder of its own under <see cref="Root"/> beside the server's saves, named so
    /// the gravest sort first, holding report.txt, the reporter's screenshot and the reported picture. Also the limit on how often one player
    /// may report the same thing. Pure but for the files.
    /// </summary>
    public sealed class ReportBook
    {
        public const int MostExplanationLetters = 500;

        /// <summary>A screenshot is a small JPEG sent in one message (a client's messages may not be much bigger: DesignNetwork).</summary>
        public const int MostScreenshotBytes = 12 * 1024;

        public const double SameThingSeconds = 600.0;

        /// <summary>Put before the gravest reports' folders, so they are listed first.</summary>
        public const string GravestMark = "!URGENT ";

        private readonly Dictionary<string, double> _lastAbout = new Dictionary<string, double>();

        public string Root { get; }

        public ReportBook(string root)
        {
            Root = root;
        }

        public static string LocalRoot => Path.Combine(CharacterDatabase.LocalServerRoot, "reports");

        /// <summary>Whether <paramref name="reporter"/> may report <paramref name="about"/> now: the same thing once in ten minutes.</summary>
        public bool Allow(string reporter, string about, double now)
        {
            string key = reporter + "\n" + about;
            if (_lastAbout.TryGetValue(key, out double last) && now - last < SameThingSeconds)
            {
                return false;
            }
            _lastAbout[key] = now;
            return true;
        }

        /// <summary>The explanation as kept: no longer than <see cref="MostExplanationLetters"/>, line breaks kept, other control letters gone.</summary>
        public static string Clean(string explanation)
        {
            if (string.IsNullOrEmpty(explanation))
            {
                return string.Empty;
            }
            var clean = new StringBuilder(Math.Min(explanation.Length, MostExplanationLetters));
            foreach (char c in explanation)
            {
                if (clean.Length >= MostExplanationLetters)
                {
                    break;
                }
                if (c == '\n' || !char.IsControl(c))
                {
                    clean.Append(c);
                }
            }
            return clean.ToString().Trim();
        }

        public static bool IsScreenshot(byte[] bytes) =>
            bytes != null && bytes.Length > 3 && bytes.Length <= MostScreenshotBytes && bytes[0] == 0xFF && bytes[1] == 0xD8;

        /// <summary>Writes the report's folder: the text, the screenshot if it is one, each picture as <c>name.png</c>. Returns the folder.</summary>
        public string Keep(Report report, byte[] screenshot, IList<KeyValuePair<string, byte[]>> pictures)
        {
            string folder = Path.Combine(Root, FolderName(report));
            for (int n = 2; Directory.Exists(folder); n++)
            {
                folder = Path.Combine(Root, FolderName(report) + " (" + n + ")");
            }
            Directory.CreateDirectory(folder);
            bool shot = IsScreenshot(screenshot);
            if (shot)
            {
                File.WriteAllBytes(Path.Combine(folder, "screenshot.jpg"), screenshot);
            }
            var names = new List<string>();
            foreach (KeyValuePair<string, byte[]> picture in pictures ?? Array.Empty<KeyValuePair<string, byte[]>>())
            {
                if (picture.Value != null && picture.Value.Length > 0)
                {
                    File.WriteAllBytes(Path.Combine(folder, picture.Key + ".png"), picture.Value);
                    names.Add(picture.Key + ".png");
                }
            }
            File.WriteAllText(Path.Combine(folder, "report.txt"), Text(report, shot, names));
            return folder;
        }

        public static string FolderName(Report report)
        {
            string name = report.At.ToString("yyyy-MM-dd HH-mm-ss") + " " + ReportReasons.For(report.Kind)[report.Reason] + " " + report.About;
            var safe = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                safe.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
            }
            return (ReportReasons.IsGravest(report.Kind, report.Reason) ? GravestMark : string.Empty) + safe.ToString().Trim();
        }

        public static string Text(Report report, bool screenshot, IList<string> pictures)
        {
            var text = new StringBuilder();
            text.AppendLine("REPORT        " + report.At.ToString("yyyy-MM-dd HH:mm:ss"));
            text.AppendLine("WHAT          " + What(report.Kind));
            text.AppendLine("WHY           " + ReportReasons.For(report.Kind)[report.Reason]);
            if (report.About.Length > 0)
            {
                text.AppendLine((report.Kind == ReportKind.Cheating ? "WHO           " : "WORN BY       ") + report.About + Where(report.AboutWhere));
            }
            if (report.PictureId.Length > 0)
            {
                text.AppendLine("PICTURE       " + report.PictureId + (pictures.Count > 0 ? " (" + string.Join(", ", pictures) + ")" : " (no longer on the server)"));
                text.AppendLine("PUT UP BY     " + (report.MadeBy.Length > 0 ? report.MadeBy : "not known"));
            }
            text.AppendLine("REPORTED BY   " + report.By + Where(report.ByWhere));
            text.AppendLine("SCREENSHOT    " + (screenshot ? "screenshot.jpg (their screen as they opened REPORT)" : "none"));
            text.AppendLine();
            text.AppendLine("THEIR WORDS");
            text.AppendLine(report.Explanation.Length > 0 ? report.Explanation : "(none)");
            return text.ToString();
        }

        private static string What(ReportKind kind) =>
            kind == ReportKind.Cheating ? "cheating" : kind == ReportKind.Shirt ? "a printed shirt's picture" : "graffiti";

        private static string Where(string where) => where.Length > 0 ? ", at " + where : string.Empty;
    }
}
