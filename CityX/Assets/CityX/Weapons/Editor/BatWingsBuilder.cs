using System.Collections.Generic;
using CityX.Items;
using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the bat wings prefab (owner, 2026-12-10, with a picture of one: "create bat wings that function like the angel wings and
    /// darkwings"), drawn in code. They ARE the angel wings to the game (the <see cref="AngelWings"/> component: the same flight, beat,
    /// pose, folding, sounds and copies on other players' screens) on a bat's wing: the same three-bone arm out from the shoulder blade,
    /// and where a bird's wing has a bone a feather, this has a bone a FINGER. Four long fingers fan back from the wrist, a spur stands
    /// back from the elbow and an edge from the shoulder, and a black skin is stretched from each to the next, its trailing edge drawn in
    /// between them in a scallop. The fan the feathers open and close by opens and closes the fingers, and the twist a feather takes
    /// against the stroke billows the skin. A thumb's claw stands forward at the wrist. The arm and the fingers are a second, paler
    /// material, so they are seen on the skin as the lines of the picture. The left wing is the right's mirror. One skinned mesh.
    /// </summary>
    public static class BatWingsBuilder
    {
        public const string PrefabPath = AngelWings.BatPrefabPath;
        private const string MeshPath = "Assets/CityX/Weapons/BatWingsMesh.asset";
        private const string SkinMaterialPath = "Assets/CityX/Weapons/BatWingSkin.mat";
        private const string BoneMaterialPath = "Assets/CityX/Weapons/BatWingBone.mat";

        /// <summary>The skin: black with a little red-violet in it (pure black loses its folds to the cel lines), a little sheen.</summary>
        private static readonly Color SkinColour = new Color(0.07f, 0.05f, 0.075f);

        /// <summary>The arm and the fingers: a dark grey, paler than the skin they lie on.</summary>
        private static readonly Color BoneColour = new Color(0.32f, 0.29f, 0.33f);

        private const float SkinSmoothness = 0.3f;
        private const float BoneSmoothness = 0.2f;

        /// <summary>Which arm bone a finger stands on.</summary>
        private enum On { Humerus, Forearm, Hand }

        /// <summary>
        /// The fingers, from the body out to the wing's leading edge (as a bird's feathers are listed: the outermost last), the skin
        /// stretched from each to the next: where each stands (at the start of its arm bone: the shoulder, the elbow, the wrist), how far
        /// it is turned back from that bone's line, degrees, its length, metres, and how far out along the wing it is counted (the twist
        /// against the stroke grows with it).
        /// </summary>
        private static readonly (string Name, On Bone, float Spread, float Length, float Along)[] Fingers =
        {
            ("Side", On.Humerus, 78.0f, 0.80f, 0.05f),
            ("Spur", On.Forearm, 78.0f, 0.95f, 0.3f),
            ("Digit5", On.Hand, 66.0f, 1.10f, 0.6f),
            ("Digit4", On.Hand, 44.0f, 1.25f, 0.7f),
            ("Digit3", On.Hand, 22.0f, 1.40f, 0.85f),
            ("Digit2", On.Hand, 0.0f, 1.45f, 1.0f),
        };

        /// <summary>The longest finger, the wing's leading edge out from the wrist, metres.</summary>
        public const float LongestFinger = 1.45f;

        public const int FingerCount = 6;

        /// <summary>How far the skin's edge is drawn in between two fingers, as a share of their length: the scallop.</summary>
        public const float Scallop = 0.27f;

        /// <summary>How far the skin hangs under the line from finger to finger at its middle, metres at the trailing edge.</summary>
        public const float Sag = 0.05f;

        private const int SkinAcross = 6;
        private const int SkinAlong = 4;

        [MenuItem("CityX/Rebuild Bat Wings")]
        public static GameObject Build()
        {
            var root = new GameObject("BatWings");
            try
            {
                var build = new AngelWingsBuilder.MeshBuild();
                var bones = new List<Transform>();
                AngelWings.Wing right = BuildWing(root.transform, build, bones, false);
                AngelWings.Wing left = BuildWing(root.transform, build, bones, true);

                Mesh mesh = AngelWingsBuilder.Save(build, bones, root.transform, MeshPath, "BatWingsMesh");
                var renderer = root.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.sharedMaterials = new[]
                {
                    HeldModelBaker.LitMaterial(SkinMaterialPath, SkinColour, 0.0f, SkinSmoothness),
                    HeldModelBaker.LitMaterial(BoneMaterialPath, BoneColour, 0.0f, BoneSmoothness),
                };
                renderer.bones = bones.ToArray();
                renderer.rootBone = root.transform;
                renderer.updateWhenOffscreen = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = FlightGear.InteractRange;
                var wings = root.AddComponent<AngelWings>();
                wings.Right = right;
                wings.Left = left;
                wings.SetItemId(ItemRegistry.BatWings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: BatWings written to {PrefabPath} -- {mesh.triangles.Length / 3} triangles, {bones.Count} bones");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AngelWings.Wing BuildWing(Transform root, AngelWingsBuilder.MeshBuild build, List<Transform> bones, bool left)
        {
            var wingRoot = new GameObject(left ? "WingL" : "WingR").transform;
            wingRoot.SetParent(root, false);
            wingRoot.localPosition = new Vector3((left ? -1.0f : 1.0f) * AngelWingsBuilder.RootSpacing, 0.0f, 0.0f);

            // The angel wings' arm, bone for bone, built open (WingPose.Rest): the pose that turns it is theirs.
            WingPose.Arm rest = WingPose.Rest;
            Transform humerus = AngelWingsBuilder.Bone("Humerus", wingRoot, Vector3.zero, rest.Humerus, left, bones);
            Transform forearm = AngelWingsBuilder.Bone("Forearm", humerus, new Vector3(AngelWingsBuilder.HumerusLength, 0.0f, 0.0f), rest.Forearm, left, bones);
            Transform hand = AngelWingsBuilder.Bone("Hand", forearm, new Vector3(AngelWingsBuilder.ForearmLength, 0.0f, 0.0f), rest.Hand, left, bones);
            Beam(build, humerus, bones.IndexOf(humerus), Vector3.zero, new Vector3(AngelWingsBuilder.HumerusLength, 0.0f, 0.0f), 0.04f, 0.032f, left);
            Beam(build, forearm, bones.IndexOf(forearm), Vector3.zero, new Vector3(AngelWingsBuilder.ForearmLength, 0.0f, 0.0f), 0.032f, 0.024f, left);
            // The thumb: a claw standing forward and up at the wrist.
            Beam(build, hand, bones.IndexOf(hand), Vector3.zero, new Vector3(0.05f, 0.07f, 0.2f), 0.02f, 0.003f, left);

            var fingers = new Transform[Fingers.Length];
            var spreads = new float[Fingers.Length];
            var alongs = new float[Fingers.Length];
            for (int i = 0; i < Fingers.Length; i++)
            {
                (string name, On on, float spread, float length, float along) = Fingers[i];
                Transform parent = on == On.Hand ? hand : on == On.Forearm ? forearm : humerus;
                fingers[i] = AngelWingsBuilder.Bone(name, parent, Vector3.zero, Quaternion.AngleAxis(spread, Vector3.up), left, bones);
                spreads[i] = spread;
                alongs[i] = along;
                Beam(build, fingers[i], bones.Count - 1, Vector3.zero, new Vector3(length, 0.0f, 0.0f), 0.018f, 0.005f, left);
            }
            for (int i = 0; i + 1 < Fingers.Length; i++)
            {
                Skin(build, fingers[i], bones.IndexOf(fingers[i]), Fingers[i].Length, fingers[i + 1], bones.IndexOf(fingers[i + 1]), Fingers[i + 1].Length, left);
            }

            return new AngelWings.Wing
            {
                Humerus = humerus,
                Forearm = forearm,
                Hand = hand,
                Feathers = fingers,
                FeatherSpread = spreads,
                FeatherAlong = alongs,
            };
        }

        /// <summary>
        /// The skin between two fingers: from the line between where they stand out to the line between their tips, drawn in toward the
        /// wing between them (<see cref="Scallop"/>) and hanging a little (<see cref="Sag"/>). Each point is carried by the two fingers
        /// by how near it is to each, so the skin stretches as they part and close. Both faces.
        /// </summary>
        private static void Skin(AngelWingsBuilder.MeshBuild build, Transform a, int boneA, float lengthA, Transform b, int boneB, float lengthB, bool left)
        {
            Vector3 Point(int i, int k)
            {
                float s = i / (float)SkinAcross, t = k / (float)SkinAlong;
                float bow = Mathf.Sin(Mathf.PI * s);
                float reach = t * (1.0f - Scallop * bow);
                Vector3 onA = AngelWingsBuilder.Local(a, new Vector3(lengthA * reach, 0.0f, 0.0f), left);
                Vector3 onB = AngelWingsBuilder.Local(b, new Vector3(lengthB * reach, 0.0f, 0.0f), left);
                return Vector3.Lerp(onA, onB, s) + Vector3.down * (Sag * bow * t);
            }
            BoneWeight Carried(int i)
            {
                float s = i / (float)SkinAcross;
                return s <= 0.5f
                    ? new BoneWeight { boneIndex0 = boneA, weight0 = 1.0f - s, boneIndex1 = boneB, weight1 = s }
                    : new BoneWeight { boneIndex0 = boneB, weight0 = s, boneIndex1 = boneA, weight1 = 1.0f - s };
            }
            Vector3 up = a.up;
            for (int i = 0; i < SkinAcross; i++)
            {
                for (int k = 0; k < SkinAlong; k++)
                {
                    Vector3 p00 = Point(i, k), p10 = Point(i + 1, k), p11 = Point(i + 1, k + 1), p01 = Point(i, k + 1);
                    if ((p00 - p10).sqrMagnitude < 1e-10f && (p00 - p11).sqrMagnitude < 1e-10f)
                    {
                        continue;
                    }
                    BoneWeight w0 = Carried(i), w1 = Carried(i + 1);
                    build.Quad(p00, p10, p11, p01, up, w0, w1, w1, w0, false);
                    build.Quad(p00, p10, p11, p01, -up, w0, w1, w1, w0, false);
                }
            }
        }

        /// <summary>
        /// A bone drawn: a square beam from one point of its frame to another (the right wing's; the left's is the mirror), so thick at
        /// each end, with a cap on its far end. The bones' material.
        /// </summary>
        private static void Beam(AngelWingsBuilder.MeshBuild build, Transform bone, int boneIndex, Vector3 from, Vector3 to, float halfFrom, float halfTo, bool left)
        {
            Vector3 along = (to - from).normalized;
            Vector3 across = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.forward).normalized;
            Vector3 over = Vector3.Cross(along, across);
            var near = new Vector3[4];
            var far = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = (i == 0 || i == 3 ? -across : across) + (i < 2 ? over : -over);
                near[i] = AngelWingsBuilder.Local(bone, from + corner * halfFrom, left);
                far[i] = AngelWingsBuilder.Local(bone, to + corner * halfTo, left);
            }
            Vector3 middle = (near[0] + near[2] + far[0] + far[2]) * 0.25f;
            var weight = new BoneWeight { boneIndex0 = boneIndex, weight0 = 1.0f };
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                Vector3 face = (near[i] + near[next] + far[i] + far[next]) * 0.25f;
                build.Quad(near[i], near[next], far[next], far[i], face - middle, weight, weight, weight, weight, true);
            }
            build.Quad(far[0], far[1], far[2], far[3], far[0] - near[0], weight, weight, weight, weight, true);
        }
    }
}
