using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The cyclops's eyeball on a body (docs/SPECIES.md): it turns to where its player looks whichever way the body stands, another player's copy
    /// turns by what it is told alone, the veins stay as they are and lie on it in every pose, and it stops when the body dies.
    /// </summary>
    public sealed class CyclopsPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator Clear()
        {
            foreach (GameObject made in _made) Object.Destroy(made);
            _made.Clear();
            yield return null;
        }

        /// <summary>The colour of a cyclops's iris, half-way from its pupil to its rim.</summary>
        internal static Color32 IrisOf(GameObject body)
        {
            var iris = BodySurface.Head(body.transform).transform.Find(EyeBall.IrisName).GetComponent<MeshRenderer>();
            return ((Texture2D)iris.sharedMaterial.mainTexture).GetPixelBilinear(0.8f, 0.5f);
        }

#if UNITY_EDITOR
        private GameObject Player(string species)
        {
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            player.GetComponent<PlayerInputReader>().enabled = false;
            player.GetComponent<PlayerLocomotion>().enabled = false;
            _made.Add(player);
            player.AddComponent<PlayerGaze>();   // (the abilities are on the bodies that are played, not on this prefab)
            SpeciesBody.Wear(player, species);
            return player;
        }

        private static Transform Ball(GameObject player) => BodySurface.Head(player.transform).transform;

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0.0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        [UnityTest]
        public IEnumerator TheEyeballTurnsToWhereItIsToldThePlayerLooksAndTheBodyAndVeinsDoNot()
        {
            GameObject player = Player(Species.Cyclops);
            yield return null;
            Transform ball = Ball(player), bone = ball.parent;
            SkinnedMeshRenderer veins = SpeciesBody.On(player).Parts;
            Transform hold = veins.bones.First(b => b.name == "VeinHold");
            player.GetComponentInChildren<Animator>().enabled = false;   // it breathes, and nods as it does
            yield return null;
            Quaternion ahead = ball.localRotation, boneStood = bone.rotation, holdStood = hold.rotation;
            yield return Wait(0.2f);
            Assert.Less(Quaternion.Angle(ahead, ball.localRotation), 0.1f, "it looks about with nobody looking out of it");

            var gaze = player.GetComponent<PlayerGaze>();
            foreach (Vector3 look in new[] { Vector3.right, Vector3.back, new Vector3(-0.4f, 0.8f, 0.3f), new Vector3(0.6f, -0.05f, -0.6f) })
            {
                gaze.PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, look));
                yield return Wait(0.7f);
                Assert.Less(Vector3.Angle(ball.forward, look), 2.0f, $"told to look along {look}, it does not");
                Assert.Less(Quaternion.Angle(boneStood, bone.rotation), 0.1f, "the head's bone turned with it");
                Assert.Less(Quaternion.Angle(holdStood, hold.rotation), 0.1f, "the veins turned with it");
            }
        }

        /// <summary>Owner, 2026-12-16: "make the cyclops pupil defaulted to being centered looking straight forward, as it is now it feels like it is looking up a bit".</summary>
        [UnityTest]
        public IEnumerator InTheCreatorThePupilIsInTheMiddleOfTheEyeAsTheCameraSeesItFarOffAndCloseUp()
        {
            UnityEngine.SceneManagement.Scene title = default;
            CharacterCreator creator = null;
            yield return CreatorShots.Open((scene, opened, canvas) => (title, creator) = (scene, opened));
            creator.SetSpecies(Species.Cyclops);
            creator.TurnToFront(1.0f);
            for (int zoomed = 0; zoomed < 2; zoomed++)
            {
                for (int i = 0; i < 5; i++) yield return null;
                Transform ball = Ball(creator.gameObject);
                Vector3 seen = creator.Camera.transform.InverseTransformDirection(ball.forward), toEye = creator.Camera.transform.InverseTransformPoint(ball.position);
                Assert.Less(Vector3.Angle(Vector3.ProjectOnPlane(-seen, Vector3.right), Vector3.ProjectOnPlane(toEye, Vector3.right)), 1.5f,
                    $"the pupil is above or below the middle of the eye ({(zoomed == 0 ? "from where the creator opens" : "zoomed in")})");
                creator.ZoomAt(creator.Camera.WorldToScreenPoint(ball.position), true);
            }
            Transform turned = Ball(creator.gameObject);
            Vector3 ahead = turned.forward;
            var beside = new Vector2(Screen.width - 4.0f, Screen.height * 0.5f);
            creator.PressAt(beside);
            creator.Drag(beside, new Vector2(300.0f, 0.0f));
            creator.Release();
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Greater(Vector3.Angle(ahead, turned.forward), 20.0f, "the body turned and its eye went on staring at the camera");
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(title);
        }

        [UnityTest]
        public IEnumerator LookingStraightDownItStopsAboveTheVeins()
        {
            GameObject player = Player(Species.Cyclops);
            yield return null;
            Transform ball = Ball(player);
            SkinnedMeshRenderer veins = SpeciesBody.On(player).Parts;
            var posed = new Mesh();
            foreach (Vector3 look in new[] { new Vector3(0.1f, -1.0f, 0.2f), new Vector3(0.8f, -0.8f, 0.0f), new Vector3(0.1f, -0.8f, -0.8f) })
            {
                player.GetComponent<PlayerGaze>().PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, look));
                yield return Wait(0.7f);
                veins.BakeMesh(posed, true);   // where they are now: the neck moves as the body breathes
                Vector3[] points = posed.vertices.Select(p => veins.transform.position + veins.transform.rotation * p - ball.position).ToArray();
                float nearest = points.Min(p => Vector3.Angle(p, ball.forward)), highest = points.Max(p => p.y);
                Assert.AreEqual(FusedBodyShape.HeadRadius, points.First(p => p.y == highest).magnitude, 0.01f, "the veins do not lie on the ball");
                Assert.Greater(nearest, Iris.HalfAngle, $"looking along {look}, the iris is under the veins");
                Assert.Less(nearest, Iris.HalfAngle + 16.0f, $"looking along {look}, it stopped well short of the veins");
            }
            Object.Destroy(posed);
        }

        [UnityTest]
        public IEnumerator DeadItStaysAsItWas()
        {
            GameObject player = Player(Species.Cyclops);
            yield return null;
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.TakeDamage(vitals.Health + 1.0f);
            Quaternion was = Ball(player).localRotation;
            player.GetComponent<PlayerGaze>().PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, Vector3.back));
            yield return Wait(0.3f);
            Assert.Less(Quaternion.Angle(was, Ball(player).localRotation), 0.1f, "a dead cyclops looks round");
        }

        [UnityTest]
        public IEnumerator ThePlayersOwnGazeIsReadFromTheCameraAndToldWhileItMovesAndNowAndThenWhenItDoesNot()
        {
            GameObject player = Player(Species.Cyclops);
            var view = new GameObject("View").AddComponent<Camera>();
            _made.Add(view.gameObject);
            var camera = view.gameObject.AddComponent<ThirdPersonCamera>();
            camera.enabled = false;
            view.transform.SetPositionAndRotation(player.transform.position + new Vector3(5.0f, 2.2f, 0.9f), Quaternion.LookRotation(Vector3.left));
            var reader = player.GetComponent<PlayerInputReader>();
            reader.enabled = true;
            var gaze = player.GetComponent<PlayerGaze>();
            var told = new List<AbilityEvent>();
            gaze.Fired += told.Add;
            yield return Wait(0.7f);
            Assert.Less(Vector3.Angle(Ball(player).forward, Vector3.left), 5.0f, "the eye does not look where the camera does");
            Assert.That(told.Count, Is.InRange(1, 3), "a still gaze is told over and over");
            Assert.Less(Vector3.Angle(told[0].Direction, Vector3.left), 5.0f);

            reader.enabled = false;
            told.Clear();
            gaze.Look(gaze.Direction, PlayerGaze.AgainSeconds);
            Assert.AreEqual(1, told.Count, "someone who has just come near is never told");
            for (int i = 0; i < 60; i++) gaze.Look(Quaternion.Euler(0.0f, i * 3.0f, 0.0f) * Vector3.left, 1.0f / 60.0f);
            Assert.That(told.Count, Is.InRange(8, 12), "a second of turning");
        }

        [UnityTest]
        public IEnumerator ABodyWithNoEyeballTellsNothing()
        {
            GameObject player = Player(Species.Human);
            var view = new GameObject("View").AddComponent<Camera>();
            _made.Add(view.gameObject);
            var camera = view.gameObject.AddComponent<ThirdPersonCamera>();
            camera.enabled = false;
            var reader = player.GetComponent<PlayerInputReader>();
            reader.enabled = true;
            int told = 0;
            player.GetComponent<PlayerGaze>().Fired += evt => told++;
            yield return Wait(0.3f);
            Assert.AreEqual(0, told);
            Assert.IsNull(EyeBall.On(player));
        }

        [UnityTest]
        public IEnumerator EachEyeballHasTheIrisItsPlayerColoured()
        {
            GameObject first = Player(Species.Cyclops), second = Player(Species.Cyclops);
            yield return null;
            Assert.Greater(IrisOf(first).b, IrisOf(first).r * 2, "it is not blue to begin with");
            FaceParts.Wear(first, new FaceLook { Iris = Color.red });
            FaceParts.Wear(second, FaceLook.None);
            Assert.Greater(IrisOf(first).r, 100);
            Assert.AreEqual(0, IrisOf(first).b, "the iris is not in the colour it was given");
            Assert.Greater(IrisOf(second).b, IrisOf(second).r * 2, "one cyclops's colour changed another's");
        }

        [UnityTest]
        public IEnumerator BecomingSomethingElseGivesTheHeadBackLookingAhead()
        {
            GameObject player = Player(Species.Cyclops);
            Assert.IsNotNull(EyeBall.On(player));
            player.GetComponent<PlayerGaze>().PlayRemote(new AbilityEvent(PlayerGaze.Looked, player.transform.position, Vector3.right));
            yield return Wait(0.3f);
            SpeciesBody.Wear(player, Species.Lizard);
            yield return Wait(0.2f);
            Assert.IsNull(EyeBall.On(player));
            Assert.IsNull(Ball(player).Find(EyeBall.IrisName), "its iris is still on the head");
            Assert.Less(Quaternion.Angle(Quaternion.identity, Ball(player).localRotation), 0.1f, "the head was left turned");
            SpeciesBody.Wear(player, Species.Cyclops);
            yield return Wait(0.4f);
            Assert.IsNotNull(Ball(player).Find(EyeBall.IrisName));
            Assert.Less(Vector3.Angle(Ball(player).forward, Vector3.right), 5.0f, "a cyclops again, it looks nowhere");
        }
#endif
    }
}
