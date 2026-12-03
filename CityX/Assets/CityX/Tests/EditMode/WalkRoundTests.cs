using System.Collections.Generic;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>Round what is in the way (docs/HOBO.md; owner, 2026-12-02: "walk around them if they are in their path"), on made up ground.</summary>
    public sealed class WalkRoundTests
    {
        private const float Body = 0.35f, Dt = 1.0f / 60.0f, Speed = 4.0f, TurnRate = 150.0f;

        /// <summary>Round things in the way (x, z, radius), stood for a wall by a row of them.</summary>
        private readonly List<Vector3> _things = new List<Vector3>();
        private Vector2 _at;
        private float _reach;

        [SetUp]
        public void SetUp()
        {
            _things.Clear();
            _at = Vector2.zero;
            _reach = WalkRound.WalkReachMetres;
        }

        private void Wall(Vector2 from, Vector2 to)
        {
            int count = Mathf.CeilToInt(Vector2.Distance(from, to) / 0.1f);
            for (int i = 0; i <= count; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, i / (float)count);
                _things.Add(new Vector3(at.x, at.y, 0.1f));
            }
        }

        private static Vector2 Forward(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        private float Clear(float yaw, float margin)
        {
            Vector2 way = Forward(yaw);
            float room = _reach;
            foreach (Vector3 thing in _things)
            {
                Vector2 to = new Vector2(thing.x, thing.y) - _at;
                float wide = Mathf.Min(Body + margin, to.magnitude - thing.z), along = Vector2.Dot(to, way);
                float off = (to - way * along).magnitude, both = wide + thing.z;
                if (along > 0.0f && off < both) room = Mathf.Min(room, Mathf.Max(0.0f, along - Mathf.Sqrt(both * both - off * off)));
            }
            return room;
        }

        /// <summary>Walks to a goal as a hobo does, turning no faster than he can. The nearest he came to anything, less his own width; how far he turned in all.</summary>
        private bool WalksTo(Vector2 goal, float seconds, out float nearest, out float turned, out float widest)
        {
            var round = new WalkRound();
            float yaw = 0.0f;
            nearest = float.MaxValue;
            turned = widest = 0.0f;
            for (float t = 0.0f; t < seconds; t += Dt)
            {
                Vector2 to = goal - _at;
                if (to.magnitude < 0.5f) return true;
                float way = round.Way(Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, yaw, _reach = Mathf.Min(WalkRound.WalkReachMetres, to.magnitude), Clear, Dt);
                float next = Mathf.MoveTowardsAngle(yaw, way, TurnRate * Dt);
                turned += Mathf.Abs(Mathf.DeltaAngle(yaw, next));
                yaw = next;
                _at += Forward(yaw) * (Speed * Dt);
                widest = Mathf.Max(widest, Mathf.Abs(_at.x));
                foreach (Vector3 thing in _things) nearest = Mathf.Min(nearest, Vector2.Distance(_at, new Vector2(thing.x, thing.y)) - thing.z - Body);
            }
            return false;
        }

        [Test]
        public void OpenGroundIsWalkedStraight()
        {
            Assert.IsTrue(WalksTo(new Vector2(0.0f, 20.0f), 8.0f, out _, out float turned, out _));
            Assert.AreEqual(0.0f, turned, 0.01f);
        }

        [Test]
        public void APostIsPassedWithASmallTurnAndWithoutTouchingIt([Values(-0.4f, -0.1f, 0.0f, 0.2f, 0.45f)] float beside)
        {
            _things.Add(new Vector3(beside, 10.0f, 0.12f));
            Assert.IsTrue(WalksTo(new Vector2(0.0f, 20.0f), 8.0f, out float nearest, out float turned, out float widest));
            Assert.Greater(nearest, 0.0f, "he walked into the post");
            Assert.Less(turned, 100.0f, "he dithered before the post");
            Assert.Less(widest, 1.3f, "he went a long way round it");
        }

        [Test]
        public void AWallIsFollowedToItsEnd()
        {
            Wall(new Vector2(-9.0f, 8.0f), new Vector2(6.0f, 8.0f));
            Assert.IsTrue(WalksTo(new Vector2(0.0f, 18.0f), 20.0f, out float nearest, out float turned, out _), $"he did not get round the wall: at {_at}");
            Assert.Greater(nearest, -0.02f, "he walked into the wall");
            Assert.Less(turned, 400.0f, "he went one way and the other along the wall");
        }

        [Test]
        public void HeGetsOutOfACornerAndRoundIt()
        {
            Wall(new Vector2(-8.0f, 8.0f), new Vector2(2.0f, 8.0f));
            Wall(new Vector2(2.0f, 8.0f), new Vector2(2.0f, 2.0f));   // on his right, a wall back toward him
            Assert.IsTrue(WalksTo(new Vector2(0.0f, 18.0f), 20.0f, out float nearest, out _, out _), $"he stayed in the corner: at {_at}");
            Assert.Greater(nearest, -0.05f);
        }

        [Test]
        public void TwoWhoMeetEachGoToTheirRight()
        {
            _things.Add(new Vector3(0.0f, 2.0f, Body));
            var round = new WalkRound();
            float way = round.Way(0.0f, 0.0f, _reach, Clear, Dt);
            Assert.Greater(Mathf.DeltaAngle(0.0f, way), 0.0f);
        }

        /// <summary>Each with a second look of his own (a look among others is dozens of casts: all in one frame, every tenth of a second, was a hitch).</summary>
        [Test]
        public void ACrowdThatSetOffTogetherLooksAtOnceAndThenNotAllInTheSameFrame()
        {
            const int crowd = 10;
            var rounds = new WalkRound[crowd];
            for (int i = 0; i < crowd; i++) rounds[i] = new WalkRound((i + 0.5f) / crowd);
            int looks = 0, most = 0;
            float Counted(float yaw, float margin)
            {
                looks++;   // (nothing in the way: one question a look)
                return _reach;
            }

            for (int frame = 0; frame < 60; frame++)
            {
                looks = 0;
                foreach (WalkRound round in rounds) round.Way(0.0f, 0.0f, _reach, Counted, Dt);
                if (frame == 0) Assert.AreEqual(crowd, looks, "somebody set off without looking");
                else most = Mathf.Max(most, looks);
            }
            Assert.LessOrEqual(most, crowd / 3, "they still look all together");
        }

        [Test]
        public void ShutInOnEverySideHeDoesNotSpin()
        {
            for (int i = 0; i < 36; i++) _things.Add(new Vector3(Forward(i * 10.0f).x * 0.5f, Forward(i * 10.0f).y * 0.5f, 0.1f));
            var round = new WalkRound();
            for (int i = 0; i < 60; i++) Assert.AreEqual(0.0f, Mathf.DeltaAngle(0.0f, round.Way(0.0f, 0.0f, _reach, Clear, Dt)), 0.01f);
        }
    }
}
