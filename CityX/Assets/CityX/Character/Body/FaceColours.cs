using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a face's premade parts are drawn in: one material for all of them, whose picture is a strip with a spot for each thing that has a
    /// colour of its own, so a character's teeth, eyes and the rest of them need no material each. One material for each set of colours, shared by
    /// every head that has them.
    /// </summary>
    public static class FaceColours
    {
        /// <summary>What has a colour of its own, in the numbers the parts' files use (SourceArt/Mouths/kit.py).</summary>
        public enum Part
        {
            Inside,
            Teeth,
            EyeWhite,
            Pupil,
        }

        private const int Parts = 4;

        /// <summary>The inside of a mouth and the edge round an eye: next to black, so no light finds anything in it.</summary>
        private static readonly Color32 Dark = new Color32(8, 5, 5, 255);

        private static readonly Dictionary<(Color32, Color32, Color32), Material> Made = new Dictionary<(Color32, Color32, Color32), Material>();

        /// <summary>Where <paramref name="part"/>'s colour is on the strip.</summary>
        public static Vector2 PlaceOf(Part part) => new Vector2(((int)part + 0.5f) / Parts, 0.5f);

        /// <summary>The material for a face's parts in <paramref name="look"/>'s colours, lit as the skin <paramref name="skin"/> is.</summary>
        public static Material For(FaceLook look, Material skin)
        {
            (Color32 Teeth, Color32 White, Color32 Pupil) colours = (look.Teeth, look.EyeWhite, look.Pupil);
            if (Made.TryGetValue(colours, out Material material) && material != null)
            {
                return material;
            }
            var strip = new Texture2D(Parts, 1, TextureFormat.RGBA32, false) { name = "FaceColours", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            strip.SetPixels32(new[] { Dark, colours.Teeth, colours.White, colours.Pupil });
            strip.Apply(false, true);
            material = new Material(skin) { name = "FaceParts", mainTexture = strip };
            PaintFinish.Wear(material, null);
            material.DisableKeyword(SpeciesBody.ScalesKeyword);
            foreach (string colour in new[] { "_BaseColor", "_Color" })
            {
                if (material.HasProperty(colour)) material.SetColor(colour, Color.white);
            }
            Made[colours] = material;
            return material;
        }
    }
}
