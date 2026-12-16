using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The pupils of the eyes on the body being made: one of Core.Pupils in a colour of the player's choice, or the player's own drawing (UI.PupilPad),
    /// which is on the head as it is drawn. A drawing is kept while another pupil is worn, so going back to it finds it as it was.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        private readonly PupilDrawing _pupil = new PupilDrawing();

        private readonly EyesInMaking _eyes = new EyesInMaking();

        /// <summary>What the pad draws on. Whoever changes it says so: <see cref="ShowThePupil"/>.</summary>
        public PupilDrawing Pupil => _pupil;

        /// <summary>The white of the eye with the drawing on it, as the eyes show it: null until there has been a drawn pupil.</summary>
        public Texture PupilPicture => _eyes.DrawnPicture;

        /// <summary>Gives the eyes one of Core.Pupils.</summary>
        public void SetPupil(string pupil)
        {
            _face.PupilShape = pupil;
            WearTheFace();
        }

        /// <summary>
        /// The colour of the pupil the body has, a cyclops's iris too (owner, 2026-12-15: "yes give the cyclops the color picker too"); null with none
        /// to colour: no eyes, or the player's drawing, which is in the colours it was drawn in.
        /// </summary>
        public Color? PupilColour
        {
            get
            {
                FaceLook face = Face;
                if (HasAnEyeball) return face.Iris;
                return face.Eyes != Eyes.None && !face.HasDrawnPupil ? face.PupilColour : (Color?)null;
            }
        }

        /// <summary>Colours it. Each pupil keeps a colour of its own; the cyclops's iris and the detailed pupil, which is the same iris, share theirs.</summary>
        public void SetPupilColour(Color colour)
        {
            if (HasAnEyeball) _face.Iris = colour;
            else _face.ColourThePupil(colour);
            WearTheEyes();
        }

        /// <summary>The colour of the white of the eyes the body has; null with no premade ones.</summary>
        public Color? EyeWhite => HasEyes ? Face.EyeWhite : (Color?)null;

        public void SetEyeWhite(Color colour)
        {
            _face.EyeWhite = colour;
            WearTheEyes();
        }

        private bool HasAnEyeball => Species == Core.Species.Cyclops;

        /// <summary>The eyeball looks out at the camera's height, wherever the zoom has it; not the tilt, which is for seeing it from above and below.</summary>
        private void KeepTheEyeLookingOut()
        {
            if (HasAnEyeball && Camera != null && EyeBall.On(gameObject) is EyeBall eye)
            {
                Transform stage = Camera.transform.parent;
                eye.LookOutAt(stage != null ? stage.TransformPoint(LevelPlace) : LevelPlace, (RotationPivot != null ? RotationPivot : transform).forward);
            }
        }

        /// <summary>Shows the drawing on the eyes as it is now; <paramref name="finished"/> at the end of a stroke, which keeps it.</summary>
        public void ShowThePupil(bool finished)
        {
            _eyes.Show(_pupil, Face.EyeWhite);
            if (finished)
            {
                _face.DrawnPupil = _pupil.Pack();
            }
        }

        private void WearTheEyes()
        {
            FaceParts.WearEyes(gameObject, _face, OwnEyes());
        }

        /// <summary>What the eyes on this body are drawn in; null on one with no head to put them on.</summary>
        private Material OwnEyes()
        {
            if (HeadRenderer == null)
            {
                return null;
            }
            Material skin = HeadRenderer.sharedMaterial;
            _pupil.Eye = EyeOutline.Of(Face.Eyes);
            return HasAnEyeball ? _eyes.ForTheBall(Face.Iris, skin) : _eyes.For(Face, _pupil, skin);
        }

        private void OnDestroy()
        {
            _eyes.Destroy();
            foreach (MouthShape mouth in _mouths.Values) mouth?.Destroy();
        }
    }
}
