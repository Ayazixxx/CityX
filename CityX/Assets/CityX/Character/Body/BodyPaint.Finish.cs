using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The paint's finish (<see cref="PaintFinish"/>): a second picture the atlas's size, holding for every texel how much it is metal, rubber,
    /// cloth and plastic, and the select tool that picks a painted patch to change the finish of.
    ///
    /// THERE IS NO FINISH MAP UNTIL A FINISH IS LAID. Nearly every body has none (every character made before 2026-12-08, every NPC), and
    /// a BodyPaint is also the canvas of a graffiti piece: those keep to the one picture, and their saved paint is the bytes it always was.
    ///
    /// THE PAINT REMEMBERS NO STROKES, only texels, so "what I painted" is found the way the bucket finds what to fill: the patch of one
    /// colour touching the click, over the whole body (<see cref="SelectAt"/>). The picked texels are marked in a picture of their own
    /// (<see cref="Picked"/>: the finish map's four channels are its four materials), which only the creator has and nothing saves: the
    /// shader flashes them, so what was picked is seen, until a slider moves; then they are picked quietly, so that what the slider does
    /// is seen (owner, 2026-12-08: "I dont get how it works what is the flashing").
    /// </summary>
    public sealed partial class BodyPaint
    {
        /// <summary>
        /// The mark (<see cref="Picked"/>) on a texel the select tool has just picked (it flashes), on a picked one a slider has since
        /// changed (it does not: the shader takes this near to 0 as not picked), and on every other.
        /// </summary>
        public const byte Selected = 255;
        public const byte PickedQuietly = 1;
        public const byte Unselected = 0;

        /// <summary>The finish map: red metal, green rubber, blue cloth, alpha plastic. Null until a finish is laid or a patch picked.</summary>
        public Texture2D Finish { get; private set; }

        /// <summary>What the select tool has picked, a mark a texel in its red. Null until a patch is first picked.</summary>
        public Texture2D Picked { get; private set; }

        /// <summary>A texel's bytes in saved paint, its finish's after them, and its finish's in paint saved before there was plastic.</summary>
        private const int PlainBytes = 4, FinishBytes = 4, FinishBytesBeforePlastic = 3;

        /// <summary>The finish the brush and the bucket lay with their colour.</summary>
        public PaintFinish BrushFinish;

        private Color32[] _finish;
        private bool _finishChanged;

        private byte[] _marks;
        private bool _marksChanged;
        private int[] _selection;
        private int _selectionCount;
        private bool _selecting;
        private Color32 _selectFrom;

        /// <summary>How many texels the select tool has picked.</summary>
        public int SelectionCount => _selectionCount;

        public bool HasSelection => _selectionCount > 0;

        /// <summary>Whether any of the paint has a finish.</summary>
        public bool HasFinish
        {
            get
            {
                if (_finish == null)
                {
                    return false;
                }
                foreach (Color32 texel in _finish)
                {
                    if (texel.r != 0 || texel.g != 0 || texel.b != 0 || texel.a != 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>The finish of whatever is painted where a ray hit.</summary>
        public PaintFinish FinishAt(Vector3 localPoint, int triangle)
        {
            return TexelAt(localPoint, triangle, out int texel) ? FinishOf(texel) : PaintFinish.None;
        }

        private PaintFinish FinishOf(int texel) => _finish != null ? PaintFinish.Of(_finish[texel]) : PaintFinish.None;

        private static bool SameFinish(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        private static Texture2D NewFinish(TextureFormat format) => new Texture2D(PaintAtlas.Width, PaintAtlas.Height, format, mipChain: false, linear: true)
        {
            // Amounts, not colours (linear), read as the atlas beside it is.
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
        };

        private void EnsureFinish()
        {
            if (_finish != null)
            {
                return;
            }
            _finish = new Color32[_pixels.Length];
            if (Finish == null)
            {
                Finish = NewFinish(TextureFormat.RGBA32);
            }
            _finishChanged = true;
        }

        private static Color32[] Plain(Color32[] finish)
        {
            System.Array.Clear(finish, 0, finish.Length);
            return finish;
        }

        /// <summary>The brush's finish on a texel it has just painted.</summary>
        private void LayFinish(int texel)
        {
            _finish[texel] = BrushFinish.Texel();
        }

        private void ShowFinish()
        {
            if (_marks != null && _marksChanged && Picked != null)
            {
                Picked.SetPixelData(_marks, 0);
                Picked.Apply(updateMipmaps: false);
                _marksChanged = false;
            }
            if (_finish == null || !_finishChanged || Finish == null)
            {
                return;
            }
            Finish.SetPixels32(_finish);
            Finish.Apply(updateMipmaps: false);
            _finishChanged = false;
        }

        // --- the select tool ---

        /// <summary>
        /// Picks the patch of one colour touching a hit, over the whole body as the bucket would fill it; <paramref name="add"/> keeps what is
        /// picked already (the mirror's patch on the other side). False when the hit is off the atlas.
        /// </summary>
        public bool SelectAt(Vector3 localPoint, int triangle, bool add = false)
        {
            if (!TexelAt(localPoint, triangle, out int seed))
            {
                return false;
            }
            FinishBucketFill();
            if (!add)
            {
                ClearSelection();
            }
            EnsureFinish();
            EnsureBucketLinks();
            _selection ??= new int[_pixels.Length];
            _marks ??= new byte[_pixels.Length];
            if (Picked == null)
            {
                Picked = NewFinish(TextureFormat.R8);
            }
            _selectFrom = _pixels[seed];
            _selecting = true;
            int reached = _selectionCount;
            Select(seed);
            while (reached < _selectionCount)
            {
                VisitNeighbours(_selection[reached++]);
            }
            _selecting = false;
            _marksChanged = true;
            return true;
        }

        /// <summary>Picks a texel of the colour being picked (each at most once: its mark is how one already picked is known).</summary>
        private void Select(int texel)
        {
            if (_marks[texel] != Unselected || !Same32(_pixels[texel], _selectFrom))
            {
                return;
            }
            _marks[texel] = Selected;
            _selection[_selectionCount++] = texel;
        }

        /// <summary>Lets go of what the select tool picked. Its finish stays as it was set.</summary>
        public void ClearSelection()
        {
            for (int i = 0; i < _selectionCount; i++)
            {
                _marks[_selection[i]] = Unselected;
            }
            _marksChanged = _marksChanged || _selectionCount > 0;
            _selectionCount = 0;
        }

        /// <summary>Gives everything picked a finish. It stays picked, and stops flashing.</summary>
        public void SetSelectionFinish(PaintFinish finish)
        {
            Color32 texel = finish.Texel();
            for (int i = 0; i < _selectionCount; i++)
            {
                _finish[_selection[i]] = texel;
                _marks[_selection[i]] = PickedQuietly;
            }
            _finishChanged = _finishChanged || _selectionCount > 0;
            _marksChanged = _marksChanged || _selectionCount > 0;
        }

        // --- worn, saved and undone ---

        /// <summary>An unpacked finish as a texture for a body that is only worn: compressed, and nothing of it kept in memory.</summary>
        public static Texture2D WornFinish(Color32[] finish)
        {
            Texture2D map = NewFinish(TextureFormat.RGBA32);
            map.SetPixels32(finish);
            map.Apply(updateMipmaps: false);
            Shrink(map);
            return map;
        }

        /// <summary>The finish as it is saved after the paint: four bytes a texel, in the atlas's order.</summary>
        private void WriteFinish(byte[] raw, int at)
        {
            for (int i = 0; i < _finish.Length; i++)
            {
                Color32 texel = _finish[i];
                raw[at++] = texel.r;
                raw[at++] = texel.g;
                raw[at++] = texel.b;
                raw[at++] = texel.a;
            }
        }

        /// <summary>A saved finish, <paramref name="bytes"/> a texel: three in paint saved before there was plastic, which has none.</summary>
        private static Color32[] ReadFinish(byte[] raw, int at, int texels, int bytes)
        {
            var finish = new Color32[texels];
            for (int i = 0; i < texels; i++)
            {
                finish[i] = new Color32(raw[at], raw[at + 1], raw[at + 2], bytes > FinishBytesBeforePlastic ? raw[at + 3] : (byte)0);
                at += bytes;
            }
            return finish;
        }

        /// <summary>Takes a whole finish as the paint's own, or plain paint with none (the brush and the undo hold on to the array).</summary>
        private void TakeFinish(Color32[] finish)
        {
            ClearSelection();
            if (finish == null)
            {
                if (_finish != null)
                {
                    Plain(_finish);
                    _finishChanged = true;
                }
                return;
            }
            EnsureFinish();
            System.Array.Copy(finish, _finish, _finish.Length);
            _finishChanged = true;
        }
    }
}
