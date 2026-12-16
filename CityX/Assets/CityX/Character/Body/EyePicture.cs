using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What an eye whose pupil is more than a plain spot is drawn in: one picture over the whole of the white (<see cref="EyeShape.At"/> lays it
    /// there), the player's drawing or the iris (IrisPupil) on the white's colour, and all round it, off the eye, the black its edge is drawn from.
    /// </summary>
    public sealed class EyePicture
    {
        private static readonly Dictionary<(string, Color32, Color32), Material> Made = new Dictionary<(string, Color32, Color32), Material>();

        private readonly int _size;
        private readonly Color32[] _pixels;

        public Texture2D Picture { get; }

        public Material Material { get; }

        public EyePicture(int size, Material skin)
        {
            _size = size;
            _pixels = new Color32[size * size];
            Picture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "EyePicture", wrapMode = TextureWrapMode.Clamp };
            Material = FaceColours.Make(Picture, skin);
        }

        /// <summary>The place on the picture of a place on the eye, metres from its middle: the same way round on both eyes, as whoever stands in front sees it.</summary>
        public static Vector2 PlaceOf(float x, float y) => new Vector2(0.5f - x / (2.0f * EyeShape.Radius), 0.5f + y / (2.0f * EyeShape.Radius));

        /// <summary>Where on the picture the black is: in its corner, as far from the eye as there is.</summary>
        public static readonly Vector2 PlaceOfEdge = Vector2.one * (3.0f / PupilDrawing.Size);

        /// <summary>How far past the white's edge its colour goes on, pixels: under the black edge, so that no black shows inside it.</summary>
        public const float EdgeUnder = 1.5f;

        /// <summary>
        /// The material for the eyes of <paramref name="look"/>, which has a pupil with a picture, lit as the skin <paramref name="skin"/> is. One for
        /// each drawing and each colour, shared by every head that has it and kept, as the plain ones are (FaceColours): a cut-off head may still be
        /// wearing it.
        /// </summary>
        public static Material For(FaceLook look, Material skin)
        {
            bool drawn = look.HasDrawnPupil;
            (string, Color32, Color32) which = (drawn ? look.DrawnPupil : look.PupilShape, look.EyeWhite, drawn ? default : look.Iris);
            if (Made.TryGetValue(which, out Material material) && material != null)
            {
                return material;
            }
            EyePicture eye;
            if (drawn)
            {
                var drawing = new PupilDrawing();
                drawing.Take(look.DrawnPupil);
                eye = new EyePicture(PupilDrawing.Size, skin);
                eye.Show(drawing.Pixels, look.EyeWhite);
            }
            else
            {
                eye = new EyePicture(IrisPupil.Size, skin);
                eye.Show(IrisPupil.In(look.Iris), look.EyeWhite);
            }
            return Made[which] = eye.Material;
        }

        /// <summary>
        /// Puts <paramref name="pupil"/>, a picture of this one's size that is see-through where the white shows, on an eye whose white is
        /// <paramref name="white"/>. Off the eye it is see-through as well as black, which the eyes do not mind and which makes it round where the
        /// creator shows it on its pad.
        /// </summary>
        public void Show(Color32[] pupil, Color32 white)
        {
            float radius = _size * 0.5f;
            for (int y = 0, i = 0; y < _size; y++)
            {
                for (int x = 0; x < _size; x++, i++)
                {
                    float across = x + 0.5f - radius, up = y + 0.5f - radius, off = Mathf.Sqrt(across * across + up * up) - radius;
                    Color32 colour = off <= EdgeUnder ? Color32.Lerp(white, pupil[i], pupil[i].a / 255.0f) : FaceColours.Dark;
                    colour.a = (byte)(255.0f * Mathf.Clamp01(0.5f - off));
                    _pixels[i] = colour;
                }
            }
            Picture.SetPixels32(_pixels);
            Picture.Apply();
        }

        /// <summary>Lets go of one that no head but its own ever wore (the creator's).</summary>
        public void Destroy()
        {
            Object.Destroy(Material);
            Object.Destroy(Picture);
        }
    }
}
