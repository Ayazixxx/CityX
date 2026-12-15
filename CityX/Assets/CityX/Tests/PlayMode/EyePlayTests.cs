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
    /// <summary>
    /// Premade eyes worn (docs/FACE_PARTS.md): put on the head beside a mouth and taken off, blinking by themselves; and in the creator chosen, and
    /// moved about the head by either eye or by the sliders, always both.
    /// </summary>
    public sealed class EyePlayTests
    {
        private static readonly FaceLook Round = new FaceLook { Eyes = Eyes.Round, Mouth = Mouths.Slit };

        private GameObject _player;
        private Scene _title;

        [UnityTearDown]
        public IEnumerator Clear()
        {
            if (_player != null) Object.Destroy(_player);
            if (_title.IsValid() && _title.isLoaded) yield return SceneManager.UnloadSceneAsync(_title);
            yield return null;
        }

#if UNITY_EDITOR
        private MeshRenderer SpawnThePlayer()
        {
            _player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            _player.GetComponent<PlayerInputReader>().enabled = false;
            _player.GetComponent<PlayerLocomotion>().enabled = false;
            return BodySurface.Head(_player.transform);
        }

        /// <summary>What draws a body's eyes, the left one first: none on one without any.</summary>
        internal static MeshFilter[] Drawn(GameObject body)
        {
            return body.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == FaceEyes.EyesName).ToArray();
        }

        [UnityTest]
        public IEnumerator EyesGoOnEachOfTheirSpeciesOverThePaintAndComeOffAgain()
        {
            MeshRenderer head = SpawnThePlayer();
            var paint = new Texture2D(4, 4);
            foreach (string species in new[] { Species.Human, Species.Plastivore, Species.Robot, Species.Lizard })
            {
                SpeciesBody.Wear(_player, species);
                FaceParts.Wear(_player, Round);
                _player.GetComponent<CharacterIdentity>().ApplyPaint(paint);
                yield return null;
                Assert.AreEqual(Eyes.Round, FaceEyes.Of(_player), species);
                Assert.AreEqual(2, Drawn(_player).Length, species);
                foreach (MeshFilter eye in Drawn(_player))
                {
                    Assert.AreSame(head.transform, eye.transform.parent);
                    Material look = eye.GetComponent<MeshRenderer>().sharedMaterial;
                    Assert.AreNotSame(paint, look.mainTexture, "the eyes were painted over");
                    Assert.IsFalse(look.IsKeywordEnabled(SpeciesBody.ScalesKeyword), "the eyes have scales");
                }
                Assert.AreSame(paint, head.sharedMaterials[0].mainTexture, "the head under them lost its paint");
                Assert.AreEqual(Mouths.Slit, FaceMouth.Of(_player), "the eyes took the mouth's place");
            }
            SpeciesBody.Wear(_player, Species.Cyclops);
            FaceParts.Wear(_player, Round);
            yield return null;
            Assert.AreEqual(Eyes.None, FaceEyes.Of(_player), "a cyclops was given two more eyes");
            Assert.IsEmpty(Drawn(_player), "the eyes of the last species are still on it");

            SpeciesBody.Wear(_player, Species.Human);
            FaceParts.Wear(_player, Round);
            yield return null;
            Assert.AreEqual(2, Drawn(_player).Length);
            FaceParts.Wear(_player, FaceLook.None);
            yield return null;
            Assert.IsEmpty(Drawn(_player), "the eyes did not come off");
            Object.Destroy(paint);
        }

        [UnityTest]
        public IEnumerator TheyBlinkByThemselvesAndABodyCopiedAsItStandsBlinksToo()
        {
            SpawnThePlayer();
            FaceParts.Wear(_player, Round);
            yield return null;
            GameObject copy = Object.Instantiate(_player);
            try
            {
                foreach (GameObject body in new[] { _player, copy })
                {
                    FaceEyes eyes = FaceEyes.On(body);
                    MeshFilter[] drawn = Drawn(body);
                    Mesh open = EyeShape.At(0.0f);
                    bool closed = false;
                    for (float waited = 0.0f; !(closed && drawn[0].sharedMesh == open); waited += Time.deltaTime)
                    {
                        Assert.AreSame(drawn[0].sharedMesh, drawn[1].sharedMesh, "they wink");
                        Assert.Less(waited, EyeMotion.LatestAgain * 2.0f + 1.0f, closed ? "the eyes did not open again" : "the eyes never blinked");
                        closed |= eyes.Shut > 0.9f && drawn[0].sharedMesh != open;
                        yield return null;
                    }
                }
            }
            finally
            {
                Object.Destroy(copy);
            }
        }

        [UnityTest]
        public IEnumerator InTheCreatorEitherEyeDraggedOrASliderMovesBothAndTheBodyStaysAsItIs()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            var tabs = Object.FindFirstObjectByType<CreatorTabs>();
            var placing = Object.FindFirstObjectByType<EyePlacing>(FindObjectsInactive.Include);
            FacePartTiles tiles = Object.FindObjectsByType<FacePartTiles>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.Of == FacePartTiles.Kind.Eyes);
            tabs.Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            creator.TurnToFront(1.0f);
            yield return null;
            Assert.IsFalse(placing.Apart.IsInteractable(), "eyes nobody has can be moved");

            int round = System.Array.FindIndex(Eyes.All, e => e.Key == Eyes.Round);
            tiles.Frames[round].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(Eyes.Round, FaceEyes.Of(creator.gameObject));
            Assert.AreEqual(CreatorPageKit.TileLit, tiles.Frames[round].color);

            placing.Apart.value = 10.0f;
            placing.Height.value = 14.0f;
            Assert.AreEqual((10, 14), (creator.Face.EyesApart, creator.Face.EyesUp), "the sliders do not move them");
            MeshFilter[] drawn = Drawn(creator.gameObject);
            void TheyAreWhereTheFaceSays()
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Quaternion there = Eyes.TurnTo(creator.Face.EyesApart, creator.Face.EyesUp, side);
                    Assert.AreEqual(0.0f, Quaternion.Angle(there, drawn[side < 0 ? 0 : 1].transform.localRotation), 0.1f, "an eye stayed where it was");
                }
            }
            TheyAreWhereTheFaceSays();

            Vector2 OnScreen(Quaternion turn) => creator.Camera.WorldToScreenPoint(creator.HeadRenderer.transform.TransformPoint(turn * Vector3.forward * FusedBodyShape.HeadRadius));
            void Drag(Quaternion from, Quaternion to)
            {
                creator.PressAt(OnScreen(from));
                creator.Drag(OnScreen(to), new Vector2(60.0f, 0.0f));
                creator.Release();
            }
            Quaternion stood = creator.RotationPivot.localRotation;
            foreach (int side in new[] { -1, 1 })
            {
                (int apart, int up) to = side < 0 ? (24, 0) : (2, 20);
                Drag(Eyes.TurnTo(creator.Face.EyesApart, creator.Face.EyesUp, side), Eyes.TurnTo(to.apart, to.up, side));
                Assert.AreEqual(to.apart, creator.Face.EyesApart, 1.0f, "the dragged eye is not where the mouse let it go");
                Assert.AreEqual(to.up, creator.Face.EyesUp, 1.0f);
                TheyAreWhereTheFaceSays();
                Assert.AreEqual(0.0f, Quaternion.Angle(stood, creator.RotationPivot.localRotation), 0.01f, "moving an eye turned the body");
                yield return null;
                Assert.AreEqual(creator.Face.EyesApart, placing.Apart.value, "the slider did not follow");
            }

            FaceLook left = creator.Face;
            Drag(Quaternion.AngleAxis(40.0f, Vector3.right), Quaternion.identity);
            Assert.AreEqual(left, creator.Face);
            Assert.Greater(Quaternion.Angle(stood, creator.RotationPivot.localRotation), 1.0f, "a drag beside the eyes no longer turns the body");

            creator.TurnToFront(1.0f);
            tabs.Show(CreatorTabs.Hair);
            yield return null;
            Drag(Eyes.TurnTo(left.EyesApart, left.EyesUp, 1), Eyes.TurnTo(40, 0, 1));
            Assert.AreEqual(left, creator.Face, "an eye was dragged on the HAIR tab");
        }
#endif
    }
}
