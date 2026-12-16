using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The creator's FACE tab (docs/CHARACTER_CREATOR.md): premade face parts for anybody who would rather not draw a face. A chip for each
    /// kind of part (FacePartCatalog: eyes, brows, mouth, nose, extras) and, under the lit chip, that kind's parts as pictures, laid out and
    /// scrolled like the hairstyles (CreatorPageKit). The eyes (Core.Eyes), the mouths (Core.Mouths) and the noses (Core.Noses) are worn at a click, and the eyes' page has
    /// their pupils (Core.Pupils); the white of the eye is coloured and the pupil coloured or drawn in a box beside the page (PupilPanel), and
    /// each page puts its part where it is wanted, on the head itself (FacePlacing); a kind with none yet says so, and the page says where a face is
    /// drawn until then. Last, BEARD: the beards (CharacterHair.ValidBeards), worn at a click in the hair's colour (owner, 2026-11-22: "try making a few basic
    /// beard styles and put them into the editor"). Canvas units from the top of the creator's panel, under its tabs; for the title screen's
    /// creator and ReDraw's alike.
    /// </summary>
    public static class FacePage
    {
        /// <summary>The chips share the tile window's width, so a kind added to the catalog still fits the row.</summary>
        public const float ChipRowY = -96.0f, ChipHeight = 24.0f, ChipGap = 2.0f;

        public const float GridTopY = -122.0f;

        public const string BeardChipLabel = "BEARD";

        /// <summary>Six chips share the row: their names at a size "EXTRAS" and "MOUTH" still fit a chip at.</summary>
        private const int ChipLabelSize = 8;

        public const string BeardNote = "Worn in the hair's colour: change it on the HAIR tab.";

        /// <summary>The kinds whose parts are <see cref="Eyes.All"/>, <see cref="Mouths.All"/> and <see cref="Noses.All"/>, and <see cref="Pupils.All"/> on the eyes' page.</summary>
        public const string EyesKey = "eyes", MouthKey = "mouth", NoseKey = "nose", PupilKey = "pupil";

        public const string EyesNote = "Drag an eye anywhere: both move together. The knobs turn them and size them. They blink.";

        public const string MouthNote = "Drag it up or down. The knob sizes it. It moves when you talk, fight and get hit.";

        public const string NoseNote = "Drag it up or down. The knob sizes it.";

        private const float PicksNoteY = -424.0f, PicksNoteHeight = 42.0f;

        /// <summary>The eyes' page shows two rows of them, and their pupils under that.</summary>
        private const int EyeRows = 2;

        private const float PupilLabelY = -244.0f, PupilsTopY = -256.0f;

        /// <summary>FLIP and RESET, under the note.</summary>
        private const float PlacingY = -462.0f, PlacingPitch = 106.0f;

        private const float KnobSize = 24.0f;

        public const string ComingNote = "Premade brows are coming. Until then, paint them on the WAR PAINT tab.";

        private const float NoteY = -374.0f;

        /// <summary>Behind a kind with no parts: the window's place, faintly, so the page shows where the parts will be.</summary>
        private static readonly Color EmptyWindow = new Color(0.17f, 0.18f, 0.22f, 0.45f);

        /// <param name="creator">The body the parts and the beards go on.</param>
        public static void Build(Transform page, CharacterCreator creator)
        {
            BuildFrom(page, FacePartCatalog.Current, creator);
        }

        /// <summary>The page from <paramref name="catalog"/> (the game's, or a test's own), with the parts and the beards for <paramref name="creator"/>.</summary>
        public static FacePartChips BuildFrom(Transform page, FacePartCatalog catalog, CharacterCreator creator = null)
        {
            int parts = catalog.Categories.Count;
            int count = parts + 1;
            var row = new GameObject("FaceChips", typeof(RectTransform));
            var rowRect = (RectTransform)row.transform;
            rowRect.SetParent(page, false);
            UiKit.Stretch(rowRect);
            FacePartChips chips = row.AddComponent<FacePartChips>();
            chips.Chips = new Button[count];
            chips.ChipFaces = new Image[count];
            chips.ChipLabels = new Text[count];
            chips.Panels = new CanvasGroup[count];

            float pitch = CreatorPageKit.WindowWidth / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                bool beard = i == parts;
                FacePartCatalog.Category category = beard ? null : catalog.Categories[i];
                string key = beard ? "beard" : category.Key;
                Image face = CreatorPageKit.MakeRect<Image>(row.transform, $"Face{key}Chip",
                    new Vector2((i - (count - 1) * 0.5f) * pitch, ChipRowY), new Vector2(pitch - ChipGap, ChipHeight));
                Button button = face.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                ColorBlock colours = button.colors;
                colours.highlightedColor = Color.white;
                colours.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1.0f);
                button.colors = colours;

                chips.Chips[i] = button;
                chips.ChipFaces[i] = face;
                // 10, not the tools' 13: EXTRAS has to fit a fifth of the row.
                chips.ChipLabels[i] = CreatorKit.Caption(face.transform, beard ? BeardChipLabel : category.Label, ChipLabelSize, CreatorKit.Paper);
                chips.Panels[i] = beard ? BuildBeardPanel(page, creator)
                    : key == EyesKey ? BuildEyesPanel(page, creator)
                    : key == MouthKey ? BuildMiddlePanel(page, creator, FacePartTiles.Kind.Mouth, key, MouthNote, ButtonAction.Kind.CreatorMouth, CharacterCreator.Part.Mouth)
                    : key == NoseKey ? BuildMiddlePanel(page, creator, FacePartTiles.Kind.Nose, key, NoseNote, ButtonAction.Kind.CreatorNose, CharacterCreator.Part.Nose)
                    : BuildPanel(page, category);
            }
            chips.Show(0);

            CreatorKit.MakeLabel(page, "FaceComingLabel", ComingNote, 11, CreatorKit.Hint, new Vector2(0.0f, NoteY), 48.0f);
            CreatorPageKit.MakeTurnHint(page, "FaceHintLabel");
            return chips;
        }

        /// <summary>The beards as tiles (their names until they have pictures), the one worn framed in gold (BeardTiles), each putting its beard on.</summary>
        private static CanvasGroup BuildBeardPanel(Transform page, CharacterCreator creator)
        {
            string[] beards = CharacterHair.ValidBeards;
            CanvasGroup group = MakePanel(page, "beard");
            GameObject window = MakePicks(group.transform, "beard", GridTopY, CreatorPageKit.RowsInView, ButtonAction.Kind.CreatorBeard, creator, beards.Length,
                i => ("Beard" + beards[i] + "Button", null, CharacterHair.BeardLabelFor(beards[i])), out Image[] frames);
            MakeNote(group.transform, "beard", BeardNote);
            BeardTiles selection = window.AddComponent<BeardTiles>();
            selection.Creator = creator;
            selection.Frames = frames;
            return group;
        }

        /// <summary>The parts of a kind that can be worn, the one that is framed in gold and those the species cannot have greyed (FacePartTiles).</summary>
        private static (CanvasGroup Panel, FacePartTiles Tiles) BuildPartsPanel(Transform page, CharacterCreator creator, FacePartTiles.Kind kind, string key, string note,
            ButtonAction.Kind action, int rows = CreatorPageKit.RowsInView)
        {
            CanvasGroup group = MakePanel(page, key);
            FacePartTiles tiles = MakePartTiles(group.transform, creator, kind, key, action, GridTopY, rows);
            MakeNote(group.transform, key, note);
            return (group, tiles);
        }

        private static FacePartTiles MakePartTiles(Transform panel, CharacterCreator creator, FacePartTiles.Kind kind, string key, ButtonAction.Kind action, float topY, int rows)
        {
            FacePart[] parts = FacePartTiles.PartsOf(kind);
            GameObject window = MakePicks(panel, key, topY, rows, action, creator, parts.Length,
                i => (kind + parts[i].Key + "Button", PictureOf(key, parts[i].Key), parts[i].Label), out Image[] frames);
            FacePartTiles selection = window.AddComponent<FacePartTiles>();
            selection.Creator = creator;
            selection.Of = kind;
            selection.Frames = frames;
            return selection;
        }

        private static Texture PictureOf(string kind, string part)
        {
            return kind == PupilKey && part == Pupils.Drawn ? ToolIcons.Build(ToolIcons.Pencil) : FaceIcons.For(kind, part);
        }

        /// <summary>The parts in the middle of the face, mouths or noses, and where on the head the one it has is.</summary>
        private static CanvasGroup BuildMiddlePanel(Transform page, CharacterCreator creator, FacePartTiles.Kind kind, string key, string note, ButtonAction.Kind action,
            CharacterCreator.Part part)
        {
            (CanvasGroup group, _) = BuildPartsPanel(page, creator, kind, key, note, action);
            MakePlacing(group.transform, creator, part, 0.0f);
            return group;
        }

        /// <summary>What a part is put where it is wanted with: the box round it on the head, the knob that sizes it, and RESET (FacePlacing).</summary>
        private static FacePlacing MakePlacing(Transform panel, CharacterCreator creator, CharacterCreator.Part part, float resetX)
        {
            FacePlacing placing = panel.gameObject.AddComponent<FacePlacing>();
            placing.Creator = creator;
            placing.Part = part;
            placing.Box = CreatorPageKit.MakeRect<FaceBox>(panel, $"Face{part}Box", Vector2.zero, Vector2.zero);
            placing.Box.raycastTarget = false;
            placing.Box.transform.SetAsFirstSibling();   // under all that is on the page
            placing.Size = MakeKnob(placing, CharacterCreator.Knob.Size);
            placing.Reset = MakePlacingButton(panel, creator, $"Face{part}ResetButton", "RESET", resetX, ButtonAction.Kind.CreatorResetPart);
            return placing;
        }

        private static FaceKnob MakeKnob(FacePlacing placing, CharacterCreator.Knob does)
        {
            RawImage picture = CreatorPageKit.MakeRect<RawImage>(placing.Box.transform, $"Face{placing.Part}{does}Knob", Vector2.zero, new Vector2(KnobSize, KnobSize));
            FaceKnob knob = picture.gameObject.AddComponent<FaceKnob>();
            knob.Creator = placing.Creator;
            knob.Does = does;
            knob.Face = picture;
            return knob;
        }

        private static Button MakePlacingButton(Transform panel, CharacterCreator creator, string name, string label, float x, ButtonAction.Kind action)
        {
            return CreatorKit.MakeButton(panel, name, label, CreatorKit.Paper, new Vector2(x, PlacingY), new Vector2(PlacingPitch - 6.0f, 26.0f), action, creator)
                .GetComponent<Button>();
        }

        /// <summary>The eyes, their pupils, and where on the head they are.</summary>
        private static CanvasGroup BuildEyesPanel(Transform page, CharacterCreator creator)
        {
            (CanvasGroup group, FacePartTiles eyes) = BuildPartsPanel(page, creator, FacePartTiles.Kind.Eyes, EyesKey, EyesNote, ButtonAction.Kind.CreatorEyes, EyeRows);
            CreatorKit.MakeLabel(group.transform, "FacePupilLabel", "PUPIL", 13, CreatorKit.Paper, new Vector2(0.0f, PupilLabelY), 18.0f);
            FacePartTiles pupils = MakePartTiles(group.transform, creator, FacePartTiles.Kind.Pupil, PupilKey, ButtonAction.Kind.CreatorPupil, PupilsTopY, rows: 1);
            PupilPanel.Build(group.transform, creator, eyes, pupils);
            FacePlacing placing = MakePlacing(group.transform, creator, CharacterCreator.Part.Eyes, PlacingPitch * 0.5f);
            placing.Turn = MakeKnob(placing, CharacterCreator.Knob.Turn);
            placing.Flip = MakePlacingButton(group.transform, creator, "FaceEyesFlipButton", "FLIP", -PlacingPitch * 0.5f, ButtonAction.Kind.CreatorFlipEyes);
            return group;
        }

        /// <summary>The whole page of one kind, shown and hidden with its chip.</summary>
        private static CanvasGroup MakePanel(Transform page, string key)
        {
            var panel = new GameObject($"Face{key}Panel", typeof(RectTransform));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(page, false);
            UiKit.Stretch(rect);
            return panel.AddComponent<CanvasGroup>();
        }

        private static void MakeNote(Transform panel, string key, string note)
        {
            CreatorKit.MakeLabel(panel, $"Face{key}NoteLabel", note, 11, CreatorKit.Hint, new Vector2(0.0f, PicksNoteY), PicksNoteHeight);
        }

        /// <summary>
        /// Tiles that put their part on at a click, in a window of so many rows: each tile's name, picture and label from <paramref name="tile"/>, its
        /// number the <paramref name="action"/>'s value. Gives back the window and the tiles' frames, for what lights the one worn.
        /// </summary>
        private static GameObject MakePicks(Transform panel, string key, float topY, int rows, ButtonAction.Kind action, CharacterCreator creator, int count,
            System.Func<int, (string Name, Texture Picture, string Label)> tile, out Image[] frames)
        {
            Transform tiles = CreatorPageKit.MakeTileWindow(panel, $"Face{key}Grid", topY, count, rows);
            frames = new Image[count];
            for (int i = 0; i < count; i++)
            {
                (string name, Texture picture, string label) = tile(i);
                Image frame = CreatorPageKit.MakeTile(tiles, name, i);
                Button button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                ColorBlock colours = button.colors;
                colours.highlightedColor = CreatorKit.Paper;
                colours.pressedColor = CreatorKit.Gold;
                button.colors = colours;
                var wiring = frame.gameObject.AddComponent<ButtonAction>();
                wiring.Action = action;
                wiring.Creator = creator;
                wiring.Value = i;
                CreatorPageKit.ShowPicture(frame.transform, picture, label);
                frames[i] = frame;
            }
            return tiles.parent.gameObject;
        }

        /// <summary>One kind's panel: its parts as tiles, or, with none yet, the window's place saying so.</summary>
        private static CanvasGroup BuildPanel(Transform page, FacePartCatalog.Category category)
        {
            CanvasGroup group = MakePanel(page, category.Key);
            Transform panel = group.transform;
            if (category.Parts.Count == 0)
            {
                Image window = CreatorPageKit.MakeRect<Image>(panel, $"Face{category.Key}Empty",
                    new Vector2(0.0f, GridTopY - CreatorPageKit.WindowHeight * 0.5f),
                    new Vector2(CreatorPageKit.WindowWidth, CreatorPageKit.WindowHeight));
                window.color = EmptyWindow;
                window.raycastTarget = false;
                CreatorKit.Caption(window.transform, $"No premade {category.Noun} yet.", 13, CreatorKit.Paper);
                return group;
            }

            Transform tiles = CreatorPageKit.MakeTileWindow(panel, $"Face{category.Key}Grid", GridTopY, category.Parts.Count);
            for (int i = 0; i < category.Parts.Count; i++)
            {
                FacePartCatalog.Part part = category.Parts[i];
                string id = part.Id ?? string.Empty;
                Image frame = CreatorPageKit.MakeTile(tiles, $"Face{category.Key}{id}Tile", i);
                // Shown, not picked: wearing a part comes with the parts themselves, and a Button here would need a ButtonAction.
                frame.raycastTarget = false;
                CreatorPageKit.ShowPicture(frame.transform, part.Icon, id.ToUpperInvariant());
            }
            return group;
        }
    }
}
