using System;
using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A pupil a player draws (owner, 2026-12-15: "make a draw your own pupil system"): a square of pixels as wide as the white of the eye, seen from in
    /// front, see-through where nothing is drawn. A round brush with a clean edge, an eraser, and undo. Pure: <see cref="EyePicture"/> puts it on the
    /// eyes, the creator's pad (UI.PupilPad) draws on it, and a save keeps it as a string (<see cref="FaceLook.DrawnPupil"/>).
    /// </summary>
    public sealed class PupilDrawing
    {
        /// <summary>Pixels along a side: about a millimetre each on the eye, finer than the body's paint.</summary>
        public const int Size = 128;

        private const int UndoDepth = 24;

        /// <summary>The pixels, the bottom row first. A step back or forward gives another array.</summary>
        public Color32[] Pixels { get; private set; } = new Color32[Size * Size];

        private readonly List<Color32[]> _undo = new List<Color32[]>(), _redo = new List<Color32[]>();

        /// <summary>How much of each pixel the stroke under way covers: where it crosses itself it is no thicker, and its edge stays clean.</summary>
        private readonly float[] _covered = new float[Size * Size];

        public bool CanUndo => _undo.Count > 0;

        public bool CanRedo => _redo.Count > 0;

        /// <summary>The eye's middle, and how far from it its white reaches, in pixels.</summary>
        public const float Radius = Size * 0.5f;

        public static readonly Vector2 Middle = new Vector2(Radius, Radius);

        /// <summary>How far a pixel is from the eye's middle.</summary>
        public static float FromMiddle(int x, int y) => Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Middle);

        /// <summary>Whether a pixel is on the round eye, or just over its edge, where the eye's own edge is drawn on it.</summary>
        public static bool IsOnTheEye(int x, int y) => FromMiddle(x, y) <= Radius + EyePicture.EdgeUnder;

        /// <summary>Starts a stroke: everything drawn or rubbed out until the next one is one step back.</summary>
        public void Begin()
        {
            _undo.Add((Color32[])Pixels.Clone());
            if (_undo.Count > UndoDepth)
            {
                _undo.RemoveAt(0);
            }
            _redo.Clear();
            Array.Clear(_covered, 0, _covered.Length);
        }

        /// <summary>Draws on from one place to the next, in pixels, with a round brush.</summary>
        public void Draw(Vector2 from, Vector2 to, float radius, Color32 colour) => Stroke(from, to, radius, colour);

        /// <summary>Rubs out from one place to the next: the white of the eye again.</summary>
        public void Erase(Vector2 from, Vector2 to, float radius) => Stroke(from, to, radius, null);

        private void Stroke(Vector2 from, Vector2 to, float radius, Color32? colour)
        {
            if (_undo.Count == 0)
            {
                return;   // no stroke was begun
            }
            Color32[] before = _undo[_undo.Count - 1];
            int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - radius - 1.0f)), right = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + radius));
            int low = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - radius - 1.0f)), high = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + radius));
            for (int y = low; y <= high; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    int i = y * Size + x;
                    float cover = Mathf.Clamp01(radius + 0.5f - DismemberRules.DistanceToSegment(new Vector2(x + 0.5f, y + 0.5f), from, to));
                    if (cover <= _covered[i] || !IsOnTheEye(x, y))
                    {
                        continue;
                    }
                    _covered[i] = cover;
                    Pixels[i] = colour.HasValue ? Over(before[i], colour.Value, cover) : Thinned(before[i], 1.0f - cover);
                }
            }
        }

        private static Color32 Over(Color32 under, Color32 colour, float cover)
        {
            float beneath = under.a / 255.0f * (1.0f - cover), all = cover + beneath;
            Color32 mixed = Color32.Lerp(under, colour, cover / all);
            mixed.a = (byte)Mathf.RoundToInt(all * 255.0f);
            return mixed;
        }

        private static Color32 Thinned(Color32 colour, float left)
        {
            colour.a = (byte)Mathf.RoundToInt(colour.a * left);
            return colour.a > 0 ? colour : default;
        }

        /// <summary>Rubs all of it out, as one step back.</summary>
        public void Clear()
        {
            Begin();
            Array.Clear(Pixels, 0, Pixels.Length);
        }

        public void Undo() => Step(_undo, _redo);

        public void Redo() => Step(_redo, _undo);

        private void Step(List<Color32[]> from, List<Color32[]> to)
        {
            if (from.Count == 0)
            {
                return;
            }
            to.Add(Pixels);
            Pixels = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
        }

        /// <summary>The drawing as a save and the network hold it: empty for one with nothing drawn.</summary>
        public string Pack()
        {
            return Array.Exists(Pixels, p => p.a > 0) ? Convert.ToBase64String(PackedPixels.Pack(Pixels)) : string.Empty;
        }

        /// <summary>Becomes a kept drawing, with nothing to step back to: blank for none, and for one that will not be read.</summary>
        public void Take(string packed)
        {
            _undo.Clear();
            _redo.Clear();
            Pixels = new Color32[Size * Size];
            if (string.IsNullOrEmpty(packed) || packed.Length > Pupils.LongestDrawing)
            {
                return;
            }
            try
            {
                PackedPixels.TryUnpack(Convert.FromBase64String(packed), Pixels);
            }
            catch (FormatException)
            {
                // A save somebody has been at costs them their drawing, not their character.
            }
        }
    }
}
