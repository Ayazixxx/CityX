using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Character
{
    /// <summary>
    /// What is different about a species' body, written by its model's scripts (SourceArt/LizardPerson, RobotPerson, CyclopsPerson, PlastivorePerson): the points of the
    /// skin that are moved (a lizard's fingertips; a robot's drawn in to a thin core; a cyclops's, muscle by muscle; a Plastivore's, in to the bones), where some of them are on the scales picture, and the parts
    /// it has beyond the skin (a lizard's tail with its own bones; a robot's shells and joints; a cyclops's veins; a Cactarian's spines). Not a second body: it is laid over the game's own, whose
    /// triangles stay the same ones in the same order, so whatever clothes hide of a human they hide of every species.
    /// </summary>
    public sealed class SpeciesBodyData
    {
        private const string Mark = "SPB2";

        // How the file keeps its numbers (SourceArt/SpeciesTools/species_file.py): whole steps of a metre, of a unit length and of a picture.
        private const float PositionSteps = 15000.0f, NormalSteps = 32767.0f, PaintSteps = 32768.0f, PlaceSteps = 65535.0f;

        /// <summary>The body it was made from: another one (a rebuilt body) cannot wear it.</summary>
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        /// <summary>Whether it has anything beyond the skin.</summary>
        public bool HasParts => _partTriangles.Length > 0;

        /// <summary>How many corners the parts' triangles have: three times as many as there are triangles.</summary>
        public int PartTriangleCorners => _partTriangles.Length;

        /// <summary>The joints at rest of the bones the parts have of their own (a tail's) and, last, its tip (body space).</summary>
        public Vector3[] TailJoints { get; private set; }

        /// <summary>How many bones the parts have of their own: none for a robot's.</summary>
        public int TailBones => TailJoints.Length - 1;

        /// <summary>The body's bones the parts are skinned to, by name, in the order their points number them; their own come after.</summary>
        public string[] BodyBones { get; private set; }

        /// <summary>
        /// For each triangle of the parts, the triangle of the skin it lies by: hidden with it under clothes (BodyCover). Empty for parts no
        /// garment hides (a tail). In a file of what stands on the skull, which has no skin (a Cactarian's head spines), the cluster each is of.
        /// </summary>
        public int[] PartsLieBy { get; private set; }

        private (int Vertex, Vector3 Position, Vector3 Normal)[] _moved;
        private int[] _doubled;
        private (int Vertex, Vector2 Place)[] _placed;
        private (int Corner, int Vertex)[] _corners;
        private Vector3[] _partPositions, _partNormals;
        private Vector2[] _partPaint, _partPlaces;
        private BoneWeight[] _partWeights;
        private int[] _partTriangles;

        private static readonly Dictionary<string, SpeciesBodyData> ReadAlready = new Dictionary<string, SpeciesBodyData>();

        /// <summary>The game's one copy of a file in Resources, read the first time it is needed; null when it is not in the build or cannot be read.</summary>
        public static SpeciesBodyData Load(string resource)
        {
            if (!ReadAlready.TryGetValue(resource, out SpeciesBodyData data))
            {
                var asset = Resources.Load<TextAsset>(resource);
                data = asset != null ? Read(asset.bytes) : null;
                ReadAlready[resource] = data;
            }
            return data;
        }

        /// <summary>The file as the model's script wrote it; null, with a line in the log, when it is not one.</summary>
        public static SpeciesBodyData Read(byte[] bytes)
        {
            if (bytes.Length < Mark.Length || Encoding.ASCII.GetString(bytes, 0, Mark.Length) != Mark)
            {
                Debug.LogError("CityX: the species' body data is not in a form this game reads.");
                return null;
            }
            using (var zip = new GZipStream(new MemoryStream(bytes, Mark.Length, bytes.Length - Mark.Length), CompressionMode.Decompress))
            using (var reader = new BinaryReader(new BufferedStream(zip, 1 << 16)))
            {
                var data = new SpeciesBodyData { VertexCount = reader.ReadInt32(), TriangleCount = reader.ReadInt32() };
                data._moved = Many(reader, r => ((int)r.ReadUInt16(), Point(r, PositionSteps), Point(r, NormalSteps).normalized));
                data._doubled = Many(reader, r => (int)r.ReadUInt16());
                data._placed = Many(reader, r => (r.ReadInt32(), new Vector2(r.ReadUInt16(), r.ReadUInt16()) / PlaceSteps));
                data._corners = Many(reader, r => (r.ReadInt32(), r.ReadInt32()));
                data.BodyBones = Many(reader, r => Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())));
                data.TailJoints = new Vector3[reader.ReadInt32() + 1];
                for (int i = 0; i < data.TailJoints.Length; i++)
                {
                    data.TailJoints[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                data.ReadPartPoints(reader);
                data._partTriangles = Many(reader, r => (int)r.ReadUInt16());
                data.PartsLieBy = Many(reader, r => r.ReadInt32());
                return data;
            }
        }

        private void ReadPartPoints(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            _partPositions = new Vector3[count];
            _partNormals = new Vector3[count];
            _partPaint = new Vector2[count];
            _partPlaces = new Vector2[count];
            _partWeights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                _partPositions[i] = Point(reader, PositionSteps);
                _partNormals[i] = Point(reader, NormalSteps).normalized;
                _partPaint[i] = new Vector2(reader.ReadUInt16(), reader.ReadUInt16()) / PaintSteps;
                _partPlaces[i] = new Vector2(reader.ReadUInt16(), reader.ReadUInt16()) / PlaceSteps;
                byte[] bones = reader.ReadBytes(4), weights = reader.ReadBytes(4);
                _partWeights[i] = new BoneWeight
                {
                    boneIndex0 = bones[0], boneIndex1 = bones[1], boneIndex2 = bones[2], boneIndex3 = bones[3],
                    weight0 = weights[0] / 255.0f, weight1 = weights[1] / 255.0f, weight2 = weights[2] / 255.0f, weight3 = weights[3] / 255.0f,
                };
            }
        }

        private static T[] Many<T>(BinaryReader reader, System.Func<BinaryReader, T> one)
        {
            var read = new T[reader.ReadInt32()];
            for (int i = 0; i < read.Length; i++)
            {
                read[i] = one(reader);
            }
            return read;
        }

        private static Vector3 Point(BinaryReader reader, float steps) => new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / steps;

        /// <summary>Whether <paramref name="body"/> is the body this was made from, as far as its size tells.</summary>
        public bool Fits(Mesh body)
        {
            return body != null && body.vertexCount == VertexCount && body.subMeshCount == 1 && body.GetIndexCount(0) == TriangleCount * 3;
        }

        /// <summary>
        /// The species' skin: <paramref name="body"/> with the points it moves moved, and a second set of coordinates saying where each point of a
        /// lizard's hands is on the scales picture. The rest of the body has none there (0, 0): its scales lie where its paint does.
        /// </summary>
        public Mesh BodyFrom(Mesh body)
        {
            int count = VertexCount + _doubled.Length;
            Vector3[] positions = Lengthened(body.vertices, count), normals = Lengthened(body.normals, count);
            Vector2[] paint = Lengthened(body.uv, count);
            BoneWeight[] weights = Lengthened(body.boneWeights, count);
            foreach ((int vertex, Vector3 position, Vector3 normal) in _moved)
            {
                positions[vertex] = position;
                normals[vertex] = normal;
            }
            for (int i = 0; i < _doubled.Length; i++)
            {
                int from = _doubled[i], to = VertexCount + i;
                positions[to] = positions[from];
                normals[to] = normals[from];
                paint[to] = paint[from];
                weights[to] = weights[from];
            }
            var places = new Vector2[count];
            foreach ((int vertex, Vector2 place) in _placed)
            {
                places[vertex] = place;
            }
            int[] triangles = body.triangles;
            foreach ((int corner, int vertex) in _corners)
            {
                triangles[corner] = vertex;
            }
            return Made(body.name, positions, normals, paint, places, weights, body.bindposes, triangles);
        }

        /// <summary>
        /// The parts beyond the skin: bent by the body's bones named in <see cref="BodyBones"/>, then by their own. <paramref name="bindposes"/>
        /// are theirs, in that order.
        /// </summary>
        public Mesh Parts(Matrix4x4[] bindposes)
        {
            return Made("SpeciesParts", _partPositions, _partNormals, _partPaint, _partPlaces, _partWeights, bindposes, _partTriangles);
        }

        /// <summary>The parts as they are written, on no bones: for what hangs stiff on the skull (a Cactarian's head spines, HeadSpines).</summary>
        public Mesh PartsAtRest(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_partPositions);
            mesh.SetNormals(_partNormals);
            mesh.SetUVs(0, _partPaint);
            mesh.SetUVs(1, _partPlaces);
            mesh.SetTriangles(_partTriangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static T[] Lengthened<T>(T[] from, int count)
        {
            System.Array.Resize(ref from, count);
            return from;
        }

        private static Mesh Made(string name, Vector3[] positions, Vector3[] normals, Vector2[] paint, Vector2[] places, BoneWeight[] weights,
            Matrix4x4[] bindposes, IList<int> triangles)
        {
            var mesh = new Mesh { name = name, indexFormat = positions.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, paint);
            mesh.SetUVs(1, places);
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.SetTriangles((int[])triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
