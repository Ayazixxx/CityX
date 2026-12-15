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
    /// Not a test: renders the creator's body in each paint finish (PaintFinish; Logs/CityShots/finish-*.png): plain, metal, rubber and
    /// cloth and their mixes over a whole body, and a face whose yellow teeth are picked with the select tool and made metal. Explicit;
    /// run by name with -Graphics. docs/PAINT_FINISH.md.
    /// </summary>
    [Explicit("renders screenshots; needs a graphics device")]
    public sealed class PaintFinishCapture
    {
        private static readonly Color Pink = new Color(0.93f, 0.55f, 0.78f);
        private static readonly Color Yellow = new Color(0.92f, 0.8f, 0.2f);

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

        /// <summary>The whole body poured over in a colour and a finish.</summary>
        private IEnumerator Pour(Color colour, PaintFinish finish)
        {
            _creator.Current = CharacterCreator.Tool.Bucket;
            _creator.Colour = colour;
            _creator.SetFinish(finish);
            _creator.PressAt(CharacterCreatorPlayTests.ChestOnScreen(_creator));
            _creator.Release();
            _creator.Paint.FinishBucketFill();
            _creator.Paint.Apply();
            yield return null;
            yield return null;
        }

        private void Dab(Vector3 onTheHead, Color colour, int size)
        {
            Transform head = _life.Animator.GetBoneTransform(HumanBodyBones.Head);
            _creator.Current = CharacterCreator.Tool.Brush;
            _creator.Colour = colour;
            _creator.BrushRadiusPixels = size;
            _creator.PressAt(_creator.Camera.WorldToScreenPoint(head.position + head.rotation * onTheHead));
            _creator.Release();
        }

        [UnityTest]
        public IEnumerator RenderEveryFinishOnAWholeBody()
        {
            yield return null;
            yield return Pour(Pink, PaintFinish.None);
            Shoot("finish-plain");
            (string Name, PaintFinish Finish)[] finishes =
            {
                ("finish-metal-50", PaintFinish.Percent(50, 0, 0)),
                ("finish-metal-100", PaintFinish.Percent(100, 0, 0)),
                ("finish-plastic-25", PaintFinish.Percent(0, 0, 0, 25)),
                ("finish-plastic-60", PaintFinish.Percent(0, 0, 0, 60)),
                ("finish-plastic-100", PaintFinish.Percent(0, 0, 0, 100)),
                ("finish-rubber-40", PaintFinish.Percent(0, 40, 0)),
                ("finish-rubber-75", PaintFinish.Percent(0, 75, 0)),
                ("finish-rubber-100", PaintFinish.Percent(0, 100, 0)),
                ("finish-cloth-100", PaintFinish.Percent(0, 0, 100)),
                ("finish-metal-50-rubber-75", PaintFinish.Percent(50, 75, 0)),
            };
            foreach ((string name, PaintFinish finish) in finishes)
            {
                yield return Pour(Pink, finish);
                Shoot(name);
            }
            yield return Pour(Yellow, PaintFinish.Percent(100, 0, 0));
            Shoot("finish-gold");
            yield return Pour(new Color(0.9f, 0.9f, 0.92f), PaintFinish.Percent(100, 0, 0));
            Shoot("finish-chrome");
            yield return Pour(new Color(0.12f, 0.12f, 0.14f), PaintFinish.Percent(0, 90, 0));
            Shoot("finish-black-rubber");
            yield return Pour(new Color(0.12f, 0.12f, 0.14f), PaintFinish.Percent(0, 0, 0, 100));
            Shoot("finish-black-plastic");
            yield return Pour(new Color(0.8f, 0.12f, 0.1f), PaintFinish.Percent(0, 0, 0, 100));
            Shoot("finish-red-plastic");
            yield return Pour(Yellow, PaintFinish.Percent(0, 0, 0, 60));
            Shoot("finish-yellow-plastic-60");

            // Turned a quarter round, the metal's horizon and the highlights sit elsewhere.
            var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
            _creator.PressAt(beside);
            _creator.Drag(beside, new Vector2(200.0f, 0.0f));
            _creator.Release();
            yield return Pour(Yellow, PaintFinish.Percent(100, 0, 0));
            Shoot("finish-gold-turned");
        }

        /// <summary>
        /// The whole creator screen, its panel drawn through the creator's camera for the picture: the select tool in hand, a gold stripe
        /// on a rubber body picked, and the sliders on what it is made of.
        /// </summary>
        [UnityTest]
        public IEnumerator RenderTheCreatorWithItsPanel()
        {
            yield return null;
            yield return Pour(Pink, PaintFinish.Percent(0, 75, 0));
            _creator.SetFinish(PaintFinish.Percent(100, 0, 0));
            _creator.Current = CharacterCreator.Tool.Brush;
            _creator.Colour = Yellow;
            _creator.BrushRadiusPixels = 8;
            Vector2 chest = CharacterCreatorPlayTests.ChestOnScreen(_creator);
            Vector2 from = chest + Vector2.left * Screen.height * 0.035f;
            Vector2 to = chest + Vector2.right * Screen.height * 0.035f;
            _creator.PressAt(from);
            _creator.Drag(to, to - from);
            _creator.Release();
            _creator.Current = CharacterCreator.Tool.Select;
            _creator.PressAt(Vector2.Lerp(from, to, 0.5f));
            _creator.Release();

            var controls = Object.FindFirstObjectByType<CreatorControls>();
            Canvas canvas = controls.GetComponentInParent<Canvas>().rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _creator.Camera;
            canvas.planeDistance = _creator.Camera.nearClipPlane + 0.05f;
            _creator.Camera.cullingMask |= 1 << canvas.gameObject.layer;
            // A window twice as wide as tall, the shortest the canvas gets: where the owner's buttons were covered.
            const int w = 1292, h = 646;
            RenderTexture target = RenderTexture.GetTemporary(w, h, 24);
            _creator.Camera.targetTexture = target;
            _creator.Camera.ResetAspect();
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }
            Canvas.ForceUpdateCanvases();
            _creator.Camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            image.Apply();
            _creator.Camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            BuildingShapeCapture.Save(image, BuildingShapeCapture.ShotsFolder, "finish-creator");
            Object.Destroy(image);
        }

        [UnityTest]
        public IEnumerator RenderYellowTeethPickedAndMadeMetal()
        {
            yield return null;
            yield return Pour(Pink, PaintFinish.Percent(0, 0, 100));
            for (int i = 0; i < 9; i++)
            {
                _creator.ZoomAt(OnScreen(HumanBodyBones.Head), closer: true);
            }
            yield return null;
            _creator.SetFinish(PaintFinish.None);
            Dab(new Vector3(-0.12f, 0.05f, 0.4f), Color.black, 3);
            Dab(new Vector3(0.12f, 0.05f, 0.4f), Color.black, 3);
            for (int tooth = -3; tooth <= 3; tooth++)
            {
                Dab(new Vector3(tooth * 0.035f, -0.12f, 0.4f), Yellow, 2);
            }
            yield return null;
            Shoot("finish-teeth-plain");

            Transform head = _life.Animator.GetBoneTransform(HumanBodyBones.Head);
            _creator.Current = CharacterCreator.Tool.Select;
            for (int tooth = -3; tooth <= 3; tooth++)
            {
                _creator.PressAt(_creator.Camera.WorldToScreenPoint(head.position + head.rotation * new Vector3(tooth * 0.035f, -0.12f, 0.4f)),
                    adding: tooth > -3);
                _creator.Release();
            }
            Assert.IsTrue(_creator.HasSelection, "the clicks on the teeth picked nothing");
            yield return null;
            Shoot("finish-teeth-picked");

            _creator.SetFinish(PaintFinish.Percent(90, 0, 0));
            _creator.Current = CharacterCreator.Tool.Brush;
            yield return null;
            yield return null;
            Shoot("finish-teeth-metal");
        }
    }
}
