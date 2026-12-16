using System;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The line round the part of the face that is put by hand, lying on the head, and the stem to the knob over it (FacePlacing): light, inside a dark one, so it
    /// shows on any paint.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FaceBox : MaskableGraphic
    {
        private const float Line = 1.6f, DarkLine = 3.6f;

        private static readonly Color Dark = new Color(0.05f, 0.05f, 0.07f, 1.0f);

        private Vector2[] _points = Array.Empty<Vector2>();

        [NonSerialized] public bool HasAStem;

        [NonSerialized] public Vector2 StemFrom, StemTo;

        /// <summary>Puts the line through these places in the world, <paramref name="seen"/> where they are in its own space.</summary>
        public void Lay(Vector3[] places, Func<Vector3, Vector2> seen)
        {
            if (_points.Length != places.Length) _points = new Vector2[places.Length];
            for (int i = 0; i < places.Length; i++) _points[i] = seen(places[i]);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color dark = Dark;
            dark.a = color.a;
            Draw(vh, DarkLine, dark);
            Draw(vh, Line, color);
        }

        private void Draw(VertexHelper vh, float wide, Color32 colour)
        {
            if (HasAStem) AddLine(vh, StemFrom, StemTo, wide, colour);
            int first = vh.currentVertCount, count = _points.Length;
            for (int i = 0; i < count; i++)   // one band round, its corners whole: pieces laid over each other would show where it is faint
            {
                Vector2 at = _points[i], before = (at - _points[(i + count - 1) % count]).normalized, after = (_points[(i + 1) % count] - at).normalized;
                Vector2 across = new Vector2(-(before + after).y, (before + after).x).normalized;
                across *= wide * 0.5f / Mathf.Max(0.5f, Vector2.Dot(across, new Vector2(-after.y, after.x)));
                vh.AddVert(at - across, colour, Vector2.zero);
                vh.AddVert(at + across, colour, Vector2.zero);
                int a = first + i * 2, b = first + (i + 1) % count * 2;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        private static void AddLine(VertexHelper vh, Vector2 from, Vector2 to, float wide, Color32 colour)
        {
            Vector2 along = (to - from).normalized, across = new Vector2(-along.y, along.x) * (wide * 0.5f);
            int first = vh.currentVertCount;
            vh.AddVert(from - across, colour, Vector2.zero);
            vh.AddVert(from + across, colour, Vector2.zero);
            vh.AddVert(to + across, colour, Vector2.zero);
            vh.AddVert(to - across, colour, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
