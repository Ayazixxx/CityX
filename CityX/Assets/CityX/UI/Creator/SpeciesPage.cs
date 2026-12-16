using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The creator's SPECIES tab (docs/CHARACTER_CREATOR.md; owner, 2026-12-15: "make the species select in the creator with the lizard people,
    /// humans, and plastivores. leave the rest as coming soon"): a row for each species, the body beside it changing as one is pressed. The one it
    /// is, is framed in gold (SpeciesRows); one still to come is greyed, says so, and is no button.
    /// </summary>
    public static class SpeciesPage
    {
        private const float LabelY = -96.0f, FirstRowY = -128.0f, RowPitch = 44.0f, RowWidth = 204.0f, RowHeight = 38.0f;

        private static readonly Color StillToCome = new Color(0.27f, 0.28f, 0.31f, 1.0f), StillToComeName = new Color(0.62f, 0.64f, 0.68f, 1.0f);

        public const string ComingSoon = "COMING SOON";

        /// <summary>Beside the column, level with the first row: what the species chosen is good (+) and bad (-) at.</summary>
        private const float TraitsPanelY = -109.0f, TraitsPanelWidth = 284.0f, TraitsPanelHeight = 100.0f, TraitsMargin = 12.0f, TraitsNameHeight = 34.0f;

        /// <summary>The page's contents, under <paramref name="page"/>.</summary>
        public static SpeciesRows Build(Transform page, CharacterCreator creator)
        {
            CreatorKit.MakeLabel(page, "SpeciesLabel", "SPECIES", 13, CreatorKit.Paper, new Vector2(0.0f, LabelY), 18.0f);
            var frames = new Image[Species.All.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = MakeRow(page, i, Species.All[i], creator);
            }
            CreatorPageKit.MakeTurnHint(page, "SpeciesHintLabel");
            SpeciesRows rows = page.gameObject.AddComponent<SpeciesRows>();
            rows.Creator = creator;
            rows.Frames = frames;
            MakeTraits(page, rows);
            return rows;
        }

        private static void MakeTraits(Transform page, SpeciesRows rows)
        {
            RectTransform panel = CreatorKit.MakeSidePanel(page, "SpeciesTraitsPanel", TraitsPanelY, TraitsPanelHeight);
            panel.sizeDelta = new Vector2(TraitsPanelWidth, TraitsPanelHeight);
            panel.GetComponent<Image>().color = CreatorPageKit.TileIdle;
            SwitchedOff(panel.gameObject);
            rows.TraitsName = CreatorKit.MakeLabel(panel.transform, "SpeciesTraitsName", string.Empty, 14, CreatorKit.Gold, new Vector2(0.0f, -TraitsNameHeight * 0.5f), 18.0f);
            float height = TraitsPanelHeight - TraitsNameHeight;
            rows.Traits = CreatorKit.MakeLabel(panel.transform, "SpeciesTraitsText", string.Empty, 14, CreatorKit.Paper,
                new Vector2(0.0f, -TraitsNameHeight - height * 0.5f), height);
            rows.Traits.rectTransform.sizeDelta = new Vector2(TraitsPanelWidth - TraitsMargin * 2.0f, height);
            rows.Traits.alignment = TextAnchor.UpperLeft;
            rows.Traits.lineSpacing = 1.1f;
            panel.gameObject.SetActive(false);
        }

        /// <summary>A control that is switched off, not a plain picture: the belt's creator clears the plates behind those (ClearTheColumn).</summary>
        private static void SwitchedOff(GameObject plate)
        {
            Selectable off = plate.AddComponent<Selectable>();
            off.transition = Selectable.Transition.None;
            off.interactable = false;
        }

        private static Image MakeRow(Transform page, int index, Species.Entry species, CharacterCreator creator)
        {
            Image frame = CreatorPageKit.MakeRect<Image>(page, "Species_" + species.Key, new Vector2(0.0f, FirstRowY - index * RowPitch),
                new Vector2(RowWidth, RowHeight));
            if (!species.Playable)
            {
                frame.color = StillToCome;
                SwitchedOff(frame.gameObject);
                CreatorKit.Caption(frame.transform, $"{species.Label}\n<size=10>{ComingSoon}</size>", 13, StillToComeName);
                return frame;
            }
            frame.color = CreatorPageKit.TileIdle;
            Button button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            ColorBlock colours = button.colors;
            colours.highlightedColor = CreatorKit.Paper;
            colours.pressedColor = CreatorKit.Gold;
            button.colors = colours;
            var wiring = frame.gameObject.AddComponent<ButtonAction>();
            wiring.Action = ButtonAction.Kind.CreatorSpecies;
            wiring.Creator = creator;
            wiring.Value = index;
            CreatorKit.Caption(frame.transform, species.Label, 14, CreatorKit.Paper);
            return frame;
        }
    }
}
