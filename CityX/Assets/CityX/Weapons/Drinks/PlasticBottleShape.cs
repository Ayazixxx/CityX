using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE SHAPE OF A PLASTIC DRINKS BOTTLE (docs/PHIZZ_CAN.md "The plastic PHIZZ bottle"; owner, 2026-12-09, with a picture of a half-litre
    /// one: "make a plastic bottle version of phizz"): a moulded foot, a ribbed lower half the hand goes round, a waist, a smooth panel the
    /// label is on, shoulders up to a neck with its ring, and a screw cap. A real one's metres, turned round its axis, standing on its
    /// foot at the origin; drawn at the glass soda bottle's size and height, so the hand holds it and pulls its cap as it does that one's.
    /// </summary>
    public static class PlasticBottleShape
    {
        /// <summary>How much bigger than drawn it is made: the soda bottle's own.</summary>
        public static float Scale => BottleShape.For(Items.GlassBottleKinds.Soda).Scale;

        /// <summary>Its height without its cap, the radius of its ribbed half (the hand's), and of its neck.</summary>
        public const float Height = 0.238f, BodyRadius = 0.0300f, NeckRadius = 0.0136f;

        /// <summary>How high it is filled: into the shoulders.</summary>
        public const float FilledTo = 0.198f;

        /// <summary>The label's panel, from and to, and how far round each of its two prints goes (as wide as it is tall).</summary>
        public const float LabelFrom = 0.114f, LabelTo = 0.168f, LabelRadius = 0.0312f;
        public static float LabelArcDegrees => (LabelTo - LabelFrom) / LabelRadius * Mathf.Rad2Deg;

        /// <summary>The ribs round its lower half: how many, from and to, and how deep each groove is.</summary>
        public const int Ribs = 4;
        public const float RibsFrom = 0.022f, RibsTo = 0.086f, RibDepth = 0.0024f;

        /// <summary>The neck, its ring and the lip: every plastic bottle's, whatever its size. (Before Profile, which is made of it.)</summary>
        private static readonly Vector2[] Neck =
        {
            new Vector2(0.0140f, 0.2120f), new Vector2(0.0172f, 0.2140f), new Vector2(0.0172f, 0.2170f), new Vector2(NeckRadius, 0.2190f),
            new Vector2(NeckRadius, 0.2360f), new Vector2(0.0120f, Height), new Vector2(0.0105f, Height),
        };

        /// <summary>The bottle's wall: (radius, height) from the middle of its foot up to its lip.</summary>
        public static readonly Vector2[] Profile = BuildProfile();

        /// <summary>The cap on it: from its skirt under the lip up over the top.</summary>
        public static readonly Vector2[] Cap =
        {
            new Vector2(0.0158f, 0.2205f), new Vector2(0.0163f, 0.2240f), new Vector2(0.0163f, 0.2390f), new Vector2(0.0148f, 0.2425f),
            new Vector2(0.0000f, 0.2425f),
        };

        private static Vector2[] BuildProfile()
        {
            var profile = new System.Collections.Generic.List<Vector2>
            {
                // The foot: pushed up in the middle, standing on a ring.
                new Vector2(0.0000f, 0.0060f), new Vector2(0.0100f, 0.0030f), new Vector2(0.0220f, 0.0000f), new Vector2(0.0285f, 0.0040f),
                new Vector2(BodyRadius, 0.0140f),
            };
            // The ribs: a groove between each pair of bands.
            float pitch = (RibsTo - RibsFrom) / Ribs;
            for (int i = 0; i < Ribs; i++)
            {
                float from = RibsFrom + i * pitch;
                profile.Add(new Vector2(BodyRadius, from));
                profile.Add(new Vector2(BodyRadius - RibDepth, from + pitch * 0.4f));
                profile.Add(new Vector2(BodyRadius, from + pitch * 0.8f));
            }
            profile.AddRange(new[]
            {
                new Vector2(BodyRadius, RibsTo),
                // The waist, and the label's panel over it.
                new Vector2(0.0285f, 0.0960f), new Vector2(0.0268f, 0.1040f), new Vector2(0.0300f, 0.1100f),
                new Vector2(LabelRadius, LabelFrom), new Vector2(LabelRadius, LabelTo),
                // The shoulders up to the neck.
                new Vector2(0.0296f, 0.1760f), new Vector2(0.0240f, 0.1900f), new Vector2(0.0172f, 0.2040f),
            });
            profile.AddRange(Neck);
            return profile.ToArray();
        }

        /// <summary>The neck and the cap for a bottle <paramref name="taller"/> than this one: the bigger sizes take the same cap.</summary>
        public static Vector2[] NeckRaised(float taller) => Raised(Neck, taller);

        public static Vector2[] CapRaised(float taller) => Raised(Cap, taller);

        private static Vector2[] Raised(Vector2[] profile, float taller) => System.Array.ConvertAll(profile, point => new Vector2(point.x, point.y + taller));
    }
}
