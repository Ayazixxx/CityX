using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// AN NPC'S HAIR, ROLLED (docs/HOBO.md, "Random hair"): one of a few hairstyles, a colour somewhere along a gradient, or both, picked by his
    /// persona, so every machine gives him the same. For any NPC with a CharacterHair (owner, 2026-12-02: "we are making theses sytems to be
    /// reused"): a list left empty keeps what his look has. The beard takes the hair's colour, as it always does.
    /// </summary>
    [RequireComponent(typeof(NpcPersona))]
    public sealed class RandomHair : MonoBehaviour
    {
        [Tooltip("The hairstyles he may have, each as likely; empty for his look's own.")]
        public string[] Styles = new string[0];

        [Tooltip("The gradient his hair colour is picked from, its colours evenly spaced along it; empty for his look's own.")]
        public Color[] Colours = new Color[0];

        [Tooltip("What is painted on his skin in the hair's colour (eyebrows), dyed with it; none to leave the paint alone.")]
        public HairPaint Painted;

        /// <summary>
        /// How many shades a gradient is picked from, both its ends among them: steps too small to tell apart, and few enough that the NPCs of a
        /// shade can share a dyed skin (HairPaint).
        /// </summary>
        public const int Shades = 33;

        private NpcPersona _persona;

        private void Awake()
        {
            _persona = GetComponent<NpcPersona>();
            _persona.SettledNow += Grow;
            if (_persona.Settled)
            {
                Grow(_persona);
            }
        }

        private void OnDestroy()
        {
            if (_persona != null)
            {
                _persona.SettledNow -= Grow;
            }
        }

        /// <summary>The hairstyle for <paramref name="seed"/>, each as likely; null to keep his look's own.</summary>
        public static string StyleFor(string[] styles, int seed) =>
            styles == null || styles.Length == 0 ? null : styles[NpcPersona.Pick(seed, NpcPersona.HairSalt, styles.Length)];

        /// <summary>The hair colour for <paramref name="seed"/>, anywhere along the gradient as likely; null to keep his look's own.</summary>
        public static Color? ColourFor(Color[] colours, int seed) =>
            colours == null || colours.Length == 0
                ? (Color?)null
                : Along(colours, NpcPersona.Pick(seed, NpcPersona.HairColourSalt, Shades) / (Shades - 1.0f));

        /// <summary>The colour <paramref name="share"/> (0 to 1) of the way along evenly spaced <paramref name="colours"/>.</summary>
        public static Color Along(Color[] colours, float share)
        {
            float at = Mathf.Clamp01(share) * (colours.Length - 1);
            int from = Mathf.Min((int)at, colours.Length - 1);
            return Color.Lerp(colours[from], colours[Mathf.Min(from + 1, colours.Length - 1)], at - from);
        }

        private void Grow(NpcPersona persona)
        {
            persona.SettledNow -= Grow;
            var hair = GetComponentInChildren<CharacterHair>();
            if (hair == null)
            {
                return;
            }
            string style = StyleFor(Styles, persona.Seed);
            if (style != null)
            {
                hair.SetStyle(style);
            }
            Color? colour = ColourFor(Colours, persona.Seed);
            if (colour.HasValue)
            {
                hair.SetColour(colour.Value);
                if (Painted != null)
                {
                    Painted.Dye(gameObject, colour.Value);
                }
            }
        }
    }
}
