using System.Collections.Generic;
using CityX.Core;

namespace CityX.UI
{
    /// <summary>
    /// WHAT THIS PLAYER MET LATELY, FOR A REPORT (docs/REPORTS.md; owner, 2026-12-17: "what if they dont know the username?"): the other
    /// players, the printed shirts and the graffiti seen in the last <see cref="LatelySeconds"/>, so a report picks one from a list (newest
    /// first) or from its picture, never by a typed name. Pure: the clock and the looking are the caller's (ReportWitness).
    /// </summary>
    public sealed class ThingsMet
    {
        public const double LatelySeconds = 1200.0;
        public const int MostListed = 8;

        public sealed class Met
        {
            public ReportKind Kind;

            /// <summary>The player's name, or the shirt's wearer; empty for graffiti.</summary>
            public string Name;

            /// <summary>The player's body (its object id): the one reported, the shirt's wearer; -1 for graffiti.</summary>
            public int Body;

            /// <summary>A shirt's design id or a graffiti piece's number; empty for a player.</summary>
            public string Picture;

            public double SeenAt;
            public float Metres;
            public bool HereNow;

            /// <summary>In the middle of the screen as REPORT opened (<see cref="Lately"/>): listed first.</summary>
            public bool InFront;
        }

        private readonly Dictionary<string, Met> _met = new Dictionary<string, Met>();

        public int Count => _met.Count;

        /// <summary>A look round begins: whatever is not seen again in it is no longer here.</summary>
        public void BeginLooking()
        {
            foreach (Met met in _met.Values)
            {
                met.HereNow = false;
            }
        }

        public void See(ReportKind kind, string name, int body, string picture, float metres, double now)
        {
            string key = kind == ReportKind.Cheating ? "player " + body : kind + " " + picture;
            if (!_met.TryGetValue(key, out Met met))
            {
                met = new Met { Kind = kind };
                _met[key] = met;
            }
            met.Name = name ?? string.Empty;
            met.Body = body;
            met.Picture = picture ?? string.Empty;
            met.SeenAt = now;
            met.Metres = metres;
            met.HereNow = true;
        }

        /// <summary>
        /// The players (<paramref name="pictures"/> false) or the pictures met lately: here now first, nearest first among them, then the
        /// most lately seen; at most <see cref="MostListed"/>. What was met longer ago than <see cref="LatelySeconds"/> is forgotten.
        /// </summary>
        public List<Met> Lately(bool pictures, double now, int frontBody = -1, string frontPicture = null)
        {
            var forgotten = new List<string>();
            var listed = new List<Met>();
            foreach (KeyValuePair<string, Met> pair in _met)
            {
                if (now - pair.Value.SeenAt > LatelySeconds)
                {
                    forgotten.Add(pair.Key);
                }
                else if ((pair.Value.Kind != ReportKind.Cheating) == pictures)
                {
                    pair.Value.InFront = pictures ? pair.Value.Picture == frontPicture || (frontBody >= 0 && pair.Value.Body == frontBody && pair.Value.Kind == ReportKind.Shirt)
                        : pair.Value.Body == frontBody;
                    listed.Add(pair.Value);
                }
            }
            foreach (string key in forgotten)
            {
                _met.Remove(key);
            }
            listed.Sort((a, b) => a.InFront != b.InFront ? (a.InFront ? -1 : 1)
                : a.HereNow != b.HereNow ? (a.HereNow ? -1 : 1)
                : a.HereNow ? a.Metres.CompareTo(b.Metres)
                : b.SeenAt.CompareTo(a.SeenAt));
            if (listed.Count > MostListed)
            {
                listed.RemoveRange(MostListed, listed.Count - MostListed);
            }
            return listed;
        }

        /// <summary>How a met thing is described under its name or picture: "here now, 12 m away", "seen 4 minutes ago".</summary>
        public static string WhenSeen(Met met, double now)
        {
            if (met.InFront)
            {
                return $"IN FRONT OF YOU, {met.Metres:0} m";
            }
            if (met.HereNow)
            {
                return $"here now, {met.Metres:0} m away";
            }
            int minutes = (int)((now - met.SeenAt) / 60.0);
            return minutes < 1 ? "seen just now" : minutes == 1 ? "seen a minute ago" : $"seen {minutes} minutes ago";
        }
    }
}
