using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The nose of a person (docs/FACE_PARTS.md), which stands out of the head: a bridge, a round tip and a wing either side of it run together into one
    /// skin, and two nostrils under the tip. Drawn as how high it stands over each place on the head, millimetres, with the middle of the nose for origin,
    /// to the right and up for whoever looks at it.
    /// </summary>
    internal static class RaisedNose
    {
        /// <summary>The skin is a web round the top of the tip: so many threads out to its edge, and so many rings on them.</summary>
        private const int Spokes = 48, Rings = 12;

        /// <summary>How far into the head its edge goes: the head's facets are a millimetre and a half under the ball they stand for.</summary>
        private const float Sunk = 3.0f;

        /// <summary>How softly its pieces run into each other.</summary>
        private const float Blend = 10.0f;

        private static readonly Vector2 TopOfTheTip = new Vector2(0.0f, -38.0f);

        // Balls pulled out of round: the middle (under the head's skin) and how far it reaches each way. The bridge is one that changes on its way down.
        private static readonly (Vector3 Middle, Vector3 Reach) Tip = (new Vector3(0.0f, -38.0f, -6.0f), new Vector3(21.0f, 20.0f, 59.0f));
        private static readonly (Vector3 Middle, Vector3 Reach) Wing = (new Vector3(20.0f, -45.0f, -8.0f), new Vector3(16.0f, 14.0f, 33.0f));
        private static readonly (Vector3 Middle, Vector3 Reach) BridgeTop = (new Vector3(0.0f, 40.0f, -4.0f), new Vector3(11.0f, 11.0f, 7.0f));
        private static readonly (Vector3 Middle, Vector3 Reach) BridgeFoot = (new Vector3(0.0f, -34.0f, -4.0f), new Vector3(18.0f, 18.0f, 50.0f));

        private static readonly Vector2 Nostril = new Vector2(11.0f, -51.0f), NostrilReach = new Vector2(7.0f, 4.2f);
        private const float NostrilLean = 28.0f;

        private static Vector3[] _web;
        private static Vector3[] _webNormals;

        /// <summary>The box it fits in, millimetres.</summary>
        public static Rect Box
        {
            get
            {
                Weave();
                Rect box = new Rect(TopOfTheTip, Vector2.zero);
                foreach (Vector3 at in _web)
                {
                    box = Rect.MinMaxRect(Mathf.Min(box.xMin, at.x), Mathf.Min(box.yMin, at.y), Mathf.Max(box.xMax, at.x), Mathf.Max(box.yMax, at.y));
                }
                return box;
            }
        }

        /// <summary>The skin of it, <paramref name="scale"/> times its usual size and <paramref name="standsOut"/> as far out of the head as it goes in full, in the middle of the face. Once turned by <paramref name="turn"/> each place on it wears the paint of the head straight under it.</summary>
        public static Mesh Skin(float scale, float standsOut, Quaternion turn)
        {
            Weave();
            var positions = new Vector3[_web.Length];
            var normals = new Vector3[_web.Length];
            var places = new Vector2[_web.Length];
            for (int i = 0; i < _web.Length; i++)
            {
                (positions[i], normals[i]) = OnTheHead(_web[i], _webNormals[i], scale, standsOut);
                places[i] = HeadMesh.PaintPlaceOf(turn * positions[i].normalized);
            }
            var triangles = new List<int>(Spokes * (Rings * 6 - 3));
            for (int spoke = 0; spoke < Spokes; spoke++)
            {
                int here = 1 + spoke * Rings, next = 1 + (spoke + 1) % Spokes * Rings;
                triangles.AddRange(new[] { 0, next, here });
                for (int ring = 0; ring + 1 < Rings; ring++)
                {
                    triangles.AddRange(new[] { here + ring, next + ring, next + ring + 1, here + ring, next + ring + 1, here + ring + 1 });
                }
            }
            var mesh = new Mesh { name = "CityXNoseSkin" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, places);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        /// <summary>The nostrils, two dark ovals lying on the skin under the tip.</summary>
        public static Mesh Nostrils(float scale, float standsOut)
        {
            var ink = new FaceInk(place =>
            {
                Vector3 on = OnTheSkin(place);
                return OnTheHead(on, NormalAt(on), scale, standsOut);
            });
            for (int side = -1; side <= 1; side += 2)
            {
                ink.Oval(new Vector2(side * Nostril.x, Nostril.y), NostrilReach, side * NostrilLean);
            }
            return ink.Made("CityXNostrils");
        }

        private static void Weave()
        {
            if (_web != null)
            {
                return;
            }
            var web = new Vector3[1 + Spokes * Rings];
            web[0] = OnTheSkin(TopOfTheTip);
            for (int spoke = 0; spoke < Spokes; spoke++)
            {
                float angle = spoke * 2.0f * Mathf.PI / Spokes;
                Spin(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), web, 1 + spoke * Rings);
            }
            _webNormals = System.Array.ConvertAll(web, NormalAt);
            _web = web;
        }

        /// <summary>One thread from the top of the tip to the edge, its knots evenly along the skin and not over the head: the sides are steep.</summary>
        private static void Spin(Vector2 way, Vector3[] web, int first)
        {
            const int Steps = 40;
            float edge = EdgeAlong(way), gone = 0.0f;
            var along = new float[Steps + 1];
            Vector3 last = web[0];
            for (int i = 1; i <= Steps; i++)
            {
                Vector3 at = OnTheSkin(TopOfTheTip + way * (edge * i / Steps));
                along[i] = gone += Vector3.Distance(last, at);
                last = at;
            }
            for (int ring = 1, i = 1; ring <= Rings; ring++)
            {
                float wanted = gone * ring / Rings;
                while (i < Steps && along[i] < wanted) i++;
                float share = Mathf.InverseLerp(along[i - 1], along[i], wanted);
                web[first + ring - 1] = OnTheSkin(TopOfTheTip + way * (edge * (i - 1 + share) / Steps));
            }
        }

        /// <summary>How far from the top of the tip it goes under the head's skin.</summary>
        private static float EdgeAlong(Vector2 way)
        {
            float inside = 0.0f, outside = 0.0f;
            while (HeightAt(TopOfTheTip + way * outside) > -Sunk)
            {
                inside = outside;
                outside += 3.0f;
            }
            for (int i = 0; i < 10; i++)
            {
                float between = (inside + outside) * 0.5f;
                if (HeightAt(TopOfTheTip + way * between) > -Sunk) inside = between;
                else outside = between;
            }
            return inside;
        }

        private static Vector3 OnTheSkin(Vector2 at) => new Vector3(at.x, at.y, Mathf.Max(HeightAt(at), -Sunk));

        /// <summary>How high it stands there: come down from over the tip to where the shape is met, or past the edge's depth where it is not.</summary>
        private static float HeightAt(Vector2 at)
        {
            float height = 60.0f;
            while (height > -2.0f * Sunk)
            {
                float off = OffTheShape(new Vector3(at.x, at.y, height));
                if (off < 0.02f)
                {
                    break;
                }
                height -= Mathf.Max(off * 0.8f, 0.05f);
            }
            return height;
        }

        private static Vector3 NormalAt(Vector3 at)
        {
            const float Step = 0.4f;
            float Slope(Vector3 way) => OffTheShape(at + way * Step) - OffTheShape(at - way * Step);
            return new Vector3(Slope(Vector3.right), Slope(Vector3.up), Slope(Vector3.forward)).normalized;
        }

        /// <summary>About how far a place is out of it; under nought is inside.</summary>
        private static float OffTheShape(Vector3 at)
        {
            at.x = Mathf.Abs(at.x);
            float down = Mathf.InverseLerp(BridgeTop.Middle.y, BridgeFoot.Middle.y, at.y);
            float bridge = OffABall(at, Vector3.Lerp(BridgeTop.Middle, BridgeFoot.Middle, down), Vector3.Lerp(BridgeTop.Reach, BridgeFoot.Reach, down));
            return RunTogether(RunTogether(bridge, OffABall(at, Tip.Middle, Tip.Reach)), OffABall(at, Wing.Middle, Wing.Reach));
        }

        private static float OffABall(Vector3 at, Vector3 middle, Vector3 reach)
        {
            at -= middle;
            var share = new Vector3(at.x / reach.x, at.y / reach.y, at.z / reach.z);
            float off = share.magnitude;
            return off * (off - 1.0f) / Mathf.Max(new Vector3(share.x / reach.x, share.y / reach.y, share.z / reach.z).magnitude, 1e-6f);
        }

        /// <summary>The nearer of two, with the fold where they meet filled.</summary>
        private static float RunTogether(float one, float other)
        {
            float share = Mathf.Clamp01(0.5f + 0.5f * (other - one) / Blend);
            return Mathf.Lerp(other, one, share) - Blend * share * (1.0f - share);
        }

        /// <summary>A place on it and the way it faces, in the head's own space.</summary>
        private static (Vector3 At, Vector3 Normal) OnTheHead(Vector3 place, Vector3 facing, float scale, float standsOut)
        {
            if (place.z > 0.0f) place.z *= standsOut;   // (its edge stays as far into the head)
            facing.z /= standsOut;
            Vector3 At(Vector3 p) => EyeShape.OnTheHead((Vector2)p * (scale * 0.001f)) * (FusedBodyShape.HeadRadius + p.z * scale * 0.001f);
            Vector3 at = At(place);
            return (at, (At(place + facing.normalized) - at).normalized);
        }
    }
}
