using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// What a body's owner did, each thing with the time on the owner's clock at which it was done, kept until the copy is shown at that time
    /// (docs/MULTIPLAYER_MOVEMENT.md, "In step"). They come out in the order of those times, whatever order they came in; things done at the
    /// same time, in the order they came. Nothing waits for ever: after <c>longest</c> seconds a thing comes out even if the copy has not got
    /// there (a body standing still is told of only now and then).
    /// </summary>
    public sealed class HeldUntilShown<T>
    {
        private struct Entry
        {
            public double Time, Heard;
            public T What;
        }

        private readonly List<Entry> _held = new List<Entry>();

        public int Count => _held.Count;

        public void Clear() => _held.Clear();

        /// <summary>Keeps what was done at <paramref name="time"/> (the owner's clock), heard of at <paramref name="now"/> (this machine's).</summary>
        public void Hold(double time, double now, T what)
        {
            int at = _held.Count;
            while (at > 0 && _held[at - 1].Time > time)
            {
                at--;
            }
            // Only the first in line is looked at, so what comes in late ahead of others must not keep them waiting longer than they would have.
            double heard = at < _held.Count ? System.Math.Min(now, _held[at].Heard) : now;
            _held.Insert(at, new Entry { Time = time, Heard = heard, What = what });
        }

        /// <summary>
        /// The next thing to show, if its turn has come: the copy is shown at <paramref name="shown"/> (the owner's clock), or it has waited
        /// <paramref name="longest"/> seconds by now.
        /// </summary>
        public bool TakeDue(double shown, double now, float longest, out T what)
        {
            if (_held.Count == 0 || (_held[0].Time > shown && now - _held[0].Heard < longest))
            {
                what = default;
                return false;
            }
            what = _held[0].What;
            _held.RemoveAt(0);
            return true;
        }
    }
}
