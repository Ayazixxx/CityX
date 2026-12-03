using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A FALLEN BODY CAN BE SEARCHED (docs/LOOTING.md; owner, 2026-11-06: "i want enemies to be lootable like skyrim how you can grab the armor
    /// and weapons off of them"). When a body that is not a player's dies with something on it (a helmet, a hat, shoes, a shield, what a hobo has in his
    /// pockets), a loot window opens on it as on a drawer (LootContainer, kind Body, on the hips so it follows the ragdoll), listing it; taking a piece
    /// it wears takes it off the body. The weapon in its hand already falls from it when it dies (docs/DROPPED_ITEMS.md).
    ///
    /// Things are <see cref="ItemToken"/>s: an id with its state. What a hobo carries (CarriedLoot) is everything he has, what he wears too; any other
    /// enemy's things are just what it wears.
    ///
    /// In a session the gear is everyone's to take but only once: the take is asked of the server (<see cref="Relay"/>, NetworkedCorpseLoot),
    /// which gives it to the first to ask and has every machine take it off its copy of the body.
    /// </summary>
    public sealed class CorpseLoot : MonoBehaviour
    {
        /// <summary>The searchable body, once fallen with something on it; null before.</summary>
        public LootContainer Container { get; private set; }

        /// <summary>Set by a networked body: takes go through the server. Null outside a session.</summary>
        public ICorpseLootRelay Relay { get; set; }

        private PlayerVitals _vitals;
        private CarriedLoot _carried;
        private bool _fell;

        /// <summary>What has been taken off the body by those who searched it (in a session heard from the server, maybe before this copy fell).</summary>
        private readonly List<string> _taken = new List<string>();

        /// <summary>Worn pieces that fell off with the part they were on (Dismemberer).</summary>
        private readonly HashSet<string> _lost = new HashSet<string>();

        /// <summary>Who on this machine asked the server for a piece: it goes into that inventory when the server says it is theirs.</summary>
        private readonly LootAsks _asked = new LootAsks();

        private void Awake()
        {
            _vitals = GetComponent<PlayerVitals>();
            if (_vitals != null)
            {
                _vitals.Died += OnDied;
            }
            WatchCarried();
        }

        private void OnDestroy()
        {
            if (_vitals != null)
            {
                _vitals.Died -= OnDied;
            }
            if (_carried != null)
            {
                _carried.Changed -= OnCarriedChanged;
            }
        }

        private void WatchCarried()
        {
            if (_carried == null && TryGetComponent(out _carried))
            {
                _carried.Changed += OnCarriedChanged;
            }
        }

        private void OnDied()
        {
            if (_fell || PlayerBodies.IsPlayer(gameObject))
            {
                return;   // a player's own body is not loot (their gear is theirs: docs/GAME_DESIGN.md, death)
            }
            WatchCarried();
            _fell = true;
            ListWhatIsLeft();
        }

        /// <summary>His list heard, or gone down (his weapon fell from his hand), after he fell.</summary>
        private void OnCarriedChanged()
        {
            if (_fell)
            {
                ListWhatIsLeft();
            }
        }

        private void ListWhatIsLeft()
        {
            List<string> items = Everything();
            foreach (string token in _taken)
            {
                items.Remove(token);
            }
            if (Container == null)
            {
                if (items.Count == 0)
                {
                    return;   // nothing on it: no prompt over every fallen body
                }
                Animator animator = GetComponentInChildren<Animator>();
                Transform hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                Container = (hips != null ? hips : transform).gameObject.AddComponent<LootContainer>();
                Container.Kind = ContainerKind.Body;
                Container.Label = NameOf(gameObject);
                Container.Taken += OnTaken;
            }
            Container.Items.Clear();   // (the same list: a window may be open on it)
            Container.Items.AddRange(items);
        }

        /// <summary>All there was on him when he fell: what he carried, and what he wears that is not in that.</summary>
        private List<string> Everything()
        {
            var items = new List<string>();
            var carriedIds = new HashSet<string>();
            if (_carried != null)
            {
                foreach (string token in _carried.Items)
                {
                    items.Add(token);
                    carriedIds.Add(ItemToken.IdOf(token));
                }
            }
            foreach (IWornItem worn in GetComponentsInChildren<IWornItem>())
            {
                if (worn.IsWorn && !string.IsNullOrEmpty(worn.WornItemId) && !carriedIds.Contains(worn.WornItemId) && !_lost.Contains(worn.WornItemId))
                {
                    items.Add(worn.WornItemId);
                }
            }
            return items;
        }

        /// <summary>What the loot window calls the body: its prefab's name, without Unity's "(Clone)" or the session's "Networked".</summary>
        public static string NameOf(GameObject body)
        {
            string name = body.name.Replace("(Clone)", "").Trim();
            name = name.StartsWith("Networked") ? name.Substring("Networked".Length) : name;
            int variant = name.IndexOf('_');
            return variant > 0 ? name.Substring(0, variant) : name;   // one of several makes of it (Hobo_1_Pole is a Hobo)
        }

        /// <summary>
        /// How many of <paramref name="token"/> there were on the body, fallen here or not (the server's check: a dedicated server's copy is never told it
        /// fell). What has been taken is counted too, as long as a worn piece's model is still on it or it is in his list: the server keeps the takes.
        /// </summary>
        public int Holds(string token)
        {
            int count = 0;
            foreach (string each in Everything())
            {
                if (each == token)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Whether <paramref name="token"/> has been taken off him (of several alike, whether any has).</summary>
        public bool IsTaken(string token) => _taken.Contains(token);

        /// <summary>Whether <paramref name="token"/> is still on the fallen body, to be taken.</summary>
        public bool Offers(string token) => Container != null && Container.Items.Contains(token);

        /// <summary>
        /// A player's ask for <paramref name="token"/> (LootSearcher): given at once outside a session (true: it leaves the list), or asked of the
        /// server in one (false: it stays listed until the server's answer takes it off, <see cref="Taken"/>).
        /// </summary>
        public bool Give(string token, Inventory looter)
        {
            string itemId = ItemToken.IdOf(token);
            ItemInstanceData data = ItemToken.DataOf(token);
            if (!Offers(token) || looter == null || !looter.CanPickUp(itemId, data))
            {
                return false;
            }
            if (Relay != null && Relay.IsShared)
            {
                _asked.Ask(token, looter);
                Relay.AskToTake(token);
                return false;
            }
            return looter.PickUp(itemId, data);
        }

        /// <summary>
        /// The server's word that <paramref name="token"/> is taken: off the list and off the body, here; into this machine's inventory that
        /// asked for it when it went to this machine's player (<paramref name="byThisMachine"/>).
        /// </summary>
        public void Taken(string token, bool byThisMachine)
        {
            _taken.Add(token);
            if (byThisMachine)
            {
                Inventory into = _asked.Answer(token);
                string itemId = ItemToken.IdOf(token);
                ItemInstanceData data = ItemToken.DataOf(token);
                if (into != null && !into.PickUp(itemId, data))
                {
                    into.AddOrSetDown(itemId, data);   // ("take all" asks for each thing that fits; all of them together may not)
                }
            }
            if (Container != null)
            {
                Container.Items.Remove(token);
            }
            TakeOff(token);
        }

        /// <summary>A thing no longer on the body by any take (its weapon fell, a hat went with the head): off the list, here.</summary>
        public void Lose(string token)
        {
            WatchCarried();
            string itemId = ItemToken.IdOf(token);
            _lost.Add(itemId);   // (its model may still be on him for the rest of this frame)
            bool carried = _carried != null && (_carried.Spend(token) || _carried.SpendOne(itemId));   // ...and the list going down lists him anew
            if (!carried && Container != null)
            {
                Container.Items.Remove(token);
            }
        }

        private void OnTaken(string token)
        {
            _taken.Add(token);
            TakeOff(token);
        }

        /// <summary>
        /// Takes the worn piece off the body (its model goes; a helmet uncovers the hair), unless another like it is still on him: the one in his pocket went
        /// first.
        /// </summary>
        private void TakeOff(string token)
        {
            string itemId = ItemToken.IdOf(token);
            int left = 0;
            foreach (string each in Everything())
            {
                if (ItemToken.IdOf(each) == itemId) left++;
            }
            foreach (string each in _taken)
            {
                if (ItemToken.IdOf(each) == itemId) left--;
            }
            if (left > 0)
            {
                return;
            }
            foreach (IWornItem worn in GetComponentsInChildren<IWornItem>())
            {
                if (worn.IsWorn && worn.WornItemId == itemId && worn is IEquippableItem equippable)
                {
                    equippable.OnUnequip(gameObject);
                    return;
                }
            }
        }
    }

    /// <summary>Carries a take from a fallen body to the server, in a session (NetworkedCorpseLoot).</summary>
    public interface ICorpseLootRelay
    {
        bool IsShared { get; }

        void AskToTake(string token);
    }
}
