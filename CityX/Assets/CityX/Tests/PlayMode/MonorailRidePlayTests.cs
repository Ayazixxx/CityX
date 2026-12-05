using System.Collections;
using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE GAME'S OWN PLAYER RIDING A TRAIN AT ITS FULL SPEED (MonorailTrains, PlayerLocomotion.CarriedBy; docs/LAYERED_CITY_PLAN.md), by
    /// the keyboard, in the game's scene. Owner, 2026-12-04: "my body kind of spazzing out a bit when standing inside the monorail while
    /// moving", "if you are walking on top of it and you step inbetween the cars it ragdolls you as if the monorail hit you", "jumping
    /// and vaulting while inside the train causes glitches".
    /// </summary>
    public sealed class MonorailRidePlayTests : InputTestFixture
    {
        private const string ScenePath = "Assets/CityX/Scenes/CityMassing.unity";
        private const float Frame = 1.0f / 60.0f;

        private Scene _scene;
        private Keyboard _keyboard;
        private GameObject _player;
        private PlayerLocomotion _locomotion;
        private CharacterController _controller;
        private Ragdoll _ragdoll;
        private ThirdPersonCamera _camera;
        private MonorailTrains _trains;
        private MonorailTimetable _timetable;
        private Transform[] _cars;
        private double _clock;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            SignalClock.Shared = null;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }

