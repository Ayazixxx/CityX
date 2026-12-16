using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What the body being made is (owner, 2026-12-15: "make the species select in the creator"). Choosing another changes the body at once, in
    /// whatever pose it stands, and what has been drawn on it stays: only what nobody has painted takes the new species' own colours.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>
        /// How long after a change the brush is got ready for the new body, seconds, unless the WAR PAINT tab is opened first: that is half a second's
        /// work on another thread, which the next change would have to wait for, and somebody looking through the species makes several.
        /// </summary>
        private const float BrushReadyAfter = 0.8f;

        /// <summary>The body's bones in the pose the brush knows it in (the one it woke in).</summary>
        private (Transform Bone, Vector3 At, Quaternion Turned)[] _stillPose;

        private Mesh _posedBody;
        private float _brushDueAt = float.PositiveInfinity;

        /// <summary>One of Core.Species' keys.</summary>
        public string Species { get; private set; } = Core.Species.Human;

        /// <summary>Makes the body <paramref name="key"/> (human for one nobody can play).</summary>
        public void SetSpecies(string key)
        {
            key = Core.Species.OrHuman(key);
            if (_paint == null || BodyRenderer == null || key == Species)
            {
                return;
            }
            Release();
            (Transform, Vector3, Quaternion)[] pose = PoseNow();
            Stand(_stillPose);
            SpeciesBody.Wear(gameObject, key);
            Species = SpeciesBody.Of(gameObject);
            WearTheFace();   // what the new species cannot have comes off, and back on with one that can
            _paint.StandOn(SpeciesPaint.Of(Species));
            BindTheBody();
            Stand(pose);
            ApplyToRenderer();
            _brushDueAt = Time.unscaledTime + BrushReadyAfter;
        }

        /// <summary>What the species has beyond the skin (a tail, a robot's shells and joints); null for one that has nothing.</summary>
        private SkinnedMeshRenderer SpeciesParts
        {
            get
            {
                SpeciesBody worn = SpeciesBody.On(gameObject);
                return worn != null ? worn.Parts : null;
            }
        }

        /// <summary>
        /// Tells the brush, the ray and the click target what the body's surface is, as it stands.
        ///
        /// AS IT STANDS, NOT ITS MESH AT REST. The mesh is modelled arms-down (BodyRig.RestBindMatrix) and the creator shows it in a T-pose, so a
        /// collider and a brush on the rest mesh put the arms where they are not: a click on an outstretched arm missed it, and one beside the
        /// hips painted an arm nobody could see.
        /// </summary>
        private void BindTheBody()
        {
            LetGoOfTheSurfaces();
            Mesh posed = Posed(BodyRenderer);
            _posedBody = posed;
            _paint.Bind(posed);
            _surfaces.Add(new Surface(BodyRenderer.transform, BodyRenderer, posed, Matrix4x4.identity, 0));

            // Into the body's space. The head is a child of the head bone and the skull does not bend, so this is fixed.
            Mesh head = FaceMouth.PlainHead(HeadRenderer);
            if (head != null)
            {
                AddSurface(HeadRenderer.transform, null, head);
            }
            SkinnedMeshRenderer parts = SpeciesParts;
            _hasParts = parts != null;
            if (_hasParts)
            {
                Mesh posedParts = Posed(parts);
                AddSurface(parts.transform, parts, posedParts);
                LetGo(posedParts, parts);
            }
            if (BodyCollider != null)
            {
                BodyCollider.sharedMesh = posed;
            }
        }

        private void AddSurface(Transform space, SkinnedMeshRenderer skin, Mesh mesh)
        {
            Matrix4x4 toBody = BodyRenderer.transform.worldToLocalMatrix * space.localToWorldMatrix;
            int first = _paint.TriangleCount;
            _paint.Add(mesh, toBody);
            _surfaces.Add(new Surface(space, skin, mesh, toBody, first));
        }

        private static Mesh Posed(SkinnedMeshRenderer skin)
        {
            var posed = new Mesh { name = "CreatorPosed" + skin.name, hideFlags = HideFlags.DontSave };
            skin.BakeMesh(posed);
            posed.RecalculateBounds();
            return posed.vertexCount == skin.sharedMesh.vertexCount ? posed : skin.sharedMesh;
        }

        private void LetGoOfTheSurfaces()
        {
            foreach (Surface surface in _surfaces)
            {
                surface.LetGo();
            }
            _surfaces.Clear();
            LetGo(_posedBody, BodyRenderer);
            _posedBody = null;
        }

        /// <summary>A mesh baked here is done with. Never the skin's own, which stands in where nothing could be baked (Posed).</summary>
        private static void LetGo(Mesh baked, SkinnedMeshRenderer skin)
        {
            if (baked == null || (baked.hideFlags & HideFlags.DontSave) == 0 || (skin != null && baked == skin.sharedMesh))
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(baked);
            }
            else
            {
                DestroyImmediate(baked);
            }
        }

        private void PrepareTheBrushIfDue()
        {
            if ((PaintEnabled && !float.IsPositiveInfinity(_brushDueAt)) || Time.unscaledTime >= _brushDueAt)
            {
                _brushDueAt = float.PositiveInfinity;
                _paint.PrepareBrush();
            }
        }

        private (Transform, Vector3, Quaternion)[] PoseNow()
        {
            Transform[] bones = BodyRenderer.bones;
            var pose = new (Transform, Vector3, Quaternion)[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] != null)
                {
                    pose[i] = (bones[i], bones[i].localPosition, bones[i].localRotation);
                }
            }
            return pose;
        }

        private static void Stand((Transform Bone, Vector3 At, Quaternion Turned)[] pose)
        {
            foreach ((Transform bone, Vector3 at, Quaternion turned) in pose)
            {
                if (bone != null)
                {
                    bone.localPosition = at;
                    bone.localRotation = turned;
                }
            }
        }
    }
}
