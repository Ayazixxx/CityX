using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.View;
using CityX.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The lifts in the running game (LiftView, LiftInteractor; docs/BUILDING_TYPES.md "Elevators"): a live one comes when called, opens,
    /// and carries the body standing in it to the storey picked; a dead one's doors are forced onto a shaft that goes all the way down,
    /// with a ladder up it.
    /// </summary>
    public sealed class LiftPlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private CityWorld _worldBefore;

        [SetUp]
        public void SetUp()
        {
            _worldBefore = CurrentWorld.Instance;
            PowerGrid.Reset();
            Lifts.Shared.Clear();
            SignalClock.Shared = null;   // (a test may have given the song a clock of its own)
        }

        [UnityTearDown]
        public IEnumerator DestroyWhatWasMade()
        {
            foreach (GameObject made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            LocalPlayerBody.Claim(null);
            PowerGrid.Reset();
            Lifts.Shared.Clear();
            CurrentWorld.Instance = _worldBefore;
            yield return null;
        }

        private CityStreamer Streamer(out Transform viewer)
        {
            var go = new GameObject("Streamer");
            _made.Add(go);
            go.SetActive(false);
            var streamer = go.AddComponent<CityStreamer>();
            streamer.WorldSeed = CitySeed.Default;
            streamer.RadiusChunks = 2;
            streamer.GeneratorThreads = 0;
            streamer.SpawnPreStreamBudget = 0;
            var eye = new GameObject("Viewer");
            _made.Add(eye);
            viewer = eye.transform;
            streamer.Viewer = viewer;
            go.SetActive(true);
            return streamer;
        }

        private static LiftPlan ALift(CityWorld world, int leastFloors)
        {
            foreach (BuildingSite candidate in TestSites.NearSpawn(world, 40))
            {
                LiftPlan lift = LiftPlan.For(candidate);
                if (lift != null && lift.Floors >= leastFloors && lift.Floors <= 14 && !PowerGrid.HasPowerFromTheStart(candidate))
                {
                    return lift;
                }
            }
            Assert.Fail("no block of flats with a lift near the spawn");
            return null;
        }

        private static Vector3 InWorld(LiftPlan lift, Vector2 local, float y)
        {
            lift.Site.LocalToWorld(local.x, local.y, out double x, out double z);
            return new Vector3((float)x, y, (float)z);
        }

        /// <summary>On a landing, <paramref name="outside"/> metres out of the shaft from its door wall, before the middle of the doorway.</summary>
        private static Vector3 BeforeTheDoors(LiftPlan lift, int floor, float outside, float above)
        {
            return InWorld(lift, lift.OnDoorWall((lift.DoorFrom + lift.DoorTo) * 0.5f, outside), lift.FloorY(floor) + above);
        }

        private static LiftDoors LandingDoors(LiftPlan lift, int floor)
        {
            foreach (LiftDoors doors in Object.FindObjectsByType<LiftDoors>(FindObjectsSortMode.None))
            {
                if (doors.Lift == lift && doors.Floor == floor) return doors;
            }
            return null;
        }

        /// <summary>This machine's player, as far as a lift knows one: a controller standing at a place.</summary>
        private GameObject Body(Vector3 at)
        {
            var body = new GameObject("Body");
            _made.Add(body);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 2.6f;
            controller.radius = 0.3f;
            controller.center = Vector3.up * 1.3f;
            body.transform.position = at;
            LocalPlayerBody.Claim(body);
            return body;
        }

        /// <summary>The city round a storey of a building whose lift has power, and the lift standing open there.</summary>
        private IEnumerator OpenAt(CityStreamer streamer, Transform viewer, LiftPlan lift, int floor)
        {
            CurrentWorld.Instance = streamer.World;
            PowerGrid.Restore(lift.Site.Id);
            viewer.position = BeforeTheDoors(lift, floor, 1.5f, 1.5f);
            streamer.StreamAround(viewer.position, int.MaxValue);
            StoreyDetailStreamer.Of(streamer).BuildAround(viewer.position);
            Lifts.Shared.Do(lift, floor, LiftAsk.Call, Time.time);
            yield return Until(() => Lifts.Shared.FloorOf(lift) == floor && Lifts.Shared.PhaseOf(lift) == LiftPhase.Open, 40.0f);
            Assert.AreEqual(LiftPhase.Open, Lifts.Shared.PhaseOf(lift), "setup: the lift did not come and open");
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float until = Time.time + seconds; Time.time < until && !done();)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ALiveLiftComesWhenCalledAndCarriesWhoeverStandsInIt()
        {
            CityStreamer streamer = Streamer(out Transform viewer);
            CityWorld world = streamer.World;
            CurrentWorld.Instance = world;
            LiftPlan lift = ALift(world, 6);
            PowerGrid.Restore(lift.Site.Id);
            int top = lift.Floors - 1;

            viewer.position = BeforeTheDoors(lift, 1, 1.5f, 1.5f);
            streamer.StreamAround(viewer.position, int.MaxValue);
            StoreyDetailStreamer.Of(streamer).BuildAround(viewer.position);
            Physics.SyncTransforms();
            LiftView lifts = LiftView.Of(streamer);
            LiftCabin cabin = lifts.CabinOf(lift.Site.Id);
            Assert.IsNotNull(cabin, "a building with its storeys built has no lift cabin");
            Assert.AreEqual(lift.FloorY(top), cabin.transform.position.y, 0.01f, "the cabin of a lift that was dead is not at the top");
            LiftDoors landing = LandingDoors(lift, 1);
            Assert.IsNotNull(landing, "the first floor's landing has no lift doors");

            // Shut doors stop a ray; and the call button is found from in front of them.
            Vector3 eye = BeforeTheDoors(lift, 1, 1.5f, 1.3f);
            Vector3 into = (BeforeTheDoors(lift, 1, -1.0f, 1.3f) - eye).normalized;
            Assert.IsTrue(Physics.Raycast(eye, into, out RaycastHit hit, 2.0f, ~0, QueryTriggerInteraction.Ignore), "nothing in the lift's doorway");
            Assert.That(hit.distance, Is.EqualTo(1.5f).Within(0.1f), "the landing's shut doors are not in its doorway");
            Vector3 feet = BeforeTheDoors(lift, 1, 1.2f, 0.05f);
            Vector3 button = LiftInteractor.InWorld(lift, lift.CallButton(1));
            Vector3 head = feet + Vector3.up * 2.2f;
            Assert.IsTrue(LiftInteractor.TryFind(world, feet, head, (button - head).normalized, out LiftPlan found, out int floor, out LiftSpot spot, out Vector3 at));
            Assert.AreSame(lift, found);
            Assert.AreEqual(1, floor);
            Assert.AreEqual(LiftSpot.CallButton, spot);

            var interactor = streamer.GetComponent<LiftInteractor>();
            Assert.IsNotNull(interactor, "the city has nothing to press a lift's buttons with");
            interactor.Press(lift, 1, LiftSpot.CallButton, at);
            Assert.IsTrue(interactor.LastWorked, "the call button of a lift with power did nothing");
            yield return Until(() => Lifts.Shared.FloorOf(lift) == 1 && Lifts.Shared.PhaseOf(lift) == LiftPhase.Open, 40.0f);
            Assert.AreEqual(LiftPhase.Open, Lifts.Shared.PhaseOf(lift), "the lift did not come and open");
            yield return null;
            Physics.SyncTransforms();
            Assert.AreEqual(lift.FloorY(1), cabin.transform.position.y, 0.01f, "the cabin is not where the lift is");
            Assert.Greater(landing.Open, 0.99f, "the landing's doors are not open with the cabin there");
            Assert.IsTrue(Physics.Raycast(eye, into, out hit, 6.0f, ~0, QueryTriggerInteraction.Ignore), "the cabin has no back wall");
            Assert.Greater(hit.distance, 2.5f, "something stands in the open doorway");

            // A body in the cabin: the panel is under its hand, and the storey picked is where it is carried.
            Vector3 inCabin = InWorld(lift, lift.Cabin.center, lift.FloorY(1) + 0.05f);
            GameObject body = Body(inCabin);
            Physics.SyncTransforms();
            Vector3 panel = LiftInteractor.InWorld(lift, lift.Panel(1));
            head = inCabin + Vector3.up * 2.2f;
            Assert.IsTrue(LiftInteractor.TryFind(world, inCabin, head, (panel - head).normalized, out _, out _, out spot, out _));
            Assert.AreEqual(LiftSpot.Panel, spot);

            Assert.IsTrue(LiftInteractor.Choose(lift, 4), "a storey picked on the panel did nothing");
            yield return Until(() => Lifts.Shared.FloorOf(lift) == 4, 30.0f);
            Assert.AreEqual(4, Lifts.Shared.FloorOf(lift), "the lift did not go where it was sent");
            yield return null;
            Assert.AreEqual(lift.FloorY(4) + 0.05f, body.transform.position.y, 0.05f, "the body in the cabin was not carried with it");
            Assert.AreEqual(inCabin.x, body.transform.position.x, 0.01f);
            Assert.AreEqual(lift.FloorY(4), cabin.transform.position.y, 0.01f);
            // It stands on the cabin's floor there.
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(body.transform.position + Vector3.up * 0.5f, Vector3.down, out hit, 2.0f, ~0, QueryTriggerInteraction.Ignore), "nothing under the body");
            Assert.Less(hit.distance, 0.7f, "the body was carried to over a hole");

            // Its music (owner, 2026-12-04): all of it to the body in the cabin; out on the landing only while the doors stand open.
            var music = streamer.GetComponent<LiftMusicPlayer>();
            Assert.IsNotNull(music, "the city's lifts have no music");
            yield return null;
            Assert.AreEqual(1.0f, music.Loudness, 1e-4f, "the body in the cabin does not hear the lift's music");
            Assert.IsNotNull(music.Clip, "the lift's song is not among the game's resources");
            yield return Until(() => Lifts.Shared.PhaseOf(lift) == LiftPhase.Open, 20.0f);
            body.transform.position = BeforeTheDoors(lift, 4, 1.2f, 0.05f);
            yield return null;
            Assert.That(music.Loudness, Is.InRange(0.05f, LiftMusic.AtTheDoorway), "before the open doors the music is not heard, or as loud as inside");
            yield return Until(() => Lifts.Shared.PhaseOf(lift) == LiftPhase.Shut, 20.0f);
            yield return null;
            yield return null;
            Assert.AreEqual(0.0f, music.Loudness, 1e-4f, "the music is heard through the shut doors");
            // ... but it plays on behind them, in step with the shared clock (owner, 2026-12-04: "when you open the door, the music should
            // already be playing as if its playing on loop in the elevator 24/7"): opening the doors finds it in the middle of a bar.
            // (The shared clock as the song's own: in a test the game's clock runs faster than the sound does. A second and more for its
            // quarter of a second dying away and its next look at the clock.)
            double realStart = Time.realtimeSinceStartupAsDouble - LiftMusic.SongTime(SignalClock.Seconds, music.Clip.length);
            SignalClock.Shared = () => Time.realtimeSinceStartupAsDouble - realStart;
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.IsTrue(music.Running, "the song stopped behind the shut doors: opening them would start it");
            Assert.Less(music.Volume, 0.05f, "the song is heard through the shut doors");
            Assert.Less(LiftMusic.Drift(music.SongAt, LiftMusic.SongTime(SignalClock.Seconds, music.Clip.length), music.Clip.length), LiftMusicPlayer.MostDrift + 0.1f,
                "the song is not where the shared clock says it is");
            SignalClock.Shared = null;
            body.transform.position = inCabin + Vector3.up * (lift.FloorY(4) - lift.FloorY(1));
            yield return null;
            Assert.AreEqual(1.0f, music.Loudness, 1e-4f, "in the cabin with its doors shut the music is not heard");
            // At full, a little under the player's music volume (owner, 2026-12-04: "make the music a tad quieter").
            yield return new WaitForSecondsRealtime(0.5f);   // (its quarter of a second coming up)
            float wanted = LiftMusicPlayer.Level * GameSettings.Load().MusicVolume;
            Assert.AreEqual(wanted, music.Volume, 0.02f, "the song in the cabin is not at its level");
            Assert.Less(LiftMusicPlayer.Level, 1.0f);
            PowerGrid.Reset();
            yield return null;
            Assert.AreEqual(0.0f, music.Loudness, 1e-4f, "a lift with no power plays music");
        }

        /// <summary>
        /// A long ride leaves every storey that was built behind in one go: the cabin is kept till those at the other end stand, or the rider is in
        /// the open shaft. Once nobody is near the building any more it goes.
        /// </summary>
        [UnityTest]
        public IEnumerator TheCabinStaysUnderARiderCarriedPastEveryStoreyThatIsBuilt()
        {
            CityStreamer streamer = Streamer(out Transform viewer);
            LiftPlan lift = ALift(streamer.World, 8);
            int top = lift.Floors - 1;
            yield return OpenAt(streamer, viewer, lift, 1);
            GameObject body = Body(InWorld(lift, lift.Cabin.center, lift.FloorY(1) + 0.05f));
            viewer.SetParent(body.transform, false);   // the eye goes where the body goes, as the game's does
            viewer.localPosition = Vector3.up * 2.2f;
            LiftView lifts = LiftView.Of(streamer);
            StoreyDetailStreamer storeys = StoreyDetailStreamer.Of(streamer);

            Assert.IsTrue(LiftInteractor.Choose(lift, top));
            for (float until = Time.time + 40.0f; Time.time < until && Lifts.Shared.PhaseOf(lift) != LiftPhase.Shut;)
            {
                yield return null;
                Assert.IsTrue(lifts.CabinOf(lift.Site.Id) != null, $"no cabin round the rider at storey {Lifts.Shared.FloorOf(lift)}");
                Physics.SyncTransforms();
                Assert.IsTrue(Physics.Raycast(body.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2.0f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.distance < 0.7f, $"no floor under the rider at storey {Lifts.Shared.FloorOf(lift)}");
            }
            Assert.AreEqual(top, Lifts.Shared.FloorOf(lift));
            Assert.AreEqual(lift.FloorY(top) + 0.05f, body.transform.position.y, 0.05f, "the rider is not at the top");
            // (By the clock: the storeys wanted are worked out four times a second.)
            bool Followed() => storeys.IsBuilt(lift.Site.Id, top) && !storeys.IsBuilt(lift.Site.Id, 1);
            for (float until = Time.realtimeSinceStartup + 10.0f; Time.realtimeSinceStartup < until && !Followed();) yield return null;
            Assert.IsTrue(Followed(), "setup: the storeys did not follow the rider");

            viewer.SetParent(null, true);
            viewer.position += new Vector3(400.0f, 0.0f, 400.0f);
            for (float until = Time.realtimeSinceStartup + 10.0f; Time.realtimeSinceStartup < until && lifts.CabinOf(lift.Site.Id) != null;) yield return null;
            Assert.IsTrue(lifts.CabinOf(lift.Site.Id) == null, "the cabin of a building nobody is near still stands");
        }

        /// <summary>The doors wait for this machine's player in the doorway, whatever storey is picked meanwhile, and not for a dead one.</summary>
        [UnityTest]
        public IEnumerator TheDoorsDoNotShutOnABodyInTheDoorwayAndTheLiftGoesOnceItHasSteppedIn()
        {
            CityStreamer streamer = Streamer(out Transform viewer);
            LiftPlan lift = ALift(streamer.World, 6);
            yield return OpenAt(streamer, viewer, lift, 1);
            GameObject body = Body(BeforeTheDoors(lift, 1, 0.0f, 0.05f));
            yield return null;

            Assert.IsTrue(LiftInteractor.Choose(lift, 3), "setup: a storey picked by somebody inside");
            for (float until = Time.time + Lifts.OpenSeconds * 2.0f; Time.time < until;)
            {
                yield return null;
                Assert.AreNotEqual(LiftPhase.Moving, Lifts.Shared.PhaseOf(lift), "the lift left with a body in its doorway");
            }
            Assert.Greater(Lifts.Shared.DoorOpen(lift, 1, Time.time), 0.99f, "the doors do not stand open for the body in them");

            body.transform.position = InWorld(lift, lift.Cabin.center, lift.FloorY(1) + 0.05f);
            yield return Until(() => Lifts.Shared.FloorOf(lift) == 3, 30.0f);
            Assert.AreEqual(3, Lifts.Shared.FloorOf(lift), "the lift forgot the storey it was sent to");
            yield return null;
            Assert.AreEqual(lift.FloorY(3) + 0.05f, body.transform.position.y, 0.05f, "the body was left behind");

            yield return Until(() => Lifts.Shared.PhaseOf(lift) == LiftPhase.Open, 20.0f);
            body.transform.position = BeforeTheDoors(lift, 3, 0.0f, 0.05f);
            var vitals = body.AddComponent<PlayerVitals>();
            vitals.TakeDamage(vitals.MaxHealth * 10.0f);
            Assert.IsFalse(vitals.IsAlive, "setup: the body is not dead");
            yield return Until(() => Lifts.Shared.PhaseOf(lift) == LiftPhase.Shut, 20.0f);
            Assert.AreEqual(LiftPhase.Shut, Lifts.Shared.PhaseOf(lift), "a dead body holds the doors open");
        }

        [UnityTest]
        public IEnumerator ADeadLiftsDoorsAreForcedOntoAShaftWithALadder()
        {
            CityStreamer streamer = Streamer(out Transform viewer);
            CityWorld world = streamer.World;
            CurrentWorld.Instance = world;
            LiftPlan lift = ALift(world, 6);
            int top = lift.Floors - 1;

            viewer.position = BeforeTheDoors(lift, 2, 1.5f, 1.5f);
            streamer.StreamAround(viewer.position, int.MaxValue);
            StoreyDetailStreamer.Of(streamer).BuildAround(viewer.position);
            Physics.SyncTransforms();
            LiftCabin cabin = LiftView.Of(streamer).CabinOf(lift.Site.Id);
            Assert.IsNotNull(cabin);
            Assert.AreEqual(lift.FloorY(top), cabin.transform.position.y, 0.01f, "a dead lift's cabin is not stuck at the top");

            // The call button does nothing; the doors are what the hand finds, and they give.
            var interactor = streamer.GetComponent<LiftInteractor>();
            Vector3 feet = BeforeTheDoors(lift, 2, 1.2f, 0.05f), head = feet + Vector3.up * 2.2f;
            interactor.Press(lift, 2, LiftSpot.CallButton, head);
            Assert.IsFalse(interactor.LastWorked, "a dead lift answered its call button");
            Vector3 doors = BeforeTheDoors(lift, 2, 0.0f, 1.5f);
            Assert.IsTrue(LiftInteractor.TryFind(world, feet, head, (doors - head).normalized, out _, out int floor, out LiftSpot spot, out Vector3 at));
            Assert.AreEqual(LiftSpot.Doors, spot);
            Assert.AreEqual(2, floor);
            Vector3 eye = BeforeTheDoors(lift, 2, 1.5f, 1.3f);
            Vector3 into = (BeforeTheDoors(lift, 2, -1.0f, 1.3f) - eye).normalized;
            Assert.IsTrue(Physics.Raycast(eye, into, out RaycastHit hit, 2.0f, ~0, QueryTriggerInteraction.Ignore), "nothing in the dead lift's doorway");

            interactor.Press(lift, 2, spot, at);
            Assert.IsTrue(interactor.LastWorked && Lifts.Shared.IsPried(lift.Site.Id, 2), "the doors of a dead lift did not give");
            LiftDoors landing = LandingDoors(lift, 2);
            yield return Until(() => landing.Open > 0.99f, 5.0f);
            Assert.Greater(landing.Open, 0.99f, "forced doors did not come apart");
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(eye, into, out hit, 8.0f, ~0, QueryTriggerInteraction.Ignore), "the shaft has no far wall");
            Assert.Greater(hit.distance, 2.5f, "something stands in the forced doorway");
            Assert.IsFalse(LiftInteractor.TryFind(world, feet, head, (doors - head).normalized, out _, out _, out spot, out _) && spot == LiftSpot.Doors,
                "doors that are open can be forced again");

            // The shaft is a hole through the floors: from the second storey a ray reaches the pit at the street.
            Vector3 inShaft = InWorld(lift, lift.Cabin.center, lift.FloorY(2) + 1.0f);
            Assert.IsTrue(Physics.Raycast(inShaft, Vector3.down, out hit, 100.0f, ~0, QueryTriggerInteraction.Ignore), "the shaft has no bottom");
            Assert.That(hit.distance, Is.EqualTo(lift.FloorY(2) + 1.0f - lift.FloorY(0)).Within(0.3f), "the shaft does not go down to the street");
            // And up to the cabin stuck at the top.
            Assert.IsTrue(Physics.Raycast(inShaft, Vector3.up, out hit, 200.0f, ~0, QueryTriggerInteraction.Ignore), "nothing over the shaft");
            Assert.That(hit.point.y, Is.EqualTo(lift.FloorY(top) - LiftPlan.CabinSlab).Within(0.3f), "the shaft is not open up to the cabin");

            // Its ladder is found from the doorway, with the forced doorway a landing.
            Assert.IsTrue(Ladders.TryNearest(BeforeTheDoors(lift, 2, -0.3f, 0.1f), PlayerLadder.TopReach, out Ladder ladder), "no ladder is found from the forced doorway");
            Assert.AreEqual(lift.FloorY(0), ladder.Foot.y, 0.01f);
            Assert.IsTrue(PlayerLadder.LandingAt(ladder, lift.FloorY(2) - 1.0f, out LedgeProbe.Ledge ledge), "no way off the ladder at the forced doorway");
            Assert.AreEqual(lift.FloorY(2), ledge.Height, 0.01f);
            // Where it is stood on is clear floor: nothing between a body's knee and head height there.
            Assert.IsFalse(Physics.CheckCapsule(ledge.Stand + Vector3.up * 0.7f, ledge.Stand + Vector3.up * 2.2f, 0.28f, ~0, QueryTriggerInteraction.Ignore),
                "the landing's standing place is in something");
        }
    }
}
