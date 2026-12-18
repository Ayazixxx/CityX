using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The creator's tabs along the top of its panel, SPECIES, PAINT, HAIR and FACE (docs/CHARACTER_CREATOR.md), one page showing at a time; ReDraw
    /// has no SPECIES, as what somebody is was settled when they were made. A page
    /// is hidden by its CanvasGroup rather than switched off, so everything on it has woken and wired itself (ButtonAction, the pickers)
    /// whichever page is up. The body is painted only on the PAINT tab: on the others a drag on it turns it, as a drag beside it does.
    /// </summary>
    public sealed class CreatorTabs : MonoBehaviour
    {
        public const int Paint = 0, Hair = 1, Face = 2, Species = 3;

        public CharacterCreator Creator;

        [Tooltip("The tab that is up when the creator wakes: SPECIES where there is one.")]
        public int First = Paint;

        [Tooltip("Each tab's page, by the numbers above.")]
        public CanvasGroup[] Pages;

        [Tooltip("Each tab's caption and the line under the one that is up.")]
        public Text[] Labels;

        public Image[] Underlines;

        private static readonly Color Lit = CreatorKit.Gold;
        private static readonly Color Unlit = CreatorKit.Hint;

        /// <summary>The tab that is up.</summary>
        public int Current { get; private set; }

        private void Awake()
        {
            Show(First);
        }

        private void OnEnable()
        {
            if (Creator != null) Creator.PartClicked += ShowThePageOf;
        }

        private void OnDisable()
        {
            if (Creator != null) Creator.PartClicked -= ShowThePageOf;
        }

        /// <summary>A part of the face clicked on the body: the FACE tab with that part's page.</summary>
        private void ShowThePageOf(CharacterCreator.Part part)
        {
            Show(Face);
            GetComponentInChildren<FacePartChips>(true).ShowThePageOf(part);
        }

        /// <summary>
        /// A tab pressed: put up, and the HAIR tab has the body look itself over (LookAtHands; owner, 2026-11-27: "make it so it plays that
        /// animation when you press the hair tab not the hairstyles"), only while it stands in its idle: held still in the T-pose it stays so
        /// (owner, 2026-12-18: "make it so if you press hair when in t pose then it doesnt do the looking at hands animation").
        /// </summary>
        public void Press(int index)
        {
            Show(index);
            if (index == Hair && Creator != null && Creator.TryGetComponent(out CreatorLife life) && life.Alive)
            {
                life.LookAtItsHands();
            }
        }

        /// <summary>Puts the tab <paramref name="index"/> up and its page on show.</summary>
        public void Show(int index)
        {
            if (Pages == null || index < 0 || index >= Pages.Length)
            {
                return;
            }
            Current = index;
            for (int i = 0; i < Pages.Length; i++)
            {
                bool up = i == index;
                if (Pages[i] != null)
                {
                    Pages[i].alpha = up ? 1.0f : 0.0f;
                    Pages[i].interactable = up;
                    Pages[i].blocksRaycasts = up;
                }
                if (Labels != null && i < Labels.Length && Labels[i] != null)
                {
                    Labels[i].color = up ? Lit : Unlit;
                }
                if (Underlines != null && i < Underlines.Length && Underlines[i] != null)
                {
                    Underlines[i].enabled = up;
                }
            }
            if (Creator != null)
            {
                Creator.PaintEnabled = index == Paint;
            }
        }
    }
}
