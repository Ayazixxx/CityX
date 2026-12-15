using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The FACE tab's mouths (FacePage): the one the body has framed in gold, as the beards are (BeardTiles), and those its species cannot have greyed.</summary>
    public sealed class MouthTiles : MonoBehaviour
    {
        public CharacterCreator Creator;

        [Tooltip("Each mouth's tile frame, in Mouths.All order.")]
        public Image[] Frames;

        private static readonly Color Away = new Color(1.0f, 1.0f, 1.0f, 0.22f);

        private string _shown;

        private void Update()
        {
            Refresh();
        }

        public void Refresh()
        {
            string mouth = Creator != null ? Creator.Face.Mouth : Mouths.None;
            string species = Creator != null ? Creator.Species : Species.Human;
            if (mouth + species == _shown || Frames == null)
            {
                return;
            }
            _shown = mouth + species;
            for (int i = 0; i < Frames.Length && i < Mouths.All.Length; i++)
            {
                if (Frames[i] == null)
                {
                    continue;
                }
                bool fits = Mouths.All[i].Fits(species);
                Frames[i].color = Mouths.All[i].Key == mouth ? CreatorPageKit.TileLit : CreatorPageKit.TileIdle;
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
