namespace CityX.Core
{
    /// <summary>What a report is about (docs/REPORTS.md).</summary>
    public enum ReportKind
    {
        Cheating = 0,
        Shirt = 1,
        Graffiti = 2,
    }

    /// <summary>The reasons a player picks from, in the order shown (docs/REPORTS.md).</summary>
    public static class ReportReasons
    {
        public static readonly string[] Cheating = { "MOVING TOO FAST OR FLYING", "HITTING FROM TOO FAR OR TOO HARD", "THINGS FROM NOWHERE", "SOMETHING ELSE" };

        /// <summary>The owner's list and order (2026-12-17): illegal pornography at the bottom, and the gravest.</summary>
        public static readonly string[] Picture = { "PORNOGRAPHY", "REAL GORE", "DOXXING", "ILLEGAL PORNOGRAPHY" };

        public static string[] For(ReportKind kind) => kind == ReportKind.Cheating ? Cheating : Picture;

        public static bool IsValid(ReportKind kind, int reason) =>
            kind >= ReportKind.Cheating && kind <= ReportKind.Graffiti && reason >= 0 && reason < For(kind).Length;

        public static bool IsGravest(ReportKind kind, int reason) => kind != ReportKind.Cheating && reason == Picture.Length - 1;
    }
}
