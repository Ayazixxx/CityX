using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The colours a species is before anybody paints it: what the creator opens on and what its eraser brings back. A human is plain white,
    /// as the creator's body always was; a lizard person green with a pale belly; a Plastivore pink plastic; a robot shiny bare metal, its
    /// joints darker; a cyclops red meat under the white of its eye; a Cactarian
    /// cactus green, its spines pale; a Phantom pale all over, its tail a little bluer to its tip; a Beast
    /// dark in its coat and paler where it is bare. None of the others has a face: the player gives it one, as on a human.
    /// </summary>
    public sealed class SpeciesPaint
    {
        public static readonly Color PlastivorePink = new Color(0.95f, 0.45f, 0.72f);
        public static readonly PaintFinish PlastivoreFinish = PaintFinish.Percent(0, 0, 0, plastic: 70);

        private const string LizardResource = "Species/LizardPaint";
        private const string LizardBellyResource = "Species/LizardBelly";
        private const string RobotResource = "Species/RobotPaint";
        private const string CyclopsResource = "Species/CyclopsPaint";
        private const string CactarianResource = "Species/CactarianPaint";
        private const string PhantomResource = "Species/PhantomPaint";
        private const string BeastResource = "Species/BeastPaint";

        /// <summary>The atlas's texels, and their finish (null: plain paint). Shared: never written to.</summary>
        public Color32[] Texels { get; private set; }
        public Color32[] Finish { get; private set; }

        /// <summary>
        /// For a species with a belly of another colour, how far each texel is belly and how far scales (<see cref="BellyAt"/>); null for the rest. The
        /// colours it starts with are mixed by it, and the bucket mixes whatever two are poured by the same (BodyPaint.Belly.cs): so the fade
        /// between them is always as wide as it was.
        /// </summary>
        public ushort[] Belly { get; private set; }
        public Color32 BellyColour { get; private set; }
        public Color32 ScalesColour { get; private set; }

        /// <summary>The tail's underside is marked: a patch apart from the belly.</summary>
        private const int OfTheTail = 0x8000, Whole = 0x7FFF;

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
                    return WithABelly(Saved(LizardResource), LizardBellyResource);
                case Species.Robot:
                    return Saved(RobotResource);
                case Species.Cyclops:
                    return Saved(CyclopsResource);
                case Species.Cactarian:
                    return Saved(CactarianResource);
                case Species.Phantom:
                    return Saved(PhantomResource);
                case Species.Beast:
                    return Saved(BeastResource);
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

        private static SpeciesPaint WithABelly(SpeciesPaint paint, string resource)
        {
            var saved = Resources.Load<TextAsset>(resource);
            if (saved == null)
            {
                return paint;
            }
            var belly = new ushort[paint.Texels.Length];
            using (var zip = new GZipStream(new MemoryStream(saved.bytes), CompressionMode.Decompress))
            using (var all = new MemoryStream())
            {
                zip.CopyTo(all);
                if (all.Length != belly.Length * sizeof(ushort))
                {
                    Debug.LogError($"CityX: {resource} was made for another size of paint (SourceArt/LizardPerson makes it).");
                    return paint;
                }
                System.Buffer.BlockCopy(all.GetBuffer(), 0, belly, 0, (int)all.Length);
            }
            paint.Belly = belly;
            paint.BellyColour = paint.Texels[System.Array.IndexOf(belly, (ushort)Whole)];
            paint.ScalesColour = paint.Texels[System.Array.IndexOf(belly, (ushort)0)];
            return paint;
        }

        /// <summary>How far a texel is belly, 0 to 1, and whether it is the tail's. Only for a species that has one.</summary>
        public float BellyAt(int texel, out bool tail)
        {
            int belly = Belly[texel];
            tail = (belly & OfTheTail) != 0;
            return (belly & Whole) / (float)Whole;
        }

        // Two colours are mixed as light, as the species' own were (game_data.py): as numbers between, the fade would look another width.
        private const int LightSteps = 1 << 14;
        private static readonly float[] Light = new float[256];
        private static readonly byte[] FromLight = new byte[LightSteps + 1];

        static SpeciesPaint()
        {
            for (int i = 0; i < Light.Length; i++) Light[i] = Mathf.GammaToLinearSpace(i / 255.0f);
            for (int i = 0; i < FromLight.Length; i++) FromLight[i] = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(i / (float)LightSteps) * 255.0f);
        }

        /// <summary>The two colours mixed, <paramref name="share"/> of it the second.</summary>
        public static Color32 Mix(Color32 none, Color32 all, float share)
        {
            return new Color32(Mix(none.r, all.r, share), Mix(none.g, all.g, share), Mix(none.b, all.b, share), byte.MaxValue);
        }

        private static byte Mix(byte none, byte all, float share)
        {
            return none == all ? none : FromLight[(int)((Light[none] + (Light[all] - Light[none]) * share) * LightSteps + 0.5f)];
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
