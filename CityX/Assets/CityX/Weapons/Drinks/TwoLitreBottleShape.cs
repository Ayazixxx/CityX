using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE SHAPE OF A TWO-LITRE PLASTIC BOTTLE (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10, with a picture of one: "make
    /// a phizz 2 liter plastic bottle version"; "figure out how much larger the 2 liter bottle should be in comparison to the 20oz and
    /// make it look right"; and of a first one with a waist for the hand: "the 2 liter bottle shouldnt have that skinny part in the
    /// middle use the inca kola image i sent as a guide for shape"). As the picture: a footed base, STRAIGHT SIDES all the way up the
    /// body with the label's band round the middle of it, and a long round shoulder like a bullet's nose up to the neck.
    ///
    /// ITS SIZE: a real two-litre stands about 316 mm against a 20 oz bottle's 222, so this one is <see cref="TimesAsTall"/> times
    /// the small plastic bottle's height; and it is as stout as the picture's, <see cref="TallToWide"/> times as tall as it is wide. That is wider against the small bottle than a real two-litre is against a real 20 oz, the small
    /// bottle here being a slim one. The neck, ring and screw cap are the small bottle's own: the two sizes take one cap. Standing on
    /// its foot at the origin, drawn as much bigger than life as the small bottles are (their Scale).
    ///
    /// THE HAND holds it as much higher than the small bottle's grip as the whole bottle is taller (<see cref="Taller"/>), so its mouth
    /// comes to the lips and its cap to the other hand where the small bottle's do; and, the bottle being about twice as wide, further
    /// off the palm by the difference, with the fingers opened to lie round it (PhizzTwoLitre).
    /// </summary>
    public static class TwoLitreBottleShape
    {
        public static float Scale => PlasticBottleShape.Scale;

        /// <summary>How many times the small (20 oz) bottle's height it is: a real two-litre's 316 mm over a real 20 oz's 222.</summary>
        public const float TimesAsTall = 316.0f / 222.0f;

        /// <summary>How many times as tall as it is wide: measured off the owner's picture (a real one, with its cap, is 2.9).</summary>
        public const float TallToWide = 2.65f;

        /// <summary>Its height without its cap, the radius of its body, and of its neck.</summary>
        public const float Height = PlasticBottleShape.Height * TimesAsTall, BodyRadius = Height / TallToWide * 0.5f, NeckRadius = PlasticBottleShape.NeckRadius;

        /// <summary>How many times the small bottle's width it is: how much flatter its side lies in the hand.</summary>
        public const float TimesAsWide = BodyRadius / PlasticBottleShape.BodyRadius;

        /// <summary>How much taller than the small plastic bottle it is: how far lower in the hand its foot hangs.</summary>
        public const float Taller = Height - PlasticBottleShape.Height;

        /// <summary>Where the hand goes round it, from and to: the small bottle's grip, as much higher as this bottle is taller.</summary>
        public const float HandFrom = PlasticBottleShape.RibsFrom + Taller, HandTo = PlasticBottleShape.RibsTo + Taller;

        /// <summary>Where the straight of its body ends and its shoulder begins.</summary>
        public const float ShoulderFrom = Height * 0.72f;

        /// <summary>How high it is filled: into the shoulder.</summary>
        public const float FilledTo = Height * 0.84f;

        /// <summary>The label's band round the middle of the body, from and to, and how far round each of its two prints goes (as wide as it is tall).</summary>
        /// (The picture's label: from a fifth of the way up the bottle to two thirds, nearly half of it.)
        public const float LabelFrom = Height * 0.21f, LabelTo = Height * 0.68f, LabelRadius = BodyRadius + 0.0015f;

        /// <summary>The print on the band, front and back: most of the band's height, and as wide as it is tall.</summary>
        public const float PrintFrom = LabelFrom + (LabelTo - LabelFrom) * 0.1f, PrintTo = LabelTo - (LabelTo - LabelFrom) * 0.1f;
        public static float LabelArcDegrees => (PrintTo - PrintFrom) / LabelRadius * Mathf.Rad2Deg;

        /// <summary>
        /// The feet a two-litre stands on: so many round its base, the base drawn up between them by so much at its rim, from the
        /// ground to so high (the wall is turned round the middle, and its foot is pressed into feet after: PhizzTwoLitreBuilder).
        /// </summary>
        public const int Feet = 5;
        public const float FootCleft = 0.012f, FootHeight = 0.030f;

        /// <summary>How far a point of the turned wall's foot is drawn up between the feet: at a radius and height of it, so far round.</summary>
        public static float CleftAt(float radius, float height, float radians)
        {
            if (height >= FootHeight || radius < BodyRadius * 0.3f)
            {
                return 0.0f;
            }
            float between = 0.5f - 0.5f * Mathf.Cos(Feet * radians);   // 0 on a foot, 1 midway between two
            float out_ = Mathf.InverseLerp(BodyRadius * 0.3f, BodyRadius * 0.8f, radius);
            return FootCleft * between * between * Mathf.Clamp01(out_) * (1.0f - height / FootHeight);
        }

        /// <summary>The bottle's wall: (radius, height) from the middle of its foot up to its lip.</summary>
        public static readonly Vector2[] Profile = BuildProfile();

        /// <summary>The cap on it: the small bottle's, as much higher as this one is taller.</summary>
        public static readonly Vector2[] Cap = Raised(PlasticBottleShape.Cap);

        private static Vector2[] BuildProfile()
        {
            float r = BodyRadius, neckFoot = 0.2120f + Taller;
            var profile = new System.Collections.Generic.List<Vector2>
            {
                // The foot: pushed up in the middle, standing on a ring of feet.
                new Vector2(0.0f, 0.010f), new Vector2(r * 0.38f, 0.006f), new Vector2(r * 0.74f, 0.0f), new Vector2(r * 0.95f, 0.007f), new Vector2(r, 0.022f),
                // The body, straight, with the label's band on it.
                new Vector2(r, LabelFrom - 0.005f), new Vector2(LabelRadius, LabelFrom), new Vector2(LabelRadius, LabelTo), new Vector2(r, LabelTo + 0.005f),
            };
            // The shoulder: round like a bullet's nose from the body's width in to the neck's ring (a quarter of an ellipse).
            const int steps = 6;
            for (int i = 0; i <= steps; i++)
            {
                float turn = i / (float)steps * Mathf.PI * 0.5f;
                profile.Add(new Vector2(0.0170f + (r - 0.0170f) * Mathf.Cos(turn), ShoulderFrom + (neckFoot - 0.002f - ShoulderFrom) * Mathf.Sin(turn)));
            }
            // The neck's ring and the lip: the small bottle's, as much higher as this one is taller.
            profile.AddRange(new[]
            {
                new Vector2(0.0140f, neckFoot), new Vector2(0.0172f, 0.2140f + Taller), new Vector2(0.0172f, 0.2170f + Taller),
                new Vector2(NeckRadius, 0.2190f + Taller), new Vector2(NeckRadius, 0.2360f + Taller), new Vector2(0.0120f, Height), new Vector2(0.0105f, Height),
            });
            return profile.ToArray();
        }

        private static Vector2[] Raised(Vector2[] profile)
        {
            var raised = new Vector2[profile.Length];
            for (int i = 0; i < profile.Length; i++)
            {
                raised[i] = new Vector2(profile[i].x, profile[i].y + Taller);
            }
            return raised;
        }
    }
}
