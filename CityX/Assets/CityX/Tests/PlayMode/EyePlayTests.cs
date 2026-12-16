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
    /// dragged, turned and flipped on the head, always both (the mouth beside them: MouthPlayTests).
    /// </summary>
    public sealed class EyePlayTests
    {
        private static readonly FaceLook Round = new FaceLook { Eyes = Eyes.Round, Mouth = Mouths.Slit }.On(Species.Human);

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
                    Mesh open = EyeShape.For(Round, 1).At(0.0f);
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

        /// <summary>The slanting eyes: each its own shape, the other's mirror image, and both blink.</summary>
        [UnityTest]
        public IEnumerator TheSlantingEyesMirrorEachOtherAndBlinkTogether()
        {
            SpawnThePlayer();
            FaceLook slant = new FaceLook { Eyes = Eyes.Slant, EyesTurn = 20 }.On(Species.Human);
            FaceParts.Wear(_player, slant);
            FaceEyes eyes = FaceEyes.On(_player);
            MeshFilter[] drawn = Drawn(_player);
            void BothAre(float shut)
            {
                for (int i = 0; i < 2; i++) Assert.AreSame(EyeShape.For(slant, i == 0 ? -1 : 1).At(shut), drawn[i].sharedMesh, $"{shut} shut");
            }
            BothAre(0.0f);
            Assert.AreNotSame(drawn[0].sharedMesh, drawn[1].sharedMesh);
            eyes.Blink();
            for (float waited = 0.0f; eyes.Shut < 1.0f; waited += Time.deltaTime)
            {
                Assert.Less(waited, 2.0f, "they do not blink");
                yield return null;
            }
            BothAre(1.0f);
        }

        [UnityTest]
        public IEnumerator InTheCreatorTheEyesAreDraggedTurnedSizedFlippedAndPutBackBothTogether()
        {
            yield return CharacterCreatorPlayTests.LoadTitle();
            _title = SceneManager.GetSceneByPath(CharacterCreatorPlayTests.ScenePath);
            Object.FindFirstObjectByType<TitleScreen>().Show(TitleScreen.Panel.Creator);
            yield return null;
            var creator = Object.FindFirstObjectByType<CharacterCreator>();
            var tabs = Object.FindFirstObjectByType<CreatorTabs>();
            FacePlacing placing = Object.FindObjectsByType<FacePlacing>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.Part == CharacterCreator.Part.Eyes);
            FacePartTiles tiles = Object.FindObjectsByType<FacePartTiles>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.Of == FacePartTiles.Kind.Eyes);
            tabs.Show(CreatorTabs.Face);
            Object.FindFirstObjectByType<FacePartChips>().Show(0);
            creator.TurnToFront(1.0f);
            yield return null;
            yield return null;
            Assert.IsFalse(placing.Box.isActiveAndEnabled, "there is a box round eyes nobody has");
            Assert.IsFalse(placing.Reset.IsInteractable() || placing.Flip.IsInteractable());

            void Pick(string eyes) => tiles.Frames[System.Array.FindIndex(Eyes.All, e => e.Key == eyes)].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Pick(Eyes.Round);
            yield return null;
            yield return null;
            Assert.AreEqual(Eyes.Round, FaceEyes.Of(creator.gameObject));
            Assert.IsTrue(placing.Box.isActiveAndEnabled);
            Assert.IsTrue(placing.Size.isActiveAndEnabled, "a round eye cannot be sized");
            Assert.IsFalse(placing.Turn.isActiveAndEnabled || placing.Flip.IsInteractable(), "a round eye with a round pupil can be turned, which shows nothing");
            Pick(Eyes.Slant);
            yield return null;
            yield return null;
            Assert.IsTrue(placing.Turn.isActiveAndEnabled && placing.Flip.IsInteractable(), "a slanting eye cannot be turned");
            Assert.IsFalse(placing.Reset.IsInteractable(), "they are where they are first put");

            MeshFilter[] drawn = Drawn(creator.gameObject);
            void TheyAreAsTheFaceSays()
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Quaternion there = Eyes.TurnTo(creator.Face.EyesApart, creator.Face.EyesUp, side) * Quaternion.AngleAxis(side * creator.Face.EyesTurn, Vector3.forward);
                    MeshFilter eye = drawn[side < 0 ? 0 : 1];
                    Assert.AreEqual(0.0f, Quaternion.Angle(there, eye.transform.localRotation), 0.1f, "an eye stayed as it was");
                    Assert.AreSame(EyeShape.For(creator.Face, side).At(FaceEyes.On(creator.gameObject).Shut), eye.sharedMesh);
                }
            }
            Vector2 OnScreen(Vector3 way) => creator.Camera.WorldToScreenPoint(creator.HeadRenderer.transform.TransformPoint(way * FusedBodyShape.HeadRadius));
            void Drag(Vector3 from, Vector3 to)
            {
                creator.PressAt(OnScreen(from));
                creator.Drag(OnScreen(to), new Vector2(60.0f, 0.0f));
                creator.Release();
            }
            Vector3 Middle(int apart, int up, int side) => Eyes.TurnTo(apart, up, side) * Vector3.forward;
            Quaternion stood = creator.RotationPivot.localRotation;
            foreach ((int side, int apart, int up) in new[] { (-1, 40, -40), (1, Eyes.Nearest, 60), (1, 6, 10) })
            {
                Drag(Middle(creator.Face.EyesApart, creator.Face.EyesUp, side), Middle(apart, up, side));
                Assert.AreEqual(apart, creator.Face.EyesApart, 1.0f, "the dragged eye is not where the mouse let it go");
                Assert.AreEqual(up, creator.Face.EyesUp, 1.0f);
                TheyAreAsTheFaceSays();
                Assert.AreEqual(0.0f, Quaternion.Angle(stood, creator.RotationPivot.localRotation), 0.01f, "moving an eye turned the body");
                yield return null;
            }

            // The knob: a quarter of the way round, and a hair off half way round, which it finds by itself.
            foreach ((float by, int turn) in new[] { (60.0f, 60), (118.0f, 180) })
            {
                Vector2 middle = OnScreen(Middle(creator.Face.EyesApart, creator.Face.EyesUp, 1));   // (the right one was held last: its outer end is on the left)
                Vector2 knob = placing.Turn.transform.position;
                creator.TakeAKnob(CharacterCreator.Knob.Turn, knob);
                creator.Drag(middle + (Vector2)(Quaternion.AngleAxis(-by, Vector3.forward) * (knob - middle)), Vector2.zero);
                creator.Release();
                Assert.AreEqual(turn, Mathf.Repeat(creator.Face.EyesTurn, 360.0f), 1.0f, "the eye did not go round with its knob");
                TheyAreAsTheFaceSays();
                yield return null;
            }

            float first = 1.0f;
            foreach (float scale in new[] { 1.5f, 2.0f, 0.4f })
            {
                Vector2 middle = OnScreen(Middle(creator.Face.EyesApart, creator.Face.EyesUp, 1)), knob = placing.Size.transform.position;
                creator.TakeAKnob(CharacterCreator.Knob.Size, knob);
                creator.Drag(middle + (knob - middle) * (scale / first), Vector2.zero);
                creator.Release();
                Assert.AreEqual(FacePart.StepsTo(scale), creator.Face.EyesSize, "the eyes are not as big as their knob was pulled");
                TheyAreAsTheFaceSays();
                first = scale;
                yield return null;
            }

            placing.Flip.onClick.Invoke();
            Assert.IsTrue(creator.Face.EyesFlipped);
            TheyAreAsTheFaceSays();
            yield return null;
            Assert.IsTrue(placing.Reset.IsInteractable());
            placing.Reset.onClick.Invoke();
            Assert.AreEqual((0, 0, 0, false, 0), (creator.Face.EyesApart, creator.Face.EyesUp, creator.Face.EyesTurn, creator.Face.EyesFlipped, creator.Face.EyesSize));
            Assert.AreEqual(Eyes.Slant, creator.Face.Eyes);
            TheyAreAsTheFaceSays();

            FaceLook left = creator.Face;
            Drag(Quaternion.AngleAxis(40.0f, Vector3.right) * Vector3.forward, Vector3.forward);
            Assert.AreEqual(left, creator.Face);
            Assert.Greater(Quaternion.Angle(stood, creator.RotationPivot.localRotation), 1.0f, "a drag beside the eyes no longer turns the body");

            creator.TurnToFront(1.0f);
            tabs.Show(CreatorTabs.Hair);
            yield return null;
            Drag(Middle(0, 0, 1), Middle(40, 0, 1));
            Assert.AreEqual(left, creator.Face, "an eye was dragged on the HAIR tab");
            Assert.IsFalse(placing.Box.isActiveAndEnabled);
        }
#endif
    }
}
