using System.Collections;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.UI;
using CityX.Wearables;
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

            creator.SetNose(Noses.Sliced);
            yield return null;
            Assert.AreEqual(Noses.Sliced, FaceNose.Of(body));
            Assert.AreSame(NoseShape.For(creator.Face).Mesh, body.GetComponentsInChildren<MeshFilter>().Single(m => m.name == FaceNose.NoseName).sharedMesh, "the other nose was not put in its place");

            Assert.IsNull(FaceNose.On(body).Skin, "a hole stands out of the face");

            placing.Reset.onClick.Invoke();
            Assert.AreEqual((0, 0, Noses.Sliced), (creator.Face.NoseUp, creator.Face.NoseSize, creator.Face.Nose));
        }

        /// <summary>A nose that stands out of the face is the head's own skin: the brush paints it where the mouse is on it, seen from the side too, and it is taken hold of by its tip.</summary>
        [UnityTest]
        public IEnumerator ANoseThatStandsOutIsPaintedWhereTheMouseIsOnIt()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            creator.SetFace(FaceLook.None);
            creator.SetNose(Noses.Human);
            creator.TurnToFront(1.0f);
            yield return null;
            yield return null;
            MeshFilter skin = FaceNose.On(creator.gameObject).Skin;
            Assert.AreSame(creator.HeadRenderer.sharedMaterial, skin.GetComponent<MeshRenderer>().sharedMaterial, "the nose is not in the head's own paint");
            Assert.IsTrue(BodySurface.Is(skin.GetComponent<MeshRenderer>()));

            Vector3[] points = skin.sharedMesh.vertices, normals = skin.sharedMesh.normals;
            Vector2[] places = skin.sharedMesh.uv;
            Vector3 face = creator.HeadRenderer.transform.position, front = creator.HeadRenderer.transform.forward;
            creator.PaintEnabled = true;
            creator.Current = CharacterCreator.Tool.Brush;
            creator.BrushRadiusPixels = 3;
            int tip = 0;   // the furthest out of the head of what the camera sees
            foreach ((float round, Color colour) in new[] { (0.0f, Color.red), (80.0f, Color.blue) })
            {
                creator.Camera.transform.position = face + Quaternion.AngleAxis(round, Vector3.up) * front * 1.6f;
                creator.Camera.transform.LookAt(face);
                creator.Colour = colour;
                Vector3 from = skin.transform.InverseTransformPoint(creator.Camera.transform.position);
                tip = Enumerable.Range(0, points.Length).Where(i => Vector3.Angle(normals[i], from - points[i]) < 50.0f).OrderByDescending(i => points[i].magnitude).First();
                Assert.Greater(points[tip].magnitude, FusedBodyShape.HeadRadius + 0.02f);
                Vector2 on = creator.Camera.WorldToScreenPoint(skin.transform.TransformPoint(points[tip]));
                creator.PressAt(on);
                creator.Drag(on + Vector2.up * Screen.height * 0.01f, Vector2.zero);   // (a press let go of where it was made is a click, which opens the nose's page)
                creator.Release();
                creator.Paint.Apply();
                Color got = creator.Paint.Atlas.GetPixelBilinear(places[tip].x, places[tip].y);
                Assert.Less(Mathf.Abs(got.r - colour.r) + Mathf.Abs(got.g - colour.g) + Mathf.Abs(got.b - colour.b), 0.1f, $"painted from {round} degrees round, the nose is not the colour of the brush there");
            }

            creator.PaintEnabled = false;
            creator.Placing = CharacterCreator.Part.Nose;
            creator.PressAt(creator.Camera.WorldToScreenPoint(skin.transform.TransformPoint(points[tip])));
            Assert.IsTrue(creator.PartHeld, "the tip, seen from the side, is not the nose to the mouse");
            creator.Release();
        }

        /// <summary>It comes out through nothing closed over the face, whichever of the two is put on first; no hole in a face is hidden for that, and no nose under a hat that leaves the face open.</summary>
        [UnityTest]
        public IEnumerator AClosedHelmetHidesANoseThatStandsOut()
        {
#if UNITY_EDITOR
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            bool Hidden(string name) => body.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == name).forceRenderingOff;
            FaceParts.Wear(body, new FaceLook { Nose = Noses.Human });
            Assert.IsFalse(Hidden(BodySurface.NoseName) || Hidden(FaceNose.NoseName));

            var hat = new GameObject("FarmerHat").AddComponent<FarmerHat>();
            hat.OnEquip(body, ItemInstanceData.None);
            Assert.IsFalse(Hidden(BodySurface.NoseName), "a hat over an open face took the nose away");
            hat.OnUnequip(body);
            yield return null;

            var helmet = new GameObject("KnightHelmet").AddComponent<KnightHelmet>();
            helmet.OnEquip(body, ItemInstanceData.None);
            Assert.IsTrue(Hidden(BodySurface.NoseName) && Hidden(FaceNose.NoseName), "the nose comes through the helmet");
            FaceParts.Wear(body, new FaceLook { Nose = Noses.Slits });
            Assert.IsFalse(Hidden(FaceNose.NoseName));
            FaceParts.Wear(body, FaceLook.None);
            yield return null;   // (what is taken off is gone at the end of the frame)
            FaceParts.Wear(body, new FaceLook { Nose = Noses.Human });
            Assert.IsTrue(Hidden(BodySurface.NoseName), "a nose put on under the helmet comes through it");

            helmet.OnUnequip(body);
            yield return null;   // (destroyed at the end of the frame)
            Assert.IsFalse(Hidden(BodySurface.NoseName) || Hidden(FaceNose.NoseName), "the nose did not come back with the helmet off");
            Object.Destroy(body);
#endif
            yield return null;
        }
    }
}
