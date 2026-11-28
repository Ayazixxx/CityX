using System.Collections;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE BAT'S HEAVY IS THE OWNER'S RECORDED STRIKE (owner, 2026-11-27: "use this strike animation for the heavy attach for the baseball bat ...
    /// cut that out"): the held click throws it, its clip plays (the stance and leg kick, the stride, the bat level through the front, the finish),
    /// the barrel comes through in front and lands on what is there; and another player's copy plays it when told its name.
    /// </summary>
    public sealed partial class BatSwingPlayTests
    {
        private sealed class Struck : MonoBehaviour, IDamageable
        {
            public int Hits;
            public bool IsAlive => true;

            public HitResponse ApplyHit(float amount, Vector3 fromPosition, float hitstunSeconds)
            {
                Hits++;
                return HitResponse.Landed;
            }
        }

        [UnityTest]
        public IEnumerator HeldTheClickThrowsTheRecordedStrikeAndItLandsInFront()
        {
#if UNITY_EDITOR
            MakeBody(false);
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var poser = _body.GetComponent<SwordPoseDriver>();
            Assert.AreEqual(SwordStrikes.BatHeavyName, combat.HeavyAttack.Animation, "the bat's heavy is not the recorded strike");
            Assert.IsTrue(SwordStrikes.HasClip(SwordStrikeKind.BatHeavy), "the strike's clip is not in BatMotion -- run bat_build.py --export");
            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            target.transform.position = new Vector3(0.0f, 1.3f, 1.6f);
            target.transform.localScale = new Vector3(1.0f, 1.3f, 1.0f);
            _made.Add(target);
            Physics.SyncTransforms();
            Struck struck = target.AddComponent<Struck>();
            for (int i = 0; i < 20; i++)
            {
                yield return Frame(Standing);
            }
            combat.RequestHeavy(0.0f);
            bool played = false;
            float furthestAhead = 0.0f;
            for (int i = 0; i < 160; i++)
            {
                yield return Frame(Standing);
                if (poser.IsStriking && poser.Kind == SwordStrikeKind.BatHeavy)
                {
                    played = true;
                    furthestAhead = Mathf.Max(furthestAhead, _body.transform.InverseTransformPoint(_bat.BladeTipWorld).z);
                }
            }
            Assert.IsTrue(played, "the heavy's clip did not play");
            Assert.Greater(furthestAhead, 1.4f, "the barrel never came through in front");
            Assert.AreEqual(1, struck.Hits, "the strike did not land on what stood in front, or landed twice");
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyThrowsTheStrikeWhenToldItsName()
        {
#if UNITY_EDITOR
            MakeBody(true);
            var poser = _body.GetComponent<SwordPoseDriver>();
            for (int i = 0; i < 50; i++)
            {
                yield return Frame(default, true);
            }
            _body.GetComponent<PlayerAnimationDriver>().PlayRemoteState(SwordStrikes.BatHeavyName);
            bool played = false;
            for (int i = 0; i < 150 && (poser.IsStriking || i < 3); i++)
            {
                yield return Frame(default, true);
                played |= poser.IsStriking && poser.Kind == SwordStrikeKind.BatHeavy;
            }
            Assert.IsTrue(played, "the copy did not play the strike");
#else
            yield break;
#endif
        }
    }
}
