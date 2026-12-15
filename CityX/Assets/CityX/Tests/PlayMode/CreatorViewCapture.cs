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
    /// Not a test: renders the creator's body from the views a drag up or down beside it gives (Logs/CityShots/creator-view-*.png: level,
    /// from over the head, from under the feet with the belt out of the way and a sole painted), and the look at its hands at the frames of
    /// the owner's recording (creator-look-NNN.png, NNN the recording's frame; docs/LOOK_AT_HANDS.md). Explicit; run by name with -Graphics.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class CreatorViewCapture
    {
        private CharacterCreator _creator;
        private CreatorLife _life;
        private Scene _title;

        [UnitySetUp]
        public IEnumerator OpenTheCreator()
        {
            CaptureGuard.NeedsGraphics();
            Time.captureFramerate = 60;
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            CharacterCreatorPlayTests.OpenTheDrawing();
            _creator = Object.FindFirstObjectByType<CharacterCreator>();
            _life = _creator.GetComponent<CreatorLife>();
            _creator.EaseIntoPaintingView(1.0f);
            _creator.Camera.aspect = (float)BuildingShapeCapture.ShotWidth / BuildingShapeCapture.ShotHeight;
        }

        [UnityTearDown]
        public IEnumerator CloseTheCreator()
        {
            Time.captureFramerate = 60;
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        private void Shoot(string name)
        {
            Transform view = _creator.Camera.transform;
            Vector3 place = view.position;
            Quaternion turn = view.rotation;
            BuildingShapeCapture.Shoot(_creator.Camera, BuildingShapeCapture.ShotsFolder, name, place, place + turn * Vector3.forward);
            view.SetPositionAndRotation(place, turn);
        }

        private Vector2 OnScreen(HumanBodyBones bone) => _creator.Camera.WorldToScreenPoint(_life.Animator.GetBoneTransform(bone).position);

        [UnityTest]
        public IEnumerator RenderTheViewsOverAndUnderTheBody()
        {
            yield return null;
            Shoot("creator-view-level");

            _creator.TiltBy(35.0f);
            yield return null;
            Shoot("creator-view-raised");

            for (int i = 0; i < 9; i++)
            {
                _creator.ZoomAt(OnScreen(HumanBodyBones.Head), closer: true);
            }
            _creator.TiltBy(60.0f);
            yield return null;
            Shoot("creator-view-over-the-head");

            _creator.TurnToFront(1.0f);
            _creator.EaseIntoPaintingView(1.0f);
            _creator.TiltBy(-30.0f);
            yield return null;
            Shoot("creator-view-sunk");

            _creator.TiltBy(-90.0f);
            yield return null;
            Shoot("creator-view-under");

            for (int i = 0; i < 8; i++)
            {
                _creator.ZoomAt(new Vector2(Screen.width * 0.5f, OnScreen(HumanBodyBones.LeftFoot).y), closer: true);
            }
            yield return null;
            _creator.Colour = new Color(0.85f, 0.1f, 0.45f);
            _creator.BrushRadiusPixels = 5;
            Transform foot = _life.Animator.GetBoneTransform(HumanBodyBones.RightFoot);
            for (int i = 0; i < 6; i++)
            {
                Vector3 under = foot.position + Vector3.down * 0.5f + _creator.RotationPivot.forward * (0.02f + 0.03f * i);
                if (_creator.BodyCollider.Raycast(new Ray(under, Vector3.up), out RaycastHit sole, 1.0f))
                {
                    _creator.PressAt(_creator.Camera.WorldToScreenPoint(sole.point));
                    _creator.Release();
                }
            }
            yield return null;
            Shoot("creator-view-under-the-feet");

            // The body turned half round with the view raised: its back, upright as ever.
            _creator.TurnToFront(1.0f);
            _creator.EaseIntoPaintingView(1.0f);
            var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
            _creator.PressAt(beside);
            _creator.Drag(beside, new Vector2(560.0f, -100.0f));
            yield return null;
            Shoot("creator-view-turned");
        }

        [UnityTest]
        public IEnumerator RenderTheLookAtItsHands()
        {
            Time.captureFramerate = 30;
            // A face to follow the head by: two eyes and a nose, dabbed on while it holds still.
            yield return null;
            Transform head = _life.Animator.GetBoneTransform(HumanBodyBones.Head);
            _creator.Colour = Color.black;
            _creator.BrushRadiusPixels = 3;
            foreach (Vector3 dab in new[] { new Vector3(-0.12f, 0.05f, 0.33f), new Vector3(0.12f, 0.05f, 0.33f), new Vector3(0.0f, -0.03f, 0.35f), new Vector3(0.0f, -0.07f, 0.35f) })
            {
                _creator.PressAt(_creator.Camera.WorldToScreenPoint(head.position + head.rotation * dab));
                _creator.Release();
            }
            yield return null;
            _life.ComeAlive(atOnce: true);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Shoot("creator-look-idle");
            _life.LookAtItsHands();
            // The recording's own frames: the clip starts half a second into it (look_pose.CUT_FROM_THE_START).
            const float CutFromTheStart = 0.5f;
            for (int recorded = 17; recorded <= 173; recorded += 4)
            {
                float at = (recorded - 1) / 30.0f - CutFromTheStart;
                while (_life.LookingAtItsHands && _life.LookSeconds < at)
                {
                    yield return null;
                }
                Shoot($"creator-look-{recorded:000}");
            }
            // From the side and from over the shoulder, at the two looks and the lifted chin.
            while (_life.LookingAtItsHands)
            {
                yield return null;
            }
            _life.LookAtItsHands();
            foreach ((float at, string name) in new[] { (1.45f, "backs"), (2.7f, "palms"), (4.6f, "chin-up") })
            {
                while (_life.LookingAtItsHands && _life.LookSeconds < at)
                {
                    yield return null;
                }
                Transform stage = _creator.Camera.transform.parent;
                Transform view = _creator.Camera.transform;
                Vector3 place = view.position;
                Quaternion turn = view.rotation;
                BuildingShapeCapture.Shoot(_creator.Camera, BuildingShapeCapture.ShotsFolder, $"creator-look-side-{name}",
                    stage.TransformPoint(new Vector3(4.2f, 1.7f, 0.3f)), stage.TransformPoint(new Vector3(0.0f, 1.5f, 0.2f)));
                BuildingShapeCapture.Shoot(_creator.Camera, BuildingShapeCapture.ShotsFolder, $"creator-look-over-{name}",
                    stage.TransformPoint(new Vector3(1.3f, 3.4f, 2.4f)), stage.TransformPoint(new Vector3(0.0f, 1.45f, 0.3f)));
                view.SetPositionAndRotation(place, turn);
            }
        }
    }
}
