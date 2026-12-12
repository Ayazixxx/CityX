using System.Collections.Concurrent;
using System.Threading;

namespace CityX.Core
{
    /// <summary>
    /// WHAT IS WORKED OUT ONCE AND KEPT, IN BOUNDS, WITHOUT THROWING OUT WHAT IS IN USE. Something kept by "clear the lot when it is
    /// full" loses, each time it fills, everything about the buildings standing round the player with what was left behind streets ago,
    /// and whoever asks next works it all out again where they stand: a blow on a wall asks for the bridges of every building near it,
    /// on the main thread, and with those just thrown out that one blow took 30 to 46 ms (WindowSprayFramePlayTests, late in a full run).
    ///
    /// Two ages instead. What is new, or was asked for lately, is young; when the young age is full the old one is dropped and the
    /// young becomes the old; anything asked for while old is young again. So a thing goes only after a whole age in which nobody
    /// asked for it, and never more than twice <c>ageSize</c> things are kept. Safe from several threads at once (chunks are built on
    /// workers while the game thread asks).
    /// </summary>
    public sealed class KeptInUse<TKey, TValue>
    {
        private sealed class Age
        {
            public readonly ConcurrentDictionary<TKey, TValue> Kept = new ConcurrentDictionary<TKey, TValue>();

            /// <summary>How many it holds, counted as they are added (a concurrent dictionary's own count locks all of it).</summary>
            public int Count;
        }

        private readonly int _ageSize;
        private readonly object _turn = new object();
        private volatile Age _young = new Age();
        private volatile Age _old = new Age();

        public KeptInUse(int ageSize)
        {
            _ageSize = ageSize;
        }

        /// <summary>How many are kept, of both ages.</summary>
        public int Count => _young.Kept.Count + _old.Kept.Count;

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (_young.Kept.TryGetValue(key, out value))
            {
                return true;
            }
            if (_old.Kept.TryGetValue(key, out value))
            {
                Keep(key, value);   // in use: it stays through the next turn of the ages
                return true;
            }
            return false;
        }

        public void Keep(TKey key, TValue value)
        {
            Age young = _young;
            if (young.Count >= _ageSize)
            {
                lock (_turn)
                {
                    if (ReferenceEquals(young, _young))
                    {
                        _old = young;
                        _young = new Age();
                    }
                }
                young = _young;
            }
            if (young.Kept.TryAdd(key, value))
            {
                Interlocked.Increment(ref young.Count);
            }
            else
            {
                young.Kept[key] = value;
            }
        }

        public void Clear()
        {
            lock (_turn)
            {
                _old = new Age();
                _young = new Age();
            }
        }
    }
}
