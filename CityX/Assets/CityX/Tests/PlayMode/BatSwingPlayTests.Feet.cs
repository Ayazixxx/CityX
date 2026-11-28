using System.Collections;
using System.Text;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// THE FEET UNDER A BAT'S SWING DO NOT GLIDE (owner, 2026-11-27: "the feet kind of glide across the floor in some of those bat swing animations
    /// especially moving to swing hits ... it registers as if their legs are making them move instead of gliding across the floor"): standing, out of
    /// a walk and out of a sprint, a foot that is down on the ground stays on its spot while the swing has the body, and on the move the legs stride.
    /// </summary>
    public sealed partial class BatSwingPlayTests
    {
        /// <summary>How far each foot is dragged over the ground while it is down on it.</summary>
        private sealed class FootSlide
        {
            /// <summary>A foot within this of its standing height is down, metres.</summary>
            private const float DownWithin = 0.05f;

            private readonly Transform _body;
            private readonly Transform[] _feet;
            private readonly float _standing;
            private readonly Vector3[] _last;
            private readonly bool[] _wasDown;
            private Vector3 _bodyLast;
            private int _frame;

            /// <summary>Metres the feet slid while down, in the frames that were counted.</summary>
            public float Slid;

            /// <summary>Metres the body went in those frames.</summary>
            public float Went;

            /// <summary>Times a foot came down in them.</summary>
            public int Footfalls;

            public readonly StringBuilder Log = new StringBuilder();

            /// <summary>Made with the body standing still: its feet's height then is "down".</summary>
            public FootSlide(GameObject body)
            {
                _body = body.transform;
                Animator animator = body.GetComponentInChildren<Animator>();
                _feet = new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) };
                _standing = Mathf.Min(_feet[0].position.y, _feet[1].position.y) - _body.position.y;
                _last = new[] { _feet[0].position, _feet[1].position };
                _wasDown = new bool[2];
                _bodyLast = _body.position;
            }

            /// <summary>After a frame: <paramref name="counted"/> when it is one the sums are kept for.</summary>
            public void Frame(float dt, bool counted, string note)
            {
                Vector3 gone = _body.position - _bodyLast;
                gone.y = 0.0f;
                _bodyLast = _body.position;
                if (counted)
                {
                    Went += gone.magnitude;
                }
                Log.Append($"{_frame * dt:0.00}s body {gone.magnitude / dt:0.0}m/s");
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = _feet[i].position;
                    float height = at.y - _body.position.y - _standing;
                    bool down = height < DownWithin;
                    Vector3 moved = at - _last[i];
                    moved.y = 0.0f;
                    bool stood = down && _wasDown[i];
                    if (counted && stood)
                    {
                        Slid += moved.magnitude;
                    }
                    if (counted && down && !_wasDown[i])
                    {
                        Footfalls++;
                    }
                    Vector3 local = _body.InverseTransformPoint(at);
                    Log.Append($" | {(i == 0 ? "L" : "R")} {(down ? "down" : "up  ")} h{height:0.00} z{local.z:+0.00;-0.00} slides {(stood ? moved.magnitude / dt : 0.0f):0.0}");
                    _wasDown[i] = down;
                    _last[i] = at;
                }
                Log.AppendLine(" " + note);
                _frame++;
            }
        }

        /// <summary>
        /// Clicks the bat <paramref name="clicks"/> times at <paramref name="pace"/> (0 standing, 1 walking, 2 sprinting), the keys held on through
        /// it, and measures the feet in every frame a swing has the body with its clip fully on it.
        /// </summary>
        private IEnumerator MeasureSwings(int pace, int clicks, System.Action<FootSlide> done)
        {
            MakeBody(false);
            var combat = _body.GetComponent<SoulsSwordCombat>();
            var poser = _body.GetComponent<SwordPoseDriver>();
            LocomotionInput moving = Standing;
            if (pace > 0)
            {
                moving.Move = Vector2.up;
                moving.Sprint = pace > 1;
            }
            for (int i = 0; i < 20; i++)
            {
                yield return Frame(Standing);
            }
            var slide = new FootSlide(_body);
            // (PlayerInputReader takes the keys off a body the swing has: here the test does.)
            LocomotionInput Keys() => combat.TakesTheBody ? Standing : moving;
            for (int i = 0; i < 90; i++)
            {
                yield return Frame(Keys());
            }
            int thrown = 0;
            combat.AttackStarted += _ => thrown++;
            for (int f = 0; f < 60 * clicks + 40; f++)
            {
                if (thrown < clicks)
                {
                    combat.RequestLight(0.0f);   // the click mashed: remembered until the next swing may start
                }
                yield return Frame(Keys());
                bool swingHasIt = combat.TakesTheBody && poser.ClipWeight > 0.99f;
                slide.Frame(Dt, swingHasIt, $"{(combat.Phase == SoulsPhase.Idle ? "idle" : combat.CurrentAttack?.Animation + " " + combat.Phase)}{(swingHasIt ? " COUNTED" : "")} " +
                                            $"stride {_body.GetComponent<PlayerLocomotion>().ClipStride:0.00}");
            }
            done(slide);
        }

        [UnityTest]
        public IEnumerator WhileASwingHasTheBodyAFootThatIsDownStaysOnItsSpot([Values(0, 1, 2)] int pace, [Values(1, 3)] int clicks)
        {
#if UNITY_EDITOR
            FootSlide measured = null;
            yield return MeasureSwings(pace, clicks, slide => measured = slide);
            TestContext.WriteLine($"pace {pace}, {clicks} click(s): the body went {measured.Went:0.00} m with a swing on it; feet that were down slid {measured.Slid:0.000} m, and came down {measured.Footfalls} times");
            TestContext.WriteLine(measured.Log.ToString());
            Assert.Greater(measured.Went, pace == 0 ? 0.3f : 0.5f * clicks, "the swings did not move the body");
            // (Before: 0.6 m standing, 3 m out of a walk and 7 m out of a sprint, a swing.)
            Assert.Less(measured.Slid, 0.05f * clicks, "a foot that was down on the ground was dragged over it");
            if (pace > 0)
            {
                // The swing out of the walk or the run strides (its first foot may land under the clip's fade-in); the ones mashed after it are
                // standing swings, a foot down each.
                Assert.GreaterOrEqual(measured.Footfalls, clicks, "on the move the legs did not stride through the swing: the body was slid along on them");
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyStridesThroughASwingThrownOnTheMove()
        {
#if UNITY_EDITOR
            MakeBody(true);
            var poser = _body.GetComponent<SwordPoseDriver>();
            for (int i = 0; i < 30; i++)
            {
                yield return Frame(default, true);
            }
            var slide = new FootSlide(_body);
            // The copy is moved as its owner's moments have it: at a walk, then as the swing steps it in.
            float swung = -1.0f;
            for (int f = 0; f < 110; f++)
            {
                float pace = SwordStrikes.WalkPace * (swung < 0.0f ? 1.0f : SwordStrikes.SteppedInShare(SwordStrikes.KeysBackAt(SwordStrikeKind.BatSwingWalk), swung));
                _body.transform.position += Vector3.forward * (pace * Dt);
                if (f == 50)
                {
                    _body.GetComponent<PlayerAnimationDriver>().PlayRemoteState(SwordStrikes.BatSwingWalkName);
                    swung = 0.0f;
                }
                else if (swung >= 0.0f)
                {
                    swung += Dt;
                }
                yield return Frame(default, true);
                bool counted = swung >= 0.0f && swung < SwordStrikes.KeysBackAt(SwordStrikeKind.BatSwingWalk) && poser.ClipWeight > 0.99f;
                if (counted)
                {
                    Assert.AreEqual(SwordStrikeKind.BatSwingWalk, poser.Kind, "the copy is not playing the swing it was told");
                }
                slide.Frame(Dt, counted, counted ? "COUNTED" : string.Empty);
            }
            TestContext.WriteLine($"the copy went {slide.Went:0.00} m with the swing on it; feet that were down slid {slide.Slid:0.000} m, and came down {slide.Footfalls} times");
            TestContext.WriteLine(slide.Log.ToString());
            Assert.Greater(slide.Went, 0.5f);
            Assert.Less(slide.Slid, 0.05f, "on another player's screen the feet were dragged over the ground");
            Assert.GreaterOrEqual(slide.Footfalls, 2, "on another player's screen the legs did not stride");
#else
            yield break;
#endif
        }
    }
}
