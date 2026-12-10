using System.Collections;
using System.Collections.Generic;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.Tests
{
    /// <summary>
    /// The bathroom's mirror (owner, 2026-12-10: "make the bathrooms also have a mirror that is functional"): a basin's cabinet door
    /// carries a sheet of glass big enough for a 2.6 m body's head and shoulders, which swings with the door; the reflection is drawn
    /// for the one mirror the camera is at (before it, near, the glass in view) by a second camera that is the first turned over in the
    /// glass, and for none when there is none, when that camera is off.
    /// </summary>
    public sealed class MirrorPlayTests
    {
        private readonly List<Object> _made = new List<Object>();
        private MirrorView _view;
        private Camera _eye;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var host = new GameObject("Mirrors");
            _made.Add(host);
            _view = host.AddComponent<MirrorView>();
            var material = new Material(Shader.Find("CityX/Mirror"));
            _made.Add(material);
            _view.MirrorMaterial = material;
            var eye = new GameObject("Eye") { tag = "MainCamera" };
            _made.Add(eye);
            _eye = eye.AddComponent<Camera>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            yield return null;
        }

        private GameObject Basin(Vector3 at, float yaw)
        {
            var root = new GameObject("Room");
            _made.Add(root);
            GameObject basin = FurnitureModel.Build(root.transform, HomeFurniture.Find(HomeFurniture.IdOf(Kind.Basin)), null, true);
            basin.transform.SetPositionAndRotation(at, Quaternion.Euler(0.0f, yaw, 0.0f));
            return basin;
        }

        private Camera MirrorCamera => _view.GetComponentInChildren<Camera>(true);

        [UnityTest]
        public IEnumerator ABasinsCabinetDoorCarriesAMirrorForABodysHeadAndShoulders()
        {
            GameObject basin = Basin(Vector3.zero, 0.0f);
            yield return null;
            MirrorSurface mirror = basin.GetComponentInChildren<MirrorSurface>();
            Assert.IsNotNull(mirror, "a basin has no mirror");
            Assert.Less(Vector3.Angle(mirror.Normal, basin.transform.forward), 0.5f, "the glass does not face the room");
            Bounds glass = mirror.Bounds;
            Assert.Less(glass.min.y, 1.7f, "the glass starts over a body's shoulders");
            Assert.Greater(glass.max.y, CityX.Character.BodyRig.StandingHeight + 0.05f, "the glass stops under the top of a body's head");
            Assert.Greater(glass.size.x, 0.6f, "the glass is narrower than a body's head");
            Assert.AreEqual(FurnitureKit.BasinCabinetHalfWidth, HomeFurniture.Find(HomeFurniture.IdOf(Kind.Basin)).Foot.xMax, 0.001f);
            // It is on the door, and goes with it.
            var door = basin.GetComponentInChildren<CityX.Character.LootContainer>();
            Assert.IsTrue(mirror.transform.IsChildOf(door.transform), "the glass is not on the cabinet's door");
            Vector3 was = mirror.Normal;
            door.transform.Rotate(0.0f, 60.0f, 0.0f);
            Assert.Greater(Vector3.Angle(was, mirror.Normal), 50.0f, "the glass stays where it was when the door swings");
        }

        [UnityTest]
        public IEnumerator TheReflectionIsDrawnForTheMirrorTheCameraIsAtAndForNoneOtherwise()
        {
            MirrorSurface near = Basin(new Vector3(0.0f, 0.0f, 0.0f), 180.0f).GetComponentInChildren<MirrorSurface>();   // faces -z
            MirrorSurface far = Basin(new Vector3(3.0f, 0.0f, 0.0f), 180.0f).GetComponentInChildren<MirrorSurface>();
            yield return null;

            // Before the first, looking at it.
            _eye.transform.position = new Vector3(0.2f, 2.3f, -2.5f);
            _eye.transform.LookAt(near.Centre);
            yield return null;
            yield return null;
            Assert.AreSame(near, _view.Showing, "the mirror the camera stands at is not the one drawn for");
            Assert.IsTrue(near.Shown && !far.Shown, "one mirror at a time shows its reflection");
            Camera second = MirrorCamera;
            Assert.IsNotNull(second);
            // (A run with no graphics draws nothing; the camera is placed all the same.)
            Assert.AreEqual(MirrorView.CanDraw, second.enabled, "nothing draws the reflection");
            Assert.AreEqual(MirrorView.CanDraw, second.targetTexture != null, "the reflection is drawn to the screen");
            // The second camera is the first turned over in the glass: as far behind it as the first is before it, looking back out.
            Vector3 wanted = MirrorView.Reflection(near.Normal, near.Centre).MultiplyPoint(_eye.transform.position);
            Assert.Less(Vector3.Distance(second.transform.position, wanted), 0.01f);
            Assert.Greater(Vector3.Dot(near.Centre - second.transform.position, near.Normal), 0.0f, "the second camera is not behind the glass");
            Assert.AreEqual(_eye.transform.position.y, second.transform.position.y, 0.01f, "an upright mirror moved the camera up or down");
            Assert.AreEqual(_eye.fieldOfView, second.fieldOfView, 0.01f);
            Assert.Less(second.worldToCameraMatrix.determinant * _eye.worldToCameraMatrix.determinant, 0.0f, "the second camera's view is not a mirrored one");

            // Behind the wall the mirrors hang on: neither faces the camera.
            _eye.transform.position = new Vector3(0.0f, 2.3f, 3.0f);
            _eye.transform.LookAt(near.Centre);
            yield return null;
            yield return null;
            Assert.IsNull(_view.Showing, "a mirror seen from behind shows a reflection");
            Assert.IsFalse(near.Shown || far.Shown);
            Assert.IsFalse(second.enabled, "the second camera draws with no mirror to draw for");

            // Too far off.
            _eye.transform.position = near.Centre + near.Normal * (MirrorView.WithinMetres + 2.0f);
            _eye.transform.LookAt(near.Centre);
            yield return null;
            yield return null;
            Assert.IsNull(_view.Showing, "a mirror far down the hall has its reflection drawn");

            // Before the other one.
            _eye.transform.position = new Vector3(3.0f, 2.3f, -2.0f);
            _eye.transform.LookAt(far.Centre);
            yield return null;
            yield return null;
            Assert.AreSame(far, _view.Showing);
            Assert.IsTrue(far.Shown && !near.Shown);

            // Looking away from it.
            _eye.transform.rotation = Quaternion.LookRotation(Vector3.back);
            yield return null;
            yield return null;
            Assert.IsNull(_view.Showing, "a mirror behind the camera has its reflection drawn");
        }

        [Test]
        public void TurningOverInAPlaneIsItsOwnUndoing()
        {
            Vector3 normal = new Vector3(0.3f, 0.1f, -0.9f).normalized, on = new Vector3(4.0f, 2.0f, -1.0f);
            Matrix4x4 turn = MirrorView.Reflection(normal, on);
            var point = new Vector3(1.0f, 5.0f, 2.0f);
            Vector3 over = turn.MultiplyPoint(point);
            Assert.AreEqual(Vector3.Dot(point - on, normal), -Vector3.Dot(over - on, normal), 1e-4f, "not as far behind the plane as it was before it");
            Assert.Less(Vector3.Distance(turn.MultiplyPoint(over), point), 1e-4f);
            Assert.Less(Vector3.Distance(turn.MultiplyPoint(on), on), 1e-5f, "a point of the plane moved");
        }
    }
}
