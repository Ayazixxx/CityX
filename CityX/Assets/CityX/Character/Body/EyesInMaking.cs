using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What the eyes of the creator's body are drawn in: its own, changed as its player draws a pupil or drags a colour, and not what every body with
    /// the same eyes shares (EyePicture.For, FaceColours.For, Iris.For), of which one would be made and kept for every colour on the way.
    /// </summary>
    public sealed class EyesInMaking
    {
        private EyePicture _drawn, _iris;
        private (EyeOutline Eye, Color32 White) _drawnOn;
        private (Color32 White, Color32 Iris) _irisIn;

        private Texture2D _strip, _ballPicture;
        private Material _plain, _ball;
        private Color32 _ballIn;

        /// <summary>The white of the eye with the player's drawing on it; null until there has been a drawn pupil.</summary>
        public Texture DrawnPicture => _drawn?.Picture;

        /// <summary>What to draw the eyes of <paramref name="look"/> in, <paramref name="drawing"/> the player's own pupil as it is now.</summary>
        public Material For(FaceLook look, PupilDrawing drawing, Material skin)
        {
            if (look.HasDrawnPupil)
            {
                _drawn ??= new EyePicture(PupilDrawing.Size, skin);
                if (!_drawnOn.Equals((drawing.Eye, (Color32)look.EyeWhite)))
                {
                    Show(drawing, look.EyeWhite);
                }
                return _drawn.Material;
            }
            if (look.HasPupilPicture)
            {
                (Color32, Color32) wanted = (look.EyeWhite, look.Iris);
                if (_iris == null || !wanted.Equals(_irisIn))
                {
                    _iris ??= new EyePicture(IrisPupil.Size, skin);
                    _iris.ShowIris(look.Iris, look.EyeWhite);
                    _irisIn = wanted;
                }
                return _iris.Material;
            }
            if (_plain == null)
            {
                _strip = FaceColours.MakeStrip();
                _plain = FaceColours.Make(_strip, skin);
            }
            FaceColours.Colour(_strip, look);
            return _plain;
        }

        /// <summary>What to draw the iris of a head that is an eyeball in.</summary>
        public Material ForTheBall(Color iris, Material skin)
        {
            Color32 wanted = iris;
            if (_ball == null || !wanted.Equals(_ballIn))
            {
                if (_ball == null)
                {
                    _ballPicture = Iris.MakePicture();
                    _ball = Iris.Make(_ballPicture, skin);
                }
                Iris.Colour(_ballPicture, iris);
                _ballIn = wanted;
            }
            return _ball;
        }

        /// <summary>The drawing has changed.</summary>
        public void Show(PupilDrawing drawing, Color white)
        {
            if (_drawn != null)
            {
                _drawn.Show(drawing.Pixels, white, drawing.Eye.PixelsPastTheWhite);
                _drawnOn = (drawing.Eye, white);
            }
        }

        public void Destroy()
        {
            _drawn?.Destroy();
            _iris?.Destroy();
            Object.Destroy(_plain);
            Object.Destroy(_strip);
            Object.Destroy(_ball);
            Object.Destroy(_ballPicture);
        }
    }
}
