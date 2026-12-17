using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// How far a body's legs come through the clothes it has on: what the long coats (CoatLegsPlayTests) and the Hooded Cloak (HoodedCloakPlayTests) are
    /// held to while the body moves.
    /// </summary>
    public sealed class LegsInCloth
    {
        /// <summary>How far into a leg the soft outer cloth may come and still read as lying on it.</summary>
        public const float Give = 0.02f;

        /// <summary>
        /// A leg in the cloth this many frames running or fewer (a twentieth of a second at 60 a second) is a flicker: cloth is pushed off the legs a
        /// frame at a time, and a knee snapping up in a swing can outrun it for a frame or two. Longer, it is seen.
        /// </summary>
        public const int Flicker = 3;

        /// <summary>The thigh is checked from this far down it: above, the waist sits round the hip joint as fitted.</summary>
        private const float ThighFrom = 0.35f;

        /// <summary>One leg's two pieces checked: the thigh's lower part and the shin, each with its skin's radius at either end.</summary>
        private struct Piece
        {
            public Transform From, To;
            public float FromAt, RadiusFrom, RadiusTo;
            public string Name;
        }

        private readonly SkinnedMeshRenderer _worn;
        private readonly List<Piece> _legs = new List<Piece>();

        public LegsInCloth(Animator body, SkinnedMeshRenderer worn)
        {
            _worn = worn;
            float knee = (FusedBodyShape.LegRadius + FusedBodyShape.AnkleRadius) * 0.5f;
            foreach ((HumanBodyBones hip, HumanBodyBones shin, HumanBodyBones foot, string side) in new[]
            {
                (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "left"),
                (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "right"),
            })
            {
                _legs.Add(new Piece { From = body.GetBoneTransform(hip), To = body.GetBoneTransform(shin), FromAt = ThighFrom,
                    RadiusFrom = FusedBodyShape.LegRadius, RadiusTo = knee, Name = side + " thigh" });
                _legs.Add(new Piece { From = body.GetBoneTransform(shin), To = body.GetBoneTransform(foot), FromAt = 0.0f,
                    RadiusFrom = knee, RadiusTo = FusedBodyShape.AnkleRadius, Name = side + " shin" });
            }
        }

        /// <summary>How deep the deepest point of the cloth is inside a leg's skin now, in which piece, and which point of the cloth it is. <paramref name="baked"/>: a mesh to work in.</summary>
        public float Deepest(Mesh baked, out string where, out int vertex)
        {
            _worn.BakeMesh(baked, true);
            Matrix4x4 toWorld = Matrix4x4.TRS(_worn.transform.position, _worn.transform.rotation, Vector3.one);
            Vector3[] vertices = baked.vertices;
            Vector3[] normals = baked.normals;
            float deepest = float.MinValue;
            where = "";
            vertex = -1;
            foreach (Piece piece in _legs)
            {
                Vector3 a = piece.From.position, b = piece.To.position;
                Vector3 start = Vector3.Lerp(a, b, piece.FromAt);
                Vector3 along = b - start;
                float length2 = Mathf.Max(along.sqrMagnitude, 1e-8f);
                for (int v = 0; v < vertices.Length; v++)
                {
                    Vector3 p = toWorld.MultiplyPoint3x4(vertices[v]);
                    float t = Mathf.Clamp01(Vector3.Dot(p - start, along) / length2);
                    float radius = Mathf.Lerp(Mathf.Lerp(piece.RadiusFrom, piece.RadiusTo, piece.FromAt), piece.RadiusTo, t);
                    Vector3 off = p - (start + along * t);
                    float inside = radius - off.magnitude;
                    // Only outer cloth counts: a lining pressed into a leg behind cloth still outside it is not seen.
                    bool outer = Vector3.Dot(toWorld.MultiplyVector(normals[v]), off) > 0.0f;
                    if (outer && inside > deepest)
                    {
                        deepest = inside;
                        where = piece.Name;
                        vertex = v;
                    }
                }
            }
            return deepest;
        }
    }
}
