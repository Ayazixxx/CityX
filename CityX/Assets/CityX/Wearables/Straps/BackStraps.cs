using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A pack's two shoulder straps (BackStrapShape; docs/JETPACK_MODEL.md), on the pack (the jetpack) worn on a body's Spine. Once the pack hangs on a
    /// body, its straps are fitted to that body and over what it wears, its pack pushed back off thick clothes, and drawn as one skinned mesh on the
    /// body's own bones, so they bend with the shoulders and the chest. When the clothes change they are fitted again. On another player's copy it
    /// runs the same (ICosmeticKeepsRunning): nothing is sent but which pack it is. Lying on the ground the pack has none.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class BackStraps : MonoBehaviour, ICosmeticKeepsRunning
    {
        [Tooltip("The pack's model: pushed back off clothes too thick for it (its home is where the builder put it).")]
        public Transform Pack;

        [Tooltip("The straps' leather.")]
        public Material Leather;

        [Tooltip("Where the right strap goes into the pack at its top and at its lower side, in the pack's frame (the left strap's are mirrored).")]
        public Vector3 TopEnd;
        public Vector3 BottomEnd;

        [Tooltip("The pack's front (the side on the back) in the pack's frame: its middle, half its width, and how far down and up it reaches.")]
        public Vector3 FrontMiddle;
        public float FrontHalfWidth;
        public float FrontBottom;
        public float FrontTop;

        /// <summary>The drawn straps under the pack's object.</summary>
        public const string LookName = "Straps";

        /// <summary>How often a pack not yet on a body, or a body with no clothes yet, is looked at again, seconds.</summary>
        private const float LookEvery = 0.5f;

        /// <summary>The drawn straps (null until the pack is on a body).</summary>
        public SkinnedMeshRenderer Look { get; private set; }

        /// <summary>The fitted straps, right then left, in the body's own space at rest (for tests).</summary>
        public BackStrapShape.Strap[] Fitted { get; private set; }

        /// <summary>How far the pack was pushed back off the clothes, metres.</summary>
        public float Pushed { get; private set; }

        private Animator _animator;
        private SkinnedMeshRenderer _skin;
        private SkinnedGarmentCombiner _clothes;
        private Mesh _clothesFittedOver;
        private Vector3 _packHome;
        private bool _homeKept;
        private float _lookedFor = LookEvery;
        private Mesh _mesh;

        private void LateUpdate()
        {
            _lookedFor += Time.deltaTime;
            if (Look == null)
            {
                if (_lookedFor < LookEvery) return;
                _lookedFor = 0.0f;
                if (PutOn()) Fit();
                return;
            }
            if (_clothes == null && _lookedFor >= LookEvery)
            {
                _lookedFor = 0.0f;
                _clothes = _animator.GetComponentInParent<SkinnedGarmentCombiner>();
            }
            Mesh worn = _clothes != null ? _clothes.CombinedMesh : null;
            if (worn != _clothesFittedOver) Fit();
        }

        /// <summary>The body the pack hangs on, found from it: its animator, its skin and its clothes. False while it hangs on none.</summary>
        private bool PutOn()
        {
            _animator = GetComponentInParent<Animator>();
            if (_animator == null || _animator.avatar == null) return false;
            Transform skin = TransformSearch.FindDeep(_animator.transform, BodySurface.SkinName);
            if (skin == null && _animator.transform.parent != null) skin = TransformSearch.FindDeep(_animator.transform.parent, BodySurface.SkinName);
            _skin = skin != null ? skin.GetComponent<SkinnedMeshRenderer>() : null;
            if (_skin == null) return false;
            _clothes = _animator.GetComponentInParent<SkinnedGarmentCombiner>();
            if (!_homeKept && Pack != null)
            {
                _packHome = Pack.localPosition;
                _homeKept = true;
            }
            var look = new GameObject(LookName);
            look.transform.SetParent(transform, false);
            look.layer = gameObject.layer;
            Look = look.AddComponent<SkinnedMeshRenderer>();
            Look.sharedMaterial = Leather;
            Look.quality = SkinQuality.Bone4;
            return true;
        }

        /// <summary>The pack pushed back off what is worn and the straps fitted between it and the body, over the clothes, made on the body's bones.</summary>
        private void Fit()
        {
            _clothesFittedOver = _clothes != null ? _clothes.CombinedMesh : null;
            Mesh body = SpeciesBody.ShapeOf(_skin, WornBodyCover.Whole(_skin));
            Transform spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform[] bones = _skin.bones;
            int spineIndex = System.Array.IndexOf(bones, spine);
            if (body == null || !body.isReadable || spineIndex < 0 || bones.Length != body.bindposes.Length) return;

            Vector3[] skin = body.vertices, skinOut = body.normals;
            Matrix4x4[] binds = body.bindposes;
            BoneWeight[] skinWeights = body.boneWeights;
            bool[] skinUsed = LainOn(skin, skinWeights, BodyBoneKinds(bones));
            Vector3[] cover = null;
            int[] coverTriangles = null;
            bool[] underStraps = null, behindPack = null;
            if (_clothesFittedOver != null && _clothesFittedOver.isReadable)
            {
                cover = _clothesFittedOver.vertices;
                coverTriangles = _clothesFittedOver.triangles;
                BoneWeight[] coverWeights = _clothesFittedOver.boneWeights;
                int coverBones = _clothesFittedOver.bindposes.Length;
                underStraps = LainOn(cover, coverWeights, GarmentBoneKinds(coverBones, true));
                behindPack = LainOn(cover, coverWeights, GarmentBoneKinds(coverBones, false));
            }

            // From the pack's frame to the body's own at rest: up to the Spine bone as it hangs now, then the Spine as it was bound.
            Matrix4x4 spineAtRest = binds[spineIndex].inverse;
            if (Pack != null)
            {
                Pack.localPosition = _packHome;
                Matrix4x4 packToRest = spineAtRest * spine.worldToLocalMatrix * Pack.localToWorldMatrix;
                Vector3 front = packToRest.MultiplyPoint3x4(FrontMiddle);
                float bottom = packToRest.MultiplyPoint3x4(FrontMiddle + Vector3.up * FrontBottom).y;
                float top = packToRest.MultiplyPoint3x4(FrontMiddle + Vector3.up * FrontTop).y;
                Pushed = Mathf.Max(BackStrapShape.PackPush(front, FrontHalfWidth, bottom, top, skin, skinUsed),
                    BackStrapShape.PackPush(front, FrontHalfWidth, bottom, top, cover, behindPack));
                Vector3 backAtRest = Vector3.back * Pushed;
                Vector3 backOnSpine = binds[spineIndex].MultiplyVector(backAtRest);
                Pack.localPosition = _packHome + Pack.parent.InverseTransformVector(spine.TransformVector(backOnSpine));
            }
            Matrix4x4 ends = spineAtRest * spine.worldToLocalMatrix * (Pack != null ? Pack.localToWorldMatrix : transform.localToWorldMatrix);

            var mirroredPath = new Vector3[BackStrapShape.OnBody.Length];
            for (int i = 0; i < mirroredPath.Length; i++) mirroredPath[i] = BackStrapShape.Mirrored(BackStrapShape.OnBody[i]);
            Fitted = new[]
            {
                BackStrapShape.Fit(ends.MultiplyPoint3x4(TopEnd), ends.MultiplyPoint3x4(BottomEnd), BackStrapShape.OnBody, skin, skinOut, skinUsed, cover, coverTriangles, underStraps),
                BackStrapShape.Fit(ends.MultiplyPoint3x4(BackStrapShape.Mirrored(TopEnd)), ends.MultiplyPoint3x4(BackStrapShape.Mirrored(BottomEnd)),
                    mirroredPath, skin, skinOut, skinUsed, cover, coverTriangles, underStraps),
            };

            // The cloth the straps lie on, and its bones as the body's: a point on cloth moves as the cloth does. Following the skin under it
            // instead, at the shoulders the strap and a shirt each bent their own way as the body moved, and the shirt came through.
            var cloth = new List<int>();
            BoneWeight[] clothWeights = null;
            int[] clothToBody = null;
            SkinnedMeshRenderer clothRenderer = ClothRenderer();
            if (cover != null && clothRenderer != null)
            {
                clothWeights = _clothesFittedOver.boneWeights;
                Transform[] clothBones = clothRenderer.bones;
                clothToBody = new int[clothBones.Length];
                for (int b = 0; b < clothBones.Length; b++) clothToBody[b] = System.Array.IndexOf(bones, clothBones[b]);
                for (int j = 0; j < cover.Length; j++)
                {
                    if (underStraps[j]) cloth.Add(j);
                }
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();
            var onSpine = new BoneWeight { boneIndex0 = spineIndex, weight0 = 1.0f };
            foreach (BackStrapShape.Strap strap in Fitted)
            {
                // On the body each point follows the bones of the cloth or the body point under it; the free runs fade to the Spine the pack hangs on.
                var strapWeights = new BoneWeight[strap.Line.Length];
                for (int i = 0; i < strapWeights.Length; i++)
                {
                    int on = strap.Nearest[i] >= 0 ? i : (i < BackStrapShape.FirstOnBody ? BackStrapShape.FirstOnBody : BackStrapShape.LastOnBody);
                    BoneWeight under = skinWeights[strap.Nearest[on]];
                    if (cloth.Count > 0)
                    {
                        // The cloth across the strap's width, its weights averaged: one point's alone, the strap's edges bent apart from the cloth
                        // under them at the front of the shoulder (a coat's cloth there follows the arm).
                        Vector3 inside = strap.Line[on] - strap.Out[on] * (BackStrapShape.Thickness * 0.5f);
                        int taken = 0;
                        BoneWeight mixed = under;
                        foreach (int j in cloth)
                        {
                            if ((cover[j] - inside).sqrMagnitude >= ClothReach * ClothReach || !OnBody(clothWeights[j], clothToBody, out BoneWeight onBody)) continue;
                            taken++;
                            mixed = taken == 1 ? onBody : BackStrapShape.Mix(mixed, onBody, 1.0f / taken);
                        }
                        if (taken > 0) under = mixed;
                    }
                    strapWeights[i] = BackStrapShape.Mix(under, onSpine, strap.Free[i]);
                }
                BackStrapShape.AddFaces(strap, strapWeights, vertices, normals, weights, triangles);
            }
            if (_mesh != null) Destroy(_mesh);
            _mesh = new Mesh { name = LookName };
            _mesh.SetVertices(vertices);
            _mesh.SetNormals(normals);
            _mesh.boneWeights = weights.ToArray();
            _mesh.bindposes = binds;
            _mesh.SetTriangles(triangles, 0);
            _mesh.RecalculateBounds();
            Look.bones = bones;
            Look.rootBone = spine;
            Look.sharedMesh = _mesh;
            Look.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.0f);
        }

        private static int Mapped(int bone, int[] toBody) => bone >= 0 && bone < toBody.Length ? toBody[bone] : -1;

        /// <summary>A strap point lying on cloth this near it takes the cloth's bones, metres.</summary>
        private const float ClothReach = 0.05f;

        /// <summary>The renderer drawing the combined clothes (its bones say which of the body's bones the clothes' weights are on).</summary>
        private SkinnedMeshRenderer ClothRenderer()
        {
            if (_clothes == null || _clothesFittedOver == null) return null;
            foreach (SkinnedMeshRenderer renderer in _clothes.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh == _clothesFittedOver) return renderer;
            }
            return null;
        }

        /// <summary>A cloth point's weights on the body's bones (<paramref name="toBody"/>: each cloth bone's place among them, -1 for a garment's own helper): false when none are.</summary>
        private static bool OnBody(BoneWeight w, int[] toBody, out BoneWeight onBody)
        {
            int b0 = Mapped(w.boneIndex0, toBody), b1 = Mapped(w.boneIndex1, toBody), b2 = Mapped(w.boneIndex2, toBody), b3 = Mapped(w.boneIndex3, toBody);
            float w0 = b0 >= 0 ? w.weight0 : 0.0f, w1 = b1 >= 0 ? w.weight1 : 0.0f, w2 = b2 >= 0 ? w.weight2 : 0.0f, w3 = b3 >= 0 ? w.weight3 : 0.0f;
            float total = w0 + w1 + w2 + w3;
            onBody = new BoneWeight
            {
                boneIndex0 = Mathf.Max(0, b0), weight0 = total > 0.0f ? w0 / total : 0.0f,
                boneIndex1 = Mathf.Max(0, b1), weight1 = total > 0.0f ? w1 / total : 0.0f,
                boneIndex2 = Mathf.Max(0, b2), weight2 = total > 0.0f ? w2 / total : 0.0f,
                boneIndex3 = Mathf.Max(0, b3), weight3 = total > 0.0f ? w3 / total : 0.0f,
            };
            return total > 0.0f;
        }

        /// <summary>What a bone's points are to the straps: lain on, an arm's (lain on only over the shoulder), or never lain on.</summary>
        private enum BoneKind : byte
        {
            Kept,
            Arm,
            Gone,
        }

        /// <summary>The body's bones: the arms (from the upper arm down), and the head, never lain on (its ball sits right over the shoulders).</summary>
        private BoneKind[] BodyBoneKinds(Transform[] bones)
        {
            Transform left = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);
            var kinds = new BoneKind[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                if (bones[b] == null) continue;
                if (head != null && bones[b].IsChildOf(head)) kinds[b] = BoneKind.Gone;
                else if ((left != null && bones[b].IsChildOf(left)) || (right != null && bones[b].IsChildOf(right))) kinds[b] = BoneKind.Arm;
            }
            return kinds;
        }

        /// <summary>
        /// The clothes' bones (clothes are all skinned to SkinnedGarment.Bones in its order): the sleeves'; and, <paramref name="underStraps"/>,
        /// never lain on, what moves with the neck or the head or on a garment's own helper bones past the list, a collar or a hood: it lies over the
        /// straps as it would over real ones (the Midnight Coat's fur collar, on a helper of its own, lies right on the shoulders and stands some
        /// 20 cm up beside the head: under it there is no room, and over it the strap stood up beside the head). The pack is kept clear of them.
        /// </summary>
        private static BoneKind[] GarmentBoneKinds(int count, bool underStraps)
        {
            var kinds = new BoneKind[count];
            for (int b = 0; b < count; b++)
            {
                if (b >= SkinnedGarment.Bones.Length)
                {
                    if (underStraps) kinds[b] = BoneKind.Gone;
                    continue;
                }
                HumanBodyBones bone = SkinnedGarment.Bones[b];
                if (underStraps && (bone == HumanBodyBones.Neck || bone == HumanBodyBones.Head)) kinds[b] = BoneKind.Gone;
                else if (bone == HumanBodyBones.LeftUpperArm || bone == HumanBodyBones.LeftLowerArm || bone == HumanBodyBones.LeftHand
                         || bone == HumanBodyBones.RightUpperArm || bone == HumanBodyBones.RightLowerArm || bone == HumanBodyBones.RightHand)
                {
                    kinds[b] = BoneKind.Arm;
                }
            }
            return kinds;
        }

        /// <summary>
        /// For each point, whether the straps lie on it: not mostly on a bone never lain on, nor mostly on an arm below the shoulder
        /// (<see cref="BackStrapShape.ShoulderCap"/>: under it an arm's points are the arm or a sleeve beside the ribs; over it, the top of the
        /// shoulder, which a coat moves with the arm).
        /// </summary>
        private static bool[] LainOn(Vector3[] points, BoneWeight[] weights, BoneKind[] kinds)
        {
            var used = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight w = weights[i];
                float gone = On(w.boneIndex0, w.weight0, BoneKind.Gone) + On(w.boneIndex1, w.weight1, BoneKind.Gone)
                    + On(w.boneIndex2, w.weight2, BoneKind.Gone) + On(w.boneIndex3, w.weight3, BoneKind.Gone);
                float arm = On(w.boneIndex0, w.weight0, BoneKind.Arm) + On(w.boneIndex1, w.weight1, BoneKind.Arm)
                    + On(w.boneIndex2, w.weight2, BoneKind.Arm) + On(w.boneIndex3, w.weight3, BoneKind.Arm);
                used[i] = gone < 0.5f && (arm < 0.5f || points[i].y >= BackStrapShape.ShoulderCap);
            }
            return used;

            float On(int bone, float weight, BoneKind kind) => bone >= 0 && bone < kinds.Length && kinds[bone] == kind ? weight : 0.0f;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
