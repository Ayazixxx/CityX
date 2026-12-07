using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE BOW'S AND THE CROSSBOW'S NUMBERS (docs/ARCHERY.md, with what other games do). The owner's shape (2026-10-28): the bow is aimed with
    /// right-click, drawn with left-click held and loosed when it is let go, flying further the longer it was drawn; the crossbow is aimed the
    /// same, fires a loaded bolt at once at full power, and reloads slowly because it hits hard. THE BOW AS OVERWATCH'S HANZO DRAWS IT (owner,
    /// 2026-12-06: "it feels really crappy right now ... make it feel like hanzo from overwatch or like red dead bows"): the arrow is on the
    /// string before the click (fetched by itself after every shot), so the draw is the pull and nothing else, full in three quarters of a
    /// second; and the arrow is a REAL THING from the string on, fast and falling, that takes its time to arrive and hurts what it lands in
    /// when it lands (it was a hit decided at the click, with the arrow shown catching up). Over its flat range it is loosed to come down on
    /// what the crosshair is on; past it, it falls short. A crossbow's bolt is still a gun's shot: instant over its range, falling past it.
    /// </summary>
    public static class ArcheryRules
    {
        // --- the bow ---

        /// <summary>How long the bow takes to draw fully, seconds.</summary>
        public const float FullDrawSeconds = 0.75f;

        /// <summary>After a loose the archer fetches the next arrow to the string by himself: no draw starts sooner, seconds (Hanzo's half second).</summary>
        public const float RenockSeconds = PlayerLocomotion.BowRenockSeconds;

        /// <summary>The least draw a loose has (a tap): a weak lob, never nothing.</summary>
        public const float MinDraw = 0.15f;

        /// <summary>
        /// How far an arrow comes down on what the crosshair is on, at a tap and at full draw, metres: it is loosed tilted up by what it will
        /// fall on the way (a hand's breadth of arc), so over this range the crosshair is where it lands. Past it, it is loosed as for this
        /// range and falls short.
        /// </summary>
        public const float TapFlatRange = 12.0f;

        public const float FullFlatRange = 60.0f;

        /// <summary>Its damage at a tap and at full draw, before Firearm Damage (an AK round is 34, a pistol's 20).</summary>
        public const float TapDamage = 18.0f;

        public const float FullDamage = 55.0f;

        /// <summary>
        /// How fast an arrow leaves the string, m/s, at a tap and at full draw: Hanzo's 25 and 110, at the game's 1.3x. A full arrow crosses
        /// twenty metres in a seventh of a second: near enough at once, and still something to lead a runner with.
        /// </summary>
        public const float TapSpeed = 32.0f;

        public const float FullSpeed = 140.0f;


        // --- the crossbow ---

        public const float BoltDamage = 90.0f;

        public const float BoltFlatRange = 80.0f;

        public const float BoltFallSpeed = 65.0f;

        /// <summary>Spanning the crossbow and laying a bolt, seconds (Minecraft's 1.25, Hunt: Showdown's 5.3; "kind of long because crossbow does big damage").</summary>
        public const float CrossbowReloadSeconds = 2.5f;

        // --- arrows and bolts in flight ---

        /// <summary>How fast a crossbow's bolt is SEEN to cross its flat range, m/s (its hit is instant, a gun's; the bolt catches up in under half a second).</summary>
        public const float VisibleSpeed = 180.0f;

        public const float Gravity = 9.81f;

        /// <summary>A falling arrow is gone after this long in the air, seconds.</summary>
        public const float FallSeconds = 6.0f;

        /// <summary>Where it lands it stays this long, seconds, in the world and in someone.</summary>
        public const float WorldStickSeconds = 20.0f;

        public const float CharacterStickSeconds = 8.0f;

        /// <summary>How deep the head goes into what it hit, metres.</summary>
        public const float EmbedMetres = 0.22f;

        /// <summary>
        /// An arrow from its nock to its point, metres (the model runs up +Z from its nock; ArcheryBuilder draws it this long): the bow's draw
        /// (PlayerLocomotion.BowDrawLength) and its head past the fist. A crossbow's bolt is shorter.
        /// </summary>
        public const float ArrowLength = 0.95f;

        public const float BoltLength = 0.78f;

        /// <summary>An arrow's sweep radius in flight, metres.</summary>
        public const float Radius = 0.03f;

        /// <summary>The bow's flat range, damage and the speed its arrow leaves at for a draw of <paramref name="draw"/> (DrawnProfile.Bow).</summary>
        public static float FlatRangeFor(float draw) => DrawnProfile.Bow.FlatRangeFor(draw);

        public static float DamageFor(float draw) => DrawnProfile.Bow.DamageFor(draw);

        public static float SpeedFor(float draw) => DrawnProfile.Bow.SpeedFor(draw);

        public static float Clamp(float draw) => DrawnProfile.Bow.Clamp(draw);
    }
}
