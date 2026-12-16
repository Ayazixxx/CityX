using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// Which box is up beside the eyes' page (PupilPanel), the white of the eye's or the pupil's: there is no room for both. A click on an eye's shape
    /// brings up the first, one on a pupil the second, and the two tabs over them either. A cyclops, whose eye is its head, has the pupil's alone.
    /// It wires them itself when it wakes, as FacePartChips does its chips.
    /// </summary>
    public sealed class EyeBoxTabs : MonoBehaviour
    {
        public CharacterCreator Creator;

        [Tooltip("The two tabs, up while there are eyes.")]
        public CanvasGroup Tabs;

        public Image WhiteTab, PupilTab;

        [Tooltip("What is under each.")]
        public CanvasGroup White, Pupil;

        [Tooltip("The eyes' tiles and the pupils'.")]
        public FacePartTiles Eyes, Pupils;

        private bool _pupil;

        /// <summary>Whether the pupil's box is the one that is up.</summary>
        public bool ShowsThePupil => _pupil || (Creator != null && Creator.Species == Species.Cyclops);

        private void Awake()
        {
            WhenPressed(WhiteTab, false);
            WhenPressed(PupilTab, true);
            foreach (Image tile in Eyes.Frames) WhenPressed(tile, false);
            foreach (Image tile in Pupils.Frames) WhenPressed(tile, true);
            Update();
        }

        private void WhenPressed(Image button, bool pupil)
        {
            button.GetComponent<Button>().onClick.AddListener(() => Show(pupil));
        }

        public void Show(bool pupil)
        {
            _pupil = pupil;
            Update();
        }

        private void Update()
        {
            bool pupil = ShowsThePupil;
            CreatorKit.Show(Tabs, Creator != null && Creator.EyeWhite.HasValue);
            CreatorKit.Show(White, !pupil);
            CreatorKit.Show(Pupil, pupil);
            WhiteTab.color = pupil ? CreatorKit.Idle : CreatorControls.Active;
            PupilTab.color = pupil ? CreatorControls.Active : CreatorKit.Idle;
        }
    }
}
