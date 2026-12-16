using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A mouth slid up or down the head and made bigger or smaller (owner, 2026-12-15: "add ability so adjust move mouth up or down and adjust mouth
    /// size"). The mouth is a hole in the head's skin, so the skin goes with it: the band of the head the mouth is in is moved and stretched whole, and
    /// what is over and under it gives way, less and less to the crown and to under the chin, which stay. Both ways every place keeps its order, so the
    /// skin cannot fold, however the mouth is put and however far it is open. The paint stays where it is on the head.
    /// </summary>
    public sealed partial class MouthShape
    {
        /// <summary>How near the crown and the bottom of the head, where the paint comes to a point, the skin gives; how far over the mouth; and how near the bottom the
        /// mouth goes, opened as far as it does; radians.</summary>
        private const float Crown = 89.5f * Mathf.Deg2Rad, Over = 80.0f * Mathf.Deg2Rad, Lowest = -75.0f * Mathf.Deg2Rad;

        /// <summary>What is less of the way out than this is inside the mouth, behind its lips.</summary>
        private const float LipsOut = 0.985f;

        /// <summary>However big the mouth, it goes no deeper into the head than this share of its radius from the middle.</summary>
        private const float Deepest = 0.35f;

        /// <summary>The band it is in, whatever it does: from its lowest to its highest, and how far to each side, radians.</summary>
        private float _low, _high, _aside;

        /// <summary>Its lips at rest: half their width, their middle's angle up the head, and half their height, radians.</summary>
        private float _lipsAside, _middle, _lipsHigh;

        /// <summary>Between its lips in the middle of the face (a grin's corners are far over it) when it is as far open as it goes, its angle up the head, radians.</summary>
        private float _middleOpen;

        /// <summary>The lips no further to a side than this are the middle of the face's, radians.</summary>
        private const float InTheMiddle = 3.0f * Mathf.Deg2Rad;

        private float _up, _scale = 1.0f;

        /// <summary>The steps made before it was put where it is.</summary>
        private readonly bool[] _moved = new bool[Steps + 1];

        /// <summary>Where the paint is on it there; null while it is where it was made.</summary>
        private Vector2[] _placesNow;

        private bool IsMoved => _up != 0.0f || _scale != 1.0f;

        /// <summary>The lips at rest as they are put: how far to each side they go, and the lowest and highest of them, degrees round the head.</summary>
        public float Aside => _lipsAside * _scale * Mathf.Rad2Deg;

        public float Bottom => (_middle + _up - _lipsHigh * _scale) * Mathf.Rad2Deg;

        public float Top => (_middle + _up + _lipsHigh * _scale) * Mathf.Rad2Deg;

        /// <summary>The middle of the open mouth on the head, in the head's frame: where a drink goes in.</summary>
        public Vector3 Opening => WayTo(0.0f, Raised(_middleOpen)) * FusedBodyShape.HeadRadius;

        private void Measure()
        {
            (_low, _high) = (float.MaxValue, float.MinValue);
            float lipsLow = float.MaxValue, lipsTop = float.MinValue, openLow = float.MaxValue, openTop = float.MinValue;
            for (int i = _skinPoints; i < _points.Length; i++)
            {
                Point point = _points[i];
                float moved = point.Angle + point.AngleBy, aside = Mathf.Abs(Mathf.Asin(point.Across));
                _low = Mathf.Min(_low, point.Angle, moved);
                _high = Mathf.Max(_high, point.Angle, moved);
                _aside = Mathf.Max(_aside, aside, Mathf.Abs(Mathf.Asin(Mathf.Clamp(point.Across + point.AcrossBy, -1.0f, 1.0f))));
                if (point.Out > LipsOut)
                {
                    lipsLow = Mathf.Min(lipsLow, point.Angle);
                    lipsTop = Mathf.Max(lipsTop, point.Angle);
                    if (aside < InTheMiddle)
                    {
                        float open = RestsOpen ? point.Angle : moved;
                        openLow = Mathf.Min(openLow, open);
                        openTop = Mathf.Max(openTop, open);
                    }
                    _lipsAside = Mathf.Max(_lipsAside, aside);
                }
            }
            _middle = (lipsLow + lipsTop) * 0.5f;
            _lipsHigh = (lipsTop - lipsLow) * 0.5f;
            _middleOpen = (openLow + openTop) * 0.5f;
        }

        /// <summary>A shape of the same mouth that is somebody's own, to be put elsewhere again and again: on the creator's body.</summary>
        public MouthShape Own()
        {
            return new MouthShape
            {
                RestsOpen = RestsOpen, _points = _points, _places = _places, _skin = _skin, _parts = _parts, _skinPoints = _skinPoints,
                _low = _low, _high = _high, _aside = _aside, _lipsAside = _lipsAside, _middle = _middle, _lipsHigh = _lipsHigh,
                _middleOpen = _middleOpen,
            };
        }

        /// <summary>Puts it so far up the head and makes it such a size (Core.Mouths). What it has drawn already is drawn anew, on the same meshes.</summary>
        public void Put(int up, int size)
        {
            float scale = FacePart.ScaleOf(size), angle = Mathf.Max(up * Mathf.Deg2Rad, Lowest - _middle - (_low - _middle) * scale);
            if (angle == _up && scale == _scale)
            {
                return;
            }
            (_up, _scale) = (angle, scale);
            System.Array.Fill(_moved, true);
            _placesNow = IsMoved ? PaintUnderIt() : null;
        }

        /// <summary>Lets go of one that no head but the creator's ever wore.</summary>
        public void Destroy()
        {
            foreach (Mesh step in _steps) Object.Destroy(step);
        }

        /// <summary>Where a place on the head goes with the mouth; false for one that stays.</summary>
        private bool Place(ref float across, ref float angle)
        {
            float top = Mathf.Min(_high + Over, Crown);
            if (!IsMoved || angle <= -Crown || angle >= top)
            {
                return false;
            }
            float share = angle < _low ? Mathf.InverseLerp(-Crown, _low, angle) : Mathf.InverseLerp(top, _high, angle);   // all of it across the mouth's band
            float side = Mathf.Asin(Mathf.Abs(across)), spread = side <= _aside ? side * _scale : Mathf.Lerp(_aside * _scale, Mathf.PI * 0.5f, Mathf.InverseLerp(_aside, Mathf.PI * 0.5f, side));
            across = Mathf.Sin(Mathf.Lerp(side, spread, share)) * Mathf.Sign(across);
            angle = angle < _low ? Mathf.Lerp(-Crown, Raised(_low), share) : angle > _high ? Mathf.Lerp(top, Raised(_high), share) : Raised(angle);
            return true;
        }

        private float Raised(float angle) => _middle + (angle - _middle) * _scale + _up;

        private float OutOf(float share) => _scale == 1.0f ? share : Mathf.Max(Deepest, 1.0f - (1.0f - share) * _scale);

        /// <summary>Where the paint is under the skin as it lies now, at rest: where it is on the plain head there.</summary>
        private Vector2[] PaintUnderIt()
        {
            var places = (Vector2[])_places.Clone();
            for (int i = 0; i < _skinPoints; i++)
            {
                float across = _points[i].Across, angle = _points[i].Angle;
                if (!Place(ref across, ref angle))
                {
                    continue;
                }
                Vector2 place = HeadMesh.PaintPlaceOf(WayTo(across, angle));
                place.x += Mathf.Round(places[i].x - place.x);   // the skin runs on past the paint's side where it did
                places[i] = place;
            }
            return places;
        }
    }
}
