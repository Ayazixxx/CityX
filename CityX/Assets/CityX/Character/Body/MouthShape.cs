using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A mouth's head: the round head's own skin with the lips cut into it, the dark inside and the teeth, at every step from shut to open
    /// (SourceArt/Mouths). A jaw that turns about the ear-to-ear axis moves every point round the head and never into it, so each is kept as a
    /// place on the head and how far it goes. Every step is a mesh of its own, made when it is first needed and shared by every head: opening a
    /// mouth is putting the next one on the same renderer, no bones, so all that knows the head (paint, gore, the portrait) knows it still.
    /// Where on the head it is and how big are the player's to choose, which is MouthShape.Placing.
    /// </summary>
    public sealed partial class MouthShape
    {
        private const string Mark = "MTH1";
        private const string Folder = "Faces/";

        /// <summary>How many steps there are between shut and open: over a degree of the jaw each.</summary>
        public const int Steps = 24;

        // How the file keeps its numbers (SourceArt/Mouths/kit.py): whole steps of a share, of half a turn, and of a whole picture.
        private const float ShareSteps = 32767.0f, PaintSteps = 32768.0f;

        private static readonly Dictionary<(string, int, int), MouthShape> Known = new Dictionary<(string, int, int), MouthShape>();

        /// <summary>Whether it rests open (the grin) or shut.</summary>
        public bool RestsOpen { get; private set; }

        /// <summary>Where a point rests: across the head (of the unit sphere), its angle round the ear-to-ear axis and its share of the head's
        /// radius; how far it goes of the first two when the mouth is as far from its rest as it gets; and its normal at rest.</summary>
        private struct Point
        {
            public float Across, Angle, Out, AcrossBy, AngleBy;
            public Vector3 Normal;
        }

        private Point[] _points;
        private Vector2[] _places;
        private int[] _skin, _parts;
        private int _skinPoints;
        private readonly Mesh[] _steps = new Mesh[Steps + 1];

        /// <summary>The game's one copy of a mouth so far up the head and of such a size (Core.Mouths), read the first time it is needed; null for no mouth,
        /// or for one that is not in the build.</summary>
        public static MouthShape Load(string mouth, int up = 0, int size = 0)
        {
            if (string.IsNullOrEmpty(mouth) || mouth == Mouths.None)
            {
                return null;
            }
            if (!Known.TryGetValue((mouth, up, size), out MouthShape shape))
            {
                if (up != 0 || size != 0)
                {
                    shape = Load(mouth)?.Own();
                    shape?.Put(up, size);
                }
                else
                {
                    var asset = Resources.Load<TextAsset>(Folder + mouth);
                    shape = asset != null ? Read(asset.bytes) : null;
                }
                Known[(mouth, up, size)] = shape;
            }
            return shape;
        }

        /// <summary>The file as the mouth's script wrote it; null, with a line in the log, when it is not one.</summary>
        public static MouthShape Read(byte[] bytes)
        {
            if (bytes.Length < Mark.Length || Encoding.ASCII.GetString(bytes, 0, Mark.Length) != Mark)
            {
                Debug.LogError("CityX: the mouth is not in a form this game reads.");
                return null;
            }
            using (var zip = new GZipStream(new MemoryStream(bytes, Mark.Length, bytes.Length - Mark.Length), CompressionMode.Decompress))
            using (var reader = new BinaryReader(new BufferedStream(zip, 1 << 16)))
            {
                var shape = new MouthShape { RestsOpen = reader.ReadInt32() != 0 };
                var points = new List<Point>();
                var places = new List<Vector2>();
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    points.Add(ReadPoint(reader));
                    places.Add(new Vector2(reader.ReadUInt16(), reader.ReadUInt16()) / PaintSteps);
                }
                shape._skin = ReadFaces(reader, 0);
                int first = shape._skinPoints = points.Count;
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    points.Add(ReadPoint(reader));
                    places.Add(FaceColours.PlaceOf((FaceColours.Part)reader.ReadByte()));
                }
                shape._parts = ReadFaces(reader, first);
                shape._points = points.ToArray();
                shape._places = places.ToArray();
                shape.Measure();
                return shape;
            }
        }

        private static Point ReadPoint(BinaryReader reader)
        {
            float Share() => reader.ReadInt16() / ShareSteps;
            return new Point
            {
                Across = Share(), Angle = Share() * Mathf.PI, Out = Share(), AcrossBy = Share(), AngleBy = Share() * Mathf.PI,
                Normal = new Vector3(Share(), Share(), Share()).normalized,
            };
        }

        private static int[] ReadFaces(BinaryReader reader, int first)
        {
            var corners = new int[reader.ReadInt32()];
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = first + reader.ReadUInt16();
            }
            return corners;
        }

        /// <summary>The head with its mouth <paramref name="open"/> so far, 0 shut to 1 open: its skin first, then the inside and the teeth.</summary>
        public Mesh At(float open)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(RestsOpen ? 1.0f - open : open) * Steps);
            Mesh mesh = _steps[step];
            if (mesh != null && !_moved[step])
            {
                return mesh;
            }
            mesh = mesh != null ? mesh : new Mesh { name = "CityXHeadWithAMouth" };
            Shape(mesh, (float)step / Steps);
            _moved[step] = false;
            return _steps[step] = mesh;
        }

        private void Shape(Mesh mesh, float away)
        {
            var positions = new Vector3[_points.Length];
            var normals = new Vector3[_points.Length];
            for (int i = 0; i < _points.Length; i++)
            {
                Point point = _points[i];
                float across = Mathf.Clamp(point.Across + point.AcrossBy * away, -1.0f, 1.0f), angle = point.Angle + point.AngleBy * away;
                Vector3 way = WayTo(across, angle);
                float sin = Mathf.Sin(point.AngleBy * away), cos = Mathf.Cos(point.AngleBy * away);
                var normal = new Vector3(point.Normal.x, cos * point.Normal.y + sin * point.Normal.z, cos * point.Normal.z - sin * point.Normal.y);
                if (Place(ref across, ref angle))
                {
                    Vector3 from = way;
                    way = WayTo(across, angle);
                    normal = Quaternion.FromToRotation(from, way) * normal;
                }
                positions[i] = way * (OutOf(point.Out) * FusedBodyShape.HeadRadius);
                normals[i] = normal;
            }
            mesh.Clear();
            mesh.subMeshCount = 2;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, _placesNow ?? _places);
            mesh.SetTriangles(_skin, 0, false);
            mesh.SetTriangles(_parts, 1, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2.0f * FusedBodyShape.HeadRadius));   // the plain head's, whatever the mouth does
        }

        /// <summary>The way to a place on the head: so far across the unit sphere, and so far round the ear-to-ear axis.</summary>
        private static Vector3 WayTo(float across, float angle)
        {
            float reach = Mathf.Sqrt(1.0f - across * across);
            return new Vector3(across, reach * Mathf.Sin(angle), reach * Mathf.Cos(angle));
        }
    }
}
