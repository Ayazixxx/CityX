using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// THE TRADE WINDOW (docs/HOBO_TALK.md; owner, 2026-11-27: "make the trading menu just like the steam trade menu but with our ingame items. just
    /// make a basic trade menu for now"): Steam's layout and colours. On the left the inventory, with a tab for the player's and one for the other's;
    /// on the right "Your offer" and "Their offer", and Make offer. A tile is all there is of one thing, with how many; a click puts one of it in the
    /// offer on its side, or takes one back. Built in code on its own canvas, shown while this machine's player trades (<see cref="NpcTalker"/>).
    /// </summary>
    public sealed class TradeWindowView : MonoBehaviour
    {
        // Steam's trade window.
        private static readonly Color Back = new Color(0.106f, 0.157f, 0.220f, 1.0f);
        private static readonly Color Box = new Color(0.165f, 0.278f, 0.369f, 0.85f);
        private static readonly Color Tile = new Color(0.09f, 0.11f, 0.15f, 1.0f);
        private static readonly Color TabOn = new Color(0.40f, 0.75f, 0.95f, 0.35f);
        private static readonly Color TabOff = new Color(1.0f, 1.0f, 1.0f, 0.06f);
        private static readonly Color Ink = new Color(0.78f, 0.84f, 0.90f);
        private static readonly Color Heading = new Color(0.40f, 0.75f, 0.95f);
        private static readonly Color Go = new Color(0.36f, 0.56f, 0.12f, 1.0f);
        private static readonly Color Muted = new Color(0.55f, 0.60f, 0.66f);

        public const int GridColumns = 5, GridRows = 4, OfferColumns = 4, OfferRows = TradeOffer.MostKindsASide / OfferColumns;
        private static readonly Vector2 GridTile = new Vector2(96.0f, 64.0f), OfferTile = new Vector2(84.0f, 46.0f);
        public const float Width = 960.0f, Height = 540.0f;

        private GameObject _panel;
        private Text _title;
        private Text _status;
        private Text _theirHeading;
        private Button _yourTab, _theirTab;
        private Text _theirTabLabel;
        private bool _showingTheirs;
        private readonly (Button button, Text label)[] _grid = new (Button, Text)[GridColumns * GridRows];
        private readonly (Button button, Text label)[] _yours = new (Button, Text)[OfferColumns * OfferRows];
        private readonly (Button button, Text label)[] _theirs = new (Button, Text)[OfferColumns * OfferRows];
        private List<TradeOffer.Stack> _gridShows, _yoursShows, _theirsShows;
        private NpcTalker _talker;
        private float _nextLook;

        public bool Showing => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            RectTransform canvas = UiKit.OverlayCanvas(transform, "TradeWindow", 47);
            Image back = UiKit.MakeImage("Panel", canvas, Back);
            back.raycastTarget = true;
            RectTransform panel = back.rectTransform;
            UiKit.Place(panel, Vector2.zero, new Vector2(Width, Height));
            _panel = back.gameObject;

            _title = Label(panel, "Title", 20, Heading, new Vector2(-Width * 0.5f + 20.0f, Height * 0.5f - 26.0f), new Vector2(600.0f, 30.0f));
            _title.fontStyle = FontStyle.Bold;

            // ---- left: the inventory, with its two tabs ----
            float left = -Width * 0.5f + 20.0f;
            float gridWidth = GridColumns * (GridTile.x + 6.0f) - 6.0f;
            _yourTab = UiKit.MakeButton(panel, "Your inventory", new Vector2(left + 90.0f, Height * 0.5f - 68.0f), new Vector2(180.0f, 30.0f), TabOn, Ink,
                () => _showingTheirs = false);
            _theirTab = UiKit.MakeButton(panel, "Their inventory", new Vector2(left + 280.0f, Height * 0.5f - 68.0f), new Vector2(190.0f, 30.0f), TabOff, Ink,
                () => _showingTheirs = true);
            _theirTabLabel = _theirTab.GetComponentInChildren<Text>();
            Image gridBox = UiKit.MakeImage("Inventory", panel, Box);
            UiKit.Place(gridBox.rectTransform, new Vector2(left + gridWidth * 0.5f + 8.0f, 30.0f),
                new Vector2(gridWidth + 16.0f, GridRows * (GridTile.y + 6.0f) + 10.0f));
            MakeTiles(gridBox.rectTransform, _grid, GridColumns, GridTile, i => OnGridClicked(i));

            // ---- right: the two offers, the outcome and the buttons ----
            float right = Width * 0.5f - 20.0f - (OfferColumns * (OfferTile.x + 6.0f) + 10.0f) * 0.5f;
            Vector2 offerSize = new Vector2(OfferColumns * (OfferTile.x + 6.0f) + 10.0f, OfferRows * (OfferTile.y + 6.0f) + 10.0f);
            Label(panel, "YourHeading", 15, Heading, new Vector2(right - offerSize.x * 0.5f, Height * 0.5f - 60.0f), new Vector2(offerSize.x, 22.0f)).text =
                "Your offer:";
            Image yours = UiKit.MakeImage("YourOffer", panel, Box);
            UiKit.Place(yours.rectTransform, new Vector2(right, Height * 0.5f - 72.0f - offerSize.y * 0.5f), offerSize);
            MakeTiles(yours.rectTransform, _yours, OfferColumns, OfferTile, i => _talker?.TakeBack(_yoursShows[i].First, true));
            float theirsTop = Height * 0.5f - 72.0f - offerSize.y - 34.0f;
            _theirHeading = Label(panel, "TheirHeading", 15, Heading, new Vector2(right - offerSize.x * 0.5f, theirsTop + 12.0f), new Vector2(offerSize.x, 22.0f));
            Image theirs = UiKit.MakeImage("TheirOffer", panel, Box);
            UiKit.Place(theirs.rectTransform, new Vector2(right, theirsTop - offerSize.y * 0.5f), offerSize);
            MakeTiles(theirs.rectTransform, _theirs, OfferColumns, OfferTile, i => _talker?.TakeBack(_theirsShows[i].First, false));

            _status = Label(panel, "Status", 14, Muted, new Vector2(right - offerSize.x * 0.5f, -Height * 0.5f + 70.0f), new Vector2(offerSize.x, 22.0f));
            UiKit.MakeButton(panel, "Make offer", new Vector2(right + 70.0f, -Height * 0.5f + 34.0f), new Vector2(160.0f, 34.0f), Go, Color.white,
                () => _talker?.MakeOffer());
            UiKit.MakeButton(panel, "Back  [Esc]", new Vector2(right - 100.0f, -Height * 0.5f + 34.0f), new Vector2(140.0f, 34.0f), TabOff, Ink,
                () => _talker?.BackToTalk());
            _panel.SetActive(false);
        }

        private static Text Label(RectTransform parent, string name, int size, Color colour, Vector2 topLeft, Vector2 box)
        {
            Text text = UiKit.MakeText(parent, name, "", size, colour);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.0f, 0.5f);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = box;
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        /// <summary>A grid of item tiles filling <paramref name="box"/> from its top-left, each a button.</summary>
        private static void MakeTiles(RectTransform box, (Button, Text)[] tiles, int columns, Vector2 size, System.Action<int> clicked)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = i;
                Image face = UiKit.MakeImage("Tile" + i, box, Tile);
                face.raycastTarget = true;
                RectTransform rect = face.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.0f, 1.0f);
                rect.pivot = new Vector2(0.0f, 1.0f);
                rect.anchoredPosition = new Vector2(8.0f + (i % columns) * (size.x + 6.0f), -8.0f - (i / columns) * (size.y + 6.0f));
                rect.sizeDelta = size;
                var button = face.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.onClick.AddListener(() => clicked(index));
                Text label = UiKit.MakeText(rect, "Name", "", 12, Ink);
                UiKit.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(4.0f, 2.0f);
                label.rectTransform.offsetMax = new Vector2(-4.0f, -2.0f);
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                tiles[i] = (button, label);
            }
        }

        private void OnGridClicked(int index)
        {
            if (_talker == null) return;
            if (_showingTheirs) _talker.PutHis(_gridShows[index].First);
            else _talker.PutMine(_gridShows[index].First);
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextLook && (_talker == null || _talker.Showing == NpcTalker.Page.Closed))
            {
                _nextLook = Time.unscaledTime + 0.5f;
                _talker = LocalPlayerBody.Find<NpcTalker>();
            }
            bool show = _talker != null && _talker.Showing == NpcTalker.Page.Trading && _talker.Current != null;
            if (_panel.activeSelf != show)
            {
                _panel.SetActive(show);
                _showingTheirs = false;
            }
            if (!show) return;

            string name = _talker.Current.Name;
            _title.text = "Trading with " + name;
            _theirTabLabel.text = name + "'s inventory";
            _theirHeading.text = name + "'s offer:";
            _yourTab.targetGraphic.color = _showingTheirs ? TabOff : TabOn;
            _theirTab.targetGraphic.color = _showingTheirs ? TabOn : TabOff;
            TradeOffer offer = _talker.Offer;
            if (_showingTheirs)
            {
                List<int> which = TradeOffer.WhichNotOffered(_talker.His, offer.Theirs);
                string[] uses = NpcGear.UsesOf(_talker.His);
                _gridShows = TradeOffer.Stacks(which.ConvertAll(index => _talker.His[index]), which.ConvertAll(index => uses[index]));
            }
            else
            {
                _gridShows = TradeOffer.Stacks(TradeOffer.NotOffered(_talker.Mine, offer.Yours));
            }
            _yoursShows = TradeOffer.Stacks(offer.Yours);
            _theirsShows = TradeOffer.Stacks(offer.Theirs);
            Fill(_grid, _gridShows, !_showingTheirs);
            Fill(_yours, _yoursShows);
            Fill(_theirs, _theirsShows);
            _status.text = _talker.Outcome ?? (offer.IsEmpty ? "Click an item to add it to the trade" : "Ready? Make offer");
        }

        /// <summary>
        /// Each thing's name on its tile, with how many when there is more than one, and under it what he uses it for (his weapon, what he is
        /// wearing). <paramref name="fromBag"/>: the player's own, whose whole number the bag knows.
        /// </summary>
        private void Fill((Button button, Text label)[] tiles, List<TradeOffer.Stack> stacks, bool fromBag = false)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                bool has = i < stacks.Count;
                tiles[i].button.interactable = has;
                if (!has)
                {
                    tiles[i].label.text = string.Empty;
                    tiles[i].label.color = Ink;
                    continue;
                }
                TradeOffer.Stack stack = stacks[i];
                int count = fromBag && stack.Count > 1 ? _talker.LeftInBag(stack.Token) : stack.Count;
                string name = count > 1 ? ItemToken.NameOf(stack.Token) + " x" + count : ItemToken.NameOf(stack.Token);
                tiles[i].label.text = stack.Use == null ? name : $"{name}\n<size=10><color=#8C99A8>{stack.Use}</color></size>";
                tiles[i].label.color = RarityLook.OnDark(ItemRarity.Of(ItemToken.IdOf(stack.Token)));
            }
        }
    }
}
