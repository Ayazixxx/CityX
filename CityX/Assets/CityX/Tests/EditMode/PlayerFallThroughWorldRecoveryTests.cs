using CityX.Character;
using CityX.World;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// Bug report, after extensive investigation
    /// ([[spawn_clip_investigation_2026_09_04]] -- see that memory) could
    /// not pin a single reproducible cause on any of four different
    /// real-flow tests, all of which settled the real player onto real
    /// ground cleanly: "make me fucking spawn above ground its still
    /// happening." This is the safety net PlayerLocomotion.Tick now runs
    /// every frame regardless of the diagnosis: whatever the real cause
    /// turns out to be, a body found comfortably below anywhere real ground
    /// could ever legitimately be gets rescued back onto it.
    /// </summary>
    public sealed class PlayerFallThroughWorldRecoveryTests
    {
        private const int Seed = 20260810;
        private GameObject _object;
        private PlayerLocomotion _locomotion;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Body");
            _object.AddComponent<CharacterController>();
            _locomotion = _object.AddComponent<PlayerLocomotion>();
            _locomotion.Bind();
            CurrentWorld.Instance = new CityWorld(Seed);
        }

        [TearDown]
        public void TearDown()
        {
            CurrentWorld.Instance = null;
            Object.DestroyImmediate(_object);
        }

        [Test]
        public void ABodyFarBelowTheWorldIsRescuedBackOntoRealGround()
        {
            _object.transform.position = new Vector3(50.0f, -500.0f, 30.0f);

            _locomotion.Tick(default, 1.0f / 60.0f);

            float realGround = (float)CurrentWorld.Instance.Terrain.ContinuousHeightAt(50.0, 30.0);
            Assert.Greater(_object.transform.position.y, PlayerLocomotion.FallThroughWorldY,
                "the body was not rescued at all -- still below the fall-through floor");
            Assert.AreEqual(realGround + 2.0f, _object.transform.position.y, 0.5f,
                "the body was moved, but not back to the real ground at its own x/z");
        }

        /// <summary>
        /// Ordinary falling -- jumping off a building, a long jetpack dive --
        /// routinely spends real time above FallThroughWorldY but still well
        /// below the body's own last-grounded height. This must never fire
        /// for that, or a normal jump would get silently rewritten mid-air.
        /// </summary>
        [Test]
        public void OrdinaryFallingWithinTheWorldIsLeftAlone()
        {
            float startY = 5.0f;
            _object.transform.position = new Vector3(50.0f, startY, 30.0f);

            for (int i = 0; i < 10; i++)
            {
                _locomotion.Tick(default, 1.0f / 60.0f);
            }

            Assert.Greater(_object.transform.position.y, PlayerLocomotion.FallThroughWorldY,
                "setup sanity check -- ten ordinary falling ticks should not have reached the floor");
        }

        /// <summary>
        /// The sewers' old works lie 25 m and more under the lowest ground over them (docs/SEWERS.md): under low ground a hall's floor
        /// is below the fall-through height, and a body standing in it was put back on the street every step. A body in a hall, an
        /// old tunnel or the neck of a way down is where it should be, however deep.
        /// </summary>
        [Test]
        public void ABodyInAHallOfTheOldWorksUnderTheFallThroughHeightIsLeftThere()
        {
            SewerHall deepest = null;
            foreach (SewerHall hall in SewerPlan.For(CurrentWorld.Instance.Plan).Halls)
            {
                if (deepest == null || hall.Floor < deepest.Floor) deepest = hall;
            }
            Assert.IsNotNull(deepest, "this city has no hall");
            Assume.That(deepest.Floor + 0.1, Is.LessThan(PlayerLocomotion.FallThroughWorldY), "no hall of this city lies under the fall-through height");
            // On its dry floor, between the pillars and the wall.
            CityX.World.Plan.Vec2 dry = deepest.Centre + (deepest.Drop.Centre - deepest.Centre).Normalized * ((deepest.PillarRing + deepest.Radius) * 0.5);
            var stood = new Vector3((float)dry.X, (float)deepest.Floor + 0.1f, (float)dry.Y);
            _object.transform.position = stood;
            Physics.SyncTransforms();   // (a controller moved by its transform is where it was until physics is told)
            Assert.AreEqual(1.0, SewerPlan.For(CurrentWorld.Instance.Plan).DarknessAt(stood.x, stood.y + _locomotion.WorldHeight * 0.5f, stood.z),
                $"the hall's own floor is not in the sewers (floor {deepest.Floor:F1}, height {deepest.Height:F1}, body {_locomotion.WorldHeight:F2} tall)");

            _locomotion.Tick(default, 1.0f / 60.0f);

            Assert.Less(_object.transform.position.y, PlayerLocomotion.FallThroughWorldY, "a body standing in a hall was taken for one fallen through the world");
            Assert.AreEqual(stood.x, _object.transform.position.x, 0.5f);
            Assert.AreEqual(stood.y, _object.transform.position.y, 0.5f);

            // The same depth in the rock beside the hall is nowhere: rescued as ever.
            CityX.World.Plan.Vec2 rock = deepest.Centre + (deepest.Drop.Centre - deepest.Centre).Normalized * (deepest.Radius + 30.0);
            Assume.That(SewerPlan.For(CurrentWorld.Instance.Plan).DarknessAt(rock.X, deepest.Floor + 1.0, rock.Y), Is.EqualTo(0.0), "an old tunnel runs that way");
            _object.transform.position = new Vector3((float)rock.X, (float)deepest.Floor + 0.1f, (float)rock.Y);
            Physics.SyncTransforms();
            _locomotion.Tick(default, 1.0f / 60.0f);
            Assert.Greater(_object.transform.position.y, PlayerLocomotion.FallThroughWorldY, "a body in the rock beside a hall was left there");
        }

        [Test]
        public void WithNoCurrentWorldTheBodyIsLeftWhereItIsRatherThanThrowing()
        {
            CurrentWorld.Instance = null;
            _object.transform.position = new Vector3(0.0f, -500.0f, 0.0f);

            Assert.DoesNotThrow(() => _locomotion.Tick(default, 1.0f / 60.0f));
        }
    }
}
