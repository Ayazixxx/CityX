using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A garment's cloth read on a grid: one number a cell, or none (UnderCoat). Kept in one flat array, not a dictionary keyed by the cell: fitting
    /// one garment under another asks about very many cells, and a coat's fits take about half the time this way.
    /// </summary>
    public sealed class ClothGrid
    {
        private readonly int _x, _y, _across, _up;
        private readonly float[] _cells;

        /// <summary>For the cells from (<paramref name="x"/>, <paramref name="y"/>) to (<paramref name="lastX"/>, <paramref name="lastY"/>), both within; there is nothing outside them.</summary>
        public ClothGrid(int x, int y, int lastX, int lastY)
        {
            _x = x;
            _y = y;
            _across = Mathf.Max(0, lastX - x + 1);
            _up = Mathf.Max(0, lastY - y + 1);
            _cells = new float[_across * _up];
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = float.NaN;
            }
        }

        /// <summary>A grid of <paramref name="cell"/> metres over <paramref name="points"/> seen straight on (x, y).</summary>
        public static ClothGrid Over(Vector3[] points, float cell)
        {
            if (points.Length == 0)
            {
                return new ClothGrid(0, 0, -1, -1);
            }
            float left = float.MaxValue, right = float.MinValue, low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 p in points)
            {
                left = Mathf.Min(left, p.x);
                right = Mathf.Max(right, p.x);
                low = Mathf.Min(low, p.y);
                high = Mathf.Max(high, p.y);
            }
            return new ClothGrid(Mathf.FloorToInt(left / cell), Mathf.FloorToInt(low / cell), Mathf.FloorToInt(right / cell), Mathf.FloorToInt(high / cell));
        }

        /// <summary>How many cells have something.</summary>
        public int Count { get; private set; }

        public bool TryGet(int x, int y, out float value)
        {
            x -= _x;
            y -= _y;
            if (x < 0 || y < 0 || x >= _across || y >= _up)
            {
                value = 0.0f;
                return false;
            }
            value = _cells[y * _across + x];
            return !float.IsNaN(value);
        }

        /// <summary>The smallest of what is put in a cell is kept.</summary>
        public void KeepSmallest(int x, int y, float value)
        {
            if (!TryGet(x, y, out float there) || value < there)
            {
                Put(x, y, value);
            }
        }

        /// <summary>...or the largest.</summary>
        public void KeepLargest(int x, int y, float value)
        {
            if (!TryGet(x, y, out float there) || value > there)
            {
                Put(x, y, value);
            }
        }

        private void Put(int x, int y, float value)
        {
            x -= _x;
            y -= _y;
            if (x < 0 || y < 0 || x >= _across || y >= _up)
            {
                return;
            }
            int at = y * _across + x;
            if (float.IsNaN(_cells[at]))
            {
                Count++;
            }
            _cells[at] = value;
        }
    }
}
