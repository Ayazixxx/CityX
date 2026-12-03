using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// An enemy far off or out of sight worked out less, on the real bodies (NpcDetail; owner, 2026-12-03: "lets do that why not make this game run as
    /// smoothly as possible"; docs/CROWD_TEST.md): a far hobo thins out and comes back in full near a player, one fighting a player never thins, and one
    /// fighting anybody keeps the pose his blows come from. Whether he is on the screen is told by the test: nothing need be drawn.
    /// </summary>
    public sealed class NpcDetailPlayTests
    {
        /// <summary>Further from the camera than every line of the rules.</summary>
        private const float Far = NpcDetailRules.ShadowWithin + NpcDetailRules.Slack + 5.0f;

        private readonly List<Object> _made = new List<Object>();
        private Transform _camera;
        private bool _seen;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            _seen = true;
            NpcDetail.SeenInTest = _ => _seen;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
            ground.transform.localScale = new Vector3(300.0f, 1.0f, 300.0f);
            _made.Add(ground);
            var camera = new GameObject("Cam") { tag = "MainCamera" };
            camera.AddComponent<Camera>().fieldOfView = ThirdPersonCamera.DefaultFieldOfView;
            _camera = camera.transform;
            _made.Add(camera);
        }

        [TearDown]
        public void TearDown()
        {
            NpcDetail.SeenInTest = null;
            NpcDetail.On = true;
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            foreach (ThrownBottle thrown in Object.FindObjectsByType<ThrownBottle>(FindObjectsSortMode.None))
            {
                Object.Destroy(thrown.gameObject);
            }
        }

        private GameObject Spawn(string path, Vector3 at)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/CityX/Character/{path}.prefab");
            Assert.IsNotNull(prefab, $"{path}.prefab is missing -- rebuild the scene");
            GameObject made = Object.Instantiate(prefab, at, Quaternion.LookRotation(Vector3.back));
            _made.Add(made);
            return made;
#else
            return null;
