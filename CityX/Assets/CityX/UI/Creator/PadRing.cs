using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>The ring at the pointer on a drawing pad, as big as the brush: a light line inside a dark one, so it shows on any colour, no thicker on a big brush.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PadRing : MaskableGraphic
    {
        private const int Segments = 48;

        private const float Line = 1.0f;

        private static readonly Color32 Light = new Color32(245, 245, 245, 255), Dark = new Color32(20, 20, 25, 255);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = rect.width * 0.5f;
            Ring(vh, rect.center, Mathf.Max(0.0f, radius - Line), radius, Light);
            Ring(vh, rect.center, radius, radius + Line, Dark);
        }

        private static void Ring(VertexHelper vh, Vector2 middle, float from, float to, Color32 colour)
        {
            int first = vh.currentVertCount;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * Mathf.PI * 2.0f / Segments;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(middle + way * from, colour, Vector2.zero);
                vh.AddVert(middle + way * to, colour, Vector2.zero);
                if (i > 0)
                {
                    int at = first + i * 2;
                    vh.AddTriangle(at - 2, at - 1, at + 1);
                    vh.AddTriangle(at - 2, at + 1, at);
                }
            }
        }
    }
}
