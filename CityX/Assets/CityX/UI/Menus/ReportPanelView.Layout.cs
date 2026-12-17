using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The report pages' layout, in the pause menu's 1152 x 648 design space, on a panel of <see cref="PanelSize"/>.</summary>
    public sealed partial class ReportPanelView
    {
        public static readonly Vector2 PanelSize = new Vector2(760.0f, 540.0f);

        private static readonly Vector2 PlayerSize = new Vector2(340.0f, 56.0f);
        private static readonly Vector2 PictureSize = new Vector2(160.0f, 190.0f);
        private const float PictureSide = 140.0f;

        private void Build()
        {
            if (_choose != null)
            {
                return;
            }
            var root = (RectTransform)transform;
            Label(root, "Title", "REPORT", 26, Gold, new Vector2(0.0f, 240.0f), new Vector2(600.0f, 36.0f));

            _choose = Page("What");
            Label(_choose, "Ask", "WHAT ARE YOU REPORTING?", 18, Paper, new Vector2(0.0f, 150.0f), new Vector2(600.0f, 30.0f));
            UiKit.MakeButton(_choose, "A PLAYER CHEATING", new Vector2(0.0f, 70.0f), new Vector2(380.0f, 52.0f), FieldInk, Paper, ChoosePlayers);
            UiKit.MakeButton(_choose, "A PICTURE: A SHIRT OR GRAFFITI", new Vector2(0.0f, 0.0f), new Vector2(380.0f, 52.0f), FieldInk, Paper, ChoosePictures);
            Label(_choose, "Where", "Reports go to whoever runs this server.", 14, Dull, new Vector2(0.0f, -80.0f), new Vector2(600.0f, 24.0f));
            UiKit.MakeButton(_choose, "BACK", new Vector2(0.0f, -220.0f), new Vector2(200.0f, 42.0f), FieldInk, Paper, Back);

            _who = Page("Who");
            _whoHeading = Label(_who, "Ask", "WHO?", 18, Paper, new Vector2(0.0f, 190.0f), new Vector2(600.0f, 30.0f));
            _nobody = Label(_who, "Nobody", string.Empty, 16, Dull, new Vector2(0.0f, 40.0f), new Vector2(600.0f, 30.0f));
            for (int i = 0; i < ThingsMet.MostListed; i++)
            {
                Button button = UiKit.MakeButton(_who, "Met" + i, Vector2.zero, PlayerSize, FieldInk, Paper, () => { });
                Image frame = UiKit.MakeImage("Picture", button.image.rectTransform, Cloth);
                UiKit.Place(frame.rectTransform, new Vector2(0.0f, 18.0f), new Vector2(PictureSide, PictureSide));
                RawImage art = UiKit.MakeRaw("Art", frame.rectTransform, null, Color.white);
                UiKit.Stretch(art.rectTransform);
                _listed.Add(button);
            }
            UiKit.MakeButton(_who, "BACK", new Vector2(0.0f, -232.0f), new Vector2(200.0f, 42.0f), FieldInk, Paper, Back);

            _why = Page("Why");
            _reporting = Label(_why, "Reporting", string.Empty, 17, Gold, new Vector2(0.0f, 205.0f), new Vector2(720.0f, 30.0f));
            Image reported = UiKit.MakeImage("Reported", _why, Cloth);
            UiKit.Place(reported.rectTransform, new Vector2(-240.0f, 95.0f), new Vector2(PictureSide, PictureSide));
            _reportingPicture = UiKit.MakeRaw("Art", reported.rectTransform, null, Color.white);
            UiKit.Stretch(_reportingPicture.rectTransform);
            _reportingFrame = reported.gameObject;
            Button show = UiKit.MakeButton(_why, string.Empty, new Vector2(-240.0f, 2.0f), new Vector2(52.0f, 36.0f), FieldInk, Paper, ToggleClear);
            _showIcon = UiKit.MakeImage("Eye", show.image.rectTransform, Paper);
            _showIcon.preserveAspect = true;
            UiKit.Place(_showIcon.rectTransform, Vector2.zero, new Vector2(32.0f, 32.0f));
            _shotPreview = UiKit.MakeRaw("Screenshot", _why, null, Color.white);
            UiKit.Place(_shotPreview.rectTransform, new Vector2(-240.0f, -95.0f), new Vector2(ShotWidth * 0.5f, ShotHeight * 0.5f));
            _shotLabel = Label(_why, "ScreenshotLabel", string.Empty, 11, Dull, new Vector2(-240.0f, -165.0f), new Vector2(240.0f, 30.0f));
            Label(_why, "Ask", "WHY?", 16, Paper, new Vector2(110.0f, 175.0f), new Vector2(380.0f, 26.0f));
            for (int i = 0; i < ReportReasons.Picture.Length; i++)
            {
                int reason = i;
                _reasons.Add(UiKit.MakeButton(_why, "Reason" + i, new Vector2(110.0f, 138.0f - i * 46.0f), new Vector2(380.0f, 40.0f), FieldInk, Paper, () => ChooseReason(reason)));
            }
            Label(_why, "ExplainLabel", "EXPLAIN WHAT HAPPENED (IF YOU WANT TO)", 13, Paper, new Vector2(110.0f, -50.0f), new Vector2(380.0f, 22.0f));
            _explain = MakeTextBox(_why, new Vector2(110.0f, -115.0f), new Vector2(380.0f, 100.0f));
            UiKit.MakeButton(_why, "BACK", new Vector2(-240.0f, -225.0f), new Vector2(200.0f, 42.0f), FieldInk, Paper, Back);
            _send = UiKit.MakeButton(_why, "SEND", new Vector2(110.0f, -225.0f), new Vector2(200.0f, 42.0f), FieldInk, Gold, Send);

            _done = Page("Done");
            _doneText = Label(_done, "Answer", string.Empty, 20, Paper, new Vector2(0.0f, 40.0f), new Vector2(680.0f, 90.0f));
            _doneText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.MakeButton(_done, "BACK TO THE MENU", new Vector2(0.0f, -120.0f), new Vector2(240.0f, 46.0f), FieldInk, Paper, Close);
        }

        /// <summary>A listed player is a wide button with their name; a listed picture a tall one with the picture over its caption.</summary>
        private static void Place(Button button, bool pictures, int index)
        {
            RectTransform rect = button.image.rectTransform;
            Text caption = button.GetComponentInChildren<Text>();
            if (pictures)
            {
                UiKit.Place(rect, new Vector2(-255.0f + index % 4 * 170.0f, index < 4 ? 85.0f : -115.0f), PictureSize);
                UiKit.Place(caption.rectTransform, new Vector2(0.0f, -72.0f), new Vector2(PictureSize.x - 6.0f, 40.0f));
                caption.fontSize = 11;
            }
            else
            {
                UiKit.Place(rect, new Vector2(index % 2 == 0 ? -178.0f : 178.0f, 130.0f - index / 2 * 66.0f), PlayerSize);
                UiKit.Stretch(caption.rectTransform);
                caption.fontSize = 14;
            }
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private RectTransform Page(string name)
        {
            RectTransform page = UiKit.NewChild(name, (RectTransform)transform);
            UiKit.Stretch(page);
            return page;
        }

        private static Text Label(RectTransform parent, string name, string content, int size, Color colour, Vector2 at, Vector2 box)
        {
            Text text = UiKit.MakeLabel(name, parent, content, size, TextAnchor.MiddleCenter, colour);
            UiKit.Place(text.rectTransform, at, box);
            return text;
        }

        private static InputField MakeTextBox(RectTransform parent, Vector2 at, Vector2 size)
        {
            Image box = UiKit.MakeImage("Explain", parent, FieldInk);
            box.raycastTarget = true;
            UiKit.Place(box.rectTransform, at, size);
            Text typed = UiKit.MakeLabel("Typed", box.rectTransform, string.Empty, 14, TextAnchor.UpperLeft, Paper);
            typed.fontStyle = FontStyle.Normal;
            typed.supportRichText = false;
            typed.horizontalOverflow = HorizontalWrapMode.Wrap;
            Inset(typed.rectTransform);
            Text hint = UiKit.MakeLabel("Hint", box.rectTransform, "What happened?", 14, TextAnchor.UpperLeft, Dull);
            hint.fontStyle = FontStyle.Italic;
            Inset(hint.rectTransform);
            InputField field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = typed;
            field.placeholder = hint;
            field.lineType = InputField.LineType.MultiLineNewline;
            field.characterLimit = ReportBook.MostExplanationLetters;
            TypingFocus.Watch(field);
            return field;
        }

        private static void Inset(RectTransform rect)
        {
            UiKit.Stretch(rect);
            rect.offsetMin = new Vector2(8.0f, 6.0f);
            rect.offsetMax = new Vector2(-8.0f, -6.0f);
        }
    }
}
