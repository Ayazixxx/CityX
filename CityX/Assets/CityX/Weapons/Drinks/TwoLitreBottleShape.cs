using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE SHAPE OF A TWO-LITRE PLASTIC BOTTLE (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10, with a picture of one: "make
    /// a phizz 2 liter plastic bottle version"; then: "figure out how much larger the 2 liter bottle should be in comparison to the 20oz
    /// and make it look right"). TWO LITRES IS 3.38 TIMES TWENTY OUNCES (591 ml), and real bottles of the two sizes are the same shape
    /// near enough (a 20 oz about 22 cm by 7.3, a two-litre about 32 by 10.8), so one is the other made <see cref="TimesTheSmall"/>
    /// times bigger every way: 1.5, whose cube is 3.375. This is the small plastic bottle's height and width times that, with the same
    /// neck, ring and screw cap (the two sizes take one cap), standing on its foot at the origin, drawn as much bigger than life as
    /// the small bottles are (their Scale).
    ///
    /// ITS WAIST IS THE HAND'S: the fist that holds a drink is closed round the small bottle's body, and would stand open inches off a
    /// straight two-litre's side, so this one is pinched in at the middle to that size (as the ones with a grip moulded in are). The
    /// waist stands <see cref="Taller"/> higher than the small bottle's ribbed half, which is how much taller the whole bottle is: held
    /// there, its mouth comes to the lips, and its cap to the other hand, exactly where the small bottle's do, so the one drinking
    /// animation serves both.
    /// </summary>
    public static class TwoLitreBottleShape
    {
        public static float Scale => PlasticBottleShape.Scale;

        /// <summary>How many times the small (20 oz) bottle it is, each way: the cube root of two litres over 591 ml.</summary>
        public const float TimesTheSmall = 1.5f;

        /// <summary>Its height without its cap, the radius of its body, of the waist the hand goes round, and of its neck.</summary>
        public const float Height = PlasticBottleShape.Height * TimesTheSmall, BodyRadius = PlasticBottleShape.BodyRadius * TimesTheSmall,
            WaistRadius = PlasticBottleShape.BodyRadius, NeckRadius = PlasticBottleShape.NeckRadius;

        /// <summary>How much taller than the small plastic bottle it is: how far lower in the hand its foot hangs.</summary>
        public const float Taller = Height - PlasticBottleShape.Height;

        /// <summary>The waist's straight, from and to.</summary>
        public const float WaistFrom = PlasticBottleShape.RibsFrom + Taller, WaistTo = PlasticBottleShape.RibsTo + Taller;

        /// <summary>How high it is filled: into the shoulders.</summary>
        public const float FilledTo = 0.305f;

        /// <summary>The label's band round the upper body, from and to, and how far round each of its two prints goes (as wide as it is tall).</summary>
        public const float LabelFrom = 0.229f, LabelTo = 0.295f, LabelRadius = PlasticBottleShape.LabelRadius * TimesTheSmall;
        public static float LabelArcDegrees => (LabelTo - LabelFrom) / LabelRadius * Mathf.Rad2Deg;

        /// <summary>The bottle's wall: (radius, height) from the middle of its foot up to its lip.</summary>
        public static readonly Vector2[] Profile =
        {
            // The foot: pushed up in the middle, standing on a ring of feet.
            new Vector2(0.0000f, 0.0090f), new Vector2(0.0160f, 0.0050f), new Vector2(0.0330f, 0.0000f), new Vector2(0.0425f, 0.0060f),
            new Vector2(BodyRadius, 0.0200f),
            // The lower body, and in to the waist.
            new Vector2(BodyRadius, 0.1000f), new Vector2(0.0425f, 0.1160f), new Vector2(0.0360f, 0.1280f), new Vector2(0.0316f, 0.1360f),
            new Vector2(WaistRadius, WaistFrom), new Vector2(WaistRadius, WaistTo),
            // Out again to the upper body, with the label's band on it.
            new Vector2(0.0316f, 0.2100f), new Vector2(0.0370f, 0.2180f), new Vector2(0.0440f, 0.2250f),
            new Vector2(LabelRadius, LabelFrom), new Vector2(LabelRadius, LabelTo),
            // The shoulders up to the neck, its ring, and the lip: the small bottle's, as much higher as this one is taller.
            new Vector2(0.0455f, 0.3010f), new Vector2(0.0390f, 0.3140f), new Vector2(0.0280f, 0.3250f), new Vector2(0.0190f, 0.3300f),
            new Vector2(0.0140f, 0.2120f + Taller), new Vector2(0.0172f, 0.2140f + Taller), new Vector2(0.0172f, 0.2170f + Taller),
            new Vector2(NeckRadius, 0.2190f + Taller), new Vector2(NeckRadius, 0.2360f + Taller), new Vector2(0.0120f, Height), new Vector2(0.0105f, Height),
        };

        /// <summary>The cap on it: the small bottle's, as much higher as this one is taller.</summary>
        public static readonly Vector2[] Cap = Raised(PlasticBottleShape.Cap);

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