#if UNITY_EDITOR
        /// <summary>The game's scene, its player stood in the second car of a train at a station; then the train is run up to its full speed.</summary>
        private IEnumerator RideAtFullSpeed()
        {
            LogAssert.ignoreFailingMessages = true;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            yield return null;
            _scene = SceneManager.GetSceneByPath(ScenePath);
            PlayerInputReader input = null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (input == null) input = root.GetComponentInChildren<PlayerInputReader>(true);
            }
            Assert.IsNotNull(input, "the scene has no player");
            _player = input.gameObject;
            _locomotion = _player.GetComponent<PlayerLocomotion>();
            _controller = _player.GetComponent<CharacterController>();
            _ragdoll = _player.GetComponent<Ragdoll>();
            var vitals = _player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            vitals.InfiniteStamina = true;
            for (int i = 0; i < 600 && !_locomotion.IsGrounded; i++) yield return null;
            Time.captureFramerate = 60;

            var streamer = Object.FindFirstObjectByType<CityStreamer>();
            _trains = streamer.GetComponent<MonorailTrains>();
            _camera = Object.FindFirstObjectByType<ThirdPersonCamera>();
            MonorailNetwork monorail = MonorailPlan.For(streamer.World.Plan);
            MonorailLine line = monorail.Lines[0];
            _timetable = MonorailTimetable.For(monorail, 0);
            int stop = line.Stations.Count / 2;
            MonorailStation station = monorail.Stations[line.Stations[stop]];
            _clock = -1.0;
            for (double t = 0.0; t < _timetable.Cycle && _clock < 0.0; t += 0.5)
            {
                TrainState at = _timetable.At(0, t);
                if (at.Stop == stop && at.Direction > 0 && at.Doors > 0.999) _clock = t;
            }
            Assert.GreaterOrEqual(_clock, 0.0, "the first train never stands at the middle station");
            SignalClock.Shared = () => _clock;
            var middle = new Vector3((float)station.P.X, (float)station.Top + 3.0f, (float)station.P.Y);
            streamer.StreamAround(middle, 900);
            Put(middle);
            yield return null;
            yield return null;
            _cars = _trains.CarsOf(0, 0);
            Assert.IsNotNull(_cars, "no train at the station");
            Stand(_cars[1], new Vector3(0.0f, MonorailCarKit.Floor + 0.05f, 0.5f));
            yield return Frames(30);
            Assert.AreSame(_cars[1], _trains.Ridden, "setup: the body in the car at the station is not riding it");
            for (int i = 0; i < 3000 && _timetable.At(0, _clock).Speed < MonorailTimetable.Cruise - 0.5; i++)
            {
                yield return Frames(1);
            }
            Assert.Greater(_timetable.At(0, _clock).Speed, MonorailTimetable.Cruise - 0.5, "setup: the train never got up to speed");
            Assert.AreSame(_cars[1], _trains.Ridden, "the rider was left behind as the train set off");
        }

        private void Put(Vector3 at)
        {
            _controller.enabled = false;
            _player.transform.position = at;
            _controller.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>Stands the body at a spot of a car's own frame, facing along the train, the camera behind it.</summary>
        private void Stand(Transform car, Vector3 local)
        {
            Put(car.TransformPoint(local));
            _player.transform.rotation = car.rotation;
            FaceAlong(car);
        }

        /// <summary>W is forward for the camera: the camera is kept looking along the car, so W goes along the train round a bend too.</summary>
        private void FaceAlong(Transform car)
        {
            if (_camera != null) _camera.Yaw = car.eulerAngles.y;
        }

        private IEnumerator Frames(int frames, System.Action each = null)
        {
            for (int f = 0; f < frames; f++)
            {
                _clock += Frame;
                yield return null;
                each?.Invoke();
            }
        }

        private Vector3 InCar(Transform car) => car.InverseTransformPoint(_player.transform.position);
#endif

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator InACarAtFullSpeedTheBodyStandsStillJumpsOnTheSpotAndIsNeverHit()
        {
#if UNITY_EDITOR
            yield return RideAtFullSpeed();
            Transform car = _cars[1];
            Animator body = _player.GetComponentInChildren<Animator>();
            Transform leftFoot = body.GetBoneTransform(HumanBodyBones.LeftFoot), rightFoot = body.GetBoneTransform(HumanBodyBones.RightFoot);
            int hits = _trains.Hits;

            // Standing: the car's 17 m/s is no sprint of the body's. Its feet stay where they are in the car and it does not lean.
            yield return Frames(30);
            Vector3 left = default, right = default;
            float most = 0.0f, lean = 0.0f;
            int frame = 0;
            yield return Frames(180, () =>
            {
                Vector3 l = car.InverseTransformPoint(leftFoot.position), r = car.InverseTransformPoint(rightFoot.position);
                if (frame++ > 0) most = Mathf.Max(most, Mathf.Max((l - left).magnitude, (r - right).magnitude));
                left = l;
                right = r;
                lean = Mathf.Max(lean, Mathf.Abs(_locomotion.LeanDegrees));
            });
            Assert.Less(most, 0.01f, "a foot of a body standing still in a car at speed moved in a frame, metres (it took the car's speed for its own)");
            Assert.Less(lean, 1.0f, "a body standing still in a car at speed leans as if it were sprinting, degrees");

            // Jumping on the spot: it comes down where it went up, on its feet.
            Vector3 from = InCar(car);
            int limp = 0;
            for (int jump = 0; jump < 3; jump++)
            {
                Press(_keyboard.spaceKey);
                yield return Frames(3);
                Release(_keyboard.spaceKey);
                yield return Frames(70, () => limp += _ragdoll != null && _ragdoll.IsLimp ? 1 : 0);
            }
            Assert.IsTrue(_locomotion.IsGrounded, "the body never came down from a jump in the car");
            Vector3 to = InCar(car);
            Assert.Less(new Vector2(to.x - from.x, to.z - from.z).magnitude, 0.5f, $"three jumps on the spot in a car at speed moved the body from {from} to {to} in the car");

            // Jumping into the end wall and into the side wall, walking at them the while: still in the car, on its feet, not hit.
            Press(_keyboard.wKey);
            for (int jump = 0; jump < 5; jump++)
            {
                FaceAlong(car);
                yield return Frames(5);
                Press(_keyboard.spaceKey);
                yield return Frames(3);
                Release(_keyboard.spaceKey);
                yield return Frames(45, () => limp += _ragdoll != null && _ragdoll.IsLimp ? 1 : 0);
            }
            Release(_keyboard.wKey);
            yield return Frames(2);
            Assert.Greater(InCar(car).z, MonorailCarKit.HalfLength - 2.0f, "setup: the body never walked to the end wall");
            Stand(car, new Vector3(0.0f, MonorailCarKit.Floor + 0.05f, 0.5f));
            yield return Frames(10);
            Press(_keyboard.dKey);
            for (int jump = 0; jump < 5; jump++)
            {
                FaceAlong(car);
                yield return Frames(5);
                Press(_keyboard.spaceKey);
                yield return Frames(3);
                Release(_keyboard.spaceKey);
                yield return Frames(45, () => limp += _ragdoll != null && _ragdoll.IsLimp ? 1 : 0);
            }
            Release(_keyboard.dKey);
            yield return Frames(60);

            Assert.AreEqual(hits, _trains.Hits, "the train hit a body that was riding in it");
            Assert.AreEqual(0, limp, "frames the body lay limp in the car");
            Assert.AreSame(car, _trains.Ridden, "the body jumping about in its car is no longer riding it");
            Vector3 end = InCar(car);
            Assert.Less(Mathf.Abs(end.x), MonorailCarKit.HalfWidth, $"the body left the car through its side: {end}");
            Assert.Less(Mathf.Abs(end.z), MonorailCarKit.HalfLength, $"the body left the car through its end: {end}");
#else
            yield break;
#endif
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ARunAlongTheRoofsAtFullSpeedGoesFromCarToCarOverTheJointAndIsNeverHit()
        {
#if UNITY_EDITOR
            yield return RideAtFullSpeed();
            int hits = _trains.Hits;
            Stand(_cars[1], new Vector3(0.0f, MonorailCarKit.RoofTop + 0.1f, MonorailCarKit.HalfLength - 4.0f));
            yield return Frames(40);
            Assert.AreSame(_cars[1], _trains.Ridden, "setup: the body on the roof is not riding");
            Assert.IsTrue(_locomotion.IsGrounded, "a body standing on the roof of a car at speed is not on the ground");
            float stood = InCar(_cars[1]).y;

            // Runs on along the train: off the second car's roof, over the joint, onto the third's.
            Press(_keyboard.wKey);
            yield return Frames(1);
            Press(_keyboard.leftShiftKey);
            int limp = 0, inTheAir = 0, lost = 0;
            float lowest = float.MaxValue;
            for (int f = 0; f < 240 && (_trains.Ridden != _cars[2] || InCar(_cars[2]).z < -MonorailCarKit.HalfLength + 3.0f); f++)
            {
                FaceAlong(_trains.Ridden != null ? _trains.Ridden : _cars[1]);
                yield return Frames(1);
                limp += _ragdoll != null && _ragdoll.IsLimp ? 1 : 0;
                inTheAir += _locomotion.IsGrounded ? 0 : 1;
                lost += _trains.Ridden == null ? 1 : 0;
                Transform under = _trains.Ridden != null ? _trains.Ridden : _cars[1];
                lowest = Mathf.Min(lowest, InCar(under).y);
            }
            Release(_keyboard.leftShiftKey);
            yield return Frames(1);
            Release(_keyboard.wKey);
            yield return Frames(30);

            Assert.AreEqual(hits, _trains.Hits, "the train hit a body running along its roofs");
            Assert.AreEqual(0, limp, "frames the runner lay limp");
            Assert.AreEqual(0, lost, "frames the runner was not riding the train it ran along");
            Assert.AreSame(_cars[2], _trains.Ridden, $"the run did not come onto the next car's roof: the body is at {InCar(_cars[2])} of it");
            Assert.Greater(lowest, stood - 0.08f, "the runner dropped into the gap between two cars, metres under the roofs");
            Assert.Less(inTheAir, 6, "frames the runner was off the roofs under its feet (a body that is carried must still stand on what carries it)");
#else
            yield break;
#endif
        }
    }
}
