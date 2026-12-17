using System;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// THE PAUSE MENU'S REPORT PAGES (docs/REPORTS.md; owner, 2026-12-17: a report for cheating and for pictures, "include a part where you
    /// can explain", and no typed names or home-made screenshots: "i think most games do it another way"). WHAT: a player cheating, or a
    /// picture. WHO: the players met lately, or the pictures themselves as thumbnails (ThingsMet), whatever was in the middle of the screen
    /// first. WHY: the reasons (Core.ReportReasons), an optional explanation, and the screenshot taken as REPORT opened, shown small. Then the
    /// server's answer. Built here on first use; the pause menu gives it its panel and the way back.
    /// </summary>
    public sealed partial class ReportPanelView : MonoBehaviour
    {
        public const float AnswerWaitSeconds = 10.0f;
        public const float FrontReachMetres = 100.0f;
        public const int ShotWidth = 400;
        public const int ShotHeight = 225;

        /// <summary>A reported picture is shown this many pixels across, smoothed: its colours and shape, not what it shows (owner: blurred).</summary>
        public const int BlurSide = 6;
        private const int BlurFrom = 192;

        private static readonly Color Gold = new Color(0.75f, 0.6f, 0.2f, 1.0f);
        private static readonly Color Paper = new Color(0.82f, 0.82f, 0.84f, 1.0f);
        private static readonly Color Dull = new Color(0.55f, 0.56f, 0.6f, 1.0f);
        private static readonly Color FieldInk = new Color(0.12f, 0.13f, 0.16f, 0.95f);
        private static readonly Color Picked = new Color(0.3f, 0.25f, 0.1f, 1.0f);
        private static readonly Color Cloth = new Color(0.86f, 0.86f, 0.84f, 1.0f);

        public ReportWitness Witness;

        /// <summary>Back out of the first page: the pause menu shows itself again.</summary>
        public Action Leave;

        private RectTransform _choose, _who, _why, _done;
        private Text _whoHeading, _nobody, _reporting, _doneText, _shotLabel;
        private RawImage _reportingPicture, _shotPreview;
        private GameObject _reportingFrame;
        private readonly List<Button> _listed = new List<Button>();
        private readonly List<Button> _reasons = new List<Button>();
        private InputField _explain;
        private Button _send;

        private readonly Dictionary<string, Texture2D> _shirts = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, RenderTexture> _blurred = new Dictionary<string, RenderTexture>();
        private Image _showIcon;
        private bool _shownClearly;
        private Texture2D _shotTexture;
        private byte[] _shot;
        private int _frontBody = -1;
        private string _frontPicture;

        private bool _pictures;
        private ThingsMet.Met _picked;
        private int _reason = -1;
        private float _waitingSince = -1.0f;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>For tests: the page shown, the names or captions listed, the answer.</summary>
        public string ShownPage => _choose.gameObject.activeSelf ? "what" : _who.gameObject.activeSelf ? "who" : _why.gameObject.activeSelf ? "why" : "done";

        public IEnumerable<string> Listed
        {
            get
            {
                foreach (Button button in _listed)
                {
                    if (button.gameObject.activeSelf)
                    {
                        yield return button.GetComponentInChildren<Text>().text;
                    }
                }
            }
        }

        public string Answer => _doneText != null ? _doneText.text : string.Empty;

        /// <summary>Opens on its first page, with what is in the middle of the screen and the game camera's picture now (no menu on it).</summary>
        public void Open()
        {
            Build();
            LookInFront();
            TakeScreenshot();
            gameObject.SetActive(true);
            Show(_choose);
        }

        /// <summary>Esc or the pad's back: one page back, out of the first.</summary>
        public void Back()
        {
            if (_why.gameObject.activeSelf)
            {
                Show(_who);
            }
            else if (_who.gameObject.activeSelf || _done.gameObject.activeSelf)
            {
                Show(_choose);
            }
            else
            {
                Close();
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Leave?.Invoke();
        }

        public void ChoosePlayers() => List(false);

        public void ChoosePictures() => List(true);

        /// <summary>Picks the <paramref name="index"/>th listed, then the <paramref name="reason"/>th reason (tests drive the pages so).</summary>
        public void Pick(int index) => _listed[index].onClick.Invoke();

        public void PickReason(int reason) => _reasons[reason].onClick.Invoke();

        public void Explain(string words) => _explain.text = words;

        public void Send()
        {
            if (_picked == null || _reason < 0 || ReportNetwork.Active == null)
            {
                return;
            }
            var message = new ReportMessage
            {
                Kind = (int)_picked.Kind,
                Reason = _reason,
                Body = _picked.Body,
                Picture = _picked.Picture,
                Explanation = ReportBook.Clean(_explain.text),
                Screenshot = _shot ?? Array.Empty<byte>(),
            };
            _send.interactable = false;
            _waitingSince = Time.unscaledTime;
            ReportNetwork.Active.Send(message, Answered);
        }

        private void Update()
        {
            if (_waitingSince >= 0.0f && Time.unscaledTime - _waitingSince > AnswerWaitSeconds)
            {
                Answered(ReportOutcome.NoAnswer);
            }
        }

        private void OnDisable()
        {
            foreach (Texture2D texture in _shirts.Values)
            {
                Destroy(texture);
            }
            _shirts.Clear();
            foreach (RenderTexture texture in _blurred.Values)
            {
                texture.Release();
                Destroy(texture);
            }
            _blurred.Clear();
        }

        private void OnDestroy()
        {
            if (_shotTexture != null) Destroy(_shotTexture);
        }

        private void List(bool pictures)
        {
            _pictures = pictures;
            List<ThingsMet.Met> met = Witness != null ? Witness.Met.Lately(pictures, Time.unscaledTimeAsDouble, _frontBody, _frontPicture) : new List<ThingsMet.Met>();
            _whoHeading.text = pictures ? "WHICH PICTURE?" : "WHO?";
            _nobody.text = pictures ? "No printed shirts or graffiti near you lately." : "Nobody else has been near you lately.";
            _nobody.gameObject.SetActive(met.Count == 0);
            for (int i = 0; i < _listed.Count; i++)
            {
                Button button = _listed[i];
                bool shown = i < met.Count;
                button.gameObject.SetActive(shown);
                if (!shown)
                {
                    continue;
                }
                ThingsMet.Met one = met[i];
                Place(button, pictures, i);
                button.GetComponentInChildren<Text>().text = Caption(one);
                Transform frame = button.transform.Find("Picture");
                frame.gameObject.SetActive(pictures);
                frame.GetComponentInChildren<RawImage>(true).texture = pictures ? Blurred(one) : null;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => Choose(one));
            }
            Show(_who);
        }

        private string Caption(ThingsMet.Met met)
        {
            string when = ThingsMet.WhenSeen(met, Time.unscaledTimeAsDouble);
            switch (met.Kind)
            {
                case ReportKind.Cheating: return met.Name + "\n" + when;
                case ReportKind.Shirt: return "shirt worn by " + met.Name + "\n" + when;
                default: return "graffiti\n" + when;
            }
        }

        private void Choose(ThingsMet.Met met)
        {
            _picked = met;
            _reason = -1;
            string[] reasons = ReportReasons.For(met.Kind);
            for (int i = 0; i < _reasons.Count; i++)
            {
                _reasons[i].gameObject.SetActive(i < reasons.Length);
                if (i < reasons.Length)
                {
                    _reasons[i].GetComponentInChildren<Text>().text = reasons[i];
                    _reasons[i].image.color = FieldInk;
                }
            }
            _reporting.text = met.Kind == ReportKind.Cheating ? "REPORTING " + met.Name.ToUpperInvariant() + " FOR CHEATING"
                : met.Kind == ReportKind.Shirt ? "REPORTING THE PICTURE ON " + met.Name.ToUpperInvariant() + "'S SHIRT" : "REPORTING THIS GRAFFITI";
            _reportingFrame.SetActive(met.Kind != ReportKind.Cheating);
            _shownClearly = false;
            ShowPicture();
            _explain.text = string.Empty;
            _send.interactable = false;
            Show(_why);
        }

        /// <summary>The eye under it (SHOW), struck through once pressed (BLUR): the picture being reported clearly, only when the player asks, to be sure it is the right one.</summary>
        public void ToggleClear()
        {
            _shownClearly = !_shownClearly;
            ShowPicture();
        }

        /// <summary>Whether the picture being reported is shown clearly now (for tests).</summary>
        public bool ShowsClearly => _shownClearly;

        private void ShowPicture()
        {
            bool picture = _picked != null && _picked.Kind != ReportKind.Cheating;
            _reportingPicture.texture = picture ? (_shownClearly ? PictureOf(_picked) : Blurred(_picked)) : null;
            _showIcon.transform.parent.gameObject.SetActive(picture);
            _showIcon.sprite = MenuIcons.Sprite(_shownClearly ? "eye-struck" : "eye");
        }

        private void ChooseReason(int reason)
        {
            _reason = reason;
            for (int i = 0; i < _reasons.Count; i++)
            {
                _reasons[i].image.color = i == reason ? Picked : FieldInk;
            }
            _send.interactable = true;
        }

        private void Answered(ReportOutcome outcome)
        {
            if (_waitingSince < 0.0f)
            {
                return;
            }
            _waitingSince = -1.0f;
            if ((outcome == ReportOutcome.Kept || outcome == ReportOutcome.TooSoon) && _picked != null && _picked.Kind != ReportKind.Cheating)
            {
                HiddenPictures.Hide(KeyOf(_picked));   // sent: this player need not see it again (docs/REPORTS.md)
                GraffitiWall.HideReported();
            }
            _doneText.text = outcome == ReportOutcome.Kept ? "SENT. THANK YOU.\nWhoever runs this server will look at it."
                : outcome == ReportOutcome.TooSoon ? "YOU REPORTED THIS IN THE LAST TEN MINUTES."
                : outcome == ReportOutcome.NotFound ? "THE SERVER NO LONGER HAS IT:\nthey may have left, or the picture is gone."
                : "NOT SENT: THE SERVER DID NOT ANSWER.";
            Show(_done);
        }

        public static string KeyOf(ThingsMet.Met met) =>
            met.Kind == ReportKind.Shirt ? HiddenPictures.Shirt(met.Picture) : int.TryParse(met.Picture, out int id) ? HiddenPictures.Graffiti(id) : string.Empty;

        /// <summary>The picture made small and smoothed back up: halved step by step (each step averaging), so it blurs rather than speckles.</summary>
        private Texture Blurred(ThingsMet.Met met)
        {
            Texture clear = PictureOf(met);
            if (clear == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }
            if (_blurred.TryGetValue(met.Picture, out RenderTexture kept))
            {
                return kept;
            }
            Texture from = clear;
            RenderTexture step = null;
            for (int side = BlurFrom; side >= BlurSide; side /= 2)
            {
                RenderTexture next = RenderTexture.GetTemporary(side, side, 0);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(from, next);
                if (step != null) RenderTexture.ReleaseTemporary(step);
                step = next;
                from = next;
            }
            var blurred = new RenderTexture(BlurSide, BlurSide, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Graphics.Blit(step, blurred);
            RenderTexture.ReleaseTemporary(step);
            _blurred[met.Picture] = blurred;
            return blurred;
        }

        private Texture PictureOf(ThingsMet.Met met)
        {
            if (met.Kind == ReportKind.Graffiti)
            {
                GraffitiPanel panel = int.TryParse(met.Picture, out int id) ? GraffitiWall.Find(id) : null;
                return panel != null ? panel.Texture : null;
            }
            if (_shirts.TryGetValue(met.Picture, out Texture2D kept))
            {
                return kept;
            }
            if (!DesignLibrary.TryGet(met.Picture, out byte[] blob) || !ShirtDesignBlob.TryUnpack(blob, out byte[] front, out _))
            {
                return null;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(front);
            _shirts[met.Picture] = texture;
            return texture;
        }

        /// <summary>What is in the middle of the screen: a player's body (and so their shirt), or a graffiti piece.</summary>
        private void LookInFront()
        {
            _frontBody = -1;
            _frontPicture = null;
            Camera camera = Camera.main;
            GameObject me = LocalPlayerBody.Current;
            if (camera == null)
            {
                return;
            }
            Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0.0f));
            var hits = new RaycastHit[16];
            int count = Casts.Ray(ray.origin, ray.direction, ref hits, FrontReachMetres);
            float nearest = float.MaxValue;
            RaycastHit front = default;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance < nearest && (me == null || !hits[i].transform.IsChildOf(me.transform)))
                {
                    nearest = hits[i].distance;
                    front = hits[i];
                }
            }
            if (front.collider == null)
            {
                return;
            }
            NetworkedPlayerIdentity player = front.collider.GetComponentInParent<NetworkedPlayerIdentity>();
            if (player != null)
            {
                _frontBody = SessionBodies.IdOf(player.gameObject);
            }
            else if (GraffitiWall.TryFindNear(front.point, front.normal, out GraffitiPanel panel))
            {
                _frontPicture = panel.Piece.Id.ToString();
            }
        }

        private void TakeScreenshot()
        {
            _shot = null;
            if (_shotTexture != null) Destroy(_shotTexture);
            _shotTexture = null;
            Camera camera = Camera.main;
            if (camera == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;   // (no camera, or a run without a graphics card)
            }
            RenderTexture full = RenderTexture.GetTemporary(ShotWidth * 2, ShotHeight * 2, 24);
            RenderTexture small = RenderTexture.GetTemporary(ShotWidth, ShotHeight, 0);
            RenderTexture target = camera.targetTexture;
            camera.targetTexture = full;
            camera.Render();
            camera.targetTexture = target;
            Graphics.Blit(full, small);
            RenderTexture.ReleaseTemporary(full);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = small;
            _shotTexture = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            _shotTexture.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            _shotTexture.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(small);
            for (int quality = 75; quality >= 15 && _shot == null; quality -= 10)
            {
                byte[] jpeg = _shotTexture.EncodeToJPG(quality);
                _shot = jpeg.Length <= ReportBook.MostScreenshotBytes ? jpeg : null;
            }
        }

        private void Show(RectTransform page)
        {
            foreach (RectTransform each in new[] { _choose, _who, _why, _done })
            {
                each.gameObject.SetActive(each == page);
            }
            bool shot = _shotTexture != null;
            _shotPreview.texture = _shotTexture;
            _shotPreview.gameObject.SetActive(shot);
            _shotLabel.text = shot ? "SENT WITH IT: YOUR SCREEN AS YOU OPENED REPORT" : "NO SCREENSHOT COULD BE TAKEN";
            Button first = page.GetComponentInChildren<Button>();
            if (first != null && EventSystem.current != null && !TypingFocus.AnyTextBoxFocused())
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);   // (a pad moves from there)
            }
        }
    }
}
