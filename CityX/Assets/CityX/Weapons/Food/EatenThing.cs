using System.Collections.Generic;
using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A THING IN THE RIGHT HAND BEING EATEN (docs/SPECIES.md "Eating"): the item's own model and nothing of the item, stood up out of the fist along the
    /// thumb's side, its far end bitten off a piece at a time (<see cref="Bite"/>). A thing too wide for a hand (the plastic bag) is crumpled to fit one.
    /// </summary>
    public sealed class EatenThing : MonoBehaviour, IHandGripStyle
    {
        /// <summary>The widest a hand holds and a mouth takes, from the middle out, and the longest and shortest an arm brings to one, metres.</summary>
        private const float WidestRadius = 0.105f, Longest = 0.8f, Shortest = 0.28f;

        /// <summary>How much of what a crumpled thing loses in width it loses in length too.</summary>
        private const float CrumplesShorter = 0.5f;

        /// <summary>The palm's face and the middle of the fist, in the right hand bone's frame, and the axis of the thinnest thing held (eat_build.py's EAT_HOLD).</summary>
        private const float Palm = -0.042f, FistAlong = 0.10f, ThinnestAxis = -0.075f, HeldFrom = -0.09f;

        /// <summary>The part of it the fist is round, from its held end, metres: how wide it is there is how wide the hand opens, and no bite goes lower.</summary>
        public const float FistTo = 0.16f;

        /// <summary>Thinner than this from the middle out it is held, and bitten through, as a solid stick: wider, it is a hollow thing in a round grip.</summary>
        private const float StickRadius = 0.035f;

        /// <summary>How slanted a bite leaves it, degrees, this way and then that.</summary>
        private const float BiteSlant = 14.0f;

        private readonly List<MeshFilter> _parts = new List<MeshFilter>();
        private float _radius;
        private int _bites;

        /// <summary>How long it was whole, as it is held.</summary>
        public float Length { get; private set; }

        /// <summary>How long it is with <paramref name="share"/> of what stands out of the fist left, 1 all to 0 none.</summary>
        public float LengthLeft(float share) => FistTo + (Length - FistTo) * share;

        /// <summary>A place up it from its held end, in its own frame.</summary>
        public static Vector3 Up(float metres) => new Vector3(0.0f, metres, 0.0f);

        /// <summary>The model of <paramref name="prefab"/> in <paramref name="hand"/>; null for a thing with no model.</summary>
        public static EatenThing In(Transform hand, GameObject prefab)
        {
            var models = new List<(MeshRenderer Renderer, Mesh Mesh)>();
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.enabled && renderer.gameObject.activeSelf && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    models.Add((renderer, filter.sharedMesh));
                }
            }
            if (models.Count == 0)
            {
                return null;
            }
            Matrix4x4 home = prefab.transform.worldToLocalMatrix;
            Bounds whole = default;
            for (int i = 0; i < models.Count; i++)
            {
                Bounds part = Around(models[i].Mesh.bounds, home * models[i].Renderer.transform.localToWorldMatrix);
                if (i == 0) whole = part;
                else whole.Encapsulate(part);
            }
            Matrix4x4 stood = StoodUp(whole, out float length);

            var thing = new GameObject(prefab.name + " (eaten)").AddComponent<EatenThing>();
            thing.Length = length;
            foreach ((MeshRenderer renderer, Mesh mesh) in models)
            {
                var part = new GameObject(renderer.name);
                part.transform.SetParent(thing.transform, false);
                var filter = part.AddComponent<MeshFilter>();
                filter.sharedMesh = BittenMesh.Placed(mesh, stood * home * renderer.transform.localToWorldMatrix);
                part.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                thing._parts.Add(filter);
                foreach (Vector3 at in filter.sharedMesh.vertices)
                {
                    if (at.y < FistTo)
                    {
                        thing._radius = Mathf.Max(thing._radius, new Vector2(at.x, at.z).magnitude);
                    }
                }
            }
            thing.transform.SetParent(hand, false);
            thing.transform.SetLocalPositionAndRotation(new Vector3(FistAlong, Mathf.Min(ThinnestAxis, Palm - thing._radius), HeldFrom), HeldDrink.HoldRotation);
            return thing;
        }

        /// <summary>The box <paramref name="box"/> is in once carried by <paramref name="place"/>.</summary>
        private static Bounds Around(Bounds box, Matrix4x4 place)
        {
            var around = new Bounds(place.MultiplyPoint3x4(box.center), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                around.Encapsulate(place.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,
                    new Vector3((corner & 1) == 0 ? -1.0f : 1.0f, (corner & 2) == 0 ? -1.0f : 1.0f, (corner & 4) == 0 ? -1.0f : 1.0f))));
            }
            return around;
        }

        /// <summary>From the item's own frame to the thing's: its longest way up Y, its low end at nothing, drawn in to what a hand holds and an arm reaches.</summary>
        private static Matrix4x4 StoodUp(Bounds whole, out float length)
        {
            Vector3 size = whole.size;
            Quaternion turn = size.y >= size.x && size.y >= size.z ? Quaternion.identity
                : size.x >= size.z ? Quaternion.FromToRotation(Vector3.right, Vector3.up) : Quaternion.FromToRotation(Vector3.forward, Vector3.up);
            Vector3 stood = turn * size;
            length = Mathf.Abs(stood.y);
            float side = Mathf.Min(1.0f, WidestRadius * 2.0f / Mathf.Max(Mathf.Abs(stood.x), Mathf.Abs(stood.z)));
            float along = Mathf.Clamp(length * Mathf.Lerp(1.0f, side, CrumplesShorter), Shortest, Longest) / length;
            length *= along;
            return Matrix4x4.Translate(Up(length * 0.5f)) * Matrix4x4.Scale(new Vector3(side, along, side)) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-whole.center);
        }

        /// <summary>Bitten through: as much of it is left, from the held end, as <see cref="LengthLeft"/> says for <paramref name="share"/>.</summary>
        public void Bite(float share)
        {
            float left = LengthLeft(share);
            float slant = (_bites++ & 1) == 0 ? BiteSlant : -BiteSlant;
            var teeth = new Plane(Quaternion.Euler(slant, 0.0f, slant) * Vector3.up, Up(left));
            foreach (MeshFilter part in _parts)
            {
                Mesh before = part.sharedMesh;
                part.sharedMesh = BittenMesh.Behind(before, teeth, _radius < StickRadius);
                Destroy(before);
            }
        }

        private void OnDestroy()
        {
            foreach (MeshFilter part in _parts)
            {
                if (part != null)
                {
                    Destroy(part.sharedMesh);
                }
            }
        }

        public FingerAmounts StrongHandGrip => _radius < StickRadius ? FingerAmounts.Wrap(1.0f) : HeldDrink.RoundACan;

        public FingerAmounts SupportHandGrip => FingerAmounts.Open;
    }
}
