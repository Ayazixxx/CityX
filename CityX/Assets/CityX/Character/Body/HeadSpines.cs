using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE SPINES ON A CACTARIAN'S HEAD (docs/SPECIES.md, SourceArt/CactarianPerson): hung stiff on the skull, the pattern all round it, and
    /// left out wherever something lies over them: under an eye, a nose or a mouth (owner, 2026-12-17: "when you do place an eye or mouth the it
    /// eliminates the spikes it is covering"), and under whatever is worn on the head: those in a hat's own box, all of them under a hood ("the
    /// spikes dont poke through clothes"). The body's own spines are the species' parts (SpeciesBody), hidden with the skin under them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeadSpines : MonoBehaviour
    {
        private const string Resource = "Species/CactarianHead";

        /// <summary>A cluster whose foot is nearer than this to a part of the face is not drawn, metres: its spines lean a few centimetres out over what is beside it.</summary>
        public const float ClearOfTheFace = 0.035f;

        /// <summary>The spines under something worn are those in its box and this far round it, metres.</summary>
        private const float RoundWhatIsWorn = 0.02f;

        /// <summary>The box of something that covers the whole head (a hood).</summary>
        public static readonly Bounds AllOfIt = new Bounds(Vector3.zero, Vector3.one * 100.0f);

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private MeshFilter _drawn;
        [SerializeField, HideInInspector] private List<Bounds> _under = new List<Bounds>();

        private static Mesh _whole;
        private static Vector3[] _feet;
        private static int[] _triangles, _cluster;

        /// <summary>The spines left once some are covered, for each way of covering them met: shared by every head covered so, never destroyed.</summary>
        private static readonly Dictionary<string, Mesh> Cut = new Dictionary<string, Mesh>();

        /// <summary>How many clusters of spines the head has in all, and how many of them are drawn now.</summary>
        public static int All => Whole() != null ? _feet.Length : 0;
        public int Standing { get; private set; }

        /// <summary>Where each cluster stands, in the skull's own frame (for tests).</summary>
        public static IReadOnlyList<Vector3> Feet => Whole() != null ? _feet : System.Array.Empty<Vector3>();

        /// <summary>The head spines of <paramref name="body"/>; null on one that never had any nor anything over them.</summary>
        public static HeadSpines On(GameObject body)
        {
            MeshRenderer head = body != null ? BodySurface.Head(body.transform) : null;
            return head != null ? head.GetComponent<HeadSpines>() : null;
        }

        /// <summary>Gives the head of <paramref name="body"/> its spines, or takes them off (SpeciesBody, as the species changes). After the skin's material is the species'.</summary>
        public static void Wear(Transform body, bool spines)
        {
            MeshRenderer head = BodySurface.Head(body);
            if (head == null || (!spines && !head.TryGetComponent(out HeadSpines _)))
            {
                return;
            }
            HeadSpines worn = At(head);
            if (spines && worn._drawn == null && Whole() != null)
            {
                MeshRenderer grown = BodySurface.AddToHead(head, BodySurface.HeadPartsName);
                grown.sharedMaterial = head.sharedMaterial;
                SpeciesBody.DrawNoLinesOn(grown.material);
                worn._drawn = grown.GetComponent<MeshFilter>();
            }
            else if (!spines && worn._drawn != null)
            {
                SpeciesBody.Remove(worn._drawn.gameObject);
                worn._drawn = null;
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
            if (_drawn == null || Whole() == null)
            {
                return;
            }
            var covered = new bool[_feet.Length];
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
                SpineCover.Mark(_feet, points, part.sharedMesh.triangles, ClearOfTheFace, covered);
            }
            // A mouth is cut into the skull itself (FaceMouth): its inside is the skull's mesh's second part.
            Mesh skull = head.TryGetComponent(out MeshFilter own) ? own.sharedMesh : null;
            for (int inside = 1; skull != null && inside < skull.subMeshCount; inside++)
            {
                skull.GetVertices(points);
                SpineCover.Mark(_feet, points, skull.GetTriangles(inside), ClearOfTheFace, covered);
            }
            foreach (Bounds room in _under)
            {
                for (int s = 0; s < _feet.Length; s++)
                {
                    covered[s] |= room.Contains(_feet[s]);
                }
            }
            _drawn.sharedMesh = Without(covered);
            Standing = SpineCover.Standing(covered);
        }

        private static Mesh Without(bool[] covered)
        {
            if (System.Array.IndexOf(covered, true) < 0)
            {
                return _whole;
            }
            var key = new StringBuilder(covered.Length);
            foreach (bool gone in covered)
            {
                key.Append(gone ? '1' : '0');
            }
            if (!Cut.TryGetValue(key.ToString(), out Mesh cut) || cut == null)
            {
                cut = Instantiate(_whole);
                cut.name = _whole.name + "Fitted";
                cut.SetTriangles(SpineCover.Kept(_triangles, _cluster, covered), 0);
                Cut[key.ToString()] = cut;
            }
            return cut;
        }

        /// <summary>The head's spines, all of them, read the first time they are needed; null when the file is not in the game.</summary>
        private static Mesh Whole()
        {
            if (_whole == null)
            {
                SpeciesBodyData data = SpeciesBodyData.Load(Resource);
                if (data == null || !data.HasParts || data.PartsLieBy.Length * 3 != data.PartTriangleCorners)
                {
                    return null;
                }
                _whole = data.PartsAtRest("HeadSpines");
                _triangles = _whole.triangles;
                _cluster = data.PartsLieBy;   // (the head's file has no skin to lie by: there it names each triangle's cluster)
                _feet = SpineCover.Feet(_whole.vertices, _triangles, _cluster);
            }
            return _whole;
        }
    }
}
