using CityX.Character;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A robe's skirt (<see cref="RobeSkirt"/>) on a body: its bones, made under the hips after the garment's other helpers (GarmentHelperBones), and the
    /// legs and seat, trousers and boots on, as they stand each frame.
    /// </summary>
    public sealed class RobeCloth
    {
        /// <summary>A leg in trousers with the cloth's clearance, at the hip, the knee and the ankle, metres.</summary>
        private const float Thigh = 0.19f, Knee = 0.185f, Ankle = 0.16f;

        /// <summary>The biggest boot (Worn Boots) with the cloth's clearance: how thick, and its middle line's height and toe end from the ankle, metres.</summary>
        private const float Boot = 0.15f, BootHigh = -0.02f, BootToe = 0.23f;

        /// <summary>The hem is this far over the floor, so that none of the cloth lying on it goes under, metres.</summary>
        private const float OverFloor = 0.04f;

        /// <summary>The seat of the trousers, the widest there is under a robe: a ball on either side of the hips' middle, so far out and so big, metres.</summary>
        private const float SeatOut = 0.06f, SeatRadius = 0.32f;

        /// <summary>A floor this near the hips (a flip, a body lying down) does not hold the hem up, metres.</summary>
        private const float FloorUnderHips = 0.3f;

        /// <summary>How often a frame the strands pull each other straight, near the camera.</summary>
        private const int Rounds = 3;

        /// <summary>A leg to the cloth: thigh, shin, foot and its side of the seat.</summary>
        private const int PiecesOfLeg = 4;

        private readonly RobeSkirt _skirt;
        private readonly Transform _body, _hips;
        private readonly Matrix4x4 _hipsBind;
        private readonly Transform[] _legs;
        private readonly RobeSkirt.Limb[] _limbs = new RobeSkirt.Limb[2 * PiecesOfLeg];
        private readonly Transform[] _bones;

        /// <summary>A bone on each point of the skirt, in the skinning's order.</summary>
        public Transform[] Bones => _bones;

        /// <summary>The skirt of a garment bound by <paramref name="bindposes"/>, whose points' bones begin at <paramref name="from"/>.</summary>
        public RobeCloth(Animator body, Matrix4x4[] bindposes, int from)
        {
            _body = body.transform;
            _hips = body.GetBoneTransform(HumanBodyBones.Hips);
            _hipsBind = bindposes[System.Array.IndexOf(SkinnedGarment.Bones, HumanBodyBones.Hips)];
            _legs = new[]
            {
                body.GetBoneTransform(HumanBodyBones.LeftUpperLeg), body.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                body.GetBoneTransform(HumanBodyBones.LeftFoot), body.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                body.GetBoneTransform(HumanBodyBones.RightLowerLeg), body.GetBoneTransform(HumanBodyBones.RightFoot),
            };
            var rest = new Vector3[bindposes.Length - from];
            _bones = new Transform[rest.Length];
            for (int i = 0; i < rest.Length; i++)
            {
                rest[i] = bindposes[from + i].inverse.MultiplyPoint3x4(Vector3.zero);
                _bones[i] = new GameObject("robe" + i).transform;
                _bones[i].SetParent(_hips, false);
            }
            _skirt = new RobeSkirt(rest);
        }

        /// <summary>The skirt's bones set for this frame; not <paramref name="full"/>, the strands hang each on its own (a body far off in a crowd).</summary>
        public void Settle(float dt, bool full)
        {
            float scale = _hips.lossyScale.x;
            float floor = _body.position.y;
            for (int leg = 0; leg < 2; leg++)
            {
                Transform hip = _legs[leg * 3], shin = _legs[leg * 3 + 1], foot = _legs[leg * 3 + 2];
                Vector3 ankle = foot.position;
                _limbs[leg * PiecesOfLeg] = Piece(hip.position, shin.position, Thigh, Knee, scale, Vector3.down);
                _limbs[leg * PiecesOfLeg + 1] = Piece(shin.position, ankle, Knee, Ankle, scale, Vector3.down);
                _limbs[leg * PiecesOfLeg + 2] = Piece(foot.TransformPoint(new Vector3(0.0f, BootHigh, 0.0f)),
                    foot.TransformPoint(new Vector3(0.0f, BootHigh, BootToe)), Boot, Boot, scale, Vector3.forward);
                Vector3 seat = _hips.TransformPoint(new Vector3(leg == 0 ? -SeatOut : SeatOut, 0.0f, 0.0f));
                _limbs[leg * PiecesOfLeg + 3] = Piece(seat, seat, SeatRadius, SeatRadius, scale, Vector3.zero);
                floor = Mathf.Min(floor, ankle.y - BodyRig.FootY * scale);
            }
            if (_hips.position.y - floor < FloorUnderHips * scale)
            {
                floor = float.NegativeInfinity;
            }
            _skirt.Settle(_hips.localToWorldMatrix * _hipsBind, _limbs, floor + OverFloor * scale, dt, full ? Rounds : 0);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].SetPositionAndRotation(_skirt.At(i), _skirt.Turn(i));
            }
        }

        private static RobeSkirt.Limb Piece(Vector3 from, Vector3 to, float radiusFrom, float radiusTo, float scale, Vector3 upright) => new RobeSkirt.Limb
        {
            From = from, To = to, RadiusFrom = radiusFrom * scale, RadiusTo = radiusTo * scale, Upright = upright,
        };

        /// <summary>Takes the bones off the body again.</summary>
        public void Remove()
        {
            foreach (Transform bone in _bones)
            {
                if (bone != null) Object.Destroy(bone.gameObject);
            }
        }
    }
}
