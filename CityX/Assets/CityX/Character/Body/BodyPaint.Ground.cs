using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What lies under the paint: the colours the body's species has before anybody draws on it (SpeciesPaint). The eraser brings it back, and
    /// choosing another species in the creator changes it under what is drawn, which stays.
    /// </summary>
    public sealed partial class BodyPaint
    {
        /// <summary>Marks a texel an erasing fill has reached until the fill is done, so it is not taken for one still to erase. Nothing draws a body's alpha.</summary>
        private const byte PouredAlpha = 128;

        /// <summary>The brush and the bucket take paint off, down to the ground, instead of laying their colour.</summary>
        public bool Erasing;

        private SpeciesPaint _ground;

        private SpeciesPaint Ground => _ground ??= SpeciesPaint.Of(Core.Species.Human);

        /// <summary>The fill under way erases, and the texels it has reached are yet to be unmarked.</summary>
        private bool _fillErases;

        /// <summary>
        /// Puts the paint on another ground: every texel nobody has painted takes the new one's colour and finish, in the undo history too, so
        /// undoing a stroke made before shows the species there is now.
        /// </summary>
        public void StandOn(SpeciesPaint ground)
        {
            SpeciesPaint before = Ground;
            if (ground == before)
            {
                return;
            }
            FinishBucketFill();
            ClearSelection();
            _ground = ground;
            if (ground.Finish != null)
            {
                EnsureFinish();
            }
            Regrounded(_pixels, _finish, before, ground);
            _finishChanged = _finish != null;
            Reground(_undo, before, ground);
            Reground(_redo, before, ground);
            Apply();
        }

        private static void Reground(System.Collections.Generic.List<Snapshot> history, SpeciesPaint before, SpeciesPaint after)
        {
            for (int i = 0; i < history.Count; i++)
            {
                history[i] = new Snapshot(history[i].Pixels, Regrounded(history[i].Pixels, history[i].Finish, before, after));
            }
        }

        /// <summary>Moves unpainted texels over in place; returns the finish, made where there was none and the new ground has one.</summary>
        private static Color32[] Regrounded(Color32[] pixels, Color32[] finish, SpeciesPaint before, SpeciesPaint after)
        {
            Color32[] laid = finish ?? (after.Finish != null ? new Color32[pixels.Length] : null);
            for (int i = 0; i < pixels.Length; i++)
            {
                if (!SameFinish(pixels[i], before.Texels[i]) || !SameFinish(finish != null ? finish[i] : default, FinishIn(before, i)))
                {
                    continue;
                }
                pixels[i] = after.Texels[i];
                if (laid != null)
                {
                    laid[i] = FinishIn(after, i);
                }
            }
            return laid;
        }

        private static Color32 FinishIn(SpeciesPaint ground, int texel) => ground.Finish != null ? ground.Finish[texel] : default;

        private bool IsBare(int texel)
        {
            return SameFinish(_pixels[texel], Ground.Texels[texel]) && SameFinish(_finish != null ? _finish[texel] : default, FinishIn(Ground, texel));
        }

        /// <summary>Whether the brush as it is now touches the finish map.</summary>
        private bool BrushTouchesFinish => _finish != null || (Erasing ? Ground.Finish != null : !BrushFinish.IsNone);

        /// <summary>One texel under the brush: its colour and finish, or the ground's.</summary>
        private void Lay(int texel, Color32 colour, bool finishing)
        {
            _pixels[texel] = Erasing ? Ground.Texels[texel] : colour;
            if (finishing)
            {
                _finish[texel] = Erasing ? FinishIn(Ground, texel) : BrushFinish.Texel();
            }
        }

        /// <summary>One texel reached by an erasing fill.</summary>
        private void Uncover(int texel)
        {
            Color32 bare = Ground.Texels[texel];
            bare.a = PouredAlpha;
            _pixels[texel] = bare;
            if (_finish != null)
            {
                _finish[texel] = FinishIn(Ground, texel);
                _finishChanged = true;
            }
        }

        /// <summary>An erasing fill is done: its texels are ordinary ones again.</summary>
        private void SettleErased()
        {
            if (!_fillErases)
            {
                return;
            }
            _fillErases = false;
            for (int i = 0; i < _fillTail; i++)
            {
                _pixels[_fillQueue[i]].a = byte.MaxValue;
            }
        }
    }
}
