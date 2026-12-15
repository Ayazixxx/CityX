using System.Collections;
using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The creator's body turns only about its own upright, its feet where they stand, and what that leaves out of reach is reached by the
    /// camera: a drag up or down beside the body takes the view under it or over it (CharacterCreator.View, CreatorTilt; owner, 2026-11-27:
    /// "instead of clicking to drag the character around and have him flipping upside down and stuff. just have his feet stuck to the
    /// ground and the ability to rotate him around horizontally ... ability to change the camera angle"). In the real title scene.
    /// </summary>
    public sealed class CreatorViewPlayTests
    {
        private CharacterCreator _creator;
        private Camera _camera;
        private Scene _title;

        [UnitySetUp]
        public IEnumerator OpenTheCreator()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            CharacterCreatorPlayTests.OpenTheDrawing();
            _creator = Object.FindFirstObjectByType<CharacterCreator>();
            _camera = _creator.Camera;
        }

        [UnityTearDown]
        public IEnumerator CloseTheCreator()
        {
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        /// <summary>A drag begun beside the body, by <paramref name="pixels"/> in steps as a mouse makes them.</summary>
        private IEnumerator DragBeside(Vector2 pixels)
        {
            var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
            _creator.PressAt(beside);
            yield return null;
            const int Steps = 20;
            for (int i = 0; i < Steps; i++)
            {
                _creator.Drag(beside, pixels / Steps);
            }
            yield return null;
        }

        private Transform Bone(HumanBodyBones bone) => _creator.GetComponentInChildren<Animator>(true).GetBoneTransform(bone);

        /// <summary>The point of the body's upright line the middle of the view is on.</summary>
        private Vector3 MiddleOfTheView()
        {
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0.0f));
            Vector3 line = _creator.RotationPivot.position;
            // Where the ray passes the upright line's depth, as the camera's parent has it.
            Transform stage = _camera.transform.parent;
            Vector3 from = stage.InverseTransformPoint(ray.origin), way = stage.InverseTransformDirection(ray.direction);
            float along = (stage.InverseTransformPoint(line).z - from.z) / way.z;
            return stage.TransformPoint(from + way * along);
        }

        [UnityTest]
        public IEnumerator HoweverItIsDraggedTheBodyStaysUprightWithItsFeetWhereTheyStand()
        {
            Transform leftFoot = Bone(HumanBodyBones.LeftFoot), rightFoot = Bone(HumanBodyBones.RightFoot), head = Bone(HumanBodyBones.Head);
            float feetAt = (leftFoot.position.y + rightFoot.position.y) * 0.5f, headAt = head.position.y;
            Vector3 middle = _creator.RotationPivot.position;
            foreach (Vector2 drag in new[] { new Vector2(0.0f, 300.0f), new Vector2(250.0f, -700.0f), new Vector2(-900.0f, 500.0f), new Vector2(40.0f, 2000.0f) })
            {
                yield return DragBeside(drag);
                Transform pivot = _creator.RotationPivot;
                Assert.Less(Vector3.Angle(pivot.up, pivot.parent.up), 0.01f, $"dragged by {drag}, the body is tipped over");
                Assert.AreEqual(feetAt, leftFoot.position.y, 1e-3f, $"dragged by {drag}, the left foot left the ground");
                Assert.AreEqual(feetAt, rightFoot.position.y, 1e-3f, $"dragged by {drag}, the right foot left the ground");
                Assert.AreEqual(headAt, head.position.y, 1e-3f, $"dragged by {drag}, the head is not over the feet");
                Assert.Less(Vector3.Distance(middle, pivot.position), 1e-4f, $"dragged by {drag}, the body moved off its spot");
            }
        }

        [UnityTest]
        public IEnumerator ADragAcrossTurnsTheBodyAboutItsUpright()
        {
            Vector3 facing = _creator.RotationPivot.forward;
            Vector3 cameraAt = _camera.transform.position;
            yield return DragBeside(new Vector2(360.0f, 0.0f));
            Assert.AreEqual(360.0f * CharacterCreator.RotateSensitivity, Vector3.Angle(facing, _creator.RotationPivot.forward), 0.5f, "it did not turn as far as it was dragged");
            Assert.AreEqual(0.0f, _creator.Tilt, 1e-4f, "a drag straight across moved the view up or down");
            Assert.Less(Vector3.Distance(cameraAt, _camera.transform.position), 1e-4f, "a drag straight across moved the camera");
        }

        [UnityTest]
        public IEnumerator ADragDownRaisesTheViewOverTheHeadAndTheMiddleOfTheViewStaysOnWhatItWasOn()
        {
            Vector3 middle = MiddleOfTheView();
            float away = Vector3.Distance(_camera.transform.position, middle);
            yield return DragBeside(new Vector2(0.0f, -2000.0f));
            Assert.Greater(_creator.Tilt, 50.0f, "the view did not go up");
            Assert.Greater(_camera.transform.position.y, Bone(HumanBodyBones.Head).position.y + 0.5f, "the camera is not over the head");
            Assert.Less(_camera.transform.forward.y, -0.9f, "it does not look down on the body");
            Assert.Greater(Vector3.Angle(_camera.transform.forward, Vector3.down), 90.0f - CreatorTilt.SteepestDegrees - 0.5f, "it looks straight down the body");
            Assert.Less(Vector3.Distance(middle, MiddleOfTheView()), 0.01f, "the middle of the view left what it was on");
            Assert.AreEqual(away, Vector3.Distance(_camera.transform.position, middle), 0.01f, "it came nearer or went further as it rose");
            Assert.Less(Mathf.Abs(_camera.transform.right.y), 1e-3f, "the view is rolled over");
        }

        [UnityTest]
        public IEnumerator ADragUpSinksTheViewUnderTheFeetAndTheBeltGoesOutOfItsWay()
        {
            ConveyorBelt belt = Object.FindFirstObjectByType<ConveyorBelt>();
            Assert.IsNotNull(belt, "the creator has no belt");
            yield return null;
            Assert.IsTrue(belt.Seen, "the belt is not drawn from in front");

            Vector3 middle = MiddleOfTheView();
            yield return DragBeside(new Vector2(0.0f, 2000.0f));
            yield return null;
            Assert.Less(_creator.Tilt, -60.0f, "the view did not go down");
            float feet = Bone(HumanBodyBones.LeftFoot).position.y;
            Assert.Less(_camera.transform.position.y, feet - 0.5f, "the camera is not under the feet");
            Assert.Greater(_camera.transform.forward.y, 0.9f, "it does not look up at the body");
            Assert.Less(Vector3.Distance(middle, MiddleOfTheView()), 0.01f, "the middle of the view left what it was on");
            Assert.IsFalse(belt.Seen, "the belt is drawn between the camera and the soles");
            foreach (MeshRenderer part in belt.GetComponentsInChildren<MeshRenderer>(true))
            {
                Assert.IsFalse(part.enabled, $"the belt's {part.name} is still drawn");
            }

            // A sole under the camera now: a click on it paints the foot.
            _creator.Colour = Color.red;
            _creator.BrushRadiusPixels = 4;
            Color32[] before = _creator.Paint.Atlas.GetPixels32();
            Transform foot = Bone(HumanBodyBones.RightFoot);
            // The middle of the sole, ahead of the ankle.
            Vector3 sole = foot.position + _creator.RotationPivot.forward * 0.08f + Vector3.down * 0.5f;
            Assert.IsTrue(_creator.BodyCollider.Raycast(new Ray(sole, Vector3.up), out RaycastHit under, 1.0f), "no sole over the belt to click on");
            _creator.PressAt(_camera.WorldToScreenPoint(under.point));
            Assert.IsTrue(_creator.IsPainting, "the click from under the body did not find the sole");
            yield return null;
            Color32[] after = _creator.Paint.Atlas.GetPixels32();
            int changed = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i].r != after[i].r || before[i].g != after[i].g || before[i].b != after[i].b)
                {
                    changed++;
                }
            }
            Assert.Greater(changed, 0, "a click on the sole from under it painted nothing");

            _creator.TurnToFront(1.0f);
            yield return null;
            yield return null;
            Assert.IsTrue(belt.Seen, "back in front, the belt is still out of the picture");
        }

        [UnityTest]
        public IEnumerator ZoomingWithTheViewRaisedKeepsWhatIsUnderTheMouseUnderIt([Values(HumanBodyBones.Head, HumanBodyBones.LeftFoot)] HumanBodyBones part, [Values(45.0f, -45.0f)] float tilt)
        {
            yield return null;
            _creator.TiltBy(tilt);
            Vector3 world = Bone(part).position;
            Vector2 before = _camera.WorldToScreenPoint(world);
            float distanceBefore = Vector3.Distance(_camera.transform.position, world);
            Quaternion looks = _camera.transform.rotation;
            for (int i = 0; i < 6; i++)
            {
                _creator.ZoomAt(before, closer: true);
            }
            Vector2 after = _camera.WorldToScreenPoint(world);
            Assert.Less(Mathf.Abs(before.y - after.y), 0.03f * Screen.height, $"tilted {tilt}, zooming in moved the {part} up or down away from the mouse");
            Assert.Less(Vector3.Distance(_camera.transform.position, world), distanceBefore * 0.7f, $"tilted {tilt}, it did not come in on the {part}");
            Assert.Less(Quaternion.Angle(looks, _camera.transform.rotation), 0.01f, "zooming turned the view");
            Assert.AreEqual(tilt, _creator.Tilt, 1e-3f, "zooming changed the tilt");

            for (int i = 0; i < 14; i++)
            {
                _creator.ZoomAt(new Vector2(Screen.width * 0.9f, Screen.height * 0.9f), closer: false);
            }
            _creator.TiltBy(-tilt);
            Vector3 home = _creator.CameraHome, back = _camera.transform.localPosition;
            Assert.AreEqual(home.x, back.x, 1e-3f, "zoomed out and levelled, the camera is off the middle");
            Assert.AreEqual(home.y, back.y, 1e-3f, "zoomed out and levelled, the camera is off the middle");
            Assert.GreaterOrEqual(back.z, home.z - 1e-3f, "fourteen notches out did not bring it back out");
        }

        [UnityTest]
        public IEnumerator TurnedToFrontTheBodyFacesTheCameraAndTheViewIsLevelWhereItStarted()
        {
            yield return null;
            Vector3 home = _camera.transform.localPosition;
            Quaternion looks = _camera.transform.localRotation;
            yield return DragBeside(new Vector2(300.0f, 180.0f));
            _creator.ZoomAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.7f), closer: true);
            Assert.Greater(Vector3.Distance(home, _camera.transform.localPosition), 0.5f);
            _creator.TurnToFront(1.0f);
            Assert.AreEqual(0.0f, _creator.Tilt, 1e-5f);
            Assert.Less(Vector3.Distance(home, _camera.transform.localPosition), 1e-4f, "the camera is not back where it started");
            Assert.Less(Quaternion.Angle(looks, _camera.transform.localRotation), 0.01f, "the view is not level again");
            Assert.Less(Quaternion.Angle(Quaternion.identity, _creator.RotationPivot.localRotation), 0.01f, "the body does not face front");
        }
    }
}
