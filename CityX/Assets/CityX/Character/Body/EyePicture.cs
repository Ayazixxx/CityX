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
        private static readonly Dictionary<(string, EyeOutline, Color32, Color32), Material> Made = new Dictionary<(string, EyeOutline, Color32, Color32), Material>();

        private static readonly Dictionary<EyeOutline, Texture2D> Edges = new Dictionary<EyeOutline, Texture2D>();

        private static float[] _pastTheDisc;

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

        /// <summary>The place on a picture that goes <paramref name="reach"/> metres out from the pupil's middle of a place on the eye (EyeOutline).</summary>
        public static Vector2 PlaceOf(Vector2 at, float reach) => Vector2.one * 0.5f + at / (2.0f * reach);

        /// <summary>Where on the picture the black is: in its lower left corner, as far from every eye as there is.</summary>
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
            EyeOutline outline = drawn ? EyeOutline.Of(look.Eyes) : null;   // (the iris is on one picture for them all)
            (string, EyeOutline, Color32, Color32) which = (drawn ? look.DrawnPupil : look.PupilShape, outline, look.EyeWhite, drawn ? default : look.Iris);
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
                eye.Show(drawing.Pixels, look.EyeWhite, outline.PixelsPastTheWhite);
            }
            else
            {
                eye = new EyePicture(IrisPupil.Size, skin);
                eye.ShowIris(look.Iris, look.EyeWhite);
            }
            return Made[which] = eye.Material;
        }

        /// <summary>
        /// Puts <paramref name="pupil"/>, a picture of this one's size that is see-through where the white shows, on an eye whose white is
        /// <paramref name="white"/> and goes as far as <paramref name="past"/> says (EyeOutline.PixelsPast). Off the eye it is see-through as well as
        /// black, which the eyes do not mind and which gives it the eye's shape where the creator shows it on its pad.
        /// </summary>
        public void Show(Color32[] pupil, Color32 white, float[] past)
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                Color32 colour = past[i] <= EdgeUnder ? Color32.Lerp(white, pupil[i], pupil[i].a / 255.0f) : FaceColours.Dark;
                colour.a = (byte)(255.0f * Mathf.Clamp01(0.5f - past[i]));
                _pixels[i] = colour;
            }
            Picture.SetPixels32(_pixels);
            Picture.Apply();
        }

        /// <summary>Puts the iris on a disc of white wide enough for any eye, turned any way.</summary>
        public void ShowIris(Color iris, Color32 white) => Show(IrisPupil.In(iris), white, _pastTheDisc ??= PastADisc(_size));

        private static float[] PastADisc(int size)
        {
            var past = new float[size * size];
            for (int i = 0; i < past.Length; i++)
            {
                past[i] = new Vector2(i % size + 0.5f - size * 0.5f, i / size + 0.5f - size * 0.5f).magnitude - size * 0.5f;
            }
            return past;
        }

        /// <summary>How much wider the picture of an eye's edge is than one on its white.</summary>
        public const float EdgeWider = 1.09f;

        /// <summary>An eye with its edge, all in one colour, for under the pad its pupil is drawn on.</summary>
        public static Texture2D EdgeOf(EyeOutline outline)
        {
            if (Edges.TryGetValue(outline, out Texture2D picture) && picture != null)
            {
                return picture;
            }
            const int Size = PupilDrawing.Size;
            float reach = outline.Reach * EdgeWider, edge = EyeOutline.Edge * Size / (2.0f * reach);
            float[] past = outline.PixelsPast(Size, reach);
            picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "EyeEdge", wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels32(System.Array.ConvertAll(past, off => new Color32(255, 255, 255, (byte)(255.0f * Mathf.Clamp01(0.5f + edge - off)))));
            picture.Apply();
            return Edges[outline] = picture;
        }

        /// <summary>Lets go of one that no head but its own ever wore (the creator's).</summary>
        public void Destroy()
        {
            Object.Destroy(Material);
            Object.Destroy(Picture);
        }
    }
}
