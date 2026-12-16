using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>The creator's NOSE page (docs/FACE_PARTS.md): a nose goes on at a click, the species decides whether, and it is dragged up and down, sized by its knob and put back.</summary>
    public sealed class NosePlayTests
    {
        private Scene _title;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_title.IsValid() && _title.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_title);
            }
        }

        private static T Of<T>(System.Func<T, bool> which) where T : Object
        {
            return Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(which);
        }

        [UnityTest]
        public IEnumerator ANoseIsPutOnAtAClickDraggedSizedAndPutBack()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            GameObject body = creator.gameObject;
            FacePlacing placing = Of<FacePlacing>(p => p.Part == CharacterCreator.Part.Nose);
            UnityEngine.UI.Button slits = Of<FacePartTiles>(t => t.Of == FacePartTiles.Kind.Nose).Frames[1].GetComponent<UnityEngine.UI.Button>();
            Object.FindFirstObjectByType<CreatorTabs>().Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().ShowThePageOf(CharacterCreator.Part.Nose);
            creator.TurnToFront(1.0f);
            yield return null;
            Assert.IsFalse(placing.Box.isActiveAndEnabled, "there is a box round no nose");

            slits.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(Noses.Slits, FaceNose.Of(body));
            Assert.AreEqual(CreatorPageKit.TileLit, slits.image.color);
            Assert.IsTrue(placing.Box.isActiveAndEnabled && placing.Size.isActiveAndEnabled, "there is no box round the nose");
            Assert.IsFalse(placing.Reset.IsInteractable());
            int paintable = creator.Paint.TriangleCount;

            Vector2 OnScreen(int up, float aside = 0.0f)
            {
                Vector3 way = NoseShape.TurnTo(new FaceLook { NoseUp = up }) * Quaternion.AngleAxis(aside, Vector3.up) * Vector3.forward;
                return creator.Camera.WorldToScreenPoint(creator.HeadRenderer.transform.TransformPoint(way * FusedBodyShape.HeadRadius));
            }
            Quaternion stood = creator.RotationPivot.localRotation;
            foreach (int up in new[] { 20, -12 })
            {
                creator.PressAt(OnScreen(creator.Face.NoseUp));
                creator.Drag(OnScreen(up, 8.0f), new Vector2(40.0f, 0.0f));
                creator.Release();
                Assert.AreEqual(up, creator.Face.NoseUp, 1.0f, "the nose is not where the mouse let it go");
                Assert.AreEqual(0.0f, Quaternion.Angle(stood, creator.RotationPivot.localRotation), 0.01f, "moving the nose turned the body");
                yield return null;
            }
            Vector2 middle = OnScreen(creator.Face.NoseUp), knob = placing.Size.transform.position;
            creator.TakeAKnob(CharacterCreator.Knob.Size, knob);
            creator.Drag(middle + (knob - middle) * 1.5f, Vector2.zero);
            creator.Release();
            Assert.AreEqual(10, creator.Face.NoseSize, 1.0f, "the knob pulled out half as far again does not make it half as big again");
            Assert.AreSame(NoseShape.For(creator.Face).Mesh, body.GetComponentsInChildren<MeshFilter>().Single(m => m.name == FaceNose.NoseName).sharedMesh, "the nose is not drawn as big as it was made");
            Assert.AreEqual(paintable, creator.Paint.TriangleCount, "the brush no longer knows the round head");

            creator.SetSpecies(Species.Cyclops);
            yield return null;
            Assert.AreEqual(Noses.None, FaceNose.Of(body), "a cyclops has a nose in its eye");
            Assert.IsFalse(slits.interactable);
            creator.SetSpecies(Species.Lizard);
            yield return null;
            Assert.AreEqual(Noses.Slits, FaceNose.Of(body), "looking at the cyclops lost the nose that was chosen");

            placing.Reset.onClick.Invoke();
            Assert.AreEqual((0, 0, Noses.Slits), (creator.Face.NoseUp, creator.Face.NoseSize, creator.Face.Nose));
        }
    }
}
