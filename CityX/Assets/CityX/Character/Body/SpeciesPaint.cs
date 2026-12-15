using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The colours a species is before anybody paints it: what the creator opens on and what its eraser brings back. A human is plain white,
    /// as the creator's body always was; a lizard person green with a pale belly; a Plastivore pink plastic; a robot shiny bare metal, its
    /// joints darker; a cyclops red meat under the white of its eye. None of the others has a face: the player gives it one, as on a human.
    /// </summary>
    public sealed class SpeciesPaint
    {
        public static readonly Color PlastivorePink = new Color(0.95f, 0.45f, 0.72f);
        public static readonly PaintFinish PlastivoreFinish = PaintFinish.Percent(0, 0, 0, plastic: 70);

        private const string LizardResource = "Species/LizardPaint";
        private const string RobotResource = "Species/RobotPaint";
        private const string CyclopsResource = "Species/CyclopsPaint";

        /// <summary>The atlas's texels, and their finish (null: plain paint). Shared: never written to.</summary>
        public Color32[] Texels { get; private set; }
        public Color32[] Finish { get; private set; }

        private static readonly Dictionary<string, SpeciesPaint> Made = new Dictionary<string, SpeciesPaint>();

        /// <summary>The paint of <paramref name="species"/>, made the first time it is asked for.</summary>
        public static SpeciesPaint Of(string species)
        {
            species = Species.OrHuman(species);
            if (!Made.TryGetValue(species, out SpeciesPaint paint))
            {
                paint = Make(species);
                Made[species] = paint;
            }
            return paint;
        }

        private static SpeciesPaint Make(string species)
        {
            switch (species)
            {
                case Species.Lizard:
                    return Saved(LizardResource);
                case Species.Robot:
                    return Saved(RobotResource);
                case Species.Cyclops:
                    return Saved(CyclopsResource);
                case Species.Plastivore:
                    return Flat(PlastivorePink, PlastivoreFinish);
                default:
                    return Flat(CharacterCreator.EraseColour, PaintFinish.None);
            }
        }

        /// <summary>Paint made with the species' model, as the creator saves it; plain white should it not be there.</summary>
        private static SpeciesPaint Saved(string resource)
        {
            var saved = Resources.Load<TextAsset>(resource);
            Color32[] finish = null;
            Color32[] texels = saved != null ? BodyPaint.Unpack(saved.bytes, out finish) : null;
            return texels != null ? new SpeciesPaint { Texels = texels, Finish = finish } : Flat(CharacterCreator.EraseColour, PaintFinish.None);
        }

        private static SpeciesPaint Flat(Color colour, PaintFinish finish)
        {
            int count = PaintAtlas.Width * PaintAtlas.Height;
            return new SpeciesPaint { Texels = All(colour, count), Finish = finish.IsNone ? null : All(finish.Texel(), count) };
        }

        private static Color32[] All(Color32 texel, int count)
        {
            var all = new Color32[count];
            System.Array.Fill(all, texel);
            return all;
        }
    }
}
