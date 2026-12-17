using System;
using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A nose on the head: what is dark of it, a piece either side that is the other's mirror image, as dark as the inside of a mouth, and bare skin between
    /// them. Both that are only that were measured off pictures of the owner's (docs/FACE_PARTS.md); a person's are RaisedNose, which stands out of the head, and DrawnNose. One mesh for each nose and size, made when it is first needed and shared by every
    /// head with it, wherever on the head it is (FaceNose turns it there).
    /// </summary>
    public sealed class NoseShape
    {
        /// <summary>How far it stands off the head: less than the eyes do, which are drawn over it where they meet.</summary>
        public const float Off = 0.0012f;

        /// <summary>How far up the head the middle of it is first put, degrees: where the lizard person has it.</summary>
        private const float UsualUp = -4.0f;

        /// <summary>A slit from its sharp top to its foot, millimetres over the head: how far over the nose's middle, how far from the middle of the face, and half its width there.</summary>
        private static readonly Vector3[] Slit =
        {
            new Vector3(24.7f, 21.7f, 0.0f), new Vector3(22.9f, 21.8f, 1.7f), new Vector3(19.2f, 21.9f, 2.7f), new Vector3(14.5f, 22.0f, 3.2f), new Vector3(9.0f, 21.8f, 3.6f),
            new Vector3(3.0f, 21.7f, 3.9f), new Vector3(-3.0f, 21.8f, 4.0f), new Vector3(-9.0f, 22.1f, 4.0f), new Vector3(-14.5f, 22.6f, 3.9f), new Vector3(-19.0f, 23.1f, 3.6f),
            new Vector3(-22.0f, 23.4f, 2.8f), new Vector3(-24.0f, 23.6f, 1.6f), new Vector3(-24.7f, 23.7f, 0.0f),
        };

        /// <summary>Half of the hole where a nose has been cut off, in the same way: one hole at its sharp top, and from a third of the way down a ridge of skin between it and the other half.</summary>
        private static readonly Vector3[] Hole =
        {
            new Vector3(38.0f, 0.0f, 0.0f), new Vector3(33.0f, 0.9f, 0.9f), new Vector3(28.0f, 1.9f, 1.9f), new Vector3(23.0f, 3.3f, 3.3f), new Vector3(18.0f, 5.0f, 5.0f),
            new Vector3(14.0f, 6.3f, 6.3f), new Vector3(10.0f, 7.9f, 7.2f), new Vector3(5.0f, 10.0f, 8.1f), new Vector3(0.0f, 11.8f, 9.3f), new Vector3(-5.0f, 13.5f, 10.5f),
            new Vector3(-10.0f, 15.1f, 11.6f), new Vector3(-15.0f, 16.4f, 12.5f), new Vector3(-20.0f, 17.5f, 13.3f), new Vector3(-25.0f, 18.4f, 13.8f), new Vector3(-30.0f, 19.0f, 14.0f),
            new Vector3(-34.0f, 19.4f, 14.1f), new Vector3(-38.0f, 19.5f, 14.0f), new Vector3(-42.0f, 18.9f, 13.1f), new Vector3(-46.0f, 17.8f, 11.7f), new Vector3(-50.0f, 16.3f, 9.8f),
            new Vector3(-53.5f, 14.8f, 7.8f), new Vector3(-57.0f, 13.2f, 5.6f), new Vector3(-60.0f, 11.5f, 3.4f), new Vector3(-62.0f, 10.0f, 1.6f), new Vector3(-63.0f, 8.6f, 0.0f),
        };

        /// <summary>How far the low one stands out of the head, against the one that does fully.</summary>
        private const float LowStandsOut = 0.35f;

        /// <summary>The widest a piece of it is across, metres: wider, and the head would come through the middle of it.</summary>
        private const float WidestAcross = 0.012f;

        private static readonly Dictionary<(string, int), NoseShape> Known = new Dictionary<(string, int), NoseShape>();

        private readonly Func<float, Mesh> _dark;

        /// <summary>What stands out of the head, so big and turned so; null where nothing does.</summary>
        private readonly Func<float, Quaternion, Mesh> _raised;

        private readonly Dictionary<int, Mesh> _skins = new Dictionary<int, Mesh>();
        private readonly float _scale;
        private Mesh _mesh;

        /// <summary>The box it fits in, metres over the head from its middle.</summary>
        public readonly Rect Box;

        /// <param name="box">The box it fits in as it is first sized, millimetres.</param>
        private NoseShape(float scale, Rect box, Func<float, Mesh> dark, Func<float, Quaternion, Mesh> raised = null)
        {
            (_scale, _dark, _raised) = (scale, dark, raised);
            Box = new Rect(box.position * (scale * 0.001f), box.size * (scale * 0.001f));
        }

        private static NoseShape Make(string nose, float scale) => nose switch
        {
            Noses.Slits => new NoseShape(scale, BoxOf(Slit), size => Holes(Slit, size)),
            Noses.Sliced => new NoseShape(scale, BoxOf(Hole), size => Holes(Hole, size)),
            Noses.Human => Raised(scale, 1.0f),
            Noses.HumanLow => Raised(scale, LowStandsOut),
            Noses.HumanFlat => new NoseShape(scale, DrawnNose.Box, DrawnNose.Make),
            _ => null,
        };

        private static NoseShape Raised(float scale, float standsOut)
        {
            return new NoseShape(scale, RaisedNose.Box, size => RaisedNose.Nostrils(size, standsOut), (size, turn) => RaisedNose.Skin(size, standsOut, turn));
        }

        private static Rect BoxOf(Vector3[] rows)
        {
            float aside = 0.0f;
            foreach (Vector3 at in rows) aside = Mathf.Max(aside, at.y + at.z);
            return Rect.MinMaxRect(-aside, rows[rows.Length - 1].x, aside, rows[0].x);
        }

        /// <summary>The nose of <paramref name="look"/>; null for none.</summary>
        public static NoseShape For(FaceLook look)
        {
            if (!Known.TryGetValue((look.Nose, look.NoseSize), out NoseShape shape))
            {
                Known[(look.Nose, look.NoseSize)] = shape = Make(look.Nose, FacePart.ScaleOf(look.NoseSize));
            }
            return shape;
        }

        /// <summary>How the middle of the face is turned to where the nose of <paramref name="look"/> is.</summary>
        public static Quaternion TurnTo(FaceLook look) => Quaternion.AngleAxis(-UsualUp - look.NoseUp, Vector3.right);

        /// <summary>What is dark of it, in the middle of the face and in the head's own space, all in the one colour (FaceColours).</summary>
        public Mesh Mesh => _mesh != null ? _mesh : _mesh = _dark(_scale);

        /// <summary>What of it stands out of the head, in the same way, with the paint of the place <paramref name="look"/> has it at; null for a nose that is nothing but dark.</summary>
        public Mesh SkinOf(FaceLook look)
        {
            if (_raised == null)
            {
                return null;
            }
            if (!_skins.TryGetValue(look.NoseUp, out Mesh skin) || skin == null)
            {
                _skins[look.NoseUp] = skin = _raised(_scale, TurnTo(look));
            }
            return skin;
        }

        /// <summary>A dark piece either side of the middle, cut across at each of <paramref name="rows"/>.</summary>
        private static Mesh Holes(Vector3[] rows, float scale)
        {
            float millimetres = scale * 0.001f, widest = 0.0f;
            foreach (Vector3 at in rows) widest = Mathf.Max(widest, at.z * 2.0f * millimetres);
            int across = Mathf.CeilToInt(widest / WidestAcross);
            var ink = new FaceInk(place => FaceInk.OnTheHead(place * millimetres));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < rows.Length; row++)
                {
                    for (int i = 0; i <= across; i++)
                    {
                        int corner = ink.Corner(new Vector2(side * rows[row].y + (2.0f * i / across - 1.0f) * rows[row].z, rows[row].x));
                        if (row > 0 && i > 0) ink.Piece(corner - across - 2, corner - across - 1, corner - 1, corner);
                    }
                }
            }
            return ink.Made("CityXNose");
        }
    }
}
