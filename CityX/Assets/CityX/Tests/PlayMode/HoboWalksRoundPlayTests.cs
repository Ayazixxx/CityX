using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// A hobo goes round what stands in his way (docs/HOBO.md; owner, 2026-12-02: "make it so hobos ... walk around them if they are in their path"): what
    /// counts as in the way, asked of real colliders, and the real body after a player behind a post and behind a wall, and running from a shot.
    /// </summary>
    public sealed class HoboWalksRoundPlayTests
    {
        private const float Reach = WalkRound.RunReachMetres;

        /// <summary>The probe's own ground, clear of whatever an earlier test left lying about the middle of the world.</summary>
        private static readonly Vector3 ClearGround = new Vector3(700.0f, 0.0f, 700.0f);

        private Vector3 _origin;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            _origin = Vector3.zero;
        }

        private GameObject Box(Vector3 centre, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = _origin + centre;
            box.transform.localScale = size;
            _made.Add(box);
            return box;
        }

        private void Ground() => Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(200.0f, 1.0f, 200.0f));

        private CharacterController Body()
        {
            var body = new GameObject("Body").AddComponent<CharacterController>();
            body.height = 2.5f;
            body.radius = 0.35f;
            body.center = Vector3.up * 1.25f;
            body.transform.position = _origin;
            _made.Add(body.gameObject);
            return body;
        }

        private static float Ahead(CharacterController body, bool mindsDrops = true) => WalkRoundProbe.Clear(body, 0.0f, Reach, WalkRound.StraightMargin, mindsDrops);

        [UnityTest]
        public IEnumerator PostsBinsAndWallsAreInTheWayAndKerbsAreNot()
        {
            _origin = ClearGround;
            Ground();
            CharacterController body = Body();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(Reach, Ahead(body), 0.01f, "open ground");

            GameObject thing = Box(new Vector3(0.2f, 2.0f, 3.0f), new Vector3(0.1f, 4.0f, 0.1f));
            Physics.SyncTransforms();
            Assert.Less(Ahead(body), 3.0f, "a thin post a little to one side");
            thing.transform.position = _origin + new Vector3(0.0f, 0.45f, 3.0f);
            thing.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            Physics.SyncTransforms();
            Assert.Less(Ahead(body), 3.0f, "a bin, lower than the chest");
            thing.transform.position = _origin + new Vector3(0.0f, 2.0f, 3.5f);
            thing.transform.localScale = new Vector3(12.0f, 4.0f, 1.0f);
            Physics.SyncTransforms();
            Assert.Less(Ahead(body), 3.0f, "a wall");
            thing.transform.position = _origin + new Vector3(0.0f, 0.0f, 3.5f);
            thing.transform.localScale = new Vector3(12.0f, 0.32f, 4.0f);
            Physics.SyncTransforms();
            Assert.AreEqual(Reach, Ahead(body), 0.01f, "a kerb");
        }

        [UnityTest]
        public IEnumerator StairsAndSlopesAreWalkedUpAndADropIsNot()
        {
            _origin = ClearGround;
            Ground();
            CharacterController body = Body();
            for (int i = 0; i < 20; i++)
            {
                Box(new Vector3(0.0f, 0.11f * (i + 1), 6.2f + 0.35f * i), new Vector3(4.0f, 0.22f * (i + 1), 0.35f));
            }
            Box(new Vector3(30.0f, 0.0f, 6.0f), new Vector3(4.0f, 0.2f, 20.0f)).transform.rotation = Quaternion.Euler(-20.0f, 0.0f, 0.0f);
            body.transform.position = _origin + new Vector3(0.0f, 0.0f, 5.0f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(Reach, Ahead(body), 0.01f, "stairs");
            Box(new Vector3(0.0f, 3.0f, 7.6f), new Vector3(0.2f, 4.0f, 0.2f));
            Physics.SyncTransforms();
            Assert.Less(Ahead(body), Reach - 0.5f, "a post on the stairs");
            body.transform.position = _origin + new Vector3(30.0f, 0.03f, 2.0f);
            Physics.SyncTransforms();
            Assert.AreEqual(Reach, Ahead(body), 0.01f, "a slope");

            Box(new Vector3(60.0f, 5.0f, 0.0f), new Vector3(4.0f, 0.2f, 4.0f));
            body.transform.position = _origin + new Vector3(60.0f, 5.1f, 1.5f);
            Physics.SyncTransforms();
            Assert.AreEqual(0.0f, Ahead(body), 0.01f, "a drop");
            Assert.AreEqual(Reach, Ahead(body, mindsDrops: false), 0.01f, "a drop, in a chase");
        }

#if UNITY_EDITOR
        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private SwordsmanBrain Hobo(Vector3 at)
        {
            GameObject hobo = Object.Instantiate(Load("Assets/CityX/Character/Hobos/Hobo_1_Machete.prefab"), at, Quaternion.LookRotation(Vector3.back));
            _made.Add(hobo);
            var brain = hobo.GetComponent<SwordsmanBrain>();
            brain.Seed = 7;
            int seed = 0;
            while (HoboNerves.FightsWhenShot(seed)) seed++;
            hobo.GetComponent<NpcPersona>().Settle(seed);
            return brain;
        }

        private GameObject Player(Vector3 at)
        {
            GameObject player = Object.Instantiate(Load("Assets/CityX/Character/Player.prefab"), at, Quaternion.identity);
            player.GetComponent<PlayerVitals>().InfiniteHealth = true;
            _made.Add(player);
            return player;
        }

        private static IEnumerator Chase(SwordsmanBrain hobo, GameObject player, float seconds, float[] touched)
        {
            var body = hobo.GetComponent<PlayerLocomotion>();
            yield return null;
            hobo.Target = player.GetComponent<PlayerVitals>();
            for (float t = 0.0f; t < seconds; t += 1.0f / 60.0f)
            {
                yield return null;
                if (Vector3.Distance(hobo.transform.position, player.transform.position) < 5.0f)
                {
                    yield break;
                }
                if ((body.LastMoveCollisionFlags & CollisionFlags.Sides) != 0) touched[0] += 1.0f / 60.0f;
            }
            Assert.Fail($"he never reached the player: at {hobo.transform.position}");
        }

        [UnityTest]
        public IEnumerator AfterThePlayerHeGoesRoundAPost()
        {
            Time.captureFramerate = 60;
            Ground();
            Box(new Vector3(0.1f, 2.0f, 10.0f), new Vector3(0.2f, 4.0f, 0.2f));
            GameObject player = Player(new Vector3(0.0f, 0.05f, 0.0f));
            SwordsmanBrain hobo = Hobo(new Vector3(0.0f, 0.05f, 20.0f));
            var touched = new float[1];
            yield return Chase(hobo, player, 6.0f, touched);
            Assert.Less(touched[0], 0.05f, "he ran into the post");
        }

        [UnityTest]
        public IEnumerator AfterThePlayerHeGoesRoundAWall()
        {
            Time.captureFramerate = 60;
            Ground();
            Box(new Vector3(3.0f, 2.0f, 10.0f), new Vector3(16.0f, 4.0f, 1.0f));
            GameObject player = Player(new Vector3(0.0f, 0.05f, 0.0f));
            SwordsmanBrain hobo = Hobo(new Vector3(0.0f, 0.05f, 20.0f));
            var touched = new float[1];
            yield return Chase(hobo, player, 12.0f, touched);
            Assert.Less(touched[0], 0.3f, "he ran into the wall");
        }

        [UnityTest]
        public IEnumerator RunningFromAShotHeGoesRoundPosts()
        {
            Time.captureFramerate = 60;
            Ground();
            for (int i = -6; i <= 6; i++)
            {
                for (int row = 0; row < 4; row++) Box(new Vector3(i * 3.0f + row % 2 * 1.5f, 2.0f, 16.0f + row * 6.0f), new Vector3(0.2f, 4.0f, 0.2f));
            }
            GameObject player = Player(new Vector3(0.0f, 0.05f, 0.0f));
            SwordsmanBrain hobo = Hobo(new Vector3(0.0f, 0.05f, 10.0f));
            yield return null;
            StreetNews.TellShot(player.transform.position, player);
            float touched = 0.0f;
            for (float t = 0.0f; t < 6.0f; t += 1.0f / 60.0f)
            {
                yield return null;
                if ((hobo.GetComponent<PlayerLocomotion>().LastMoveCollisionFlags & CollisionFlags.Sides) != 0) touched += 1.0f / 60.0f;
            }
            Assert.Greater(Vector3.Distance(hobo.transform.position, player.transform.position), 30.0f, "he did not get away");
            Assert.Less(touched, 0.05f, "he ran into a post");
        }
#endif
    }
}
