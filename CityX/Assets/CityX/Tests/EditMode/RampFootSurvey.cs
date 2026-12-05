using System;
using System.Collections.Generic;
using System.Text;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// What is drawn where the expressways' ramps come down to their streets (docs/HIGHWAYS.md, "A ramp's foot"), in the meshes the chunks are
    /// built of: whatever lies on a ramp's roadway, parapets standing in the street, rays from above that go through or meet a face from behind,
    /// steps and obstacles on the way up, two grounds lying together, how steep the drawn ramp gets. No NUnit in it, so a tool outside Unity can
    /// measure the whole city with the same code; RampFootTests asserts it.
    /// </summary>
    internal sealed class RampFootSurvey
    {
        /// <summary>A ramp is looked at from its foot this far up, metres.</summary>
        public const double UpTo = 40.0;

        /// <summary>What a ramp's foot was found to be.</summary>
        public sealed class Findings
        {
            public int Ramp;
            public string Shape;

            /// <summary>Between the ramp and its street at the foot, degrees.</summary>
            public double Angle;

            /// <summary>Square metres of the roadway, beyond the kerb line and near the ground, with something else on top: paving, a block's ground, a thing.</summary>
            public double Buried;

            /// <summary>Metres of parapet standing on the carriageway.</summary>
            public double ParapetInTheStreet;

            /// <summary>Rays from above, at and round the foot, that met nothing or met a face from behind (which neither the eye nor physics sees), of all.</summary>
            public int Holes, Rays;

            /// <summary>Parapets whose first piece, where the ramp leaves the carriageway, is left open at its end.</summary>
            public int OpenParapetEnds;

            /// <summary>Places on three lines up the ramp from the street where the surface jumps, and where paving, a thing or a parapet stands on it.</summary>
            public int Steps, Blocked;

            /// <summary>Points at and round the foot where two upward grounds lie within <see cref="TogetherWithin"/> of each other: they flicker.</summary>
            public int Together;

            /// <summary>The steepest rise of the middle line over <see cref="GradeWindow"/>, as drawn and as planned.</summary>
            public double Steepest, SteepestPlanned;

            /// <summary>Each kind of fault found: how many, and where the first two are.</summary>
            private readonly Dictionary<string, (int Count, string Places)> _faults = new Dictionary<string, (int Count, string Places)>();

            public void Note(string what, Vec2 p, double y)
            {
                _faults.TryGetValue(what, out (int Count, string Places) had);
                _faults[what] = (had.Count + 1, had.Count < 2 ? had.Places + $" ({p.X:0.000}, {y:0.000}, {p.Y:0.000})" : had.Places);
            }

            public override string ToString()
            {
                var text = new StringBuilder($"ramp {Ramp} ({Shape}, {Angle:0} deg): buried {Buried:0.0} m2, parapet in the street {ParapetInTheStreet:0.0} m, "
                    + $"holes {Holes} of {Rays} rays, open parapet ends {OpenParapetEnds}, steps {Steps}, blocked {Blocked}, "
                    + $"two grounds together {Together}, steepest {Steepest:0.000} (planned {SteepestPlanned:0.000})");
                foreach (KeyValuePair<string, (int Count, string Places)> fault in _faults)
                {
                    text.Append($"\n    {fault.Value.Count} x {fault.Key}, at{fault.Value.Places}");
                }
                return text.ToString();
            }
        }

        /// <summary>The roadway and the grounds are looked at on a grid this fine; the roadway this far in from the deck's edges, clear of its parapets, metres.</summary>
        private const double Cell = 0.5, Inset = 0.45;

        /// <summary>Only where the deck is this near the ground: higher, nothing of the ground can reach it, metres.</summary>
        private const double NearTheGround = 3.0;

        /// <summary>Anything up to this over the roadway lies on it or stands in the way, metres.</summary>
        private const double OverTheRoadway = 2.5;

        /// <summary>The roadway is looked at from this far beyond the kerb line: short of it the street's own carriageway is the road, metres.</summary>
        private const double OffTheKerb = 0.1;

        /// <summary>Parapets are looked for this near the foot and this low over the ground (a main line's, high over the street, is not one), metres.</summary>
        private const double ParapetReach = 30.0, ParapetLow = 2.5;

        /// <summary>
        /// Rays are aimed at a grid this fine over the ramp grown by <see cref="HoleMargin"/> and past its end, and at points this close along its
        /// edges, its end and the kerb line, this far to each side of them: a crack between two meshes lies along a line, metres.
        /// </summary>
        private const double HoleMargin = 1.5, HoleSpacing = 1.0, LineSpacing = 0.25, BothSides = 0.03;

        /// <summary>A ray starts this far back from its point, and reaches this far; it may slip by a face by this much of the face, metres.</summary>
        private const float RayBack = 6.0f, RayReach = 12.0f, Slack = 1e-5f;

        /// <summary>A face met from behind is no hole when the ray meets one from in front this soon after (the corner of a kerb or a parapet), metres.</summary>
        private const float EdgeSlop = 0.02f;

        /// <summary>A ray that meets nothing is tried again this far to each side: two meshes that meet on a line leave no hole there, metres.</summary>
        private const float SeamWidth = 0.004f;

        /// <summary>A face this near parallel to a ray (the cosine between them) is not met by it.</summary>
        private const float Grazing = 0.01f;

        /// <summary>A parapet's end is looked for from this far in front of it, and its top this far up the ramp from its end, metres.</summary>
        private const double CapReach = 0.6, CapIn = 0.05;

        /// <summary>
        /// The way up is walked from this far out in the street, in steps this long, half a step off its end (where two meshes meet on a line, a
        /// point on it meets whichever is higher); a rise of more than this from one to the next is a step, metres.
        /// </summary>
        private const double StepFrom = -3.0, StepSpacing = 0.25, StepRise = 0.05;

        /// <summary>The way up is walked along the middle and along lines this far in from each edge, metres.</summary>
        private const double LineIn = 0.6;

        /// <summary>Two upward grounds within this of each other flicker (GroundFlickerTests' figure), metres.</summary>
        private const double TogetherWithin = 0.025;

        /// <summary>The steepest rise is measured over this length, metres.</summary>
        private const double GradeWindow = 4.0;

        /// <summary>The meshes are gathered this far round the part of a ramp looked at, and filed by squares this big, metres.</summary>
        private const double Reach = 8.0;

        private const float GridCell = 2.0f;

        /// <summary>A column down through a point starts this far over the highest of the ground and the deck, metres.</summary>
        private const float ColumnReach = 10.0f;

        private enum Layer : byte { Ground, Pavement, Structures, GuardRail }

        private struct Face
        {
            public Vector3 A, B, C, N;
            public Layer Layer;
            public int Slice;
        }

        private struct Point
        {
            public Vec2 P;
            public int Seg;
            public double Top;
            public bool Inside;
        }

        private readonly CityWorld _world;
        private readonly PlanWorld _plan;
        private readonly bool _far;
        private readonly Dictionary<long, MeshBuffer[]> _chunks = new Dictionary<long, MeshBuffer[]>();
        private readonly List<Face> _faces = new List<Face>();
        private readonly Dictionary<long, List<int>> _grid = new Dictionary<long, List<int>>();
        private readonly HashSet<long> _cellsMet = new HashSet<long>();
        private readonly List<(float Y, int Face)> _column = new List<(float Y, int Face)>();
        private readonly Vector3[] _rays = new Vector3[5];
        private int[] _metOnRay = new int[0];
        private int _ray;

        // The ramp being looked at: its street, its foot's sample and the way up from it, out of the street, down out of its end, and the
        // point the meshes are gathered round (they are kept near it, where floats are fine enough).
        private ViaductPath _path;
        private EdgeGeometry _street;
        private int _end, _up;
        private Vec2 _out, _down;
        private double _ox, _oz;

        private RampFootSurvey(CityWorld world, bool far)
        {
            _world = world;
            _plan = world.Plan;
            _far = far;
        }

        /// <summary>Every ramp that meets a street (or only those named), looked at in near chunks, or distant ones (<paramref name="far"/>).</summary>
        public static List<Findings> Measure(CityWorld world, bool far, ICollection<int> only = null)
        {
            var survey = new RampFootSurvey(world, far);
            var all = new List<Findings>();
            foreach (ViaductPath path in world.Plan.Data.Expressways.Paths)
            {
                if (path.StreetEdge < 0 || path.Count < 2 || (only != null && !only.Contains(path.Id))) continue;
                EdgeGeometry street = world.Plan.Geometry.Edges[path.StreetEdge];
                if (street == null) continue;
                all.Add(survey.Look(path, street));
            }
            return all;
        }

        private Findings Look(ViaductPath path, EdgeGeometry street)
        {
            _path = path;
            _street = street;
            _end = path.StreetAtEnd ? path.Count - 1 : 0;
            _up = path.StreetAtEnd ? -1 : 1;
            int up4 = Math.Max(0, Math.Min(path.Count - 1, _end + 4 * _up));
            _out = street.Dir.Perp * (Vec2.Dot(path.P[up4] - street.A, street.Dir.Perp) < 0.0 ? -1.0 : 1.0);
            _down = (path.P[_end] - path.P[_end + _up]).Normalized;
            _ox = Math.Round(path.P[_end].X);
            _oz = Math.Round(path.P[_end].Y);
            Vec2 across = _down.Perp;
            const float diagonal = 0.70710678f;
            _rays[0] = Vector3.down;
            _rays[1] = new Vector3((float)_down.X * diagonal, -diagonal, (float)_down.Y * diagonal);
            _rays[2] = new Vector3((float)-_down.X * diagonal, -diagonal, (float)-_down.Y * diagonal);
            _rays[3] = new Vector3((float)across.X * diagonal, -diagonal, (float)across.Y * diagonal);
            _rays[4] = new Vector3((float)-across.X * diagonal, -diagonal, (float)-across.Y * diagonal);

            var f = new Findings
            {
                Ramp = path.Id,
                Shape = path.Shape,
                Angle = Math.Asin(Math.Min(1.0, Math.Abs(Vec2.Cross(_down, street.Dir)))) * 180.0 / Math.PI,
            };
            Gather();
            Roadway(f);
            Parapets(f);
            Holes(f);
            if (!_far) ParapetEnds(f);   // a distant chunk draws no parapets
            WayUp(f);
            Grounds(f);
            return f;
        }

        /// <summary>How far beyond the street's kerb line on the ramp's side a point is, metres (less than 0: over the carriageway).</summary>
        private double Off(Vec2 p) => Vec2.Dot(p - _street.A, _out) - _street.HalfWidth;

        private double Ground(Vec2 p) => _plan.GroundHeight(p.X, p.Y);

        /// <summary>Whether a face is a road's or a ramp's running surface: the ground's mesh holds only those (a road may be laid in setts).</summary>
        private static bool IsRoadway(Face face) => face.Layer == Layer.Ground;

        private static string Name(Face face)
        {
            string look = face.Slice switch
            {
                SurfaceLook.Paving => "paving",
                SurfaceLook.Asphalt => "asphalt",
                SurfaceLook.Earth => "earth",
                SurfaceLook.Setts => "setts",
                _ => "material " + face.Slice,
            };
            return $"{face.Layer.ToString().ToLowerInvariant()} ({look})";
        }

        // ---- What lies on the roadway, and parapets in the street ----

        private void Roadway(Findings f)
        {
            foreach (Point q in Over(-Inset, Cell))
            {
                if (Off(q.P) < OffTheKerb) continue;
                double ground = Ground(q.P);
                if (q.Top - ground > NearTheGround) continue;
                int hit = FirstUp(q.P, Math.Max(q.Top, ground) + OverTheRoadway, out float y);
                if (hit < 0 || IsRoadway(_faces[hit])) continue;
                f.Buried += Cell * Cell;
                f.Note(Name(_faces[hit]) + " on the roadway", q.P, y);
            }
        }

        private void Parapets(Findings f)
        {
            Vec2 foot = _path.P[_end];
            foreach (Face face in _faces)
            {
                if (face.Layer != Layer.GuardRail || face.N.y < 0.5f) continue;
                Vector3 m = (face.A + face.B + face.C) / 3.0f;
                var centre = new Vec2(m.x + _ox, m.z + _oz);
                if ((centre - foot).Length > ParapetReach || m.y - Ground(centre) > ParapetLow) continue;
                // By points over the face: its triangles are long, and may lie partly over the street.
                float area = Vector3.Cross(face.B - face.A, face.C - face.A).magnitude * 0.5f;
                int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(area / 0.02)));
                int all = 0, over = 0;
                for (int u = 0; u < n; u++)
                {
                    for (int v = 0; u + v < n; v++)
                    {
                        float wa = (u + 1.0f / 3.0f) / n, wb = (v + 1.0f / 3.0f) / n;
                        Vector3 p = face.A * wa + face.B * wb + face.C * (1.0f - wa - wb);
                        all++;
                        if (OnTheCarriageway(new Vec2(p.x + _ox, p.z + _oz))) over++;
                    }
                }
                if (over == 0) continue;
                f.ParapetInTheStreet += area * over / all / CitySurfaceBuilder.DeckParapetThickness;
                f.Note("a parapet in the street", centre, m.y);
            }
        }

        /// <summary>Whether a point lies on the ramp's street's carriageway, or on a junction's plate.</summary>
        private bool OnTheCarriageway(Vec2 q)
        {
            double along = Vec2.Dot(q - _street.A, _street.Dir);
            if (Off(q) < -0.02 && Math.Abs(Vec2.Dot(q - _street.A, _street.Dir.Perp)) < _street.HalfWidth
                && along > _street.TrimA && along < _street.Length - _street.TrimB) return true;
            foreach (int id in _plan.JunctionsIn(PlanWorld.ChunkOf(q.X), PlanWorld.ChunkOf(q.Y)))
            {
                JunctionGeometry j = _plan.Geometry.Junctions[id];
                if (j?.Plate != null && PlanMath.PointInPolygon(q, j.Plate)) return true;
            }
            return false;
        }

        // ---- Holes ----

        private void Holes(Findings f)
        {
            foreach (Point q in Over(HoleMargin, HoleSpacing))
            {
                if (q.Inside) RaysAt(f, q.P, Math.Max(q.Top, Ground(q.P)), "on the deck");
                else RaysAt(f, q.P, Ground(q.P), "beside the deck");
            }
            Vec2 left = _path.Left(_end), right = _path.Right(_end), n = _path.N[_end];
            for (double s = HoleSpacing * 0.5; s < HoleMargin; s += HoleSpacing)
            {
                for (double x = -_path.HalfRight[_end] - HoleMargin; x <= _path.HalfLeft[_end] + HoleMargin; x += HoleSpacing)
                {
                    Vec2 p = _path.P[_end] + _down * s + n * x;
                    RaysAt(f, p, Ground(p), "past its end");
                }
            }

            // Along the lines where two meshes meet: the deck's edges, its end, the kerb line across its mouth.
            for (int side = -1; side <= 1; side += 2)
            {
                for (double s = 0.0; s <= UpTo; s += LineSpacing)
                {
                    if (!OnLine(s, side, 0.0, out Vec2 p, out Vec2 normal, out double top)) break;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vec2 q = p + normal * (k * BothSides);
                        if (k * side > 0) RaysAt(f, q, Ground(q), "just off its edge");
                        else RaysAt(f, q, Math.Max(top, Ground(q)), "just in from its edge");
                    }
                }
            }
            int footSegment = Math.Min(_end, _end + _up);
            int across = Math.Max(1, (int)Math.Ceiling((right - left).Length / LineSpacing));
            for (int a = 0; a <= across; a++)
            {
                Vec2 p = left + (right - left) * ((double)a / across);
                Vec2 past = p + _down * BothSides, within = p - _down * BothSides;
                RaysAt(f, past, Ground(past), "just past its end");
                RaysAt(f, within, Math.Max(_path.TopAt(footSegment, within), Ground(within)), "just short of its end");
            }
            KerbLineSpan(out double from, out double to);
            Vec2 kerb = _street.A + _out * _street.HalfWidth;
            for (double along = from; along <= to; along += LineSpacing)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    Vec2 q = kerb + _street.Dir * along + _out * (k * BothSides);
                    RaysAt(f, q, Ground(q), k > 0 ? "just beyond the kerb line" : "just in the street");
                }
            }
        }

        /// <summary>The stretch of the kerb line the ramp's first metres lie on or over, and <see cref="HoleMargin"/> beyond, as distances along the street.</summary>
        private void KerbLineSpan(out double from, out double to)
        {
            from = double.MaxValue;
            to = double.MinValue;
            for (int i = _end; i >= 0 && i < _path.Count && Math.Abs(_path.S[i] - _path.S[_end]) <= UpTo; i += _up)
            {
                foreach (Vec2 corner in new[] { _path.Left(i), _path.Right(i) })
                {
                    if (Off(corner) > 1.0) continue;
                    double along = Vec2.Dot(corner - _street.A, _street.Dir);
                    from = Math.Min(from, along);
                    to = Math.Max(to, along);
                }
            }
            from -= HoleMargin;
            to += HoleMargin;
        }

        /// <summary>
        /// Five rays at a point, from straight over it and from four sides at 45 degrees: each must first meet a face from in front, or one from
        /// behind with another from in front within <see cref="EdgeSlop"/> (a ray down the corner of a kerb or a parapet meets both).
        /// </summary>
        private void RaysAt(Findings f, Vec2 p, double height, string where)
        {
            var at = new Vector3((float)(p.X - _ox), (float)height + 0.05f, (float)(p.Y - _oz));
            for (int r = 0; r < _rays.Length; r++)
            {
                Vector3 dir = _rays[r];
                Vector3 from = at - dir * RayBack;
                // A ray that would start inside a deck, under its top (a foot tilted across a steep street rises faster than the ray falls), looks at nothing.
                if (StartsUnder(from)) continue;
                f.Rays++;
                int hit = First(from, dir, RayReach, out float distance, out float front);
                if (hit < 0 && DownASeam(from, dir)) continue;
                // A building's or a thing's faces are met from inside where a ray starts in one: only the ground's, the paving's and the parapets' count.
                if (hit >= 0 && (_faces[hit].Layer == Layer.Structures || Vector3.Dot(_faces[hit].N, dir) < 0.0f || front - distance < EdgeSlop)) continue;
                f.Holes++;
                f.Note($"{(hit < 0 ? "a ray through nothing" : "a ray meeting the back of the " + Name(_faces[hit]))} {RayNames[r]}, {where}", p, height);
            }
        }

        private static readonly string[] RayNames = { "from over it", "from up the ramp", "from the street", "from one side", "from the other side" };

        /// <summary>
        /// Whether a ray that met nothing went down the very line two meshes meet on (a ramp's end on its road's edge, where each has its own
        /// corners along the one line): a ray <see cref="SeamWidth"/> to each side of it, across or along, meets a face from in front. A seam
        /// of no width, not a hole; ramp 97 of seed 33294469 has one ray land on it, the road as drawn two centimetres over the plan's there.
        /// </summary>
        private bool DownASeam(Vector3 from, Vector3 dir)
        {
            var along = new Vector3(dir.x, 0.0f, dir.z);
            along = along.sqrMagnitude < 1e-6f ? Vector3.forward : along.normalized;
            Vector3 across = Vector3.Cross(along, Vector3.up);
            return MeetsFromInFront(from + along * SeamWidth, dir) && MeetsFromInFront(from - along * SeamWidth, dir)
                || MeetsFromInFront(from + across * SeamWidth, dir) && MeetsFromInFront(from - across * SeamWidth, dir);
        }

        private bool MeetsFromInFront(Vector3 from, Vector3 dir)
        {
            int hit = First(from, dir, RayReach, out _, out _);
            return hit >= 0 && Vector3.Dot(_faces[hit].N, dir) < 0.0f;
        }

        /// <summary>
        /// Each parapet of the foot begins, walking up from the street, where its edge leaves the carriageway, and is closed there: a ray along
        /// the edge at half its height, from in front of that point, meets the parapet's end there from in front.
        /// </summary>
        private void ParapetEnds(Findings f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = _end; i + _up >= 0 && i + _up < _path.Count && Math.Abs(_path.S[i] - _path.S[_end]) < UpTo; i += _up)
                {
                    int seg = Math.Min(i, i + _up);
                    Vec2 low = side > 0 ? _path.Left(i) : _path.Right(i), high = side > 0 ? _path.Left(i + _up) : _path.Right(i + _up);
                    double offLow = Off(low), offHigh = Off(high);
                    if (offHigh < 0.0) continue;
                    if (!(side > 0 ? _path.ParapetLeft[seg] : _path.ParapetRight[seg])) break;
                    Vec2 start = offLow >= 0.0 ? low : low + (high - low) * (offLow / (offLow - offHigh));
                    Vec2 down = (low - high).Normalized, outward = (_path.N[i] + _path.N[i + _up]).Normalized * side;
                    Vec2 inside = start - outward * (CitySurfaceBuilder.DeckParapetThickness * 0.5);
                    if (FirstUp(start - outward * (CitySurfaceBuilder.DeckParapetThickness + LineIn), OverTheRoadway + Math.Max(Ground(start), _path.TopAt(seg, start)), out float surface) < 0) break;
                    // Half way up the parapet where it begins, by its own top there: a foot tilted to a steep street lies half a metre lower at
                    // its edge than a little in from it, and a ray at the roadway's height went over the parapet's end.
                    float half = surface + CitySurfaceBuilder.DeckParapet * 0.5f;
                    int cap = FirstUp(inside - down * CapIn, surface + OverTheRoadway, out float capTop);
                    if (cap >= 0 && _faces[cap].Layer == Layer.GuardRail) half = capTop - CitySurfaceBuilder.DeckParapet * 0.5f;
                    Vec2 front = inside + down * CapReach;
                    var from = new Vector3((float)(front.X - _ox), half, (float)(front.Y - _oz));
                    var dir = new Vector3((float)-down.X, 0.0f, (float)-down.Y);
                    int hit = First(from, dir, (float)CapReach + EdgeSlop, out _, out _);
                    if (hit < 0 || _faces[hit].Layer != Layer.GuardRail || Vector3.Dot(_faces[hit].N, dir) >= 0.0f)
                    {
                        f.OpenParapetEnds++;
                        f.Note($"a parapet open at its end ({(side > 0 ? "left" : "right")})", start, surface);
                    }
                    break;
                }
            }
        }

        // ---- The way up, and the grounds ----

        private void WayUp(Findings f)
        {
            int count = (int)Math.Round((UpTo - StepFrom) / StepSpacing);
            var drawn = new double[count];
            var planned = new double[count];
            for (int line = -1; line <= 1; line++)
            {
                double previous = double.NaN;
                for (int k = 0; k < count; k++)
                {
                    double s = StepFrom + (k + 0.5) * StepSpacing;
                    drawn[k] = planned[k] = double.NaN;
                    if (!OnLine(s, line, LineIn, out Vec2 p, out _, out double top) || (s < 0.0 && Off(p) >= -OffTheKerb))
                    {
                        previous = double.NaN;
                        continue;
                    }
                    double ground = Ground(p);
                    int hit = FirstUp(p, Math.Max(double.IsNaN(top) ? ground : top, ground) + OverTheRoadway, out float y);
                    if (hit < 0)
                    {
                        previous = double.NaN;
                        continue;
                    }
                    if (!IsRoadway(_faces[hit]))
                    {
                        f.Blocked++;
                        f.Note(Name(_faces[hit]) + " in the way up", p, y);
                        previous = double.NaN;
                        continue;
                    }
                    if (!double.IsNaN(previous) && Math.Abs(y - previous) > StepRise)
                    {
                        f.Steps++;
                        f.Note($"a step of {y - previous:0.00} m on the way up", p, y);
                    }
                    previous = y;
                    drawn[k] = y;
                    planned[k] = top;
                }
                if (line == 0)
                {
                    f.Steepest = SteepestRise(drawn);
                    f.SteepestPlanned = SteepestRise(planned);
                }
            }
        }

        /// <summary>The steepest rise over <see cref="GradeWindow"/> from the foot up, of heights at every step of the way up (NaN where none).</summary>
        private static double SteepestRise(double[] heights)
        {
            int window = (int)Math.Round(GradeWindow / StepSpacing), foot = (int)Math.Round(-StepFrom / StepSpacing);
            double steepest = 0.0;
            for (int k = foot; k + window < heights.Length; k++)
            {
                if (double.IsNaN(heights[k]) || double.IsNaN(heights[k + window])) continue;
                steepest = Math.Max(steepest, Math.Abs(heights[k + window] - heights[k]) / GradeWindow);
            }
            return steepest;
        }

        private void Grounds(Findings f)
        {
            foreach (Point q in Over(HoleMargin, Cell))
            {
                double ground = Ground(q.P);
                List<(float Y, int Face)> hits = Column(q.P, (q.Inside ? Math.Max(q.Top, ground) : ground) + 3.0);
                bool flickers = false;
                for (int a = 0; a < hits.Count && !flickers; a++)
                {
                    Face fa = _faces[hits[a].Face];
                    if (fa.N.y <= 0.0f || fa.Layer > Layer.Pavement) continue;
                    for (int b = a + 1; b < hits.Count && !flickers; b++)
                    {
                        Face fb = _faces[hits[b].Face];
                        if (fb.N.y <= 0.0f || fb.Layer > Layer.Pavement || hits[a].Y - hits[b].Y > TogetherWithin) continue;
                        // A car park's drive runs on under the road past the kerb (GarageEntrances.UnderRoad), as at every drive in the city; and two
                        // triangles of one surface both hold a point on the edge they share.
                        if (Off(q.P) < 0.0 && fa.Layer == Layer.Ground && fb.Layer == Layer.Pavement && fb.Slice == SurfaceLook.Asphalt) continue;
                        if (SharedCorners(fa, fb) >= 2) continue;
                        flickers = true;
                        f.Note($"{Name(fa)} and {Name(fb)} together", q.P, hits[a].Y);
                    }
                }
                if (flickers) f.Together++;
            }
        }

        private static int SharedCorners(Face a, Face b)
        {
            int shared = 0;
            foreach (Vector3 p in new[] { a.A, a.B, a.C })
            {
                if ((p - b.A).sqrMagnitude < 1e-8f || (p - b.B).sqrMagnitude < 1e-8f || (p - b.C).sqrMagnitude < 1e-8f) shared++;
            }
            return shared;
        }

        // ---- Points on the ramp ----

        /// <summary>Points on the ramp's first <see cref="UpTo"/> metres, on a grid of <paramref name="spacing"/>, grown across by <paramref name="grow"/> (less than 0: inset).</summary>
        private IEnumerable<Point> Over(double grow, double spacing)
        {
            for (int i = _end; i + _up >= 0 && i + _up < _path.Count; i += _up)
            {
                double s0 = Math.Abs(_path.S[i] - _path.S[_end]), s1 = Math.Abs(_path.S[i + _up] - _path.S[_end]);
                if (s0 >= UpTo) yield break;
                int seg = Math.Min(i, i + _up);
                int along = Math.Max(1, (int)Math.Round((s1 - s0) / spacing));
                for (int a = 0; a < along; a++)
                {
                    double t = (a + 0.5) / along;
                    Vec2 c = _path.P[i] + (_path.P[i + _up] - _path.P[i]) * t;
                    Vec2 n = (_path.N[i] * (1.0 - t) + _path.N[i + _up] * t).Normalized;
                    double left = _path.HalfLeft[i] + (_path.HalfLeft[i + _up] - _path.HalfLeft[i]) * t;
                    double right = _path.HalfRight[i] + (_path.HalfRight[i + _up] - _path.HalfRight[i]) * t;
                    for (double x = -right - grow + spacing * 0.5; x < left + grow; x += spacing)
                    {
                        Vec2 p = c + n * x;
                        yield return new Point { P = p, Seg = seg, Top = _path.TopAt(seg, p), Inside = x > -right && x < left };
                    }
                }
            }
        }

        /// <summary>
        /// The point <paramref name="s"/> metres up the ramp from its foot (less than 0: out of its end into the street) on its middle line
        /// (<paramref name="line"/> 0) or <paramref name="inset"/> in from its left (1) or right (-1) edge; the way across there, and the plan's
        /// height of the deck at the point (NaN out of its end). False beyond <see cref="UpTo"/>.
        /// </summary>
        private bool OnLine(double s, int line, double inset, out Vec2 p, out Vec2 normal, out double top)
        {
            if (s < 0.0)
            {
                normal = _path.N[_end];
                p = _path.P[_end] - _down * s + normal * Offset(_path.HalfLeft[_end], _path.HalfRight[_end], line, inset);
                top = double.NaN;
                return true;
            }
            for (int i = _end; i + _up >= 0 && i + _up < _path.Count; i += _up)
            {
                double s0 = Math.Abs(_path.S[i] - _path.S[_end]), s1 = Math.Abs(_path.S[i + _up] - _path.S[_end]);
                if (s0 > UpTo) break;
                if (s > s1) continue;
                double t = (s - s0) / Math.Max(1e-9, s1 - s0);
                Vec2 c = _path.P[i] + (_path.P[i + _up] - _path.P[i]) * t;
                normal = (_path.N[i] * (1.0 - t) + _path.N[i + _up] * t).Normalized;
                double left = _path.HalfLeft[i] + (_path.HalfLeft[i + _up] - _path.HalfLeft[i]) * t;
                double right = _path.HalfRight[i] + (_path.HalfRight[i + _up] - _path.HalfRight[i]) * t;
                p = c + normal * Offset(left, right, line, inset);
                top = _path.TopAt(Math.Min(i, i + _up), p);
                return true;
            }
            p = normal = default;
            top = double.NaN;
            return false;
        }

        private static double Offset(double left, double right, int line, double inset) => line > 0 ? left - inset : line < 0 ? -(right - inset) : 0.0;

        // ---- The meshes ----

        /// <summary>A chunk as the streamer builds it, near or distant: its ground, paving, structures and parapets (not its paint).</summary>
        private MeshBuffer[] Chunk(int cx, int cy)
        {
            long key = Key(cx, cy);
            if (_chunks.TryGetValue(key, out MeshBuffer[] built)) return built;
            var b = new MeshBuffer[6];
            for (int i = 0; i < b.Length; i++) b[i] = new MeshBuffer();
            var origin = new Vector3(cx * (float)PlanWorld.ChunkSize, 0.0f, cy * (float)PlanWorld.ChunkSize);
            CitySurfaceBuilder.Build(_world, cx, cy, origin, b[0], b[1], b[2], b[3], b[4], b[5], _far);
            var kept = new[] { b[0], b[1], b[2], b[5] };
            _chunks.Add(key, kept);
            return kept;
        }

        /// <summary>The faces of every chunk round the ramp's first metres, near its foot's point, filed by squares.</summary>
        private void Gather()
        {
            _faces.Clear();
            _grid.Clear();
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            void Grow(Vec2 p)
            {
                x0 = Math.Min(x0, p.X);
                z0 = Math.Min(z0, p.Y);
                x1 = Math.Max(x1, p.X);
                z1 = Math.Max(z1, p.Y);
            }
            for (int i = _end; i >= 0 && i < _path.Count && Math.Abs(_path.S[i] - _path.S[_end]) < UpTo + Reach; i += _up)
            {
                Grow(_path.Left(i));
                Grow(_path.Right(i));
            }
            Grow(_path.Left(_end) + _down * Reach);
            Grow(_path.Right(_end) + _down * Reach);
            KerbLineSpan(out double from, out double to);
            Vec2 kerb = _street.A + _out * _street.HalfWidth;
            Grow(kerb + _street.Dir * from);
            Grow(kerb + _street.Dir * to);
            x0 -= Reach;
            z0 -= Reach;
            x1 += Reach;
            z1 += Reach;

            for (int cy = PlanWorld.ChunkOf(z0); cy <= PlanWorld.ChunkOf(z1); cy++)
            {
                for (int cx = PlanWorld.ChunkOf(x0); cx <= PlanWorld.ChunkOf(x1); cx++)
                {
                    MeshBuffer[] layers = Chunk(cx, cy);
                    double ox = cx * PlanWorld.ChunkSize - _ox, oz = cy * PlanWorld.ChunkSize - _oz;
                    for (int layer = 0; layer < layers.Length; layer++)
                    {
                        MeshBuffer m = layers[layer];
                        for (int k = 0; k + 2 < m.Triangles.Count; k += 3)
                        {
                            Vector3 a = Near(m.Vertices[m.Triangles[k]], ox, oz), b = Near(m.Vertices[m.Triangles[k + 1]], ox, oz);
                            Vector3 c = Near(m.Vertices[m.Triangles[k + 2]], ox, oz);
                            float lx = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), hx = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                            float lz = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), hz = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                            if (hx < x0 - _ox || lx > x1 - _ox || hz < z0 - _oz || lz > z1 - _oz) continue;
                            Vector3 normal = Vector3.Cross(b - a, c - a);
                            float length = normal.magnitude;
                            if (length < 1e-9f) continue;
                            SurfaceLook.Unpack(m.Colors[m.Triangles[k]], out _, out int slice, out _);
                            int index = _faces.Count;
                            _faces.Add(new Face { A = a, B = b, C = c, N = normal / length, Layer = (Layer)layer, Slice = slice });
                            for (int gz = Mathf.FloorToInt(lz / GridCell); gz <= Mathf.FloorToInt(hz / GridCell); gz++)
                            {
                                for (int gx = Mathf.FloorToInt(lx / GridCell); gx <= Mathf.FloorToInt(hx / GridCell); gx++)
                                {
                                    long cell = Key(gx, gz);
                                    if (!_grid.TryGetValue(cell, out List<int> list)) _grid.Add(cell, list = new List<int>());
                                    list.Add(index);
                                }
                            }
                        }
                    }
                }
            }
            if (_metOnRay.Length < _faces.Count) _metOnRay = new int[_faces.Count * 2];
            Array.Clear(_metOnRay, 0, _metOnRay.Length);
            _ray = 0;
        }

        private static Vector3 Near(Vector3 v, double ox, double oz) => new Vector3((float)(v.x + ox), v.y, (float)(v.z + oz));

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        private static long CellOf(float x, float z) => Key(Mathf.FloorToInt(x / GridCell), Mathf.FloorToInt(z / GridCell));

        /// <summary>Every face a ray straight down from <paramref name="from"/> metres meets at a point, as (height, face), highest first.</summary>
        private List<(float Y, int Face)> Column(Vec2 p, double from)
        {
            _column.Clear();
            var start = new Vector3((float)(p.X - _ox), (float)from, (float)(p.Y - _oz));
            if (!_grid.TryGetValue(CellOf(start.x, start.z), out List<int> list)) return _column;
            foreach (int i in list)
            {
                Face face = _faces[i];
                float d = MeshRays.Meets(start, Vector3.down, face.A, face.B, face.C, Slack);
                if (d >= 0.0f && d < ColumnReach) _column.Add((start.y - d, i));
            }
            _column.Sort(Highest);
            return _column;
        }

        private static readonly Comparison<(float Y, int Face)> Highest = (a, b) => b.Y.CompareTo(a.Y);

        /// <summary>The first upward face straight down from <paramref name="from"/> metres at a point, and its height; -1 if none.</summary>
        private int FirstUp(Vec2 p, double from, out float y)
        {
            foreach ((float Y, int Face) hit in Column(p, from))
            {
                if (_faces[hit.Face].N.y <= 0.0f) continue;
                y = hit.Y;
                return hit.Face;
            }
            y = float.NaN;
            return -1;
        }

        /// <summary>
        /// The nearest face a ray (unit <paramref name="dir"/>) meets within <paramref name="reach"/>, from either side, and how far; -1 if none.
        /// <paramref name="front"/>: how far the nearest it meets from in front is.
        /// </summary>
        private int First(Vector3 from, Vector3 dir, float reach, out float distance, out float front)
        {
            _ray++;
            _cellsMet.Clear();
            int best = -1;
            distance = front = reach;
            float across = Mathf.Sqrt(dir.x * dir.x + dir.z * dir.z) * reach;
            int steps = Mathf.Max(1, Mathf.CeilToInt(across / (GridCell * 0.5f)));
            Vector3 last = from;
            for (int k = 0; k <= steps; k++)
            {
                // Each step crosses less than a square, so the squares of its two ends and their two other corners hold every face it passes.
                Vector3 at = from + dir * (reach * k / steps);
                MeetIn(CellOf(at.x, at.z), from, dir, ref best, ref distance, ref front);
                MeetIn(CellOf(last.x, at.z), from, dir, ref best, ref distance, ref front);
                MeetIn(CellOf(at.x, last.z), from, dir, ref best, ref distance, ref front);
                last = at;
            }
            return best;
        }

        private void MeetIn(long cell, Vector3 from, Vector3 dir, ref int best, ref float nearest, ref float front)
        {
            if (!_cellsMet.Add(cell) || !_grid.TryGetValue(cell, out List<int> list)) return;
            foreach (int i in list)
            {
                if (_metOnRay[i] == _ray) continue;
                _metOnRay[i] = _ray;
                Face face = _faces[i];
                // A ray along a face (one up a ramp, beside its parapet) meets it, in floats, anywhere or nowhere: it does not see it.
                if (Mathf.Abs(Vector3.Dot(face.N, dir)) < Grazing) continue;
                float d = MeshRays.Meets(from, dir, face.A, face.B, face.C, Slack);
                if (d <= 0.0f) continue;
                if (d < nearest)
                {
                    nearest = d;
                    best = i;
                }
                if (d < front && Vector3.Dot(face.N, dir) < 0.0f) front = d;
            }
        }

        /// <summary>Whether a point lies under a surface: the first face straight up from it, a thing's aside, is met from behind.</summary>
        private bool StartsUnder(Vector3 point)
        {
            if (!_grid.TryGetValue(CellOf(point.x, point.z), out List<int> list)) return false;
            float nearest = float.MaxValue;
            bool under = false;
            foreach (int i in list)
            {
                Face face = _faces[i];
                if (face.Layer == Layer.Structures) continue;
                float d = MeshRays.Meets(point, Vector3.up, face.A, face.B, face.C, Slack);
                if (d <= 0.0f || d >= nearest) continue;
                nearest = d;
                under = face.N.y > 0.0f;
            }
            return under;
        }
    }
}
