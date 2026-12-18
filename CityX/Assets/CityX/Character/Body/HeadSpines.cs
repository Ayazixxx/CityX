using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHAT A SPECIES HAS STANDING ON ITS HEAD (docs/SPECIES.md): a Cactarian's spines (SourceArt/CactarianPerson), a Beast's fur
    /// (SourceArt/BeastPerson). Hung stiff on the skull, the pattern all round it, and left out wherever something lies over them: under an eye,
    /// a nose or a mouth (owner, 2026-12-17: "when you do place an eye or mouth the it eliminates the spikes it is covering"), and under whatever
    /// is worn on the head: those in a hat's own box, all of them under a hood ("the spikes dont poke through clothes"). The body's own are the
    /// species' parts (SpeciesBody), hidden with the skin under them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeadSpines : MonoBehaviour
    {
        /// <summary>A cluster whose foot is nearer than this to a part of the face is not drawn, metres: its spines lean a few centimetres out over what is beside it.</summary>
        public const float ClearOfTheFace = 0.035f;

        /// <summary>The spines under something worn are those in its box and this far round it, metres.</summary>
        private const float RoundWhatIsWorn = 0.02f;

        /// <summary>The box of something that covers the whole head (a hood).</summary>
        public static readonly Bounds AllOfIt = new Bounds(Vector3.zero, Vector3.one * 100.0f);

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private MeshFilter _drawn;
        [SerializeField, HideInInspector] private string _resource;
        [SerializeField, HideInInspector] private List<Bounds> _under = new List<Bounds>();

        /// <summary>
        /// One species' own, read from its file: all of them, where each cluster stands in the skull's own frame, and what is left once some
        /// are covered, for each way of covering them met (shared by every head covered so, never destroyed).
        /// </summary>
        private sealed class Kind
        {
            public Mesh Whole;
            public Vector3[] Feet;
            public int[] Triangles, Cluster;
            public readonly Dictionary<string, Mesh> Cut = new Dictionary<string, Mesh>();
        }

        private static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>();

        /// <summary>How many clusters this head's species has in all, and how many of them are drawn now.</summary>
        public int All => Of(_resource) != null ? Of(_resource).Feet.Length : 0;
        public int Standing { get; private set; }

        /// <summary>The head spines of <paramref name="body"/>; null on one that never had any nor anything over them.</summary>
        public static HeadSpines On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null ? head.GetComponent<HeadSpines>() : null;
        }

        /// <summary>
        /// Gives the head of <paramref name="body"/> what its species has standing on it, from the file <paramref name="resource"/>, or takes it
        /// off (null: SpeciesBody, as the species changes). After the skin's material is the species'. <paramref name="lined"/>: with the game's
        /// black lines round them (a Beast's coat, for its ragged outline) or without (spines, finer than two lines).
        /// </summary>
        public static void Wear(Transform body, string resource, bool lined = false)
        {
            MeshRenderer head = BodySurface.Head(body);
            if (head == null || (resource == null && !head.TryGetComponent(out HeadSpines _)))
            {
                return;
            }
            HeadSpines worn = At(head);
            if (worn._drawn != null && worn._resource != resource)
            {
                SpeciesBody.Remove(worn._drawn.gameObject);
                worn._drawn = null;
            }
            worn._resource = resource;
            if (worn._drawn == null && Of(resource) != null)
            {
                MeshRenderer grown = BodySurface.AddToHead(head, BodySurface.HeadPartsName);
                grown.sharedMaterial = head.sharedMaterial;
                if (!lined)
                {
                    SpeciesBody.DrawNoLinesOn(grown.material);
                }
                worn._drawn = grown.GetComponent<MeshFilter>();
            }
            worn.Fit(head);
        }

        /// <summary>Leaves out the spines under the face <paramref name="body"/> has now (FaceParts, whenever it changes).</summary>
        public static void Fit(GameObject body)
        {
            HeadSpines worn = On(body);
            if (worn != null)
            {
                worn.Fit(BodySurface.Head(body.transform));
            }
        }

        /// <summary>
        /// Leaves out the spines in <paramref name="room"/>, a box in the skull's own frame (<see cref="RoomOf"/>, <see cref="AllOfIt"/>), while
        /// something worn on the head of <paramref name="body"/> is there; undone by <see cref="Uncover"/> with the same box.
        /// </summary>
        public static HeadSpines Cover(GameObject body, Bounds room)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            if (head == null)
            {
                return null;
            }
            HeadSpines covered = At(head);   // (also on a head with none: it may be given some while this is still on)
            covered._under.Add(room);
            covered.Fit(head);
            return covered;
        }

        public void Uncover(Bounds room)
        {
            _under.Remove(room);
            Fit(GetComponent<MeshRenderer>());
        }

        /// <summary>The box <paramref name="worn"/> takes up on the head of <paramref name="body"/>, in the skull's own frame.</summary>
        public static Bounds RoomOf(GameObject body, GameObject worn)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            var room = new Bounds();
            bool any = false;
            foreach (Renderer piece in head != null ? worn.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>())
            {
                Bounds own = piece.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var at = new Vector3((corner & 1) == 0 ? own.min.x : own.max.x, (corner & 2) == 0 ? own.min.y : own.max.y, (corner & 4) == 0 ? own.min.z : own.max.z);
                    at = head.transform.InverseTransformPoint(piece.transform.TransformPoint(at));
                    if (any) room.Encapsulate(at);
                    else room = new Bounds(at, Vector3.zero);
                    any = true;
                }
            }
            room.Expand(2.0f * RoundWhatIsWorn);
            return any ? room : new Bounds(Vector3.zero, Vector3.zero);
        }

        private static HeadSpines At(MeshRenderer head)
        {
            return head.TryGetComponent(out HeadSpines worn) ? worn : head.gameObject.AddComponent<HeadSpines>();
        }

        private void Fit(MeshRenderer head)
        {
            Kind kind = _drawn != null ? Of(_resource) : null;
            if (kind == null)
            {
                return;
            }
            var covered = new bool[kind.Feet.Length];
            var points = new List<Vector3>();
            foreach (MeshFilter part in head.GetComponentsInChildren<MeshFilter>(false))
            {
                string called = part.gameObject.name;
                bool ofTheFace = called == FaceEyes.EyesName || called == FaceNose.NoseName || called == BodySurface.NoseName;
                if (!ofTheFace || part.sharedMesh == null)
                {
                    continue;
                }
                part.sharedMesh.GetVertices(points);
                for (int i = 0; i < points.Count; i++)
                {
                    points[i] = head.transform.InverseTransformPoint(part.transform.TransformPoint(points[i]));
                }
                SpineCover.Mark(kind.Feet, points, part.sharedMesh.triangles, ClearOfTheFace, covered);
            }
            // A mouth is cut into the skull itself (FaceMouth): its inside is the skull's mesh's second part.
            Mesh skull = head.TryGetComponent(out MeshFilter own) ? own.sharedMesh : null;
            for (int inside = 1; skull != null && inside < skull.subMeshCount; inside++)
            {
                skull.GetVertices(points);
                SpineCover.Mark(kind.Feet, points, skull.GetTriangles(inside), ClearOfTheFace, covered);
            }
            foreach (Bounds room in _under)
            {
                for (int s = 0; s < kind.Feet.Length; s++)
                {
                    covered[s] |= room.Contains(kind.Feet[s]);
                }
            }
            _drawn.sharedMesh = Without(kind, covered);
            Standing = SpineCover.Standing(covered);
        }

        private static Mesh Without(Kind kind, bool[] covered)
        {
            if (System.Array.IndexOf(covered, true) < 0)
            {
                return kind.Whole;
            }
            var key = new StringBuilder(covered.Length);
            foreach (bool gone in covered)
            {
                key.Append(gone ? '1' : '0');
            }
            if (!kind.Cut.TryGetValue(key.ToString(), out Mesh cut) || cut == null)
            {
                cut = Instantiate(kind.Whole);
                cut.name = kind.Whole.name + "Fitted";
                cut.SetTriangles(SpineCover.Kept(kind.Triangles, kind.Cluster, covered), 0);
                kind.Cut[key.ToString()] = cut;
            }
            return cut;
        }

        /// <summary>What the file <paramref name="resource"/> has for a head, read the first time it is needed; null for no file, or one that is not in the game.</summary>
        private static Kind Of(string resource)
        {
            if (string.IsNullOrEmpty(resource))
            {
                return null;
            }
            if (!Kinds.TryGetValue(resource, out Kind kind) || (kind != null && kind.Whole == null))
            {
                SpeciesBodyData data = SpeciesBodyData.Load(resource);
                kind = null;
                if (data != null && data.HasParts && data.PartsLieBy.Length * 3 == data.PartTriangleCorners)
                {
                    kind = new Kind { Whole = data.PartsAtRest("HeadSpines") };
                    kind.Triangles = kind.Whole.triangles;
                    kind.Cluster = data.PartsLieBy;   // (the head's file has no skin to lie by: there it names each triangle's cluster)
                    kind.Feet = SpineCover.Feet(kind.Whole.vertices, kind.Triangles, kind.Cluster);
                }
                Kinds[resource] = kind;
            }
            return kind;
        }
    }
}
