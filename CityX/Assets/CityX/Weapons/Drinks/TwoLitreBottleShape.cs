using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE SHAPE OF A TWO-LITRE PLASTIC BOTTLE (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10, with a picture of one: "make
    /// a phizz 2 liter plastic bottle version"): a real one's metres, turned round its axis, standing on its foot at the origin, drawn
    /// as much bigger than life as the small bottles are (their Scale), so it is to them what a two-litre is to a half. A footed base,
    /// a wide lower body, the label's band round its upper body, long shoulders to the same neck, ring and screw cap as the small one.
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

        /// <summary>Its height without its cap, the radius of its body, of the waist the hand goes round, and of its neck.</summary>
        public const float Height = 0.317f, BodyRadius = 0.0520f, WaistRadius = PlasticBottleShape.BodyRadius, NeckRadius = PlasticBottleShape.NeckRadius;

        /// <summary>How much taller than the small plastic bottle it is: how far lower in the hand its foot hangs.</summary>
        public const float Taller = Height - PlasticBottleShape.Height;

        /// <summary>The waist's straight, from and to.</summary>
        public const float WaistFrom = 0.022f + Taller, WaistTo = 0.086f + Taller;

        /// <summary>How high it is filled: into the shoulders.</summary>
        public const float FilledTo = 0.268f;

        /// <summary>The label's band round the upper body, from and to, and how far round each of its two prints goes (as wide as it is tall).</summary>
        public const float LabelFrom = 0.190f, LabelTo = 0.250f, LabelRadius = 0.0528f;
        public static float LabelArcDegrees => (LabelTo - LabelFrom) / LabelRadius * Mathf.Rad2Deg;

        /// <summary>The bottle's wall: (radius, height) from the middle of its foot up to its lip.</summary>
        public static readonly Vector2[] Profile =
        {
            // The foot: pushed up in the middle, standing on a ring of feet.
            new Vector2(0.0000f, 0.0090f), new Vector2(0.0180f, 0.0050f), new Vector2(0.0380f, 0.0000f), new Vector2(0.0490f, 0.0060f),
            new Vector2(BodyRadius, 0.0200f),
            // The lower body, and in to the waist.
            new Vector2(BodyRadius, 0.0600f), new Vector2(0.0490f, 0.0760f), new Vector2(0.0390f, 0.0900f), new Vector2(0.0318f, 0.0980f),
            new Vector2(WaistRadius, WaistFrom), new Vector2(WaistRadius, WaistTo),
            // Out again to the upper body, with the label's band on it.
            new Vector2(0.0318f, 0.1720f), new Vector2(0.0400f, 0.1790f), new Vector2(0.0495f, 0.1860f),
            new Vector2(LabelRadius, LabelFrom), new Vector2(LabelRadius, LabelTo),
            // The shoulders up to the neck, its ring, and the lip.
            new Vector2(0.0510f, 0.2560f), new Vector2(0.0430f, 0.2700f), new Vector2(0.0300f, 0.2820f), new Vector2(0.0190f, 0.2890f),
            new Vector2(0.0140f, 0.2910f), new Vector2(0.0172f, 0.2930f), new Vector2(0.0172f, 0.2960f), new Vector2(NeckRadius, 0.2980f),
            new Vector2(NeckRadius, 0.3150f), new Vector2(0.0120f, Height), new Vector2(0.0105f, Height),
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
