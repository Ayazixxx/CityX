using System.Collections;
using CityX.Character;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE SHOOTA ON THE REAL BODY WITH THE REAL AK (owner, 2026-10-15): he shoots a player he can see and hurts them, never through a wall,
    /// runs behind a crate when hurt, and when his magazine runs dry he takes cover and changes it there; a sword combo kept up keeps him off
    /// the trigger, and too close he backs away shooting, but not off an edge (2026-12-06). Simulated at a steady 60 frames a second.
    /// </summary>
    public sealed class ShootaPlayTests
    {
        private const string ShootaPath = "Assets/CityX/Character/Shoota.prefab";
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";
        private readonly System.Collections.Generic.List<GameObject> _made = new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            Time.captureFramerate = SteadyFrameTime.FramesPerSecond;
        }

        private static GameObject Load(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
            return null;
#endif
        }

        private GameObject Box(Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = centre;
            box.transform.localScale = size;
            _made.Add(box);
            return box;
        }

        /// <summary>Ground, the Shoota at the origin facing +z, and the player <paramref name="distance"/> m away along +z, hard to kill.</summary>
        private (ShootaBrain shoota, PlayerVitals player) Stage(float distance, bool sturdy = true)
        {
            Time.captureFramerate = 60;
            Box(new Vector3(0.0f, -0.5f, 0.0f), new Vector3(120.0f, 1.0f, 120.0f));
            GameObject playerObject = Object.Instantiate(Load(PlayerPath), new Vector3(0.0f, 0.05f, distance), Quaternion.Euler(0.0f, 180.0f, 0.0f));
            _made.Add(playerObject);
            var player = playerObject.GetComponent<PlayerVitals>();
            player.InfiniteHealth = sturdy;
            GameObject shootaObject = Object.Instantiate(Load(ShootaPath), new Vector3(0.0f, 0.05f, 0.0f), Quaternion.identity);
            _made.Add(shootaObject);
            Physics.SyncTransforms();
            var shoota = shootaObject.GetComponent<ShootaBrain>();
            Assert.IsNotNull(shoota, "the Shoota prefab has no brain -- rebuild the scene");
            shoota.Target = player;
            return (shoota, player);
        }

        private static IEnumerator Seconds(float seconds)
        {
            for (int i = 0; i < Mathf.CeilToInt(seconds * 60.0f); i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HeShootsAPlayerHeCanSeeAndHurtsThem()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(15.0f, sturdy: false);
            int hurt = 0;
            player.Damaged += amount => hurt++;
            int shotsAnnounced = 0;   // told to other players' copies of him, which flash, crack and throw brass (PlayerAnimationDriver.AnnounceShot)
            shoota.GetComponent<PlayerAnimationDriver>().ShotAnnounced += path => { if (path.Known) shotsAnnounced++; };
            Assert.IsNotNull(shoota.GetComponentInChildren<PistolWeapon>(), "no AK in his hands");
            yield return Seconds(3.0f);
            Assert.Greater(shoota.RoundsFired, 5, $"he hardly fired ({shoota.State})");
            Assert.AreEqual(shoota.RoundsFired, shotsAnnounced, "not every shot was announced: other players would see him fire fewer");
            Assert.Greater(hurt, 2, $"{shoota.RoundsFired} rounds at 15 m and only {hurt} hit");
            Assert.Less(player.Health, player.MaxHealth, "the hits did no harm");
        }

        [UnityTest]
        public IEnumerator HeNeverShootsThroughAWall()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(15.0f);
            Box(new Vector3(0.0f, 2.5f, 7.0f), new Vector3(10.0f, 5.0f, 0.5f));
            Physics.SyncTransforms();
            yield return Seconds(3.0f);
            Assert.AreEqual(0, shoota.RoundsFired, "he shot at someone he could not see");
        }

        /// <summary>Two players: he shoots the one he sees, not a nearer one behind a wall; and the one who hurts him, not a nearer one who does nothing.</summary>
        [UnityTest]
        public IEnumerator HeGoesForTheOneHeSeesAndForTheOneWhoHurtHim()
        {
            (ShootaBrain shoota, PlayerVitals far) = Stage(15.0f);
            shoota.Target = null;   // he looks for himself
            GameObject nearObject = Object.Instantiate(Load(PlayerPath), new Vector3(-6.0f, 0.05f, 3.0f), Quaternion.identity);
            _made.Add(nearObject);
            var near = nearObject.GetComponent<PlayerVitals>();
            near.InfiniteHealth = true;
            GameObject wall = Box(new Vector3(-3.0f, 2.5f, 1.5f), new Vector3(0.5f, 5.0f, 8.0f));
            Physics.SyncTransforms();
            yield return Seconds(1.5f);
            Assert.AreEqual(far, shoota.Target, "he is after the one behind the wall, with another in plain sight");

            Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            yield return Seconds(1.5f);
            Assert.AreEqual(near, shoota.Target, "setup: the nearer one, now in sight, is not his target");
            DamageContext.Strike(shoota.GetComponent<PlayerVitals>(), 1.0f, far.transform.position, 0.0f, DamageKind.Physical, 0.0f, null, far.gameObject);
            yield return Seconds(1.5f);
            Assert.AreEqual(far, shoota.Target, "shot by the one further off, he went on at the one who did nothing");
        }

        [UnityTest]
        public IEnumerator HurtHeRunsBehindACrateAndOutOfRoundsHeReloadsInCover()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(18.0f);
            // A crate off to his left, between him and where the player stands.
            Box(new Vector3(-4.0f, 1.0f, 3.0f), new Vector3(3.0f, 2.0f, 1.0f));
            Physics.SyncTransforms();
            yield return Seconds(1.5f);
            Assert.AreEqual(ShootaState.Engage, shoota.State, "he never engaged");

            ((IDamageable)shoota.GetComponent<PlayerVitals>()).ApplyHit(10.0f, player.transform.position, 0.0f);
            bool tookCover = false;
            for (int i = 0; i < 60 * 4 && !tookCover; i++)
            {
                yield return null;
                tookCover = shoota.HasCover && Vector3.Distance(Flat(shoota.transform.position), Flat(shoota.CoverSpot)) < ShootaBrain.AtCoverMetres;
            }
            Assert.IsTrue(tookCover, $"hurt, he never reached cover ({shoota.State}, cover {shoota.HasCover} at {shoota.CoverSpot})");
            Assert.Less(shoota.transform.position.z, 2.6f, "the spot is not behind the crate");

            // Fight on until the magazine runs dry: he goes back to cover (or stays) and changes it.
            int reloadsAnnounced = 0;
            shoota.GetComponent<PlayerAnimationDriver>().TimedStatePlayed += (state, speed, start) => { if (GunReload.Has(state)) reloadsAnnounced++; };
            bool reloaded = false;
            bool wasDry = false;
            for (int i = 0; i < 60 * 20 && !reloaded; i++)
            {
                yield return null;
                wasDry |= shoota.Magazine <= 3 || shoota.State == ShootaState.Reload;
                reloaded = wasDry && shoota.Magazine == 30 && shoota.State != ShootaState.Reload;
            }
            Assert.IsTrue(wasDry, $"he never ran low ({shoota.Magazine} left, {shoota.RoundsFired} fired)");
            Assert.IsTrue(reloaded, $"he never finished changing the magazine ({shoota.State}, {shoota.Magazine})");
            Assert.Greater(reloadsAnnounced, 0, "his reload was not announced: other players would see the magazine fill by itself");
        }

        /// <summary>His magazine change stood still while he was staggered or ran for cover: begun with rounds left in it, it was never finished and he never shot again.</summary>
        [UnityTest]
        public IEnumerator HitAndDrivenToCoverWhileHeReloadsHeFinishesItOnTheWay()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(18.0f);
            for (int i = 0; i < 60 * 20 && shoota.State != ShootaState.Reload; i++)
            {
                yield return null;
            }
            Assert.AreEqual(ShootaState.Reload, shoota.State, "setup: with nothing to hide behind he never reloaded where he stood");

            Box(new Vector3(-4.0f, 1.0f, 3.0f), new Vector3(3.0f, 2.0f, 1.0f));
            Physics.SyncTransforms();
            float longest = shoota.GetComponentInChildren<PistolWeapon>().Profile.EmptyReloadSeconds + 0.5f;
            bool ran = false;
            for (int i = 0; i < longest * 60.0f && shoota.Magazine < 30; i++)
            {
                if (!ran && i % 30 == 0)
                {
                    ((IDamageable)shoota.GetComponent<PlayerVitals>()).ApplyHit(1.0f, player.transform.position, 0.2f);
                }
                yield return null;
                ran |= shoota.State == ShootaState.TakeCover;
            }
            Assert.IsTrue(ran, "setup: hit in the open, he did not run for the crate");
            Assert.AreEqual(30, shoota.Magazine, "his magazine change did not go on");
        }

        /// <summary>
        /// The real player with the Combat Sword, driven as the input reader drives it: facing the Shoota, running at him when he is out of
        /// reach, and within it clicking for a light every frame <paramref name="clicking"/> says so.
        /// </summary>
        private static IEnumerator Fight(PlayerVitals player, ShootaBrain shoota, float seconds, System.Func<bool> clicking, System.Func<bool> until)
        {
            var combat = player.GetComponent<SoulsSwordCombat>();
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds && !until(); t += 1.0f / 60.0f)
            {
                Vector3 to = Flat(shoota.transform.position - player.transform.position);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                bool inReach = to.magnitude <= SwordReach;
                if (inReach && clicking())
                {
                    combat.RequestLight(yaw);
                }
                combat.Tick(1.0f / 60.0f);
                // Walking on at him through the swings (a sword takes nothing from the walk), running when out of reach and not swinging.
                bool chase = !inReach && !combat.IsCommitted;
                bool sprinting = player.TickStamina(chase, 1.0f / 60.0f);
                locomotion.Tick(new LocomotionInput
                {
                    Move = to.magnitude > StandOff ? new Vector2(0.0f, 1.0f) : Vector2.zero,
                    YawDegrees = yaw,
                    Sprint = sprinting,
                    Sword1HEquipped = true,
                    LockedOn = !sprinting,
                }, 1.0f / 60.0f);
                yield return null;
            }
        }

        /// <summary>How near the player has to be to swing: a light's step carries the blade the rest of the way, metres.</summary>
        private const float SwordReach = 3.0f;

        /// <summary>...and how near the player walks before standing to swing, metres.</summary>
        private const float StandOff = 1.8f;

        /// <summary>The player with the Combat Sword in hand (the real prefab, put in the hand as the inventory does), its input reader off.</summary>
        private IEnumerator TakeOutTheSword(PlayerVitals player)
        {
            player.GetComponent<PlayerInputReader>().enabled = false;
            GameObject sword = Object.Instantiate(Load("Assets/CityX/Weapons/CombatSword.prefab"));
            Assert.IsNotNull(sword, "no CombatSword.prefab -- rebuild the scene");
            _made.Add(sword);
            sword.GetComponent<SwordWeapon>().OnEquip(player.gameObject, CityX.Items.ItemInstanceData.None);
            yield return null;
            var combat = player.GetComponent<SoulsSwordCombat>();
            Assert.IsTrue(combat != null && combat.IsEquipped && combat.IsOneHanded, "setup: the Combat Sword is not in hand, one-handed");
        }

        /// <summary>
        /// The owner's fight (2026-12-06: "once i get close even if ive got him in a "combo" he just shoots me while im hitting him"): with the
        /// real sword against the real Shoota, from the combo's first hit to its last he gets no round off.
        /// </summary>
        [UnityTest]
        public IEnumerator ASwordComboKeptUpKeepsHimOffTheTrigger()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(2.2f);
            yield return TakeOutTheSword(player);
            var shootaVitals = shoota.GetComponent<PlayerVitals>();
            shootaVitals.Vitality = 200;   // 2,100 health: he lives through the combo, and every hit is still counted (infinite health counts none)
            shootaVitals.Revive();
            var roundsAtHit = new System.Collections.Generic.List<int>();
            shootaVitals.Damaged += amount => roundsAtHit.Add(shoota.RoundsFired);
            yield return Seconds(ShootaMind.ReactionSeconds + 0.3f);
            Assert.Greater(shoota.RoundsFired, 0, "setup: he never opened fire");

            yield return Fight(player, shoota, 4.0f, () => true, () => roundsAtHit.Count >= 3);
            Assert.GreaterOrEqual(roundsAtHit.Count, 3, $"the combo's three hits did not all land ({roundsAtHit.Count}; he is {Vector3.Distance(player.transform.position, shoota.transform.position):F1} m off)");
            Assert.AreEqual(roundsAtHit[0], roundsAtHit[2], $"he fired {roundsAtHit[2] - roundsAtHit[0]} rounds between the combo's first hit and its third");
        }

        /// <summary>Stood next to, he backs off shooting until he is well clear, and comes back to standing his ground.</summary>
        [UnityTest]
        public IEnumerator TooCloseHeBacksAwayShootingUntilHeIsWellClear()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(3.0f);
            int roundsBefore = 0;
            bool backed = false;
            for (int i = 0; i < 60 * 5; i++)
            {
                yield return null;
                if (shoota.BacksAway && !backed)
                {
                    backed = true;
                    roundsBefore = shoota.RoundsFired;
                }
            }
            Assert.IsTrue(backed, "a player 3 m off never made him back away");
            float distance = Vector3.Distance(Flat(shoota.transform.position), Flat(player.transform.position));
            Assert.Greater(distance, ShootaMind.BackAwayWithin + 1.0f, $"he is only {distance:F1} m off after five seconds");
            Assert.Greater(shoota.RoundsFired, roundsBefore + 3, "he stopped shooting while backing away");
            Assert.IsFalse(shoota.BacksAway, "well clear, he is still backing away");
        }

        /// <summary>On a roof with its edge just behind him, he stands his ground rather than back off it.</summary>
        [UnityTest]
        public IEnumerator HeDoesNotBackOffAnEdge()
        {
            (ShootaBrain shoota, PlayerVitals player) = Stage(3.0f);
            // A raised deck 6 m up: the Shoota stands a metre from its back edge, the player on it 3 m in front of him.
            Box(new Vector3(0.0f, 5.5f, 4.0f), new Vector3(12.0f, 1.0f, 10.0f));
            shoota.transform.position = new Vector3(0.0f, 6.05f, -0.2f);
            player.transform.position = new Vector3(0.0f, 6.05f, 3.0f);
            Physics.SyncTransforms();
            yield return Seconds(3.0f);
            Assert.Greater(shoota.transform.position.y, 5.5f, "he backed off the edge and fell");
            Assert.Greater(shoota.transform.position.z, -1.0f, "he went over the edge");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0.0f, v.z);
    }
}
