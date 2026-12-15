using System.Collections;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A STATION'S LIFT IS RIDDEN (World.LiftPlan.ForStation, View.LiftView; docs/LAYERED_CITY_PLAN.md, "A station's lifts"): the game's own
    /// player, in the game's scene, walks by the keyboard from the strip under a platform into the lift, is carried up, walks out
    /// over the gangway onto the platform, and goes back down the same way. Its shut doors are a wall; its shaft, cabin and doors are all there.
    /// </summary>
    public sealed class StationLiftPlayTests : ScenePlayerFixture
    {
        private LiftPlan _lift;

        protected override void AfterTheScene()
        {
            Lifts.Shared.Clear();
        }

#if UNITY_EDITOR
        /// <summary>A point of the lift's own frame (x along its door wall, z on away from the platform) at a height.</summary>
        private Vector3 At(float x, float z, float y)
        {
            _lift.LocalToWorld(x, z, out double wx, out double wz);
            return new Vector3((float)wx, y, (float)wz);
        }

        /// <summary>Where the body is in the lift's frame.</summary>
        private Vector2 InLift()
        {
            _lift.WorldToLocal(Player.transform.position.x, Player.transform.position.z, out double x, out double z);
            return new Vector2((float)x, (float)z);
        }

        /// <summary>Walks (W held, the camera turned that way) toward or away from the shaft until <paramref name="there"/> or so many frames.</summary>
        private IEnumerator Walk(bool intoTheShaft, System.Func<bool> there, int frames)
        {
            Vector3 way = At(0.0f, intoTheShaft ? 1.0f : -1.0f, 0.0f) - At(0.0f, 0.0f, 0.0f);
            Press(Keys.wKey);
            for (int f = 0; f < frames && !there(); f++)
            {
                // (Toward the middle of the doorway, so a body set down a little to one side still goes through it.)
                Vector2 at = InLift();
                Vector3 aim = intoTheShaft ? At(0.0f, Mathf.Max(at.y + 1.5f, 0.0f), 0.0f) - Player.transform.position : way;
                LookAlong(aim);
                yield return Frames(1);
            }
            Release(Keys.wKey);
            yield return Frames(10);
        }

        private IEnumerator Until(System.Func<bool> done, int frames)
        {
            for (int f = 0; f < frames && !done(); f++)
            {
                yield return Frames(1);
            }
        }
#endif

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheGamesPlayerRidesAStationsLiftUpToThePlatformAndBackDown()
        {
#if UNITY_EDITOR
            yield return LoadThePlayersScene();
            Lifts.Shared.Clear();
            PlanWorld plan = City.World.Plan;
            MonorailNetwork monorail = MonorailPlan.For(plan);
            // A station of an ordinary height, not at an end of the line, with a lift.
            MonorailStation station = null;
            int side = 0;
            foreach (MonorailStation candidate in monorail.Stations)
            {
                for (int s = 0; s < 2; s++)
                {
                    if (!candidate.End && LiftPlan.ForStation(plan, candidate.Id, s) != null && (station == null || candidate.Top - candidate.Ground < station.Top - station.Ground))
                    {
                        station = candidate;
                        side = s;
                    }
                }
            }
            Assert.IsNotNull(station, "no station between the line's ends has a lift");
            _lift = LiftPlan.ForStation(plan, station.Id, side);
            float street = _lift.FloorY(0), platform = _lift.FloorY(1), front = -(float)StationShape.LiftOuterHalfLong;
            City.StreamAround(At(0.0f, 0.0f, street), 900);
            yield return null;
            yield return null;
            LiftView lifts = LiftView.Of(City);
            lifts.LookForStations(At(0.0f, 0.0f, street));
            var interactor = City.GetComponent<LiftInteractor>();
            Assert.IsNotNull(interactor, "the city has nothing to press a lift's buttons with");
            LiftCabin cabin = lifts.CabinOf(_lift.Id);
            Assert.IsNotNull(cabin, "a station near the viewer has no lift cabin");
            Assert.AreEqual(street, cabin.transform.position.y, 0.01f, "the cabin does not wait at the street");
            int doors = 0;
            foreach (LiftDoors pair in Object.FindObjectsByType<LiftDoors>(FindObjectsSortMode.None))
            {
                doors += pair.Lift == _lift ? 1 : 0;
            }
            Assert.AreEqual(3, doors, "the lift's pairs of doors: the street's landing, the platform's, the cabin's own");

            // On the apron before the doorway at the street: on its feet; the shut doors are a wall.
            Put(At(0.0f, front - 1.1f, street + 0.3f));
            Player.transform.rotation = Quaternion.LookRotation(At(0.0f, 1.0f, 0.0f) - At(0.0f, 0.0f, 0.0f), Vector3.up);
            yield return Frames(40);
            Assert.IsTrue(Locomotion.IsGrounded, "setup: the body is not on its feet before the lift");
            StationShape shape = monorail.ShapeOf(plan, station.Id);
            float foot = (float)System.Math.Min(shape.LiftApronFoot[side][0], shape.LiftApronFoot[side][1]);
            Assert.That(Player.transform.position.y, Is.InRange(foot - 0.1f, street + 0.1f), "on the apron before the doorway the body is not between its foot and the lift's floor");
            yield return Walk(true, () => false, 60);
            Assert.Less(InLift().y, front + 0.05f, "the body walked through the lift's shut doors");

            // Called: the doors open; in through them; the panel sends it up, the body with it.
            Assert.IsTrue(LiftInteractor.TryFind(City.World, Player.transform.position, Player.transform.position + Vector3.up * 2.2f,
                (LiftInteractor.InWorld(_lift, _lift.CallButton(0)) - Player.transform.position - Vector3.up * 2.2f).normalized, out LiftPlan found, out int at, out LiftSpot spot,
                out Vector3 button), "before the doorway, looking at the call button finds nothing");
            Assert.AreSame(_lift, found);
            interactor.Press(found, at, spot, button);
            Assert.IsTrue(interactor.LastWorked, "the call button did nothing");
            yield return Until(() => Lifts.Shared.DoorOpen(_lift, 0, Time.time) > 0.99f, 200);
            Assert.Greater(Lifts.Shared.DoorOpen(_lift, 0, Time.time), 0.99f, "the doors never opened");
            yield return Walk(true, () => InLift().y > -0.2f, 240);
            Assert.IsTrue(_lift.IsRiding(0, Player.transform.position), $"the body did not walk into the cabin: it is at {InLift()} of the lift");
            interactor.Press(_lift, 0, LiftSpot.Panel, LiftInteractor.InWorld(_lift, _lift.Panel(0)));
            Assert.IsTrue(interactor.LastWorked, "the panel did nothing");
            int limp = 0;
            yield return Until(() =>
            {
                limp += IsLimp ? 1 : 0;
                return Lifts.Shared.FloorOf(_lift) == 1 && Lifts.Shared.DoorOpen(_lift, 1, Time.time) > 0.99f;
            }, 600);
            Assert.AreEqual(1, Lifts.Shared.FloorOf(_lift), "the cabin never went up");
            Assert.AreEqual(platform, cabin.transform.position.y, 0.01f, "the cabin is not shown at the platform");
            Assert.IsTrue(_lift.IsRiding(1, Player.transform.position), $"the body was not carried up with the cabin: it is at {Player.transform.position}, the platform at {platform:F1}");
            Assert.AreEqual(0, limp, "frames the rider lay limp");

            // Out onto the platform.
            yield return Walk(false, () => InLift().y < front - 2.5f, 300);
            Assert.Less(InLift().y, front - 2.5f, $"the body did not walk out of the cabin onto the platform: it is at {InLift()} of the lift");
            Assert.AreEqual(platform, Player.transform.position.y, 0.25f, "out of the lift's doorway the body is not on the platform");
            Assert.IsTrue(Locomotion.IsGrounded);

            // And back: called again at the platform (its doors have shut or not), in, down, out onto the strip.
            yield return Until(() => Lifts.Shared.PhaseOf(_lift) == LiftPhase.Shut, 600);
            interactor.Press(_lift, 1, LiftSpot.CallButton, LiftInteractor.InWorld(_lift, _lift.CallButton(1)));
            Assert.IsTrue(interactor.LastWorked, "the call button on the platform did nothing");
            yield return Until(() => Lifts.Shared.DoorOpen(_lift, 1, Time.time) > 0.99f, 200);
            yield return Walk(true, () => InLift().y > -0.2f, 300);
            Assert.IsTrue(_lift.IsRiding(1, Player.transform.position), $"the body did not walk back into the cabin: it is at {InLift()} of the lift");
            interactor.Press(_lift, 1, LiftSpot.Panel, LiftInteractor.InWorld(_lift, _lift.Panel(1)));
            Assert.IsTrue(interactor.LastWorked, "the panel did nothing at the platform");
            yield return Until(() => Lifts.Shared.FloorOf(_lift) == 0 && Lifts.Shared.DoorOpen(_lift, 0, Time.time) > 0.99f, 600);
            Assert.IsTrue(_lift.IsRiding(0, Player.transform.position), "the body was not carried down with the cabin");
            yield return Walk(false, () => InLift().y < front - 1.0f, 300);
            Assert.Less(InLift().y, front - 1.0f, "the body did not walk out of the cabin at the street");
            Assert.AreEqual(street, Player.transform.position.y, 0.3f, "out of the lift at the street the body is not on the ground");
            Assert.IsFalse(IsLimp);
#else
            yield break;
#endif
        }
    }
}
