using System.Collections.Generic;
using CityX.Wearables;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The cloth of a closed robe (RobeSkirt; owner, 2026-12-17: "make sure its functional for player animations without body clipping through"): on a
    /// cone of the Hooded Cloak's size and two legs posed here, so the rule is held to without a body.
    /// </summary>
    public sealed class RobeSkirtTests
    {
        private const float Step = 1.0f / 60.0f;
        private const int Rounds = 3;
        private const float HipHigh = 0.9f, HipOut = 0.17f, ThighLong = 0.4f, ShinLong = 0.36f;

        /// <summary>The cloth's clearance and a leg's own thickness under it, metres: what the cloth is kept off, and what would be seen through it.</summary>
        private const float Clear = 0.17f, Leg = 0.12f;

        /// <summary>The most a strand is pulled long between two points, of its length, with the legs at their fastest.</summary>
        private const float MostPulled = 1.8f;

        /// <summary>The robe as made: five rings from the waist to the ankles, wider at the hem.</summary>
        private static Vector3[] Rest()
        {
            float[] high = { 1.06f, 0.835f, 0.61f, 0.38f, 0.15f };
            var rest = new Vector3[high.Length * RobeSkirt.Columns];
            for (int i = 0; i < rest.Length; i++)
            {
                float up = high[i / RobeSkirt.Columns], wide = Mathf.Lerp(0.48f, 0.36f, up), turn = i % RobeSkirt.Columns * Mathf.PI * 2.0f / RobeSkirt.Columns;
                rest[i] = new Vector3(Mathf.Sin(turn) * wide, up, Mathf.Cos(turn) * wide * 0.85f);
            }
            return rest;
        }

        /// <summary>Both legs: each thigh turned ahead and out, each knee bent back, degrees.</summary>
        private static RobeSkirt.Limb[] Legs(Vector3 hips, (float ahead, float outward, float knee) left, (float ahead, float outward, float knee) right)
        {
            var limbs = new RobeSkirt.Limb[4];
            for (int leg = 0; leg < 2; leg++)
            {
                (float ahead, float outward, float knee) = leg == 0 ? left : right;
                float side = leg == 0 ? -1.0f : 1.0f;
                Quaternion thigh = Quaternion.Euler(0.0f, 0.0f, outward * side) * Quaternion.Euler(-ahead, 0.0f, 0.0f);
                Vector3 hip = hips + new Vector3(HipOut * side, 0.0f, 0.0f);
                Vector3 at = hip + thigh * Vector3.down * ThighLong;
                Vector3 ankle = at + thigh * Quaternion.Euler(knee, 0.0f, 0.0f) * Vector3.down * ShinLong;
                limbs[leg * 2] = new RobeSkirt.Limb { From = hip, To = at, RadiusFrom = Clear, RadiusTo = Clear, Upright = Vector3.down };
                limbs[leg * 2 + 1] = new RobeSkirt.Limb { From = at, To = ankle, RadiusFrom = Clear, RadiusTo = Clear, Upright = Vector3.down };
            }
            return limbs;
        }

        private static RobeSkirt.Limb[] Standing(Vector3 hips) => Legs(hips, (0.0f, 0.0f, 0.0f), (0.0f, 0.0f, 0.0f));

        private static Vector3 HipsAt(float high) => new Vector3(0.0f, high, 0.0f);

        private static Matrix4x4 Frame(float hipsHigh) => Matrix4x4.Translate(new Vector3(0.0f, hipsHigh - HipHigh, 0.0f));

        [Test]
        public void OnABodyStandingItHangsAsItIsMade()
        {
            Vector3[] rest = Rest();
            var skirt = new RobeSkirt(rest);
            for (int frame = 0; frame < 30; frame++) skirt.Settle(Frame(HipHigh), Standing(HipsAt(HipHigh)), 0.0f, Step, Rounds);
            for (int i = 0; i < skirt.Count; i++)
            {
                Assert.Less(Vector3.Distance(rest[i], skirt.At(i)), 0.05f, $"point {i} stands at {skirt.At(i):F3}, made at {rest[i]:F3}");
                Assert.Less(Quaternion.Angle(Quaternion.identity, skirt.Turn(i)), 12.0f, $"the cloth is turned at point {i}");
            }
        }

        private static readonly object[] Poses =
        {
            new object[] { "walking", (25.0f, 0.0f, 10.0f), (-20.0f, 0.0f, 25.0f), 0.9f },
            new object[] { "sprinting", (75.0f, 0.0f, 80.0f), (-35.0f, 0.0f, 60.0f), 0.9f },
            new object[] { "crouching", (95.0f, 10.0f, 130.0f), (60.0f, 10.0f, 130.0f), 0.5f },
            new object[] { "one knee raised to the chest", (120.0f, 0.0f, 120.0f), (0.0f, 0.0f, 0.0f), 0.9f },
            new object[] { "both knees tucked", (110.0f, 5.0f, 120.0f), (110.0f, 5.0f, 120.0f), 0.9f },
            new object[] { "legs apart, climbing", (20.0f, 70.0f, 90.0f), (10.0f, 35.0f, 60.0f), 0.9f },
            new object[] { "a kick to the side", (0.0f, 85.0f, 0.0f), (0.0f, 0.0f, 0.0f), 0.9f },
        };

        /// <summary>
        /// Into the pose in a fifth of a second, as a fast move does, and held there for two: no strand, nor the cloth between two, in a leg at any moment of
        /// it, and no strand pulled long (a hem thrown over a thigh it hung in front of crept into the leg only after a while).
        /// </summary>
        [TestCaseSource(nameof(Poses))]
        public void NoLegComesThrough(string pose, (float ahead, float outward, float knee) left, (float ahead, float outward, float knee) right, float hipsHigh)
        {
            Vector3[] rest = Rest();
            var skirt = new RobeSkirt(rest);
            float floor = hipsHigh < HipHigh ? 0.05f : -5.0f;
            skirt.Settle(Frame(HipHigh), Standing(HipsAt(HipHigh)), floor, Step, Rounds);
            for (int frame = 1; frame <= 120; frame++)
            {
                float t = Mathf.Clamp01(frame / 12.0f), high = Mathf.Lerp(HipHigh, hipsHigh, t);
                RobeSkirt.Limb[] legs = Legs(HipsAt(high), Part(left, t), Part(right, t));
                skirt.Settle(Frame(high), legs, floor, Step, Rounds);
                Assert.Less(Deepest(skirt, legs, out string where), 0.0f, $"{pose}, frame {frame}: {where}");
                Assert.Less(Pulled(skirt, rest), MostPulled, $"{pose}, frame {frame}: the cloth is pulled long");
            }
        }

        private static (float, float, float) Part((float ahead, float outward, float knee) whole, float t) => (whole.ahead * t, whole.outward * t, whole.knee * t);

        /// <summary>The longest any strand is between two of its points, of the length it is made.</summary>
        private static float Pulled(RobeSkirt skirt, Vector3[] rest)
        {
            float most = 0.0f;
            for (int i = RobeSkirt.Columns; i < skirt.Count; i++)
            {
                int above = i - RobeSkirt.Columns;
                most = Mathf.Max(most, Vector3.Distance(skirt.At(i), skirt.At(above)) / Vector3.Distance(rest[i], rest[above]));
            }
            return most;
        }

        /// <summary>How far the cloth is inside a leg at the worst, metres: each point and the middles to the next one round and the one below.</summary>
        private static float Deepest(RobeSkirt skirt, RobeSkirt.Limb[] legs, out string where)
        {
            float deepest = float.MinValue;
            where = "";
            for (int i = 0; i < skirt.Count; i++)
            {
                int next = i % RobeSkirt.Columns == RobeSkirt.Columns - 1 ? i - RobeSkirt.Columns + 1 : i + 1;
                var looked = new List<Vector3> { skirt.At(i), (skirt.At(i) + skirt.At(next)) * 0.5f };
                if (i + RobeSkirt.Columns < skirt.Count) looked.Add((skirt.At(i) + skirt.At(i + RobeSkirt.Columns)) * 0.5f);
                foreach (Vector3 at in looked)
                {
                    for (int l = 0; l < legs.Length; l++)
                    {
                        Vector3 along = legs[l].To - legs[l].From;
                        float t = Mathf.Clamp01(Vector3.Dot(at - legs[l].From, along) / along.sqrMagnitude);
                        float inside = Leg - Vector3.Distance(at, legs[l].From + along * t);
                        if (inside > deepest)
                        {
                            deepest = inside;
                            where = $"the cloth at point {i} is {inside * 100.0f:F1} cm into leg piece {l}";
                        }
                    }
                }
            }
            return deepest;
        }

        [Test]
        public void TheClothInFrontLiesOverARaisedKneeAndTheClothBehindHangs()
        {
            var skirt = new RobeSkirt(Rest());
            RobeSkirt.Limb[] legs = Legs(HipsAt(HipHigh), (90.0f, 0.0f, 90.0f), (0.0f, 0.0f, 0.0f));
            for (int frame = 0; frame < 60; frame++) skirt.Settle(Frame(HipHigh), legs, -5.0f, Step, Rounds);
            int overKnee = RobeSkirt.Columns - 1 + RobeSkirt.Columns;   // the strand ahead of the left leg, its second point
            Assert.Greater(skirt.At(overKnee).y, legs[0].To.y, "the robe's front went under the raised knee");
            int behind = RobeSkirt.Columns / 2 + 4 * RobeSkirt.Columns;
            Assert.Less(skirt.At(behind).z, 0.0f, "the robe's back came forward");
            Assert.Less(skirt.At(behind).y, 0.45f, "the robe's back does not hang");
        }

        [Test]
        public void NothingGoesUnderTheFloorAndWhatIsTooLongDoesNotSpreadFar()
        {
            var skirt = new RobeSkirt(Rest());
            const float crouched = 0.5f, floor = 0.06f;
            for (int frame = 0; frame < 60; frame++)
            {
                skirt.Settle(Frame(crouched), Legs(HipsAt(crouched), (95.0f, 10.0f, 130.0f), (80.0f, 10.0f, 130.0f)), floor, Step, Rounds);
            }
            for (int i = 0; i < skirt.Count; i++)
            {
                Vector3 at = skirt.At(i);
                Assert.GreaterOrEqual(at.y, floor - 1e-4f, $"point {i} is under the floor");
                Assert.Less(new Vector2(at.x, at.z).magnitude, 1.0f, $"the cloth lies spread out to {at:F2}");
                if (at.y < floor + 0.01f)
                {
                    Assert.Greater((skirt.Turn(i) * Vector3.up).y, 0.95f, $"the cloth at point {i} is tipped over on the floor: its folds go through it");
                }
            }
        }

        [Test]
        public void ABodyPutSomewhereElseHasItsRobeOnAtOnce()
        {
            Vector3[] rest = Rest();
            var skirt = new RobeSkirt(rest);
            skirt.Settle(Frame(HipHigh), Standing(HipsAt(HipHigh)), 0.0f, Step, Rounds);
            var moved = new Vector3(300.0f, 0.0f, -80.0f);
            skirt.Settle(Matrix4x4.Translate(moved), Standing(HipsAt(HipHigh) + moved), 0.0f, Step, Rounds);
            for (int i = 0; i < skirt.Count; i++)
            {
                Assert.Less(Vector3.Distance(rest[i] + moved, skirt.At(i)), 0.06f, $"point {i} was left behind");
            }
        }

        [Test]
        public void UpsideDownItGoesWithTheBodyInsteadOfFallingOverTheHead()
        {
            var skirt = new RobeSkirt(Rest());
            Matrix4x4 over = Matrix4x4.TRS(new Vector3(0.0f, 2.0f * HipHigh, 0.0f), Quaternion.Euler(180.0f, 0.0f, 0.0f), Vector3.one);
            RobeSkirt.Limb[] legs = Legs(HipsAt(HipHigh), (180.0f, 0.0f, 0.0f), (180.0f, 0.0f, 0.0f));
            for (int frame = 0; frame < 30; frame++) skirt.Settle(over, legs, float.NegativeInfinity, Step, Rounds);
            for (int i = skirt.Count - RobeSkirt.Columns; i < skirt.Count; i++)
            {
                Assert.Greater(skirt.At(i).y, HipHigh, "the hem of a body in a flip hangs over its head");
            }
        }

        [Test]
        public void ItTakesNothingFromTheCollector()
        {
            var skirt = new RobeSkirt(Rest());
            RobeSkirt.Limb[] legs = Legs(HipsAt(HipHigh), (60.0f, 0.0f, 60.0f), (-20.0f, 0.0f, 20.0f));
            skirt.Settle(Frame(HipHigh), legs, 0.0f, Step, Rounds);
            Assert.AreEqual(0, GarbageMeasure.TimesTakenBy(() =>
            {
                for (int frame = 0; frame < 20; frame++) skirt.Settle(Frame(HipHigh), legs, 0.0f, Step, Rounds);
            }));
        }
    }
}
