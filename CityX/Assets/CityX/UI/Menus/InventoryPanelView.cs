using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The storage grid and equipment slots, toggled with I. Ported from
    /// ui/inventory_panel.gd's own Inventory tab -- the Stats and Skills
    /// tabs it also carries are not: nothing in this port tracks level/
    /// stats or a skill tree yet (see CharacterIdentity, which has neither),
    /// so those tabs would be UI for systems that don't exist. Skills was
    /// already just a "Coming soon" placeholder even in the Godot original.
    ///
    /// CLICK-TO-EQUIP ONLY, NOT DRAG-AND-DROP. Godot's item_slot.gd supports
    /// both; drag-and-drop needs its own IBeginDragHandler/IDropHandler pair
    /// and a drag-ghost visual, real scope on top of the storage/equipment
    /// wiring this pass is actually about. Click already reaches every
    /// state a slot can be in (empty, holding a plain item, equipped) --
    /// see Refresh.
    ///
    /// NO ICONS. items/item_icons.gd renders a live photograph of each
    /// item's own 3D scene into a cached texture; nothing in this port has
    /// that render-to-texture pipeline, and ItemDefinition carries no
    /// sprite/texture field to point one at yet. Slots fall back to text --
    /// exactly the path item_slot.gd itself takes when its own icon cache
    /// comes back empty (its comment names a headless run; here it is
    /// simply the normal path) -- so nothing here is left silently broken,
    /// just plainer than Godot's until an icon pipeline exists to build on.
    ///
    /// POLLED, NOT EVENT-DRIVEN. Inventory raises no change notification of
    /// any kind (see its own file) -- neither does player/inventory.gd,
    /// which inventory_panel.gd's own _refresh() reads by direct dictionary
    /// indexing exactly like this does. Refresh runs once on Open and again
    /// after every click this view itself causes, which is every way the
    /// data can change while a single player is looking at their own panel.
    ///
    /// ALL LISTENERS WIRED IN AWAKE -- see PauseMenuView's doc comment for
    /// why an editor-time AddListener never survives the scene being saved.
    /// </summary>
    public sealed class InventoryPanelView : MonoBehaviour
    {
        /// <summary>
        /// The equipment slots, head to foot, then the back, the two weapons and the shield: the order the row of equipped slots is drawn in. The keys are
        /// the ones items are registered under (EquipSlots). They used to be Godot's own (hat, hands, feet), which nothing registers against, so
        /// a hat or a jetpack worn never showed here; the owner asked for shoes, gloves and back slots (2026-10-15). Gloves have no item yet,
        /// the mask neither; they sit empty and ready (the shoes' first, the White Sneaker, came 2026-10-25).
        /// </summary>
        public static readonly string[] EquipSlotKeys =
        {
            EquipSlots.Helmet, EquipSlots.Mask, EquipSlots.Torso, EquipSlots.Gloves, EquipSlots.Legs, EquipSlots.Shoes, EquipSlots.Back,
            EquipSlots.Primary, EquipSlots.Secondary, EquipSlots.Shield,
        };

        /// <summary>The caption over each slot, in <see cref="EquipSlotKeys"/>' order.</summary>
        public static readonly string[] SlotLabelText =
        {
            "HELMET", "MASK", "TORSO", "GLOVES", "LEGS", "SHOES", "BACK", "PRIMARY", "SECONDARY", "SHIELD",
        };

        [Tooltip("The whole overlay, hidden until I is pressed.")]
        public GameObject Root;

        [Tooltip("The body this panel reads and equips items onto.")]
        public Inventory Inventory;

        [Tooltip("Inventory.EquipItemId/UnequipToSlot take the player GameObject itself, not the Inventory component's own.")]
        public GameObject Player;

        [Tooltip("One button+label per storage slot, StorageSlotCount long.")]
        public Button[] StorageButtons = new Button[0];

        public Text[] StorageLabels = new Text[0];

        [Tooltip("The picture in each storage slot (ItemIcons), same order; hidden in an empty slot.")]
        public RawImage[] StorageIcons = new RawImage[0];

        [Tooltip("One button+label per EquipSlotKeys entry, same order.")]
        public Button[] EquipButtons = new Button[0];

        public Text[] EquipLabels = new Text[0];

        [Tooltip("The picture in each equip slot, same order as EquipSlotKeys.")]
        public RawImage[] EquipIcons = new RawImage[0];

        /// <summary>The line of keys along the foot of the panel, and what one who eats things out of the bag reads too.</summary>
        public const string HintText = "[I] close   ·   click: equip or unequip   ·   right-click: drop one (Shift: 10)";
        public const string EatHintText = "   ·   E: eat plastic";

        [Tooltip("The line of keys along the foot of the panel.")]
        public Text Hint;

        [Tooltip("Movement/combat input. Disabled while the panel is open.")]
        public PlayerInputReader InputReader;

        [Tooltip("Mouse-look. Disabled while the panel is open.")]
        public ThirdPersonCamera OrbitCamera;

        [Tooltip("I is ignored while the console is open -- typing a command should not also open the inventory.")]
        public DevConsoleView Console;

        [Tooltip("I is ignored while the game is paused.")]
        public PauseMenuView Pause;

        [Tooltip("I is ignored while the map is open -- both cover the same part of the screen.")]
        public MapPanelView Map;

        [Tooltip("I is ignored while the C-menu is open -- see MapPanelView's own Menu field for why.")]
        public PlayerMenuView Menu;

        [Tooltip("I is ignored while chat is open -- typing a message with the letter I in it should not also open the inventory.")]
        public PlayerChat Chat;

        private readonly MenuFocus _focus = new MenuFocus(cameraFollows: true);

        public bool IsOpen => Root != null && Root.activeSelf;

        private void Awake()
        {
            for (int i = 0; i < StorageButtons.Length; i++)
            {
                int index = i;   // captured per-iteration, not the loop variable itself
                if (StorageButtons[i] != null)
                {
                    StorageButtons[i].onClick.AddListener(() => OnStorageClicked(index));
                }
            }
            for (int i = 0; i < EquipButtons.Length && i < EquipSlotKeys.Length; i++)
            {
                string slotKey = EquipSlotKeys[i];
                if (EquipButtons[i] != null)
                {
                    EquipButtons[i].onClick.AddListener(() => OnEquipSlotClicked(slotKey));
                }
            }
            Close();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if ((Console != null && Console.IsOpen) || (Pause != null && Pause.IsOpen) ||
                (Map != null && Map.IsOpen) || (Menu != null && Menu.IsOpen) ||
                (Chat != null && Chat.IsOpen) || HeatPressView.IsAnyOpen || HomeStorage.Current != null || TypingFocus.HasTheKey)
            {
                return;   // (over the press screen, a shirt swapped in the bag left the press offering one no longer there)
            }
            if (!IsOpen && PlayerInputReader.AnyHeld)
            {
                return;   // another page has the keys (the stats, the skills, the loadout): the two closed in the wrong order left the pointer captured
            }

            if (GameControls.Now.Inventory.Pressed)
            {
                if (IsOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }
            }
            else if (IsOpen && GameControls.Now.Cancel.Pressed)
            {
                Close();
                return;
            }

            if (IsOpen)
            {
                PutOnBar(keyboard);
                Mouse mouse = Mouse.current;
                if (mouse != null && GameControls.Now.Interact.Pressed && EatUnder(mouse.position.ReadValue()))
                {
                    return;
                }
                if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                {
                    DropUnder(mouse.position.ReadValue(), keyboard.shiftKey.isPressed ? MostDroppedAtOnce : 1);
                }
            }
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }
            _focus.Take(this, InputReader, OrbitCamera);

            if (Root != null) Root.SetActive(true);
            if (Hint != null)
            {
                Hint.text = Eater != null && Eater.EatsAnything ? HintText + EatHintText : HintText;
            }
            Refresh();
        }

        public void Close()
        {
            if (Root != null) Root.SetActive(false);

            _focus.GiveBack(this, InputReader, OrbitCamera);
        }

        /// <summary>
        /// Equips the clicked storage item, exactly the RemoveFromStorage-
        /// then-EquipItemId composition DevConsoleView.Equip already uses --
        /// Inventory has no single "equip from this slot" call of its own
        /// (unlike Godot's equip_from_slot(index)), so this is that same
        /// two-step with the same rollback if the second step fails.
        /// Non-equippable items (no EquipSlot registered) are eaten by one who can, and left alone otherwise --
        /// clicking a slot that can't go anywhere does nothing rather than
        /// erroring, since a bare storage-only item is a real, unremarkable
        /// state, not a broken one.
        /// </summary>
        private void OnStorageClicked(int index)
        {
            if (Inventory == null || Player == null || index >= Inventory.Storage.Length)
            {
                return;
            }

            Inventory.StorageSlot slot = Inventory.Storage[index];
            if (slot.IsEmpty)
            {
                return;
            }
            if (FurniturePlacing.Begin(Inventory, index))
            {
                Close();   // furniture: put down in a room (FurniturePlacer), with the bag out of the way
                return;
            }
            if (!ItemRegistry.TryGet(slot.ItemId, out ItemDefinition definition) ||
                string.IsNullOrEmpty(definition.EquipSlot))
            {
                Eat(slot.ItemId);
                return;
            }

            if (!Inventory.RemoveFromStorageAt(index, 1, out ItemInstanceData instanceData))
            {
                return;
            }
            if (!Inventory.EquipItemId(slot.ItemId, Player, instanceData))
            {
                // Put it back rather than leaving it removed from storage
                // and nowhere else -- see DevConsoleView.Equip's own copy
                // of this same rollback.
                Inventory.AddOrSetDown(slot.ItemId, instanceData);
            }
            Refresh();
        }

        private Eater Eater => Player != null ? Player.GetComponent<Eater>() : null;

        /// <summary>E over a thing to eat eats it (a plastic knife is taken in the hand by a click, so it needs a key of its own). True when it is being eaten.</summary>
        public bool EatUnder(Vector2 screenPoint)
        {
            if (Inventory == null)
            {
                return false;
            }
            int carried = StorageSlotUnder(screenPoint), held = SlotUnder(EquipButtons, screenPoint);
            return carried >= 0 && carried < Inventory.Storage.Length ? Eat(Inventory.Storage[carried].ItemId)
                : held >= 0 && held < EquipSlotKeys.Length && Eat(Inventory.EquippedItemId(EquipSlotKeys[held]));
        }

        /// <summary>Eats one, with the bag out of the way; whoever it is no food for is told whose it is.</summary>
        private bool Eat(string itemId)
        {
            if (Eater == null || !Edibles.TryGet(itemId, out _))
            {
                return false;
            }
            if (!Eater.CanEat(itemId))
            {
                Homes.Say("Only a Plastivore can eat plastic.");
                return false;
            }
            if (!Eater.Eat(itemId))
            {
                return false;
            }
            Close();
            return true;
        }

        /// <summary>
        /// A number key with the mouse over a drink in the bag puts that drink on the hotbar slot of that key (owner, 2026-11-23: "make it so drinks can be
        /// equipped in the hotbar"; docs/PHIZZ_CAN.md), as a number key puts a skill there in the skill menu. Its key then takes one out and drinks it.
        /// So with a thing this body can eat.
        /// </summary>
        private void PutOnBar(Keyboard keyboard)
        {
            var skills = Player != null ? Player.GetComponent<PlayerSkills>() : null;
            Mouse mouse = Mouse.current;
            if (skills == null || mouse == null || Inventory == null)
            {
                return;
            }
            for (int bar = 0; bar < Hotbar.SlotCount; bar++)
            {
                if (!keyboard[PlayerSkills.KeyFor(bar)].wasPressedThisFrame)
                {
                    continue;
                }
                int under = StorageSlotUnder(mouse.position.ReadValue());
                string itemId = under >= 0 && under < Inventory.Storage.Length ? Inventory.Storage[under].ItemId : null;
                if (Hotbar.IsDrink(itemId) || (Eater != null && Eater.CanEat(itemId)))
                {
                    skills.PutOnBar(bar, itemId);
                }
            }
        }

        /// <summary>Right-click with Shift held lets go of this many of a stack.</summary>
        public const int MostDroppedAtOnce = 10;

        /// <summary>
        /// What is in the slot under <paramref name="screenPoint"/>, carried or worn, is dropped on the ground in front of the player, up to
        /// <paramref name="most"/> of it (owner, 2026-12-02: "make a way to drop items out of inventory").
        /// </summary>
        public void DropUnder(Vector2 screenPoint, int most)
        {
            if (Inventory == null || Player == null)
            {
                return;
            }
            int storage = StorageSlotUnder(screenPoint);
            if (storage >= 0 && storage < Inventory.Storage.Length)
            {
                string itemId = Inventory.Storage[storage].ItemId;
                for (int i = 0; i < most && Inventory.Storage[storage].ItemId == itemId && Inventory.DropOne(storage, null, Player); i++)
                {
                }
            }
            else
            {
                int worn = SlotUnder(EquipButtons, screenPoint);
                if (worn >= 0 && worn < EquipSlotKeys.Length) Inventory.DropOne(-1, EquipSlotKeys[worn], Player);
            }
            Refresh();
        }

        /// <summary>The bag slot whose button is under <paramref name="screenPoint"/>, or -1.</summary>
        private int StorageSlotUnder(Vector2 screenPoint) => SlotUnder(StorageButtons, screenPoint);

        private static int SlotUnder(Button[] buttons, Vector2 screenPoint)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var rect = buttons[i] != null ? buttons[i].transform as RectTransform : null;
                Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
                Camera eye = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, eye))
                {
                    return i;
                }
            }
            return -1;
        }

        private void OnEquipSlotClicked(string slotKey)
        {
            if (Inventory == null || Player == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(Inventory.EquippedItemId(slotKey)))
            {
                return;
            }
            Inventory.UnequipLast(slotKey, Player);   // a pair of pistols gives back its left-hand one first, a coat over a shirt the coat
            Refresh();
        }

        private void Refresh()
        {
            if (Inventory == null)
            {
                return;
            }

            for (int i = 0; i < StorageLabels.Length && i < Inventory.Storage.Length; i++)
            {
                if (StorageLabels[i] == null)
                {
                    continue;
                }
                Inventory.StorageSlot slot = Inventory.Storage[i];
                StorageLabels[i].text = slot.IsEmpty
                    ? string.Empty
                    : SlotText(slot.ItemId, slot.Count);
                ShowIcon(StorageIcons, i, slot.IsEmpty ? null : slot.ItemId);
            }

            for (int i = 0; i < EquipLabels.Length && i < EquipSlotKeys.Length; i++)
            {
                if (EquipLabels[i] == null)
                {
                    continue;
                }
                string itemId = Inventory.EquippedItemId(EquipSlotKeys[i]);
                string name = string.IsNullOrEmpty(itemId) ? "--" : LoadoutPanelView.SlotText(itemId, Inventory.SecondItemId(EquipSlotKeys[i]));
                bool inHand = !string.IsNullOrEmpty(itemId) && Inventory.IsWeaponSlot(EquipSlotKeys[i]) && Inventory.ActiveWeaponSlot == EquipSlotKeys[i] && !Inventory.IsHolstered(EquipSlotKeys[i]);
                EquipLabels[i].text = inHand ? "> " + name : name;
                ShowIcon(EquipIcons, i, itemId);
            }
        }

        /// <summary>The picture of <paramref name="itemId"/> in slot <paramref name="index"/> of <paramref name="icons"/>; none for an empty slot or an item with none baked.</summary>
        private static void ShowIcon(RawImage[] icons, int index, string itemId)
        {
            if (index >= icons.Length || icons[index] == null)
            {
                return;
            }
            Texture2D icon = ItemIcons.For(itemId);
            icons[index].texture = icon;
            icons[index].enabled = icon != null;
        }

        private static string SlotText(string itemId, int count)
        {
            string name = DisplayNameFor(itemId);
            return count > 1 ? name + " x" + count : name;
        }

        private static string DisplayNameFor(string itemId) =>
            ItemRegistry.TryGet(itemId, out ItemDefinition definition) ? definition.DisplayName : itemId;
    }
}
