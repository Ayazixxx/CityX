using System.Collections.Concurrent;
using System.Collections.Generic;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A STOREY'S FURNITURE AS ONE MESH, FOR AN EYE THAT IS NOT IN ITS ROOMS (docs/HOMES.md, "Seen from the street"): every piece found
    /// on the storey, whole and shut, in the building's frame. Nothing of it is opened, taken or walked into: the pieces that are
    /// (HomeFurnitureView) stand in its place in the rooms right round the player. Each piece keeps its own run of the triangles, so a
    /// piece or a room is left out by leaving its run out (<see cref="Triangles"/>) and the mesh is never made again. Worked out from the
    /// plan alone: safe on any thread.
    /// </summary>
    public sealed class StoreyFurniture
    {
        public Vector3[] Vertices, Normals;
        public Vector2[] Uvs;
        public Color32[] Colors;

        /// <summary>Every piece's triangles, one piece after another.</summary>
        public int[] All;

        /// <summary>Each piece: the room it was found in and its number there (its place in FoundFurniture.In).</summary>
        public RoomKey[] Room;

        public int[] Number;

        /// <summary>Where each piece's triangles begin in <see cref="All"/>, and after the last where they end.</summary>
        public int[] Start;

        public int Count => Room.Length;

        /// <summary>A piece as it is drawn shut, in its own frame: made once for each kind.</summary>
        private sealed class Shape
        {
            public Vector3[] Vertices, Normals;
            public Vector2[] Uvs;
            public Color32[] Colors;
            public int[] Triangles;
        }

        private static readonly ConcurrentDictionary<string, Shape> Shapes = new ConcurrentDictionary<string, Shape>();

        private static Shape ShapeOf(HomeFurniture what)
        {
            if (Shapes.TryGetValue(what.ItemId, out Shape known))
            {
                return known;
            }
            var buffer = new MeshBuffer();
            FurnitureKit.AddShut(buffer, what.Kind, what.Tint);
            var shape = new Shape
            {
                Vertices = buffer.Vertices.ToArray(), Normals = buffer.Normals.ToArray(), Uvs = buffer.Uvs.ToArray(),
                Colors = buffer.Colors.ToArray(), Triangles = buffer.Triangles.ToArray(),
            };
            return Shapes.GetOrAdd(what.ItemId, shape);
        }

        /// <summary>
        /// Everything found on a storey of a building: in the flats and shared rooms of one with a floor plan, in the corner room of one
        /// without. Before anybody took any of it: what is gone is left out when it is drawn.
        /// </summary>
        public static StoreyFurniture Of(in BuildingSite site, int floor)
        {
            var rooms = new List<HomeRoom>();
            if (InteriorPlan.For(site) != null)
            {
                HomeRoom.OnStorey(site, floor, rooms);
            }
            else
            {
                HomeRoom corner = HomeRoom.Of(site, floor);
                if (corner != null) rooms.Add(corner);
            }
            var pieces = new List<(HomeRoom Room, int Number, PlacedFurniture Piece, Shape Shape)>();
            int vertices = 0, triangles = 0;
            foreach (HomeRoom room in rooms)
            {
                List<PlacedFurniture> found = FoundFurniture.In(room);
                for (int i = 0; i < found.Count; i++)
                {
                    Shape shape = ShapeOf(found[i].What);
                    pieces.Add((room, i, found[i], shape));
                    vertices += shape.Vertices.Length;
                    triangles += shape.Triangles.Length;
                }
            }
            var all = new StoreyFurniture
            {
                Vertices = new Vector3[vertices], Normals = new Vector3[vertices], Uvs = new Vector2[vertices], Colors = new Color32[vertices],
                All = new int[triangles], Room = new RoomKey[pieces.Count], Number = new int[pieces.Count], Start = new int[pieces.Count + 1],
            };
            int vertex = 0, index = 0;
            for (int p = 0; p < pieces.Count; p++)
            {
                (HomeRoom room, int number, PlacedFurniture piece, Shape shape) = pieces[p];
                all.Room[p] = room.Key;
                all.Number[p] = number;
                all.Start[p] = index;
                // Turned as the piece's own object is (a yaw about the vertical, in the building's frame) and put where it stands.
                float yaw = piece.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(yaw), sin = Mathf.Sin(yaw);
                float x = piece.At.x, y = room.FloorY + piece.What.MountHeight, z = piece.At.y;
                for (int v = 0; v < shape.Vertices.Length; v++)
                {
                    Vector3 at = shape.Vertices[v], normal = shape.Normals[v];
                    all.Vertices[vertex + v] = new Vector3(at.x * cos + at.z * sin + x, at.y + y, -at.x * sin + at.z * cos + z);
                    all.Normals[vertex + v] = new Vector3(normal.x * cos + normal.z * sin, normal.y, -normal.x * sin + normal.z * cos);
                }
                System.Array.Copy(shape.Uvs, 0, all.Uvs, vertex, shape.Uvs.Length);
                System.Array.Copy(shape.Colors, 0, all.Colors, vertex, shape.Colors.Length);
                for (int t = 0; t < shape.Triangles.Length; t++)
                {
                    all.All[index + t] = shape.Triangles[t] + vertex;
                }
                vertex += shape.Vertices.Length;
                index += shape.Triangles.Length;
            }
            all.Start[pieces.Count] = index;
            return all;
        }

        /// <summary>
        /// The triangles of every piece that is to be drawn, written to the front of <paramref name="into"/> (as long as
        /// <see cref="All"/> at least): none of a room <paramref name="roomHidden"/> names, nor a piece <paramref name="pieceHidden"/>
        /// does. Says how many indices that is.
        /// </summary>
        public int Triangles(System.Predicate<RoomKey> roomHidden, System.Func<RoomKey, int, bool> pieceHidden, int[] into)
        {
            int written = 0;
            bool hidden = false;
            for (int p = 0; p < Room.Length; p++)
            {
                // A room's pieces follow one another: the room is asked about once.
                if (p == 0 || !Room[p].Equals(Room[p - 1]))
                {
                    hidden = roomHidden(Room[p]);
                }
                if (hidden || pieceHidden(Room[p], Number[p]))
                {
                    continue;
                }
                int length = Start[p + 1] - Start[p];
                System.Array.Copy(All, Start[p], into, written, length);
                written += length;
            }
            return written;
        }

        /// <summary>Lets go of what only making the mesh needed, once it is made: the runs of triangles are kept.</summary>
        public void ForgetVertices()
        {
            Vertices = null;
            Normals = null;
            Uvs = null;
            Colors = null;
        }
    }
}
