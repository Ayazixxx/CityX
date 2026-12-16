using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The bucket on a body that has a belly (SpeciesPaint.Belly: a lizard person's). Owner, 2026-12-16: "make the paint bucket tool work on the lighter
    /// bit on the lizard persons tummy ... is it possible to have whatever color you put as the tummy gradient blend into whatever color you select as the
    /// outer scales color", "make the gradient fade distance the same as it is now with the dark green to light green, no longer or shorter".
    ///
    /// The belly and the scales round it are two patches with a fade between them, and the fade is never a colour of its own: a fill of either patch
    /// mixes it again from the colour poured and the one the other patch has, by how far each place was belly to begin with. Nothing is kept
    /// of what the two colours are: they are read off the body as a fill starts, so undo, a saved character and a brushed patch all need nothing done.
    /// What has been drawn over the fade is no mix of the two, and is filled as one flat colour like anywhere else.
    /// </summary>
    public sealed partial class BodyPaint
    {
        /// <summary>A colour some of a patch has, and its finish.</summary>
        private struct Tone
        {
            public Color32 Colour;
            public Color32 Finish;
            public int Seen;
        }

        // The patches: all the scales, the belly, and the underside of the tail, which the belly does not touch (PourTheTailToo).
        private const int Scales = 0, Patches = 3;

        /// <summary>How many places of each patch are looked at for the colours it has, how many colours are told apart, and how many are kept.</summary>
        private const int LooksPerPatch = 6000, TonesTold = 32, TonesKept = 4;

        /// <summary>A colour on less of a patch than this is something drawn on it.</summary>
        private const float LeastOfAPatch = 0.02f;

        /// <summary>How far each channel of a mix may be from what is worked out for it, of 255: paint saved as bytes, and the species' own.</summary>
        private const int MixSlack = 2;

        private ushort[] _looksFor;
        private int[] _looksOn;
        private readonly int[][] _looks = new int[Patches][];
        private readonly Tone[][] _tones = { new Tone[TonesTold], new Tone[TonesTold], new Tone[TonesTold] };
        private readonly int[] _toneCounts = new int[Patches];

        // The fill under way on such a body: which side it fills, from and to what, and whether what it fills was drawn across onto the other side.
        private bool _fillMixes;
        private bool _fillBelly;
        private bool _fillUncovers;
        private bool _fillKeepsColour;
        private bool _fillsThePatch;
        private Tone _fillOld;
        private Tone _fillNew;
        private readonly bool[] _fillCrosses = new bool[Patches];

        /// <summary>For each texel, the number of the last such fill that reached it: a mix can come out as it was, so its colour does not tell.</summary>
        private int[] _reachedBy;
        private int _fillNumber;

        private static Color32 Opaque(Color32 colour) => new Color32(colour.r, colour.g, colour.b, byte.MaxValue);

        private Tone ToneAt(int texel) => new Tone { Colour = _pixels[texel], Finish = _finish != null ? _finish[texel] : default };

        private bool StartMixingFill(int texel, Color32 colour, PaintFinish finish, bool erase)
        {
            SpeciesPaint ground = Ground;
            CountTones();
            float belly = ground.BellyAt(texel, out bool tail);
            _fillBelly = belly > 0.5f;
            _fillOld = belly > 0.0f && belly < 1.0f ? SideOfTheMixAt(texel, belly) : ToneAt(texel);
            _fillNew = erase
                ? new Tone { Colour = _fillBelly ? ground.BellyColour : ground.ScalesColour }
                : new Tone { Colour = Opaque(colour), Finish = finish.Texel() };
            _fillUncovers = erase;
            _fillKeepsColour = Same32(_fillOld.Colour, _fillNew.Colour);
            if (_finish != null || !finish.IsNone)
            {
                EnsureFinish();
            }
            _fillsThePatch = IsMostOf(!_fillBelly ? Scales : tail ? 2 : 1, _fillOld);
            for (int patch = 0; patch < Patches; patch++)
            {
                _fillCrosses[patch] = !_fillsThePatch && !IsMostOf(_fillBelly ? Scales : patch, _fillOld);
            }
            _fillQueue ??= new int[_pixels.Length];
            _reachedBy ??= new int[_pixels.Length];
            _fillNumber++;
            if (_fillsThePatch && _fillBelly && !tail)
            {
                PourTheTailToo(colour, finish, erase);
            }
            _fillMixes = true;
            Mix(texel);
            return _fillTail > 0;
        }

        /// <summary>
        /// What is poured on the belly goes on the underside of the tail after it (owner, 2026-12-16: "yes fill the tail strip too"), whatever colour that
        /// had. Poured on the tail itself it stays there, so the two can still differ.
        /// </summary>
        private void PourTheTailToo(Color32 colour, PaintFinish finish, bool erase)
        {
            foreach (int texel in _looks[2])
            {
                if (IsMostOf(2, ToneAt(texel)))
                {
                    _fillSeeds.Enqueue((texel, colour, finish, erase));
                    return;
                }
            }
        }

        /// <summary>
        /// The colour of the side a place in the fade is nearer to: of the two whose mix it is, or, with nothing drawn there since the body was made,
        /// what most of that side has. Its own colour for something drawn over the fade.
        /// </summary>
        private Tone SideOfTheMixAt(int texel, float belly)
        {
            Ground.BellyAt(texel, out bool tail);
            int under = tail ? 2 : 1;
            for (int s = 0; s < _toneCounts[Scales]; s++)
            {
                for (int b = 0; b < _toneCounts[under]; b++)
                {
                    if (IsMix(texel, _tones[Scales][s], _tones[under][b], belly))
                    {
                        return _fillBelly ? _tones[under][b] : _tones[Scales][s];
                    }
                }
            }
            int side = _fillBelly ? under : Scales;
            return IsUntouched(texel) && _toneCounts[side] > 0 ? _tones[side][0] : ToneAt(texel);
        }

        /// <summary>Fills a texel the fill has come to, if it is the fill's, and queues it to spread from.</summary>
        private void Mix(int texel)
        {
            if (_reachedBy[texel] == _fillNumber || !Remix(texel))
            {
                return;
            }
            _reachedBy[texel] = _fillNumber;
            _finishChanged |= _finish != null;
            _fillQueue[_fillTail++] = texel;
        }

        private bool Remix(int texel)
        {
            float belly = Ground.BellyAt(texel, out bool tail);
            int under = tail ? 2 : 1;
            bool fades = belly > 0.0f && belly < 1.0f;
            bool otherSide = fades || (belly > 0.5f) != _fillBelly;
            if ((!otherSide || _fillCrosses[under]) && IsWhatIsFilled(texel))
            {
                LayFlat(texel);
                return true;
            }
            if (fades)
            {
                float share = _fillBelly ? belly : 1.0f - belly;   // how much of it is the side being filled
                int across = _fillBelly ? Scales : under;
                for (int i = 0; i < _toneCounts[across]; i++)
                {
                    if (IsMix(texel, _tones[across][i], _fillOld, share) && (_fillsThePatch || !IsMix(texel, _tones[across][i], _fillOld, 0.0f)))
                    {
                        // (Something drawn at the fade's edge must not spread along it where it would be hardly any of the mix.)
                        LayMix(texel, _tones[across][i], share);
                        return true;
                    }
                }
                if (_fillsThePatch && IsUntouched(texel) && _toneCounts[across] > 0)
                {
                    LayMix(texel, _tones[across][0], share);   // poured over before the bucket mixed: still the species' own fade
                    return true;
                }
            }
            return false;
        }

        private void LayFlat(int texel)
        {
            if (_fillUncovers)
            {
                _pixels[texel] = Ground.Texels[texel];
                if (_finish != null) _finish[texel] = FinishIn(Ground, texel);
            }
            else
            {
                _pixels[texel] = _fillNew.Colour;
                if (_finish != null) _finish[texel] = _fillNew.Finish;
            }
        }

        private bool IsUntouched(int texel) => Same32(_pixels[texel], Ground.Texels[texel]);

        private bool IsWhatIsFilled(int texel)
        {
            return Same32(_pixels[texel], _fillOld.Colour) && (!_fillKeepsColour || _finish == null || SameFinish(_finish[texel], _fillOld.Finish));
        }

        private bool IsMix(int texel, Tone none, Tone all, float share)
        {
            Color32 mix = SpeciesPaint.Mix(none.Colour, all.Colour, share);
            Color32 here = _pixels[texel];
            return Mathf.Abs(mix.r - here.r) <= MixSlack && Mathf.Abs(mix.g - here.g) <= MixSlack && Mathf.Abs(mix.b - here.b) <= MixSlack;
        }

        private void LayMix(int texel, Tone across, float share)
        {
            _pixels[texel] = SpeciesPaint.Mix(across.Colour, _fillNew.Colour, share);
            if (_finish != null)
            {
                _finish[texel] = Color32.Lerp(across.Finish, _fillNew.Finish, share);
            }
        }

        // --- what colours each patch has now ---

        /// <summary>Whether a colour is the one most of a patch has: the patch itself, then, and not something drawn on it.</summary>
        private bool IsMostOf(int patch, Tone tone) => _toneCounts[patch] > 0 && Same32(_tones[patch][0].Colour, tone.Colour);

        /// <summary>The colours each patch has away from its fade, the one on most of it first. Looked up in a few thousand places, so it costs a fill nothing.</summary>
        private void CountTones()
        {
            ChooseWhereToLook();
            for (int patch = 0; patch < Patches; patch++)
            {
                Tone[] tones = _tones[patch];
                int told = 0;
                foreach (int texel in _looks[patch])
                {
                    Tone here = ToneAt(texel);
                    int i = 0;
                    while (i < told && !(Same32(tones[i].Colour, here.Colour) && SameFinish(tones[i].Finish, here.Finish)))
                    {
                        i++;
                    }
                    if (i == TonesTold)
                    {
                        continue;
                    }
                    if (i == told)
                    {
                        tones[told++] = here;
                    }
                    tones[i].Seen++;
                }
                int kept = 0;
                int least = Mathf.CeilToInt(_looks[patch].Length * LeastOfAPatch);
                while (kept < TonesKept)
                {
                    int most = kept;
                    for (int i = kept + 1; i < told; i++)
                    {
                        if (tones[i].Seen > tones[most].Seen) most = i;
                    }
                    if (most >= told || tones[most].Seen < least)
                    {
                        break;
                    }
                    (tones[kept], tones[most]) = (tones[most], tones[kept]);
                    kept++;
                }
                _toneCounts[patch] = kept;
            }
        }

        /// <summary>Places spread over each patch, off its fade, that are drawn on the body: worked out once for a body.</summary>
        private void ChooseWhereToLook()
        {
            EnsureTexelIndex();
            if (ReferenceEquals(_looksFor, Ground.Belly) && ReferenceEquals(_looksOn, _texelFirstPoint))
            {
                return;
            }
            _looksFor = Ground.Belly;
            _looksOn = _texelFirstPoint;
            var counts = new int[Patches];
            for (int texel = 0; texel < _pixels.Length; texel++)
            {
                int patch = WholePatchAt(texel);
                if (patch >= 0) counts[patch]++;
            }
            var each = new int[Patches];
            var seen = new int[Patches];
            for (int patch = 0; patch < Patches; patch++)
            {
                each[patch] = Mathf.Max(1, counts[patch] / LooksPerPatch);
                _looks[patch] = new int[(counts[patch] + each[patch] - 1) / each[patch]];
            }
            for (int texel = 0; texel < _pixels.Length; texel++)
            {
                int patch = WholePatchAt(texel);
                if (patch >= 0 && seen[patch]++ % each[patch] == 0)
                {
                    _looks[patch][(seen[patch] - 1) / each[patch]] = texel;
                }
            }
        }

        /// <summary>The patch a texel is wholly of; -1 in a fade, and where the atlas is not on the body.</summary>
        private int WholePatchAt(int texel)
        {
            float belly = Ground.BellyAt(texel, out bool tail);
            return _texelFirstPoint[texel] < 0 || (belly > 0.0f && belly < 1.0f) ? -1 : belly <= 0.0f ? Scales : tail ? 2 : 1;
        }
    }
}
