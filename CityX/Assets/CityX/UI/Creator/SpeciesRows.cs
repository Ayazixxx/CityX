using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The SPECIES tab's rows (SpeciesPage): the one the body is framed in gold, as the hairstyles are (HairStyleTiles), and what it is good and bad
    /// at (SpeciesTraits) beside them, with no panel for one that has nothing of its own.
    /// </summary>
    public sealed class SpeciesRows : MonoBehaviour
    {
        public CharacterCreator Creator;

        [Tooltip("Each species' row, in Species.All order.")]
        public Image[] Frames;

        [Tooltip("The name and the lines of the panel beside the rows.")]
        public Text TraitsName, Traits;

        private string _shown;

        private void Update()
        {
            Refresh();
        }

        public void Refresh()
        {
            string species = Creator != null ? Creator.Species : Species.Human;
            if (species == _shown || Frames == null)
            {
                return;
            }
            _shown = species;
            for (int i = 0; i < Frames.Length && i < Species.All.Length; i++)
            {
                if (Frames[i] != null && Species.All[i].Playable)
                {
                    bool chosen = Species.All[i].Key == species;
                    Frames[i].color = chosen ? CreatorPageKit.TileLit : CreatorPageKit.TileIdle;
                    if (chosen) ShowTraits(Species.All[i]);
                }
            }
        }

        private void ShowTraits(Species.Entry species)
        {
            if (Traits == null || TraitsName == null)
            {
                return;
            }
            string[] lines = SpeciesTraits.Lines(species.Key);
            Traits.transform.parent.gameObject.SetActive(lines.Length > 0);
            TraitsName.text = species.Label;
            Traits.text = string.Join("\n", lines);
        }
    }
}
