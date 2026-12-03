using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// ARMED WITH THE BEST HE CARRIES (docs/HOBO_TALK.md; owner, 2026-12-02: "make it so hobos outfits and weapons are in their items list when trading
    /// and you can give them new ones and takes their old ones and they will use whatever is strongest as their primary"). One who carries things
    /// (CarriedLoot: a hobo) has his weapon among them, and fights with the strongest melee weapon there is in them (NpcGear.WeaponOf): another comes into
    /// his hand as he is given it, one taken from him leaves it, a bottle broken to nothing is followed by the next, and with none at all he uses his
    /// fists. The list is the same on every machine, so his weapon is too.
    /// </summary>
    public sealed partial class SwordsmanBrain
    {
        private CarriedLoot _carried;

        /// <summary>The weapon he fights with, as it stands in his list; null with none (or with no list: the swordsman, Crazy Guy).</summary>
        private string _weapon;

        private bool _rearm;
        private MeleeAttacker _fists;

        /// <summary>He has a list and no weapon in it.</summary>
        public bool FightsWithFists => _carried != null && _weapon == null && _bladeBody == null && _fists != null;

        private bool Punching => FightsWithFists && _fists.IsSwinging;

        /// <summary>His own weapon goes to the front of his list, as he is made.</summary>
        private void CarryTheWeapon()
        {
            _carried = GetComponent<CarriedLoot>();
            if (_carried == null)
            {
                return;
            }
            _fists = GetComponent<MeleeAttacker>();
            if (!string.IsNullOrEmpty(BladeItemId))
            {
                _weapon = ItemToken.Write(BladeItemId, BladeState(BladeDurability));
                _carried.Insert(0, _weapon);
            }
            _carried.Changed += OnCarriedChanged;
            OnCarriedChanged();
        }

        private static ItemInstanceData BladeState(int durability) =>
            durability >= 0 ? new ItemInstanceData { HasDurability = true, Durability = durability } : ItemInstanceData.None;

        private string Strongest()
        {
            int best = NpcGear.WeaponOf(_carried.Items);
            return best >= 0 ? _carried.Items[best] : null;
        }

        private void OnCarriedChanged()
        {
            if (_vitals != null && _vitals.IsDead)
            {
                return;
            }
            _rearm = _weapon != Strongest();
            // Nothing in his hand, or he is another machine's, which changes it at the moment it may be changed: now. Else when he is free to (TickArming).
            if (_rearm && (!WeaponDrawn || EnemySession.IsCopy(gameObject)))
            {
                Rearm();
            }
        }

        /// <summary>Every frame on the machine that runs him: his list kept true to the weapon in his hand, and the hand to the list.</summary>
        private void TickArming()
        {
            if (_carried == null)
            {
                return;
            }
            if (WeaponDrawn && _weapon != null)
            {
                if (_bladeBody == null)
                {
                    string gone = _weapon;   // broken away to nothing in his hand
                    _weapon = null;
                    _rearm = true;
                    _carried.Spend(gone);
                }
                else if (_bladeItem != null && HasChanged(_bladeItem.GetInstanceData()))
                {
                    string now = ItemToken.Write(BladeItemId, _bladeItem.GetInstanceData());
                    if (now != _weapon)
                    {
                        string was = _weapon;
                        _weapon = now;
                        _carried.Restate(was, now);
                    }
                }
            }
            if (_rearm && !_throwing && !_vitals.IsStunned && !Punching && (_combat == null || !_combat.IsCommitted))
            {
                Rearm();
            }
        }

        /// <summary>The strongest he has takes the place of what he fought with, in his hand too if that was out.</summary>
        private void Rearm()
        {
            _rearm = false;
            string token = Strongest();
            if (token == _weapon && (_bladeBody != null || !WeaponDrawn))
            {
                return;
            }
            if (token != null && _bladeBody != null && _bladeBody.gameObject.activeSelf && ItemToken.Write(BladeItemId, _bladeItem.GetInstanceData()) == token)
            {
                _weapon = token;   // (it has only worn in his hand, and this machine has seen that already)
                return;
            }
            _weapon = token;
            PutWeaponAway();
            _mind = null;   // he fights as the new one is fought with (Mind)
            if (token == null)
            {
                return;
            }
            string itemId = ItemToken.IdOf(token);
            if (itemId != BladeItemId)
            {
                SwordPrefab = Inventory.FindPrefab(itemId);
                BladeItemId = itemId;
            }
            ItemInstanceData state = ItemToken.DataOf(token);
            BladeDurability = state.HasDurability ? state.Durability : -1;
            if (WeaponDrawn)
            {
                EquipSword();
                _sinceDrawnTold = DrawnRepeatSeconds;
            }
        }

        private void PutWeaponAway()
        {
            if (_combat != null)
            {
                _combat.Telegraphed -= OnTelegraphed;
            }
            if (_bladeBody != null)
            {
                _bladeItem.OnUnequip(gameObject);
            }
            _blade = null;
            _bladeItem = null;
            _bladeBody = null;
        }

        /// <summary>How he fights: by his weapon, if it is one of several he might have; by his make otherwise.</summary>
        private DuelistStyle StyleNow => _givenStyle ?? (FightsWithFists ? DuelistStyle.Fists
            : string.IsNullOrEmpty(BladeItemId) ? DuelistStyle.For(Style) : DuelistStyle.ForWeapon(BladeItemId));

        /// <summary>What his mind presses, with his fists.</summary>
        private void Punch(DuelistMind.Intent intent, bool stunned, float deltaTime)
        {
            _fists.SetGuardHeld(intent.Guard && !stunned);
            if (!stunned && (intent.Light || intent.Heavy))
            {
                _fists.TryAttack(intent.Heavy);
            }
            _fists.Tick(deltaTime);
        }
    }
}
