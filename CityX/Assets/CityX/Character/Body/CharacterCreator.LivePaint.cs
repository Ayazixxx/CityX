using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// Painting the body while it idles (owner, 2026-11-10: "make it so you can draw on your character when its not tposed"). The brush and
    /// its atlas know the body as it stood when the creator woke; the ray has to find it as it stands now. So the ray goes against the
    /// body baked in this frame's pose, and the point it hits is carried over, by its place on its triangle, to that same triangle as it
    /// stood. From there a stroke is the same as any other.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        /// <summary>Everything the brush can reach: the skin, the skull, and what the species has beyond them.</summary>
        private readonly List<Surface> _surfaces = new List<Surface>();

        private Vector3 _hitNow;
        private Vector3 _normalNow;

        /// <summary>Whether a press is found by <see cref="RaycastAsItStands"/>: the body has left the pose its colliders are in, or has more to it than they have.</summary>
        private bool FindsItAsItStands => !HoldingStill || _hasParts;

        private bool _hasParts;

        /// <summary>The ray against the body as it stands now. <paramref name="localPoint"/> and <paramref name="triangle"/> are as the brush knows them.</summary>
        private bool RaycastAsItStands(Ray ray, out Vector3 localPoint, out int triangle, out float metres)
        {
            localPoint = Vector3.zero;
            triangle = -1;
            Surface nearest = null;
            var hit = new SurfaceHit { Metres = float.MaxValue };
            foreach (Surface surface in _surfaces)
            {
                if (surface.Cast(ray, out SurfaceHit here) && here.Metres < hit.Metres)   // whichever is in front, as Raycast: they overlap at the neck
                {
                    nearest = surface;
                    hit = here;
                }
            }
            metres = hit.Metres;
            if (nearest == null)
            {
                return false;
            }
            localPoint = nearest.AsTheBrushKnowsIt(hit);
            triangle = nearest.FirstTriangle + hit.Face;
            nearest.OnTheScreen(hit, out _hitNow, out _normalNow);   // the brush ring is drawn there, not on the body as the brush knows it
            return true;
        }

        private struct SurfaceHit
        {
            public float Metres;
            public int Face;
            public float U, V;
        }

        /// <summary>One mesh of the body: as it stood when the brush was told of it, and as it stands this frame.</summary>
        private sealed class Surface
        {
            /// <summary>Where its triangles begin in the brush's count (BodyPaint.Add).</summary>
            public readonly int FirstTriangle;

            private readonly Transform _space;
            private readonly SkinnedMeshRenderer _skin;
            private readonly Matrix4x4 _toBody;
            private readonly Vector3[] _still;
            private readonly Vector3[] _now;
            private readonly int[] _triangles;
            private readonly float[] _boxes;
            private Mesh _baked;
            private int _bakedFrame = -1;

            /// <param name="skin">What bends it; null for one that does not bend (the skull).</param>
            /// <param name="mesh">As it stands now, in <paramref name="space"/>.</param>
            public Surface(Transform space, SkinnedMeshRenderer skin, Mesh mesh, Matrix4x4 toBody, int firstTriangle)
            {
                _space = space;
                _skin = skin;
                _toBody = toBody;
                FirstTriangle = firstTriangle;
                _still = mesh.vertices;
                _triangles = mesh.triangles;
                _now = skin != null ? new Vector3[_still.Length] : _still;
                _boxes = MeshRay.NewBoxes(_triangles.Length);
                if (skin == null)
                {
                    MeshRay.FitBoxes(_now, _triangles, _boxes);
                }
            }

            /// <summary><see cref="MeshRay.Nearest"/> from the world into its space, with the distance back in metres.</summary>
            public bool Cast(Ray ray, out SurfaceHit hit)
            {
                BakeItAsItIs();
                Vector3 origin = _space.InverseTransformPoint(ray.origin);
                Vector3 direction = _space.InverseTransformVector(ray.direction).normalized;
                hit = default;
                bool met = MeshRay.Nearest(_now, _triangles, _boxes, origin, direction, out float distance, out hit.Face, out hit.U, out hit.V);
                hit.Metres = met ? Vector3.Distance(ray.origin, _space.TransformPoint(origin + direction * distance)) : float.MaxValue;
                return met;
            }

            public Vector3 AsTheBrushKnowsIt(SurfaceHit hit)
            {
                Corners(_still, hit.Face, out Vector3 a, out Vector3 b, out Vector3 c);
                return _toBody.MultiplyPoint3x4(a + (b - a) * hit.U + (c - a) * hit.V);
            }

            public void OnTheScreen(SurfaceHit hit, out Vector3 at, out Vector3 normal)
            {
                Corners(_now, hit.Face, out Vector3 a, out Vector3 b, out Vector3 c);
                at = _space.TransformPoint(a + (b - a) * hit.U + (c - a) * hit.V);
                normal = _space.TransformDirection(Vector3.Cross(b - a, c - a)).normalized;
            }

            public void LetGo()
            {
                CharacterCreator.LetGo(_baked, _skin);
                _baked = null;
            }

            private void Corners(Vector3[] vertices, int face, out Vector3 a, out Vector3 b, out Vector3 c)
            {
                a = vertices[_triangles[face * 3]];
                b = vertices[_triangles[face * 3 + 1]];
                c = vertices[_triangles[face * 3 + 2]];
            }

            /// <summary>As drawn on the screen, once a frame and only while the pointer is asking.</summary>
            private void BakeItAsItIs()
            {
                if (_skin == null || _bakedFrame == Time.frameCount)
                {
                    return;
                }
                _bakedFrame = Time.frameCount;
                if (_baked == null)
                {
                    _baked = new Mesh { name = "CreatorBodyNow", hideFlags = HideFlags.DontSave };
                    _baked.MarkDynamic();
                }
                _skin.BakeMesh(_baked);
                using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(_baked))
                using (var vertices = new NativeArray<Vector3>(_now.Length, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
                {
                    data[0].GetVertices(vertices);
                    vertices.CopyTo(_now);
                }
                MeshRay.FitBoxes(_now, _triangles, _boxes);
            }
        }
    }
}
