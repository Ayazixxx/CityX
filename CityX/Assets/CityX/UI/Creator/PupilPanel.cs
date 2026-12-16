using CityX.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The box beside the eyes' page, right of the tool column as the paint's FINISH is: for the white of the eyes its colour (EyeWhiteControls), or, at
    /// the other of its two tabs (EyeBoxTabs), what the pupil that is worn has. For the player's own that is where it is drawn (PupilPad): the white of the
    /// eye with the drawing on it, its eraser, undo, redo and clear, the brush's size, and its colour (PupilColours). For the others it is the pupil's colour
    /// (PupilColourControls). On the page, so it goes with it; for the title screen's creator and ReDraw's alike.
    /// </summary>
    public static class PupilPanel
    {
        /// <summary>Level with the kinds' chips.</summary>
        private const float TabsY = FacePage.ChipRowY;

        private const float TabWidth = (CreatorKit.SidePanelWidth - TabGap) * 0.5f, TabGap = 2.0f;

        /// <summary>The boxes' top, right under the tabs.</summary>
        private const float TopY = TabsY - FacePage.ChipHeight * 0.5f - TabGap;

        private const float TitleY = -15.0f, Height = 446.0f, PadSize = 178.0f, EdgeSize = PadSize * EyePicture.EdgeWider, PadY = -124.0f;

        private const float ButtonsY = -236.0f, ButtonPitch = 49.0f;

        private const float SizeY = -262.0f, PickerY = -276.0f, HintY = -429.0f;

        private const float ColourHeight = 174.0f, ColourPickerY = -30.0f;

        /// <summary>A picker's square, and how far under its top are the middles of the square, the hue strip and the colour's code.</summary>
        private const float SquareSize = 96.0f, SquareY = -48.0f, HueY = -110.0f, CodeY = -129.0f;

        private const float SwatchPitch = 24.0f, SwatchSize = 22.0f;

        private const int SwatchesPerRow = 4;

        public const string Hint = "It is on both eyes as you draw.\nA click in the middle is a round pupil.";

        /// <param name="eyes">The tiles that bring up the white's box.</param>
        /// <param name="pupils">Those that bring up the pupil's.</param>
        public static void Build(Transform page, CharacterCreator creator, FacePartTiles eyes, FacePartTiles pupils)
        {
            var tabs = page.gameObject.AddComponent<EyeBoxTabs>();
            (tabs.Creator, tabs.Eyes, tabs.Pupils) = (creator, eyes, pupils);
            tabs.Tabs = MakeSide(page, "EyeBoxTabs");
            tabs.WhiteTab = MakeTab(tabs.Tabs.transform, "EyeWhiteTab", "EYE", -1);
            tabs.PupilTab = MakeTab(tabs.Tabs.transform, "PupilTab", "PUPIL", 1);
            tabs.White = MakeSide(page, "EyeWhiteSide");
            tabs.Pupil = MakeSide(page, "PupilSide");
            CreatorKit.Show(tabs.Tabs, false);
            CreatorKit.Show(tabs.Pupil, false);

            MakeColourBox<EyeWhiteControls>(tabs.White.transform, "EyeWhite", "WHITE OF THE EYE", creator);
            MakeColourBox<PupilColourControls>(tabs.Pupil.transform, "PupilColour", "PUPIL COLOUR", creator);
            BuildPad(tabs.Pupil.transform, creator);
        }

        /// <summary>The whole page's size, so that what is on it is put as if it were on the page.</summary>
        private static CanvasGroup MakeSide(Transform page, string name)
        {
            var side = new GameObject(name, typeof(RectTransform));
            side.transform.SetParent(page, false);
            UiKit.Stretch((RectTransform)side.transform);
            return side.AddComponent<CanvasGroup>();
        }

        private static Image MakeTab(Transform row, string name, string label, int side)
        {
            RectTransform place = CreatorKit.MakeSidePanel(row, name, TabsY + FacePage.ChipHeight * 0.5f, FacePage.ChipHeight);
            place.sizeDelta = new Vector2(TabWidth, FacePage.ChipHeight);
            place.anchoredPosition += new Vector2(side > 0 ? TabWidth + TabGap : 0.0f, 0.0f);
            Image face = place.GetComponent<Image>();
            place.gameObject.AddComponent<Button>().targetGraphic = face;
            CreatorKit.Caption(place, label, 11, CreatorKit.Paper);
            return face;
        }

        private static void MakeColourBox<T>(Transform side, string name, string title, CharacterCreator creator) where T : PartColourControls
        {
            CanvasGroup card = MakeCard(side, name + "Panel", title, ColourHeight);
            T colour = MakePicker<T>(card.transform, name, ColourPickerY);
            colour.Creator = creator;
            colour.Card = card;
        }

        private static void BuildPad(Transform side, CharacterCreator creator)
        {
            CanvasGroup card = MakeCard(side, "PupilPanel", "DRAW YOUR PUPIL", Height);
            Transform panel = card.transform;

            RawImage edge = CreatorPageKit.MakeRect<RawImage>(panel, "PupilEdge", new Vector2(0.0f, PadY), new Vector2(EdgeSize, EdgeSize));
            edge.color = FaceColours.Dark;
            edge.raycastTarget = false;
            edge.gameObject.AddComponent<RectMask2D>();   // (the brush's ring is bigger than the pad at its largest)
            RawImage picture = CreatorPageKit.MakeRect<RawImage>(edge.transform, "PupilPad", new Vector2(0.0f, -EdgeSize * 0.5f), new Vector2(PadSize, PadSize));
            PupilPad pad = picture.gameObject.AddComponent<PupilPad>();
            pad.Edge = edge;
            pad.Creator = creator;
            pad.Panel = card;
            pad.Ring = CreatorPageKit.MakeRect<PadRing>(picture.transform, "Brush", Vector2.zero, Vector2.zero);
            pad.Ring.rectTransform.anchorMin = pad.Ring.rectTransform.anchorMax = Vector2.zero;
            pad.Ring.raycastTarget = false;

            Image MakeTool(int place, string name, string label, PupilPad.Tool tool)
            {
                Image button = CreatorKit.MakeButton(panel, name, label, CreatorKit.Paper, new Vector2((place - 1.5f) * ButtonPitch, ButtonsY),
                    new Vector2(ButtonPitch - 3.0f, 24.0f), ButtonAction.Kind.CreatorPupilPad, creator, value: (int)tool, fontSize: 10);
                button.GetComponent<ButtonAction>().Pad = pad;
                return button;
            }
            pad.EraserButton = MakeTool(0, "PupilEraserButton", "ERASER", PupilPad.Tool.Eraser);
            pad.UndoButton = MakeTool(1, "PupilUndoButton", "UNDO", PupilPad.Tool.Undo).GetComponent<Button>();
            pad.RedoButton = MakeTool(2, "PupilRedoButton", "REDO", PupilPad.Tool.Redo).GetComponent<Button>();
            MakeTool(3, "PupilClearButton", "CLEAR", PupilPad.Tool.Clear);

            pad.Brush = CreatorKit.MakeSliderRow(panel, "PupilBrush", CreatorKit.SizeLabel(PupilPad.UsualBrush), SizeY, PupilPad.FinestBrush, PupilPad.BroadestBrush,
                PupilPad.UsualBrush, out pad.BrushLabel);

            PupilColours colours = MakePicker<PupilColours>(panel, "Pupil", PickerY);
            colours.Pad = pad;
            colours.Refresh();

            CreatorKit.MakeLabel(panel, "PupilHint", Hint, 10, CreatorKit.Hint, new Vector2(0.0f, HintY), 28.0f);
        }

        /// <summary>One of the boxes, hidden until what is on it has it up.</summary>
        private static CanvasGroup MakeCard(Transform page, string name, string title, float height)
        {
            RectTransform panel = CreatorKit.MakeSidePanel(page, name, TopY, height);
            CanvasGroup card = panel.gameObject.AddComponent<CanvasGroup>();
            CreatorKit.Show(card, false);
            CreatorKit.MakeLabel(card.transform, name + "Label", title, 13, CreatorKit.Gold, new Vector2(0.0f, TitleY), 18.0f);
            return card;
        }

        /// <summary>A colour square, swatches beside it, and the hue strip and the colour's code under them, from <paramref name="topY"/> down.</summary>
        private static T MakePicker<T>(Transform panel, string name, float topY) where T : SquarePicker
        {
            const float Left = -CreatorKit.SidePanelWidth * 0.5f + 8.0f, Across = CreatorKit.SidePanelWidth - 16.0f;
            RawImage square = CreatorKit.MakeSquare(panel, name + "SVSquare", new Vector2(Left + SquareSize * 0.5f, topY + SquareY), SquareSize);
            T colours = square.gameObject.AddComponent<T>();
            CreatorKit.AddColourMarker(square, colours);
            for (int i = 0; i < CreatorKit.Palette.Length; i++)
            {
                var at = new Vector2(Left + Across - SwatchSize * 0.5f - (SwatchesPerRow - 1 - i % SwatchesPerRow) * SwatchPitch,
                    topY + SquareY + (SquareSize - SwatchSize) * 0.5f - (i / SwatchesPerRow) * SwatchPitch);
                CreatorPageKit.MakeSwatchButton(panel, $"{name}Swatch{i}", at, SwatchSize, CreatorKit.Palette[i], colours);
            }
            colours.Hue = CreatorKit.MakeHueSlider(panel, name + "HueSlider", new Vector2(0.0f, topY + HueY), Across);
            colours.Preview = CreatorKit.MakeColourCode(panel, name + "Code", new Vector2(0.0f, topY + CodeY), new Vector2(Across, 16.0f), colours);
            return colours;
        }
    }
}
