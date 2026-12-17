using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A DRINK FROM THE HOTBAR (owner, 2026-11-23: "make it so drinks can be equipped in the hotbar ant it appears and does the drinking animation
    /// immediately"; docs/PHIZZ_CAN.md): its key puts away what is in the hand, takes one out of the bag and drinks it at once; once it is drunk, or left
    /// off (the wheel turned to the other weapon), the weapon slot it took has back what it held, the very same (what is left of the drink goes in the
    /// bag). On the player's body; other players see the drink in the hand and the drinking as they see any (the equipment, Drinker). What a body can eat
    /// its key eats instead, a plastic bottle and all (Eater).
    /// </summary>
    public sealed class QuickDrink : MonoBehaviour
    {
        private PlayerInputReader _input;
        private Inventory _inventory;
        private Drinker _drinker;
        private PlayerVitals _vitals;

        /// <summary>The weapon slot a drink from the bar is in, or has been and has not given back; null for none. And which drink, and what it held.</summary>
        private string _slot;

        private string _drink;
        private readonly List<string> _lent = new List<string>();

        private void Awake()
        {
            _vitals = GetComponent<PlayerVitals>();
        }

        private void OnEnable()
        {
            _input = GetComponent<PlayerInputReader>();
            if (_input != null)
            {
                _input.HotbarItemPressed += Pressed;
            }
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.HotbarItemPressed -= Pressed;
            }
        }

        private void Pressed(string itemId)
        {
            Use(itemId);
        }

        /// <summary>A drink left off before it was done, put away or let fall: its slot has back what it held, a dead body's once it is up again.</summary>
        private void Update()
        {
            if (_slot != null && !_drinker.Drinking && (_vitals == null || !_vitals.IsDead))
            {
                GiveBack();
            }
        }

        /// <summary>The slot the drink took has back what it held (DrinkStack, the drink drunk).</summary>
        public void GiveBack()
        {
            if (_slot == null)
            {
                return;
            }
            string slot = _slot;
            _slot = null;
            _inventory.GiveBackSlot(slot, _lent, _drink, gameObject);
        }

        /// <summary>Drinks or eats one <paramref name="itemId"/> now. False if it cannot (one going already, none in the bag or the hand, the bag full).</summary>
        public bool Use(string itemId)
        {
            if (TryGetComponent(out Eater eater) && (eater.Eating || eater.CanEat(itemId)))
            {
                return eater.Eat(itemId);
            }
            _inventory = GetComponent<Inventory>();
            _drinker = GetComponent<Drinker>();
            if (_inventory == null || _drinker == null || _drinker.Drinking || _slot != null || !Hotbar.IsDrink(itemId))
            {
                return false;
            }
            string slot = _inventory.ActiveWeaponSlot;
            if (_inventory.EquippedItemId(slot) == itemId)
            {
                HeldDrink inHand = InHand(slot);
                return inHand != null && inHand.Drink();
            }
            if (!_inventory.LendSlot(itemId, _lent, gameObject))
            {
                return false;
            }
            (_slot, _drink) = (slot, itemId);
            HeldDrink drink = InHand(slot);
            if (drink != null)
            {
                drink.Quick = true;
                if (drink.Drink())
                {
                    return true;
                }
            }
            GiveBack();
            return false;
        }

        private HeldDrink InHand(string slot)
        {
            GameObject held = _inventory.EquippedInstance(slot);
            return held != null ? held.GetComponent<HeldDrink>() : null;
        }
    }
}
