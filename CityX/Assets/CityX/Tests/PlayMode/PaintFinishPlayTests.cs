using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CityX.Tests
{
    /// <summary>
    /// THE PAINT'S FINISH IN THE REAL CREATOR (owner, 2026-12-08: "paint yellow teeth and then use the metallic slider to make them shiny",
    /// "select things you have painted on and adjust their material effect"): the title scene's creator has the select tool and the METAL,
    /// RUBBER and CLOTH sliders where a mouse reaches them; a slider sets what the brush lays; a patch picked takes the sliders and
    /// nothing else does; the eyedropper reads a finish back; the body's material lights by the finish map; and a body that only wears
    /// saved paint (the player's in the city, another player's) wears its finish too.
    /// </summary>
    public sealed class PaintFinishPlayTests
    {
        private static readonly Color Red = new Color(0.72f, 0.16f, 0.16f);

        private CharacterCreator _creator;
        private CreatorControls _controls;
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
            Assert.IsNotNull(_creator, "showing the creator did not switch its stage on");
            _controls = Object.FindObjectsByType<CreatorControls>(FindObjectsSortMode.None).First(c => c.Creator == _creator);
        }

        [UnityTearDown]
        public IEnumerator CloseTheCreator()
        {
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        private Vector2 Chest => CharacterCreatorPlayTests.ChestOnScreen(_creator);

        private int TexelsOf(PaintFinish finish)
        {
            return _creator.Paint.Finish == null ? 0 : _creator.Paint.Finish.GetPixels32().Count(t => PaintFinish.Of(t) == finish);
        }

        /// <summary>A red dab on the chest in plain paint.</summary>
        private void DabTheChest()
        {
            _creator.Current = CharacterCreator.Tool.Brush;
            _creator.Colour = Red;
            _creator.BrushRadiusPixels = 6;
            _creator.PressAt(Chest);
            _creator.Release();
        }

        [UnityTest]
        public IEnumerator TheSelectToolAndTheFinishSlidersAreWhereAMouseReachesThem()
        {
            yield return null;
            Assert.AreEqual(4, _controls.ToolButtons.Length, "brush, bucket, eyedropper and select");
            Assert.AreEqual(4, _controls.FinishSliders.Length, "metal, plastic, rubber and cloth");
            var reached = _controls.ToolButtons.Select(b => (RectTransform)b.transform)
                .Concat(_controls.FinishSliders.Select(s => (RectTransform)s.transform))
                .Append((RectTransform)_controls.UndoButton.transform)
                .Append((RectTransform)_controls.RedoButton.transform)
                .Append((RectTransform)_controls.MirrorButton.transform)
                .Append((RectTransform)_controls.BrushSize.transform);
            foreach (RectTransform rect in reached)
            {
                Vector2 centre = CharacterCreatorPlayTests.ScreenCentre(rect);
                GameObject top = CharacterCreatorPlayTests.InterfaceAt(centre);
                Assert.IsNotNull(top, $"nothing under {rect.name}");
                Assert.IsTrue(top.transform.IsChildOf(rect), $"{rect.name} is under {top.name}");
            }

            _creator.Current = CharacterCreator.Tool.Select;
            yield return null;
            Color lit = _controls.ToolButtons[(int)CharacterCreator.Tool.Select].color;
            Assert.AreNotEqual(_controls.ToolButtons[(int)CharacterCreator.Tool.Brush].color, lit, "the select tool's button does not show it is in hand");
        }

        /// <summary>The shortest the canvas gets on a screen the game is played on (a window twice as wide as tall).</summary>
        private const float ShortestCanvas = 610.0f;

        [UnityTest]
        public IEnumerator TheFinishSlidersTakeNoRoomFromTheToolColumn()
        {
            yield return null;
            var column = (RectTransform)_controls.transform;
            Rect Within(Component part)
            {
                var corners = new Vector3[4];
                ((RectTransform)part.transform).GetWorldCorners(corners);
                Vector3 low = column.InverseTransformPoint(corners[0]), high = column.InverseTransformPoint(corners[2]);
                float left = column.rect.xMin, top = column.rect.yMax;
                return Rect.MinMaxRect(low.x - left, top - high.y, high.x - left, top - low.y);   // from the column's top left, down
            }
            foreach (Slider slider in _controls.FinishSliders)
            {
                Assert.GreaterOrEqual(Within(slider).xMin, column.rect.width, $"{slider.name} is in the column");
                Assert.Less(Within(slider).yMax, ShortestCanvas * 0.5f, $"{slider.name} is down where the arms and the buttons are");
                Assert.Less(Within(slider.handleRect).height, 20.0f, $"{slider.name}'s handle runs into the next one");
            }
            Assert.LessOrEqual(Within(_controls.UndoButton).yMax, 478.0f, "UNDO and REDO went down under the PROCEED arrow");
            for (int i = 0; i < _controls.FinishSliders.Length; i++)
            {
                Rect name = Within(_controls.FinishLabels[i]), bar = Within(_controls.FinishSliders[i]);
                Assert.AreEqual(bar.center.y, name.center.y, 1.0f, $"{_controls.FinishLabels[i].name} is not beside its slider");
                Assert.LessOrEqual(name.xMax, bar.xMin, $"{_controls.FinishLabels[i].name} lies over its slider");
            }
        }

        [UnityTest]
        public IEnumerator ASliderSetsTheFinishTheBrushLaysAndTheBodyIsLitByIt()
        {
            yield return null;
            Assert.IsNull(_creator.Paint.Finish, "a creator nobody has given a finish made a finish map");
            _controls.FinishSliders[CreatorKit.MetalRow].value = 60.0f;
            Assert.AreEqual(PaintFinish.Percent(60, 0, 0), _creator.Finish);
            Assert.AreEqual("METAL  60", _controls.FinishLabels[0].text);

            DabTheChest();
            yield return null;
            Assert.Greater(TexelsOf(PaintFinish.Percent(60, 0, 0)), 0, "the dab was laid in plain paint");
            Material skin = _creator.BodyRenderer.material;
            Assert.AreSame(_creator.Paint.Finish, skin.GetTexture(PaintFinish.MapProperty), "the body is not lit by the paint's finish map");
            Assert.AreEqual(1.0f, skin.GetFloat(PaintFinish.OnProperty));
            Assert.AreSame(_creator.Paint.Finish, _creator.HeadRenderer.material.GetTexture(PaintFinish.MapProperty), "the head is not");

            // The eraser lays plain paint, whatever the sliders say.
            _creator.Erasing = true;
            _creator.PressAt(Chest);
            _creator.Release();
            Assert.AreEqual(0, TexelsOf(PaintFinish.Percent(60, 0, 0)), "the eraser left the finish on what it erased");
        }

        [UnityTest]
        public IEnumerator APickedPatchTakesTheSlidersAndOneUndoTakesItBack()
        {
            yield return null;
            DabTheChest();
            _creator.Current = CharacterCreator.Tool.Select;
            _creator.PressAt(Chest);
            _creator.Release();
            Assert.IsTrue(_creator.HasSelection, "a click on the dab picked nothing");
            int picked = _creator.Paint.SelectionCount;
            Assert.Less(picked, PaintAtlas.Width * PaintAtlas.Height / 20, "the click picked far more than the dab");
            yield return null;

            _controls.FinishSliders[CreatorKit.RubberRow].value = 40.0f;
            _controls.FinishSliders[CreatorKit.RubberRow].value = 75.0f;
            Assert.AreEqual(picked, TexelsOf(PaintFinish.Percent(0, 75, 0)), "the picked patch, and it alone, takes the sliders");

            // Shift held, a click adds a patch to what is picked, and it takes the finish the others were given.
            var arm = (Vector2)_creator.Camera.WorldToScreenPoint(
                _creator.GetComponent<CreatorLife>().Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position);
            _creator.PressAt(arm, adding: true);
            _creator.Release();
            Assert.Greater(_creator.Paint.SelectionCount, picked, "a Shift-click on other paint added nothing");
            Assert.AreEqual(_creator.Paint.SelectionCount, TexelsOf(PaintFinish.Percent(0, 75, 0)), "the added patch did not take the finish");
            Assert.AreEqual(CreatorControls.SelectHint, _controls.Hint.text);
            // A plain click picks the one patch again.
            _creator.PressAt(Chest);
            _creator.Release();
            Assert.AreEqual(picked, _creator.Paint.SelectionCount);
            _controls.FinishSliders[CreatorKit.RubberRow].value = 74.0f;
            _controls.FinishSliders[CreatorKit.RubberRow].value = 75.0f;
            int rubber = TexelsOf(PaintFinish.Percent(0, 75, 0));

            // Another tool in hand lets go of the patch and leaves its finish.
            _creator.Current = CharacterCreator.Tool.Brush;
            yield return null;
            Assert.IsFalse(_creator.HasSelection);
            Assert.AreEqual(rubber, TexelsOf(PaintFinish.Percent(0, 75, 0)));
            Assert.AreEqual(CreatorControls.PaintHint, _controls.Hint.text);

            // The eyedropper reads the finish with the colour, and the sliders follow.
            _controls.FinishSliders[CreatorKit.RubberRow].value = 0.0f;
            _creator.Current = CharacterCreator.Tool.Eyedropper;
            _creator.PressAt(Chest);
            _creator.Release();
            yield return null;
            Assert.AreEqual(PaintFinish.Percent(0, 75, 0), _creator.Finish);
            Assert.AreEqual(75.0f, _controls.FinishSliders[CreatorKit.RubberRow].value);

            // The two moves of the slider on the patch picked again are one undo; the one before it takes back the first picking's.
            _creator.Undo();
            Assert.AreEqual(rubber, TexelsOf(PaintFinish.Percent(0, 75, 0)));
            _creator.Undo();
            Assert.IsFalse(_creator.Paint.HasFinish, "undoing the first picking's finish left some");
            Assert.IsTrue(_creator.CanUndo, "the dab itself is still there to undo");
        }

        [UnityTest]
        public IEnumerator ABodyThatOnlyWearsSavedPaintWearsItsFinish()
        {
            yield return null;
            _controls.FinishSliders[CreatorKit.PlasticRow].value = 100.0f;
            DabTheChest();
            byte[] saved = _creator.Paint.Encode();

            var body = new GameObject("WornBody");
            try
            {
                var skin = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                skin.name = BodySurface.SkinName;
                skin.transform.SetParent(body.transform, false);
                skin.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find(LitShader.Name));
                var identity = body.AddComponent<CharacterIdentity>();

                Assert.IsTrue(identity.WearPaint(saved));
                Material worn = skin.GetComponent<Renderer>().material;
                var finish = worn.GetTexture(PaintFinish.MapProperty) as Texture2D;
                Assert.IsNotNull(finish, "saved paint with a finish was worn without it");
                Assert.AreEqual(PaintAtlas.Width, finish.width);
                Assert.AreEqual(1.0f, worn.GetFloat(PaintFinish.OnProperty));

                // And plain paint after it is lit plainly again.
                Assert.IsTrue(identity.WearPaint(new BodyPaint(Color.white).Encode()));
                Assert.IsNull(worn.GetTexture(PaintFinish.MapProperty));
                Assert.AreEqual(0.0f, worn.GetFloat(PaintFinish.OnProperty));
            }
            finally
            {
                Object.Destroy(body);
            }
        }
    }
}
