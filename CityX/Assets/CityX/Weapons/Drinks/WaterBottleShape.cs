using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE SHAPE OF A LITRE WATER BOTTLE (docs/PHIZZ_CAN.md "The water bottle"; owner, 2026-12-16, with a picture of one: "make a drinkable water
    /// bottle"). Measured off the picture: a ribbed lower half, a waist pinched in for the hand, the label's panel over it, and a long shoulder up to
    /// the neck. The neck, ring and screw cap are the small plastic bottle's own, as the picture's come out at that size. Standing on its foot at the
    /// origin, drawn as much bigger than life as the other bottles are (their Scale).
    ///
    /// Held as much higher than the small bottle's grip as it is taller (<see cref="Taller"/>), so its mouth comes to the mouth where that one's does:
    /// and that is round its waist.
    /// </summary>
    public static class WaterBottleShape
    {
        public static float Scale => PlasticBottleShape.Scale;

        /// <summary>How many times the small (20 oz) bottle's height it is: a real litre bottle's 274 mm over a real 20 oz's 222.</summary>
        public const float TimesAsTall = 274.0f / 222.0f;

        /// <summary>Its height without its cap, and how much taller than the small plastic bottle that is.</summary>
        public const float Height = PlasticBottleShape.Height * TimesAsTall, Taller = Height - PlasticBottleShape.Height;

        /// <summary>The radius of its ribbed half, of its waist, of the label's panel, and of its neck.</summary>
        public const float BodyRadius = 0.0428f, WaistRadius = 0.0379f, LabelRadius = 0.0449f, NeckRadius = PlasticBottleShape.NeckRadius;

        public const float WaistAt = 0.1088f;

        /// <summary>How high it is filled: into the shoulder.</summary>
        public const float FilledTo = 0.246f;

        /// <summary>The label's panel, from and to: the label goes all the way round it.</summary>
        public const float LabelFrom = 0.1494f, LabelTo = 0.2069f;

        /// <summary>The grooves round its lower half, and how deep each is.</summary>
        private const float GrooveDepth = 0.0022f, GrooveHalf = 0.004f;
        private static readonly float[] Grooves = { 0.0308f, 0.0449f, 0.0653f, 0.0835f };

        /// <summary>The bottle's wall: (radius, height) from the middle of its foot up to its lip.</summary>
        public static readonly Vector2[] Profile = BuildProfile();

        /// <summary>The cap on it: the small bottle's, as much higher as this one is taller.</summary>
        public static readonly Vector2[] Cap = PlasticBottleShape.CapRaised(Taller);

        private static Vector2[] BuildProfile()
        {
            var profile = new System.Collections.Generic.List<Vector2>
            {
                // The foot: pushed up in the middle, standing on a ring.
                new Vector2(0.0000f, 0.0080f), new Vector2(0.0140f, 0.0040f), new Vector2(0.0300f, 0.0000f), new Vector2(0.0385f, 0.0040f),
                new Vector2(BodyRadius, 0.0150f),
            };
            foreach (float groove in Grooves)
            {
                profile.Add(new Vector2(BodyRadius, groove - GrooveHalf));
                profile.Add(new Vector2(BodyRadius - GrooveDepth, groove));
                profile.Add(new Vector2(BodyRadius, groove + GrooveHalf));
            }
            profile.AddRange(new[]
            {
                // In to the waist and out again, and a groove under the label's panel and over it.
                new Vector2(0.0412f, 0.0965f), new Vector2(WaistRadius, WaistAt), new Vector2(0.0396f, 0.1228f), new Vector2(0.0436f, 0.1380f),
                new Vector2(0.0442f, 0.1425f), new Vector2(0.0428f, 0.1462f),
                new Vector2(LabelRadius, LabelFrom), new Vector2(LabelRadius, LabelTo),
                new Vector2(0.0432f, 0.2105f), new Vector2(0.0447f, 0.2145f), new Vector2(0.0446f, 0.2210f),
                // The shoulder: drawn in to the neck, steeper the higher it goes.
                new Vector2(0.0420f, 0.2310f), new Vector2(0.0368f, 0.2430f), new Vector2(0.0290f, 0.2540f), new Vector2(0.0205f, 0.2625f),
            });
            profile.AddRange(PlasticBottleShape.NeckRaised(Taller));
            return profile.ToArray();
        }
    }
}
