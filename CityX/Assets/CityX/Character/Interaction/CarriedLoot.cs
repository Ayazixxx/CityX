using System.Collections.Generic;
using CityX.Items;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a body carries (docs/LOOTING.md, bodies). A hobo's is everything he has (docs/HOBO_TALK.md): his weapon, what he wears and what is in his
    /// pockets, in that order, each as an <see cref="ItemToken"/>. What he holds and wears follows from it (NpcGear), it is spent as it is used (a
    /// bottle thrown), it is what he trades, and what is left is found on his body (CorpseLoot). Every machine keeps its own copy of the list the same
    /// way (NetworkedCorpseLoot).
    /// </summary>
    public sealed class CarriedLoot : MonoBehaviour
    {
        /// <summary>The most one body carries: a trade window shows no more of it.</summary>
        public const int Most = 20;

        [Tooltip("Items carried, one entry each (three glass bottles are three entries).")]
        public List<string> Items = new List<string>();

        /// <summary>Raised with every change of the list.</summary>
        public event System.Action Changed;

        /// <summary>How many times it has changed: what a machine has told the others of is remembered by it.</summary>
        public int Version { get; private set; }

        /// <summary>The list has come from the session: it stands as it is, and nothing this machine would have rolled is added to it.</summary>
        public bool Heard { get; private set; }

        /// <summary>How many of <paramref name="token"/> are carried, in just that state.</summary>
        public int Count(string token)
        {
            int count = 0;
            foreach (string each in Items)
            {
                if (each == token)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>One <paramref name="token"/> gone (thrown, dropped, broken to nothing): false when none was carried.</summary>
        public bool Spend(string token)
        {
            if (!Items.Remove(token))
            {
                return false;
            }
            Tell();
            return true;
        }

        /// <summary>One thing of <paramref name="itemId"/>, whatever its state, gone.</summary>
        public bool SpendOne(string itemId)
        {
            int at = Items.FindIndex(token => ItemToken.IdOf(token) == itemId);
            return at >= 0 && Spend(Items[at]);
        }

        /// <summary>Puts <paramref name="tokens"/> in at <paramref name="index"/>, in order.</summary>
        public void Insert(int index, params string[] tokens)
        {
            if (tokens.Length > 0)
            {
                Items.InsertRange(Mathf.Clamp(index, 0, Items.Count), tokens);
                Tell();
            }
        }

        /// <summary>The first <paramref name="was"/> is now in another state (a bottle broken in the hand), in its place in the list.</summary>
        public void Restate(string was, string now)
        {
            int at = Items.IndexOf(was);
            if (at >= 0 && was != now)
            {
                Items[at] = now;
                Tell();
            }
        }

        public void Replace(IList<string> items)
        {
            if (SameAs(items))
            {
                return;
            }
            Items = new List<string>(items);
            Tell();
        }

        /// <summary>The list as the session has it.</summary>
        public void Hear(IList<string> items)
        {
            Heard = true;
            Replace(items);
        }

        private bool SameAs(IList<string> items)
        {
            if (items.Count != Items.Count)
            {
                return false;
            }
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != items[i])
                {
                    return false;
                }
            }
            return true;
        }

        private void Tell()
        {
            Version++;
            Changed?.Invoke();
        }
    }
}