#endif
        }

        /// <summary>A hobo at the middle, his clothes the same every run, and the camera this far from him.</summary>
        private NpcDetail Hobo(float cameraMetres, out SwordsmanBrain brain)
        {
            GameObject hobo = Spawn("Hobos/Hobo_1_Pole", new Vector3(0.0f, 0.05f, 0.0f));
            hobo.GetComponent<NpcPersona>().Settle(20261203);
            brain = hobo.GetComponent<SwordsmanBrain>();
            brain.Seed = 20261203;
            PutTheCamera(cameraMetres);
            return hobo.GetComponent<NpcDetail>();
        }

        private void PutTheCamera(float metres) => _camera.position = new Vector3(metres, 2.0f, 0.0f);

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>A piece of him as small as a badge on his hat, whatever he came dressed in.</summary>
        private static Renderer BadgeOn(NpcDetail body)
        {
            GameObject badge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(badge.GetComponent<Collider>());
            badge.transform.SetParent(body.transform, false);
            badge.transform.localPosition = Vector3.up * 2.7f;
            badge.transform.localScale = Vector3.one * 0.1f;
            return badge.GetComponent<Renderer>();
        }

        private static Dictionary<Renderer, ShadowCastingMode> Shadows(NpcDetail body)
        {
            var shadows = new Dictionary<Renderer, ShadowCastingMode>();
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) shadows[r] = r.shadowCastingMode;
            return shadows;
        }

        private static int Casting(NpcDetail body)
        {
            int casting = 0;
            foreach (ShadowCastingMode mode in Shadows(body).Values)
            {
                if (mode != ShadowCastingMode.Off) casting++;
            }
            return casting;
        }

        [UnityTest]
        public IEnumerator AFarHoboThinsOutAndComesBackInFullNearAPlayer()
        {
            NpcDetail detail = Hobo(6.0f, out _);
            Assert.IsNotNull(detail, "a hobo has no level of detail");
            Renderer badge = BadgeOn(detail);
            yield return Frames(10);
            Assert.AreEqual(CrowdTier.Full, detail.Tier, "near the camera he is not in full");
            Dictionary<Renderer, ShadowCastingMode> were = Shadows(detail);
            var bent = new List<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer skinned in detail.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.updateWhenOffscreen) bent.Add(skinned);
            }
            Assert.Greater(bent.Count, 1, "neither his skin nor his clothes are bent off the screen: nothing is tested");

            PutTheCamera(NpcDetailRules.WholeShadowWithin + NpcDetailRules.Slack + 10.0f);
            yield return Frames(5);
            Assert.AreEqual(CrowdTier.Light, detail.Tier, "far off he is still in full");
            Assert.AreEqual(ShadowCastingMode.Off, badge.shadowCastingMode, "far off, his small pieces still cast shadows");
            Assert.Greater(Casting(detail), 1, "far off, the shadows of his body and clothes are gone already");
            Assert.IsFalse(detail.GetComponent<PlayerLocomotion>().FootIkActive, "far off his feet are placed");
            PutTheCamera(Far);
            yield return Frames(5);
            Assert.AreEqual(0, Casting(detail), "further off still, he casts a shadow");

            _seen = false;
            yield return Frames(Mathf.CeilToInt(NpcDetailRules.UnseenAfter * 60.0f) + 5);
            Assert.AreEqual(CrowdTier.Unseen, detail.Tier, "off the screen and calm, he is still posed");
            Assert.AreEqual(NpcDetailRules.UnseenThinksEvery, detail.ThinksEvery);
            Assert.IsFalse(bent.Exists(skinned => skinned != null && skinned.updateWhenOffscreen), "off the screen his skin is still bent");
            yield return Frames(120);
            Assert.AreEqual(0.0f, detail.transform.position.y, 0.15f, "stepped in one frame of three, he does not stay on the ground");

            // A player walks up to him, behind the camera's back: nothing of him is left out, whoever looks.
            GameObject player = Spawn("Player", detail.transform.position + new Vector3(0.0f, 0.05f, NpcDetailRules.ReachOfAPlayer - 3.0f));
            player.GetComponent<PlayerVitals>().InfiniteHealth = true;
            yield return Frames(3);
            Assert.AreEqual(CrowdTier.Full, detail.Tier, "with a player near he is thinned");
            Assert.AreEqual(1, detail.ThinksEvery);
            foreach (KeyValuePair<Renderer, ShadowCastingMode> was in were)
            {
                if (was.Key != null) Assert.AreEqual(was.Value, was.Key.shadowCastingMode, $"{was.Key.name} did not get its shadow back");
            }
            foreach (SkinnedMeshRenderer skinned in bent)
            {
                if (skinned != null) Assert.IsTrue(skinned.updateWhenOffscreen, $"{skinned.name} is still left unbent off the screen");
            }
        }

        [UnityTest]
        public IEnumerator OneFightingAPlayerIsNeverThinned()
        {
            NpcDetail detail = Hobo(Far, out SwordsmanBrain brain);
            GameObject player = Spawn("Player", new Vector3(0.0f, 0.05f, -(NpcDetailRules.ReachOfAPlayer + 10.0f)));   // out of reach: it is the fight that counts
            var vitals = player.GetComponent<PlayerVitals>();
            vitals.InfiniteHealth = true;
            brain.Target = vitals;
            _seen = false;
            for (int frame = 0; frame < 180; frame++)
            {
                yield return null;
                if (frame > 1)
                {
                    Assert.AreEqual(CrowdTier.Full, detail.Tier, $"thinned in frame {frame} of a fight with a player");
                    Assert.AreEqual(ShadowShare.Whole, detail.Shadow);
                }
            }
        }

        [UnityTest]
        public IEnumerator TwoFightingEachOtherUnseenKeepThePoseTheirBlowsComeFrom()
        {
            NpcDetail detail = Hobo(Far, out SwordsmanBrain brain);
            GameObject other = Spawn("Hobos/Hobo_2_Machete", new Vector3(0.0f, 0.05f, -3.0f));
            brain.Target = other.GetComponent<PlayerVitals>();
            _seen = false;
            for (int frame = 0; frame < 120; frame++)
            {
                yield return null;
                Assert.AreNotEqual(CrowdTier.Unseen, detail.Tier, $"unposed in frame {frame} of a fight");
            }
            Assert.AreEqual(CrowdTier.Light, detail.Tier, "far off, in nobody's reach, his feet and coat need not be worked out");
        }

        [UnityTest]
        public IEnumerator SwitchedOffEveryoneIsInFull()
        {
            NpcDetail detail = Hobo(Far, out _);
            yield return Frames(10);
            Assert.AreEqual(CrowdTier.Light, detail.Tier);
            Assert.GreaterOrEqual(NpcDetail.CountAt(CrowdTier.Light), 1);
            NpcDetail.On = false;
            yield return Frames(2);
            Assert.AreEqual(CrowdTier.Full, detail.Tier, "switched off (the fight benchmark's -bench-npcdetail 0), he is still thinned");
            Assert.Greater(Casting(detail), 1, "switched off, he still casts no shadow");
        }
    }
}
