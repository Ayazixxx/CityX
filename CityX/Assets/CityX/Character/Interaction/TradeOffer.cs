using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// A TRADE BEING PUT TOGETHER (docs/HOBO_TALK.md; owner, 2026-11-27: "make the trading menu just like the steam trade menu but with our ingame
    /// items"): what the player puts in from their bag and what they ask for from the other's, one item a click, either taken back with a click.
    /// Items are counted one by one (two bottles are two entries), each an ItemToken, so a broken one is not a whole one. Plain: the window (UI's
    /// TradeWindowView) shows it, the talker (<see cref="NpcTalker"/>) sends it.
    /// </summary>
    public sealed class TradeOffer
    {
        /// <summary>The player's side: what they give.</summary>
        public readonly List<string> Yours = new List<string>();

        /// <summary>The other side: what the player asks for.</summary>
        public readonly List<string> Theirs = new List<string>();

        /// <summary>The most on either side of one trade (the server refuses more).</summary>
        public const int MostASide = 20;

        /// <summary>The most different things on either side: the window has a tile for each, so nothing is given away unseen.</summary>
        public const int MostKindsASide = 12;

        /// <summary>One tile of the window: so many of one thing.</summary>
        public readonly struct Stack
        {
            public readonly string Token;

            /// <summary>What he uses it for, or null (NpcGear.UsesOf).</summary>
            public readonly string Use;

            public readonly int Count;

            /// <summary>Where the first of them stands in the list the stacks were made of.</summary>
            public readonly int First;

            public Stack(string token, string use, int count, int first)
            {
                Token = token;
                Use = use;
                Count = count;
                First = first;
            }
        }

        /// <summary><paramref name="items"/> a stack to a kind, in the order each first comes; two used differently are two kinds.</summary>
        public static List<Stack> Stacks(IList<string> items, IList<string> uses = null)
        {
            var stacks = new List<Stack>();
            for (int i = 0; i < items.Count; i++)
            {
                string token = items[i], use = uses?[i];
                int at = stacks.FindIndex(stack => stack.Token == token && stack.Use == use);
                if (at < 0) stacks.Add(new Stack(token, use, 1, i));
                else stacks[at] = new Stack(token, use, stacks[at].Count + 1, stacks[at].First);
            }
            return stacks;
        }

        public bool IsEmpty => Yours.Count == 0 && Theirs.Count == 0;

        public void Clear()
        {
            Yours.Clear();
            Theirs.Clear();
        }

        /// <summary>What of <paramref name="have"/> is not in <paramref name="offered"/> yet, in order (each offered entry hides one of the same).</summary>
        public static List<string> NotOffered(IList<string> have, IList<string> offered) => WhichNotOffered(have, offered).ConvertAll(index => have[index]);

        /// <summary>The same by their places in <paramref name="have"/>.</summary>
        public static List<int> WhichNotOffered(IList<string> have, IList<string> offered)
        {
            var hidden = new Dictionary<string, int>();
            foreach (string id in offered)
            {
                hidden.TryGetValue(id, out int count);
                hidden[id] = count + 1;
            }
            var left = new List<int>();
            for (int i = 0; i < have.Count; i++)
            {
                if (hidden.TryGetValue(have[i], out int count) && count > 0)
                {
                    hidden[have[i]] = count - 1;
                    continue;
                }
                left.Add(i);
            }
            return left;
        }

        /// <summary>
        /// Puts the <paramref name="index"/>-th of <paramref name="have"/> that is not offered yet on that side. False if there is none, or no room.
        /// </summary>
        public bool Put(IList<string> have, int index, bool yours)
        {
            List<string> side = yours ? Yours : Theirs;
            List<string> left = NotOffered(have, side);
            if (index < 0 || index >= left.Count || side.Count >= MostASide
                || !side.Contains(left[index]) && Stacks(side).Count >= MostKindsASide)
            {
                return false;
            }
            side.Add(left[index]);
            return true;
        }

        /// <summary>Takes the <paramref name="index"/>-th item back off that side.</summary>
        public bool TakeBack(int index, bool yours)
        {
            List<string> side = yours ? Yours : Theirs;
            if (index < 0 || index >= side.Count)
            {
                return false;
            }
            side.RemoveAt(index);
            return true;
        }

        /// <summary>Drops from each side what its owner no longer has (a bottle thrown, an item used while the window was open).</summary>
        public void KeepTo(IList<string> mine, IList<string> theirs)
        {
            Trim(Yours, mine);
            Trim(Theirs, theirs);
        }

        private static void Trim(List<string> side, IList<string> have)
        {
            var left = new Dictionary<string, int>();
            foreach (string id in have)
            {
                left.TryGetValue(id, out int count);
                left[id] = count + 1;
            }
            for (int i = 0; i < side.Count; i++)
            {
                if (left.TryGetValue(side[i], out int count) && count > 0)
                {
                    left[side[i]] = count - 1;
                }
                else
                {
                    side.RemoveAt(i--);
                }
            }
        }

        /// <summary>
        /// <paramref name="had"/> after giving away <paramref name="away"/> and taking in <paramref name="taken"/>, or null if any of what goes away
        /// was not there (the other side changed meanwhile: the trade is off).
        /// </summary>
        public static List<string> After(IList<string> had, IList<string> away, IList<string> taken)
        {
            var left = new List<string>(had);
            foreach (string id in away)
            {
                if (!left.Remove(id))
                {
                    return null;
                }
            }
            left.AddRange(taken);
            return left;
        }
    }
}
