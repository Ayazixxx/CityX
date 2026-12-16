using System.Collections.Generic;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// Draws the creator's tool icons (brush, bucket, eyedropper, select), and the pencil of its
    /// draw-your-own pupil and the knobs of its face parts, into small textures. Ported from character_creator/tool_icon.gd.
    ///
    /// PROCEDURAL RATHER THAN IMPORTED ART, which is how this project draws
    /// everything else: the weapons, the buildings and the character itself are
    /// all built in code, and a pair of PNGs for two buttons would be the only
    /// hand-drawn assets in the repository.
    ///
    /// Godot got these by rendering a Control's _draw() into a throwaway
    /// SubViewport and capturing the result. Unity has no equivalent that works
    /// outside play mode, so the same handful of shapes are rasterised straight
    /// into a Texture2D here. The coordinates below are tool_icon.gd's own,
    /// unchanged, including its y-down screen convention -- <see cref="Plot"/>
    /// is the only place the flip to Unity's y-up texture happens.
    /// </summary>
    public static class ToolIcons
    {
        /// <summary>tool_icon.gd's own TOOL_ICON_SIZE.</summary>
        public const int Size = 64;

        /// <summary>Samples per pixel per axis. Three is enough to hide the stair-steps.</summary>
        private const int Samples = 3;

        /// <summary>The picture of something to draw yourself.</summary>
        public const string Pencil = "pencil";

        /// <summary>The two knobs on the box round a part of the face (FacePlacing): one turns it, one sizes it.</summary>
        public const string Turn = "turn", Resize = "resize";

        private static readonly Color Stroke = new Color(0.9f, 0.92f, 1.0f, 1.0f);
        private static readonly Color Accent = new Color(0.55f, 0.75f, 1.0f, 1.0f);
        private static readonly Color Metal = new Color(0.62f, 0.64f, 0.7f, 1.0f);

        public static Texture2D Build(string kind)
        {
            var shapes = new List<Shape>();
            switch (kind)
            {
                case "bucket": Bucket(shapes); break;
                case "eyedropper": Eyedropper(shapes); break;
                case "select": Select(shapes); break;
                case Pencil: PencilLeaning(shapes); break;
                case Turn: TurnKnob(shapes); break;
                case Resize: ResizeKnob(shapes); break;
                default: Brush(shapes); break;
            }
            return Rasterise(shapes);
        }

        /// <summary>
        /// A diagonal handle, a wide flat-tipped bristle wedge, a metal
        /// ferrule band CROSSING both, and a paint tint merged onto the
        /// bristle tip itself.
        ///
        /// SAME BUG REPORT TWICE NOW: "change the paintbrush icon into a
        /// paintbrush instead of a toothbrush." The previous fix drew the
        /// ferrule BEFORE the bristle polygon -- <see cref="Rasterise"/>
        /// paints shapes in order, so the bristle polygon painted directly
        /// on top of it and completely hid it (confirmed by actually
        /// rendering it upscaled: no crossing band is visible at all, just
        /// a thin shaft smoothly widening into a triangle -- an ice-cream
        /// cone / lollipop silhouette, not a paintbrush). Fixed by drawing
        /// the ferrule LAST, on top of the bristles, so the crossing band
        /// is actually visible. Also blunted the bristle tip (a trapezoid,
        /// not a triangle to a single point) since a real brush's bristles
        /// end in a short flat/rounded edge, not a needle -- a sharp point
        /// is what made it read as a cone even with the ferrule restored.
        /// The paint accent now tints the tip trapezoid directly rather
        /// than floating a separate circle past it, which used to read as
        /// a candy stuck on top of the cone.
        /// </summary>
        private static void Brush(List<Shape> shapes)
        {
            // Handle: a plain diagonal shaft, narrow.
            shapes.Add(Shape.Line(new Vector2(10, 56), new Vector2(26, 38), Stroke, 5.0f));

            // Bristles: a wedge from a wide base near the handle's own end
            // to a shorter, blunt (flat, not pointed) tip -- wider than the
            // handle at the base, and not tapering to a single spike.
            shapes.Add(Shape.Polygon(new[]
            {
                new Vector2(20, 32), new Vector2(32, 44),
                new Vector2(50, 20), new Vector2(44, 15),
            }, Stroke));

            // The last inch of bristle, tinted as if freshly dipped --
            // overlapping the bristle wedge's own tip rather than a
            // separate shape floating past it.
            shapes.Add(Shape.Polygon(new[]
            {
                new Vector2(29, 40), new Vector2(35, 45),
                new Vector2(50, 20), new Vector2(44, 15),
            }, Accent));

            // Ferrule: a short metal band CROSSING the handle/bristle
            // boundary (perpendicular to the handle, not parallel to it),
            // drawn LAST so it actually shows up over both instead of
            // being painted over.
            shapes.Add(Shape.Line(new Vector2(21, 33), new Vector2(33, 45), Metal, 7.0f));
        }

        /// <summary>A yellow pencil leaning up to the right, its point at the bottom left: the one on a character's card (CharacterSelectBuilder), larger.</summary>
        private static void PencilLeaning(List<Shape> shapes)
        {
            Vector2 tip = new Vector2(9.0f, 55.0f), along = new Vector2(0.7071f, -0.7071f), across = new Vector2(0.7071f, 0.7071f);
            void Piece(float from, float to, float wideFrom, float wideTo, Color tint)
            {
                shapes.Add(Shape.Polygon(new[]
                {
                    tip + along * from - across * wideFrom, tip + along * from + across * wideFrom,
                    tip + along * to + across * wideTo, tip + along * to - across * wideTo,
                }, tint));
            }
            Piece(0.0f, 17.0f, 0.0f, 8.0f, new Color(0.93f, 0.82f, 0.62f, 1.0f));
            Piece(0.0f, 6.0f, 0.0f, 2.8f, new Color(0.16f, 0.16f, 0.20f, 1.0f));
            Piece(17.0f, 48.0f, 8.0f, 8.0f, new Color(0.96f, 0.76f, 0.18f, 1.0f));
            Piece(17.0f, 48.0f, 2.6f, 2.6f, new Color(1.0f, 0.86f, 0.42f, 1.0f));
            Piece(48.0f, 53.0f, 8.0f, 8.0f, Metal);
            Piece(53.0f, 61.0f, 8.0f, 7.0f, new Color(0.93f, 0.48f, 0.52f, 1.0f));
        }

        private static readonly Color KnobDark = new Color(0.08f, 0.08f, 0.10f, 1.0f);

        /// <summary>A white knob with a dark rim, for a dark sign on it.</summary>
        private static void Knob(List<Shape> shapes)
        {
            shapes.Add(Shape.Circle(new Vector2(32, 32), 31.0f, KnobDark));
            shapes.Add(Shape.Circle(new Vector2(32, 32), 27.0f, Color.white));
        }

        /// <summary>An arrow's head, its point <paramref name="along"/> from the middle of its base.</summary>
        private static Shape Head(Vector2 at, Vector2 along, float wide)
        {
            Vector2 side = new Vector2(-along.y, along.x).normalized * wide;
            return Shape.Polygon(new[] { at + along, at + side, at - side }, KnobDark);
        }

        /// <summary>An arrow going most of the way round.</summary>
        private static void TurnKnob(List<Shape> shapes)
        {
            const float Radius = 14.0f, From = 0.9f, To = 5.5f;
            var middle = new Vector2(32, 32);
            Knob(shapes);
            shapes.Add(Shape.Arc(middle, Radius, From, To, KnobDark, 5.0f));
            shapes.Add(Head(middle + new Vector2(Mathf.Cos(To), Mathf.Sin(To)) * Radius, new Vector2(-Mathf.Sin(To), Mathf.Cos(To)) * 12.0f, 8.0f));
        }

        /// <summary>An arrow pointing both ways, out from the part's corner and in to it.</summary>
        private static void ResizeKnob(List<Shape> shapes)
        {
            Knob(shapes);
            shapes.Add(Shape.Line(new Vector2(24, 40), new Vector2(40, 24), KnobDark, 5.0f));
            shapes.Add(Head(new Vector2(39, 25), new Vector2(9, -9), 8.0f));
            shapes.Add(Head(new Vector2(25, 39), new Vector2(-9, 9), 8.0f));
        }

        /// <summary>The select tool: a wand with a four-pointed star at its tip and two sparks beside it.</summary>
        private static void Select(List<Shape> shapes)
        {
            shapes.Add(Shape.Line(new Vector2(11, 55), new Vector2(36, 30), Stroke, 5.0f));
            // The star, as two diamonds crossed (each is convex).
            shapes.Add(Shape.Polygon(new[]
            {
                new Vector2(45, 5), new Vector2(49, 20), new Vector2(45, 35), new Vector2(41, 20),
            }, Accent));
            shapes.Add(Shape.Polygon(new[]
            {
                new Vector2(30, 20), new Vector2(45, 16), new Vector2(60, 20), new Vector2(45, 24),
            }, Accent));
            shapes.Add(Shape.Circle(new Vector2(22, 13), 2.5f, Accent));
            shapes.Add(Shape.Circle(new Vector2(55, 42), 2.5f, Accent));
        }

        /// <summary>A trapezoid pail with a rim, a top handle arc and a drip below.</summary>
        private static void Bucket(List<Shape> shapes)
        {
            shapes.Add(Shape.Polygon(new[]
            {
                new Vector2(16, 26), new Vector2(48, 26),
                new Vector2(42, 54), new Vector2(22, 54),
            }, Stroke));
            shapes.Add(Shape.Line(new Vector2(14, 26), new Vector2(50, 26), Accent, 4.0f));
            shapes.Add(Shape.Arc(new Vector2(32, 22), 13.0f,
                Mathf.PI + 0.3f, Mathf.PI * 2.0f - 0.3f, Accent, 3.0f));
            shapes.Add(Shape.Circle(new Vector2(32, 59), 2.5f, Accent));
        }

        /// <summary>A round bulb, a diagonal glass stem, a tapered tip and a falling drop.</summary>
        private static void Eyedropper(List<Shape> shapes)
        {
            shapes.Add(Shape.Circle(new Vector2(18, 14), 9.0f, Accent));
            shapes.Add(Shape.Line(new Vector2(23, 20), new Vector2(44, 41), Stroke, 6.0f));
            shapes.Add(Shape.Line(new Vector2(44, 41), new Vector2(51, 48), Stroke, 3.0f));
            shapes.Add(Shape.Circle(new Vector2(53, 55), 3.0f, Accent));
        }

        // --- the rasteriser ---

        /// <summary>
        /// Paints the shapes over each other in order, the way a canvas does,
        /// rather than picking a winner per pixel -- the brush's ferrule is
        /// drawn ON TOP of its handle and the two overlap deliberately.
        /// </summary>
        private static Texture2D Rasterise(List<Shape> shapes)
        {
            var pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Color accumulated = new Color(0.0f, 0.0f, 0.0f, 0.0f);
                    foreach (Shape shape in shapes)
                    {
                        float coverage = Coverage(shape, x, y);
                        if (coverage <= 0.0f)
                        {
                            continue;
                        }
                        Color over = shape.Tint;
                        float alpha = coverage;
                        accumulated.r = Mathf.Lerp(accumulated.r, over.r, alpha);
                        accumulated.g = Mathf.Lerp(accumulated.g, over.g, alpha);
                        accumulated.b = Mathf.Lerp(accumulated.b, over.b, alpha);
                        accumulated.a = accumulated.a + alpha * (1.0f - accumulated.a);
                    }
                    Plot(pixels, x, y, accumulated);
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "CityXToolIcon",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// The one place the coordinate systems meet: the shapes are all in
        /// Godot's y-down screen space, and a Texture2D's first row is its
        /// bottom one.
        /// </summary>
        private static void Plot(Color[] pixels, int x, int y, Color colour)
        {
            pixels[(Size - 1 - y) * Size + x] = colour;
        }

        private static float Coverage(Shape shape, int x, int y)
        {
            int inside = 0;
            for (int sy = 0; sy < Samples; sy++)
            {
                for (int sx = 0; sx < Samples; sx++)
                {
                    var point = new Vector2(
                        x + (sx + 0.5f) / Samples,
                        y + (sy + 0.5f) / Samples);
                    if (shape.Contains(point))
                    {
                        inside++;
                    }
                }
            }
            return inside / (float)(Samples * Samples);
        }

        private enum Kind { Line, Polygon, Circle, Arc }

        private readonly struct Shape
        {
            private readonly Kind _kind;
            private readonly Vector2 _a;
            private readonly Vector2 _b;
            private readonly float _radius;
            private readonly float _width;
            private readonly float _from;
            private readonly float _to;
            private readonly Vector2[] _points;

            public readonly Color Tint;

            private Shape(Kind kind, Vector2 a, Vector2 b, float radius, float width,
                float from, float to, Vector2[] points, Color tint)
            {
                _kind = kind;
                _a = a;
                _b = b;
                _radius = radius;
                _width = width;
                _from = from;
                _to = to;
                _points = points;
                Tint = tint;
            }

            public static Shape Line(Vector2 a, Vector2 b, Color tint, float width) =>
                new Shape(Kind.Line, a, b, 0.0f, width, 0.0f, 0.0f, null, tint);

            public static Shape Polygon(Vector2[] points, Color tint) =>
                new Shape(Kind.Polygon, Vector2.zero, Vector2.zero, 0.0f, 0.0f, 0.0f, 0.0f,
                    points, tint);

            public static Shape Circle(Vector2 centre, float radius, Color tint) =>
                new Shape(Kind.Circle, centre, Vector2.zero, radius, 0.0f, 0.0f, 0.0f, null, tint);

            public static Shape Arc(Vector2 centre, float radius, float from, float to,
                Color tint, float width) =>
                new Shape(Kind.Arc, centre, Vector2.zero, radius, width, from, to, null, tint);

            public bool Contains(Vector2 point)
            {
                switch (_kind)
                {
                    case Kind.Line:
                        return IconGeometry.DistanceToSegment(point, _a, _b) <= _width * 0.5f;
                    case Kind.Circle:
                        return Vector2.Distance(point, _a) <= _radius;
                    case Kind.Arc:
                        return InArc(point);
                    default:
                        return IconGeometry.InPolygon(_points, point);
                }
            }

            private bool InArc(Vector2 point)
            {
                Vector2 offset = point - _a;
                if (Mathf.Abs(offset.magnitude - _radius) > _width * 0.5f)
                {
                    return false;
                }
                // Wrapped into [from, from + sweep], so an arc that crosses zero
                // is one range rather than two.
                float angle = Mathf.Atan2(offset.y, offset.x);
                float sweep = _to - _from;
                float relative = Mathf.Repeat(angle - _from, Mathf.PI * 2.0f);
                return relative <= sweep;
            }
        }
    }
}
