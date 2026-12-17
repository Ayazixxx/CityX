using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using CityX.Core;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// What a species does by itself once its level has come (docs/SPECIES.md "By level"), on real bodies: the cyclops's glowing eye, the lizard's
    /// camouflage, the robot's rocket boosters and laser eyes; and each of them on another player's copy, which shows it and does nothing.
    /// </summary>
    public sealed class SpeciesAbilityPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        private sealed class Dummy : MonoBehaviour, IDamageable
        {
            public float Taken;

            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Taken += amount;
                return HitResponse.Landed;
            }
        }

        [TearDown]
        public void TearDown()
        {
            SeenThroughWalls.Clear();
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
        }

        private GameObject Body(string species, Vector3 at)
        {
#if UNITY_EDITOR
            if (_made.Count == 0)
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
                ground.transform.localScale = new Vector3(300.0f, 1.0f, 300.0f);
                _made.Add(ground);
            }
            GameObject body = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"), at, Quaternion.identity);
            _made.Add(body);
            body.GetComponent<PlayerInputReader>().enabled = false;
            body.GetComponent<CharacterIdentity>().ApplyLook(new CharacterSave { Name = species, Species = species });
            return body;
#else
            return null;
#endif
        }

        private static T Its<T>(GameObject body) where T : Component => body.TryGetComponent(out T had) ? had : body.AddComponent<T>();

        private static AbilityEvent Told(int kind, GameObject body, Vector3 direction, float a) => new AbilityEvent(kind, body.transform.position, direction, a);

        // --- the glowing eye ---

        [UnityTest]
        public IEnumerator TheGlowingEyeBurnsAndSeesWhoeverIsNearTheHiddenToo()
        {
            GameObject cyclops = Body(Species.Cyclops, Vector3.zero), near = Body(Species.Human, new Vector3(0.0f, 0.0f, 20.0f));
            GameObject hidden = Body(Species.Lizard, new Vector3(10.0f, 0.0f, 0.0f)), far = Body(Species.Human, new Vector3(0.0f, 0.0f, GlowingEyeAbility.SeesWithin + 10.0f));
            Its<CamouflageAbility>(hidden).TryCast();
            yield return null;
            var eye = Its<GlowingEyeAbility>(cyclops);
            Assert.IsTrue(eye.TryCast());
            yield return null;
            yield return null;
            bool Sees(GameObject body) => SeenThroughWalls.Pieces.Any(piece => piece.Renderer != null && piece.Renderer.transform.IsChildOf(body.transform));
            Assert.IsTrue(Sees(near), "it does not see somebody 20 m off");
            Assert.IsTrue(Sees(hidden), "it does not see somebody hidden");
            Assert.IsFalse(Sees(far), "it sees further than it should");
            Assert.IsFalse(Sees(cyclops), "its own body is outlined");
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(SeenThroughWalls.Strength, 0.95f, "the outlines did not come up");
            Assert.Greater(cyclops.GetComponentInChildren<EyeFlame>().Strength, 0.95f, "the eye does not burn");
            eye.Tick(GlowingEyeAbility.DurationSeconds);
            yield return new WaitForSeconds(0.6f);
            Assert.Less(SeenThroughWalls.Strength, 0.05f, "the outlines stayed");
            Assert.Less(cyclops.GetComponentInChildren<EyeFlame>().Strength, 0.05f, "the eye still burns");
            Assert.IsFalse(eye.TryCast(), "it did not wait");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersEyeBurnsAndOutlinesNobodyHere()
        {
            GameObject cyclops = Body(Species.Cyclops, Vector3.zero);
            Body(Species.Human, new Vector3(0.0f, 0.0f, 8.0f));
            yield return null;
            var eye = Its<GlowingEyeAbility>(cyclops);
            eye.PlayRemote(Told(TimedAbility.Started, cyclops, Vector3.zero, 5.0f));
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(cyclops.GetComponentInChildren<EyeFlame>().Strength, 0.95f, "the copy's eye does not burn");
            Assert.AreEqual(0.0f, SeenThroughWalls.Strength, "somebody else's eye outlines people on this screen");
            eye.PlayRemote(Told(TimedAbility.Ended, cyclops, Vector3.zero, 0.0f));
            Assert.IsFalse(eye.IsActive);
        }

        // --- the camouflage ---

        [UnityTest]
        public IEnumerator CamouflagedItIsDrawnSeeThroughAndNobodyFindsItFromAfar()
        {
            GameObject lizard = Body(Species.Lizard, Vector3.zero);
            yield return null;
            Renderer skin = BodySurface.Skin(lizard.transform);
            Material[] was = skin.sharedMaterials;
            lizard.GetComponent<PlayerInputReader>().enabled = true;   // this machine's own player, whom enemies go for
            var vitals = lizard.GetComponent<PlayerVitals>();
            Vector3 afar = new Vector3(0.0f, 0.0f, 12.0f), close = new Vector3(0.0f, 0.0f, 2.0f);
            Assert.AreSame(vitals, PlayerBodies.NearestAlive(afar, 50.0f), "it is not found to begin with");
            var camouflage = Its<CamouflageAbility>(lizard);
            Assert.IsTrue(camouflage.TryCast());
            yield return null;
            Assert.AreEqual(CamouflageLook.ShaderName, skin.sharedMaterial.shader.name, "its skin is still to be seen");
            Assert.IsNull(PlayerBodies.NearestAlive(afar, 50.0f), "an enemy finds it from 12 m");
            Assert.AreSame(vitals, PlayerBodies.NearestAlive(close, 50.0f), "right beside it, it is still not found");
            camouflage.Tick(CamouflageAbility.DurationSeconds);
            Assert.AreEqual(was, skin.sharedMaterials, "it did not get its own look back");
            Assert.AreSame(vitals, PlayerBodies.NearestAlive(afar, 50.0f), "it stayed hidden");
        }

        [UnityTest]
        public IEnumerator ABlowItLandsOrTakesGivesItAway()
        {
            GameObject lizard = Body(Species.Lizard, Vector3.zero), other = Body(Species.Human, new Vector3(0.0f, 0.0f, 1.5f));
            yield return null;
            var camouflage = Its<CamouflageAbility>(lizard);
            Assert.IsTrue(camouflage.TryCast());
            DamageContext.Strike(other.GetComponent<PlayerVitals>(), 5.0f, lizard.transform.position, 0.0f, DamageKind.Physical, 0.0f, null, lizard);
            Assert.IsFalse(camouflage.IsActive, "it landed a blow and is still hidden");
            camouflage.Tick(CamouflageAbility.CooldownSeconds * 2.0f);
            Assert.IsTrue(camouflage.TryCast());
            lizard.GetComponent<PlayerVitals>().TakeDamage(5.0f);
            Assert.IsFalse(camouflage.IsActive, "it was hurt and is still hidden");
            Assert.IsFalse(lizard.GetComponent<PlayerVitals>().IsHidden);
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyIsHiddenHereToo()
        {
            GameObject copy = Body(Species.Lizard, Vector3.zero);
            yield return null;
            var camouflage = Its<CamouflageAbility>(copy);
            camouflage.PlayRemote(Told(TimedAbility.Started, copy, Vector3.zero, 6.0f));
            Assert.AreEqual(CamouflageLook.ShaderName, BodySurface.Skin(copy.transform).sharedMaterial.shader.name);
            Assert.IsTrue(copy.GetComponent<PlayerVitals>().IsHiddenFrom(new Vector3(0.0f, 0.0f, 12.0f)), "this machine's enemies find it");
            camouflage.PlayRemote(Told(TimedAbility.Ended, copy, Vector3.zero, 0.0f));
            Assert.AreNotEqual(CamouflageLook.ShaderName, BodySurface.Skin(copy.transform).sharedMaterial.shader.name);
        }

        /// <summary>Given another look meanwhile (something dyed, a coat put on), it has that one after, not the one it had when it hid, and is not left see-through.</summary>
        [UnityTest]
        public IEnumerator WhatWasGivenAnotherLookMeanwhileKeepsIt()
        {
            GameObject lizard = Body(Species.Lizard, Vector3.zero);
            yield return null;
            Renderer skin = BodySurface.Skin(lizard.transform), head = BodySurface.Head(lizard.transform);
            Material[] hadBefore = head.sharedMaterials;
            var camouflage = Its<CamouflageAbility>(lizard);
            Assert.IsTrue(camouflage.TryCast());
            var dyed = new Material(LitShader.Find());
            skin.sharedMaterial = dyed;
            head.material.color = Color.red;   // (its own copy of what it is hidden in)
            for (float t = 0.0f; t < 0.4f; t += Time.deltaTime) yield return null;
            Assert.AreEqual(CamouflageLook.ShaderName, skin.sharedMaterial.shader.name, "dyed, it is in plain sight");
            camouflage.Tick(CamouflageAbility.DurationSeconds);
            Assert.AreSame(dyed, skin.sharedMaterial, "the dye is gone");
            Assert.AreEqual(hadBefore, head.sharedMaterials, "its head stayed see-through");
            Object.Destroy(dyed);
        }

        // --- the rocket boosters ---

        [UnityTest]
        public IEnumerator TheBoostersLiftItUntilTheFuelIsGoneAndTheLandingIsFree()
        {
            GameObject robot = Body(Species.Robot, new Vector3(0.0f, 0.05f, 0.0f));
            var boosters = Its<RocketBoosters>(robot);
            var body = robot.GetComponent<PlayerLocomotion>();
            var vitals = robot.GetComponent<PlayerVitals>();
            for (int i = 0; i < 20; i++)
            {
                body.Tick(default, Step);
                yield return null;
            }
            Assert.IsTrue(body.IsGrounded, "it does not stand");
            float from = robot.transform.position.y, highest = from, health = vitals.Health;
            var told = new List<int>();
            boosters.Fired += evt => told.Add(evt.Kind);
            for (int i = 0; i < 400; i++)
            {
                boosters.Tick(i == 0, true, Step);
                body.Tick(default, Step);
                vitals.TickFallDamage(body.IsGrounded, robot.transform.position.y);
                highest = Mathf.Max(highest, robot.transform.position.y);
                if (i == 30) Assert.IsTrue(boosters.IsBurning, "the fire went out");
                if (i > 120 && body.IsGrounded) break;
            }
            Assert.That(highest - from, Is.InRange(9.0f, 15.0f), "how high a full tank lifts it");
            Assert.IsFalse(boosters.IsBurning, "it burns with no fuel");
            Assert.IsTrue(body.IsGrounded, "it never came down");
            Assert.AreEqual(health, vitals.Health, 0.01f, "its own climb hurt it on landing");
            Assert.AreEqual(RocketBoosters.Burning, told.First());
            Assert.AreEqual(RocketBoosters.Out, told.Last());
            for (float t = 0.0f; t <= RocketBoosters.RefuelSeconds; t += Step)
            {
                boosters.Tick(false, true, Step);
            }
            Assert.AreEqual(RocketBoosters.FuelSeconds, boosters.Fuel, 0.02f, "standing did not fill it again");
            Assert.IsFalse(boosters.IsBurning, "a key held since before lit it again");
        }

        /// <summary>A fall stopped with the boosters was charged in full on landing: from the roof, not from where they had stopped it.</summary>
        [UnityTest]
        public IEnumerator AFallTheyStopIsCountedFromWhereTheyStoppedIt()
        {
            GameObject robot = Body(Species.Robot, new Vector3(0.0f, 60.0f, 0.0f));
            var boosters = Its<RocketBoosters>(robot);
            var body = robot.GetComponent<PlayerLocomotion>();
            var vitals = robot.GetComponent<PlayerVitals>();
            yield return null;
            float health = vitals.Health, stoppedAt = -1.0f;
            for (int i = 0; i < 900; i++)
            {
                bool burn = robot.transform.position.y < 30.0f && stoppedAt < 0.0f;
                boosters.Tick(burn && !boosters.IsBurning, burn, Step);
                body.Tick(default, Step);
                vitals.TickFallDamage(body.IsGrounded, robot.transform.position.y);
                if (burn && body.VerticalVelocity >= 0.0f) stoppedAt = robot.transform.position.y;
                if (body.IsGrounded) break;
            }
            Assert.Greater(stoppedAt, 1.0f, "setup: the fall was not stopped in the air");
            Assert.IsTrue(body.IsGrounded, "setup: it never landed");
            Assert.Less(Mathf.Abs(robot.transform.position.y), 0.8f, "setup: it landed on something else");
            float landedAt = robot.transform.position.y;   // (a landing this fast is seen up to half a metre, one step, above the ground)
            float charged = Mathf.Max(0.0f, stoppedAt - landedAt - PlayerVitals.SafeFallDistance) * PlayerVitals.BaseMaxHealth * PlayerVitals.FallDamagePerMetreFraction;
            Assert.AreEqual(charged, health - vitals.Health, PlayerVitals.BaseMaxHealth * 0.03f, $"the fall was stopped {stoppedAt:0.0} m up and landed at {landedAt:0.00}");
        }

        [Test]
        public void TheBoostersBrakeAFallAndNeverSlowAClimb()
        {
            float falling = -25.0f;
            for (float t = 0.0f; t < 0.6f; t += Step)
            {
                falling = RocketBoosters.Climb(falling, false, Step);
            }
            Assert.Greater(falling, 0.0f, "a fall is not stopped in 0.6 s");
            Assert.AreEqual(14.0f, RocketBoosters.Climb(14.0f, false, Step), 1e-4f, "a quicker rise was slowed");
            Assert.AreEqual(RocketBoosters.ClimbSpeed, RocketBoosters.Climb(RocketBoosters.ClimbSpeed, false, Step), 1e-4f);
        }

        [UnityTest]
        public IEnumerator AnotherPlayersBoostersBurnOnTheirCopyAndMoveNothing()
        {
            GameObject copy = Body(Species.Robot, new Vector3(0.0f, 0.05f, 0.0f));
            yield return null;
            var boosters = Its<RocketBoosters>(copy);
            float from = copy.transform.position.y;
            boosters.PlayRemote(Told(RocketBoosters.Burning, copy, Vector3.up, 0.0f));
            yield return null;
            yield return null;
            Assert.IsTrue(boosters.IsBurning);
            Assert.AreEqual(2, copy.GetComponentsInChildren<FlameStreamLook>().Count(flame => flame.IsOn), "not a flame at each foot");
            Assert.AreEqual(from, copy.transform.position.y, 0.2f, "the copy was lifted here");
            boosters.PlayRemote(Told(RocketBoosters.Out, copy, Vector3.zero, 0.0f));
            Assert.IsFalse(boosters.IsBurning);
        }

        // --- the laser eyes ---

        [UnityTest]
        public IEnumerator TheLaserEyesBurnWhatIsBeforeThemAndGoOut()
        {
            GameObject robot = Body(Species.Robot, Vector3.zero);
            Dummy target = Target(new Vector3(0.0f, 2.0f, 8.0f)), beside = Target(new Vector3(5.0f, 2.0f, 8.0f));
            yield return null;
            var eyes = Its<LaserEyes>(robot);
            Assert.IsTrue(eyes.TryCast());
            for (float t = 0.0f; t < 0.5f; t += Time.deltaTime)
            {
                yield return null;
            }
            Assert.IsTrue(eyes.FacesTheCrosshair);
            StaffBeam[] beams = robot.GetComponentsInChildren<StaffBeam>().Where(beam => beam.IsRunning).ToArray();
            Assert.AreEqual(2, beams.Length, "not a beam from each eye");
            Assert.IsTrue(beams.All(beam => beam.Lands && Mathf.Abs(beam.End.z - 7.5f) < 0.8f), "the beams do not end on what they meet");
            Assert.Greater(target.Taken, 0.0f, "it burns nothing");
            Assert.AreEqual(0.0f, beside.Taken, "it burns what is beside its beams");
            eyes.enabled = false;   // (over: the rest by hand)
            Assert.IsFalse(eyes.IsActive);
            Assert.IsTrue(beams.All(beam => !beam.IsRunning), "the beams stayed");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersLaserEyesPointWhereTheySayAndHurtNobodyHere()
        {
            GameObject copy = Body(Species.Robot, Vector3.zero);
            Dummy target = Target(new Vector3(5.0f, 2.0f, 5.0f));
            yield return null;
            var eyes = Its<LaserEyes>(copy);
            eyes.PlayRemote(Told(TimedAbility.Started, copy, Vector3.zero, 2.5f));
            eyes.PlayRemote(Told(LaserEyes.Aimed, copy, new Vector3(1.0f, 0.0f, 1.0f), 0.0f));
            for (float t = 0.0f; t < 0.4f; t += Time.deltaTime)
            {
                yield return null;
            }
            Transform face = BodySurface.Head(copy.transform).transform;
            Assert.Less(Vector3.Angle(face.forward, eyes.Direction), 6.0f, "its head does not turn to what it burns");
            StaffBeam beam = copy.GetComponentsInChildren<StaffBeam>().First(b => b.IsRunning);
            Assert.IsTrue(beam.Lands && beam.End.x > 3.0f, "its beam does not go where its player points it");
            Assert.AreEqual(0.0f, target.Taken, "a copy's eyes hurt somebody");
        }

        /// <summary>Knocked down they went on burning, and the neck of a body lying there was turned.</summary>
        [UnityTest]
        public IEnumerator KnockedDownItsLaserEyesGoOut()
        {
            GameObject robot = Body(Species.Robot, new Vector3(0.0f, 0.05f, 0.0f));
            yield return null;
            var eyes = Its<LaserEyes>(robot);
            Assert.IsTrue(eyes.TryCast());
            yield return null;
            Assert.IsTrue(eyes.IsActive, "setup");
            robot.GetComponent<Ragdoll>().Activate(Vector3.back);
            yield return null;
            yield return null;
            Assert.IsFalse(eyes.IsActive, "they burn on while it lies there");
        }

        private Dummy Target(Vector3 at)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = at;
            go.transform.localScale = new Vector3(0.9f, 1.4f, 0.9f);
            _made.Add(go);
            return go.AddComponent<Dummy>();
        }
    }
}
