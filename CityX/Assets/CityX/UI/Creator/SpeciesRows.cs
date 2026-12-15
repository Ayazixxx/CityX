using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The SPECIES tab's rows (SpeciesPage): the one the body is framed in gold, as the hairstyles are (HairStyleTiles).</summary>
    public sealed class SpeciesRows : MonoBehaviour
    {
        public CharacterCreator Creator;

        [Tooltip("Each species' row, in Species.All order.")]
        public Image[] Frames;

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
                    Frames[i].color = Species.All[i].Key == species ? CreatorPageKit.TileLit : CreatorPageKit.TileIdle;
                }
            }
        }
    }
}
