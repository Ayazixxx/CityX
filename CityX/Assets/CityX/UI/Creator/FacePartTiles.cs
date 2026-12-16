using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The FACE tab's eyes, pupils or mouths (FacePage): the one the body has framed in gold, as the beards are (BeardTiles), and those its species cannot have greyed, as the pupils are on a face with no eyes.</summary>
    public sealed class FacePartTiles : MonoBehaviour
    {
        public enum Kind
        {
            Eyes,
            Pupil,
            Mouth,
        }

        public CharacterCreator Creator;

        public Kind Of;

        [Tooltip("Each part's tile frame, in its kind's order.")]
        public Image[] Frames;

        private static readonly Color Away = new Color(1.0f, 1.0f, 1.0f, 0.22f);

        private string _shown, _shownOn;

        public static FacePart[] PartsOf(Kind kind) => kind == Kind.Eyes ? Eyes.All : kind == Kind.Pupil ? Pupils.All : Mouths.All;

        /// <summary>Which of this kind <paramref name="face"/> has; null where it can have none of them.</summary>
        private string WornOn(FaceLook face)
        {
            if (Of == Kind.Pupil) return face.Eyes != Eyes.None ? face.PupilShape : null;
            return Of == Kind.Eyes ? face.Eyes : face.Mouth;
        }

        private void Update()
        {
            Refresh();
        }

        public void Refresh()
        {
            FaceLook face = Creator != null ? Creator.Face : FaceLook.None;
            string worn = WornOn(face);
            string species = Creator != null ? Creator.Species : Species.Human;
            if ((worn == _shown && species == _shownOn) || Frames == null)
            {
                return;
            }
            _shown = worn;
            _shownOn = species;
            FacePart[] parts = PartsOf(Of);
            for (int i = 0; i < Frames.Length && i < parts.Length; i++)
            {
                if (Frames[i] == null)
                {
                    continue;
                }
                bool fits = worn != null && parts[i].Fits(species);
                Frames[i].color = parts[i].Key == worn ? CreatorPageKit.TileLit : CreatorPageKit.TileIdle;
                if (Frames[i].TryGetComponent(out Button button))
                {
                    button.interactable = fits;
                }
                var picture = Frames[i].GetComponentInChildren<RawImage>(true);
                if (picture != null)
                {
                    picture.color = fits ? Color.white : Away;
                }
            }
        }
    }
}
