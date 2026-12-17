using System;
using System.Collections.Generic;

namespace CityX.Core
{
    /// <summary>
    /// THE PICTURES THIS PLAYER REPORTED, HIDDEN ON THEIR SCREEN (docs/REPORTS.md; owner, 2026-12-17: "if what they are reporting truly is
    /// traumatizing then why should we have them stare at it"): once sent, whatever the reason, a reported shirt's picture shows as plain
    /// cloth and a reported graffiti piece is not drawn, on this machine, for this session. Only what is shown changes: the shirt keeps its
    /// design, the server keeps the piece.
    /// </summary>
    public static class HiddenPictures
    {
        private static readonly HashSet<string> Hidden = new HashSet<string>();

        /// <summary>A picture was hidden: whatever shows it looks again.</summary>
        public static event Action Changed;

        public static string Shirt(string designId) => "shirt " + designId;

        public static string Graffiti(int pieceId) => "graffiti " + pieceId;

        public static bool Has(string key) => Hidden.Contains(key);

        public static void Hide(string key)
        {
            if (Hidden.Add(key))
            {
                Changed?.Invoke();
            }
        }

        /// <summary>The picture under <paramref name="key"/> is not the one reported any more (painted over): shown again.</summary>
        public static void Unhide(string key) => Hidden.Remove(key);

        /// <summary>For tests.</summary>
        public static void Clear() => Hidden.Clear();
    }
}
