using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A HAND CLOSED ROUND A HANDLE UNTIL IT TOUCHES (owner, 2026-11-27, of a close picture of the fist on the bat: the fingers "shouldnt be sticking up
    /// like this make them wrap around it cleanly. research hand + finger ik"). A fixed fold (FingerAmounts.Wrap) suits one thickness of handle at one
    /// place under the palm; on any other the fingertips stand off it or go into it. Games close a hand on a thing in one of three ways: a pose made by
    /// hand for each kind of grip, a limit set by hand on each finger's curl, or each joint folded until it meets the thing (the procedural grab of the
    /// VR toolkits; Rijpkema and Girard's grasping, 1991). A handle is a round bar, so the third can be worked out exactly from the hand's own shape:
    /// each finger's root folds until the finger meets the bar, then its tip folds until that meets it; the thumb goes round the other side, opposite
    /// the fingers, the same way. Pure maths on the modelled hand (FusedBodyShape.Digits), in the right hand's frame; the left hand is its mirror, and
    /// the folds are the same.
    /// </summary>
    public static class HandleGrip
    {
        /// <summary>How far a finger sinks into the handle, metres: a hand that only touches looks as if it is not holding.</summary>
        public const float PressMetres = 0.005f;

        /// <summary>The most a finger's root and its tip fold, degrees: with no handle to meet (a thin one, out of reach), a closed fist.</summary>
        public const float MostRootDegrees = 100.0f;

        public const float MostTipDegrees = 110.0f;

        /// <summary>The most the thumb's two bones fold.</summary>
        public const float MostThumbDegrees = 110.0f;

        /// <summary>
        /// The turns tried for the thumb's two bones (HandGrip.ThumbForward), degrees: swung round from lying along the handle to across it on the
        /// wrist's side, and its tip turned on round under.
        /// </summary>
        private static readonly float[] ThumbRootTurns = { -120.0f, -135.0f, -150.0f, -165.0f };

        private static readonly float[] ThumbTipTurns = { 0.0f, -25.0f, -45.0f, -65.0f };

        /// <summary>
        /// The fingers of a right hand closed round a handle <paramref name="radius"/> thick that runs along <paramref name="axis"/> through
        /// <paramref name="onAxis"/>, both in the hand bone's frame at the hand's modelled size.
        /// </summary>
        public static FingerAmounts Around(Vector3 onAxis, Vector3 axis, float radius)
        {
            axis.Normalize();
            var folds = new float[8];
            for (int digit = 0; digit < 4; digit++)
            {
                FusedBodyShape.Digit d = FusedBodyShape.Digits[digit];
                float reach = radius + d.Radius - PressMetres;
                Vector3 first = d.Knuckle - d.Root, second = d.Tip - d.Knuckle;
                // The root, until the finger (either bone of it, the tip still as modelled) meets the handle.
                float root = 0.0f;
                for (float degrees = 1.0f; degrees <= MostRootDegrees; degrees += 1.0f)
                {
                    Quaternion turn = HandGrip.FingerCurl(true, degrees);
                    Vector3 knuckle = d.Root + turn * first;
                    if (FromTheAxis(d.Root, knuckle, onAxis, axis) < reach || FromTheAxis(knuckle, knuckle + turn * second, onAxis, axis) < reach)
                    {
                        break;
                    }
                    root = degrees;
                }
                // Then the tip.
                Quaternion rootTurn = HandGrip.FingerCurl(true, root);
                Vector3 at = d.Root + rootTurn * first;
                float tip = 0.0f;
                for (float degrees = 1.0f; degrees <= MostTipDegrees; degrees += 1.0f)
                {
                    if (FromTheAxis(at, at + rootTurn * HandGrip.FingerCurl(true, degrees) * second, onAxis, axis) < reach)
                    {
                        break;
                    }
                    tip = degrees;
                }
                folds[digit * 2] = root;
                folds[digit * 2 + 1] = tip;
            }

            var amounts = new FingerAmounts(1.0f, 1.0f, 1.0f, 1.0f, 1.0f)
            {
                Authored = 1.0f,
                IndexRootDegrees = folds[0],
                IndexTipDegrees = folds[1],
                FingerRootDegrees = folds[2],
                FingerTipDegrees = folds[3],
                RingRootExtraDegrees = folds[4] - folds[2],
                RingTipExtraDegrees = folds[5] - folds[3],
                LittleRootExtraDegrees = folds[6] - folds[2],
                LittleTipExtraDegrees = folds[7] - folds[3],
            };
            CloseTheThumb(ref amounts, onAxis, axis, radius);
            return amounts;
        }

        /// <summary>
        /// The thumb round the handle's near side: of the turns tried, the one whose two bones, each folded until it meets the handle, end furthest
        /// round under it while lying on it.
        /// </summary>
        private static void CloseTheThumb(ref FingerAmounts amounts, Vector3 onAxis, Vector3 axis, float radius)
        {
            FusedBodyShape.Digit d = FusedBodyShape.Digits[4];
            float reach = radius + d.Radius - PressMetres;
            Vector3 first = d.Knuckle - d.Root, second = d.Tip - d.Knuckle;
            float best = float.MinValue;
            foreach (float rootTurn in ThumbRootTurns)
            {
                foreach (float tipTurn in ThumbTipTurns)
                {
                    float root = 0.0f;
                    for (float degrees = 1.0f; degrees <= MostThumbDegrees; degrees += 1.0f)
                    {
                        Quaternion turn = HandGrip.ThumbForward(true, rootTurn) * HandGrip.ThumbCurl(degrees);
                        Vector3 knuckle = d.Root + turn * first;
                        if (FromTheAxis(d.Root, knuckle, onAxis, axis) < reach
                            || FromTheAxis(knuckle, knuckle + turn * (HandGrip.ThumbForward(true, tipTurn) * second), onAxis, axis) < reach)
                        {
                            break;
                        }
                        root = degrees;
                    }
                    Quaternion rootRotation = HandGrip.ThumbForward(true, rootTurn) * HandGrip.ThumbCurl(root);
                    Vector3 at = d.Root + rootRotation * first;
                    float tip = 0.0f;
                    for (float degrees = 1.0f; degrees <= MostThumbDegrees; degrees += 1.0f)
                    {
                        if (FromTheAxis(at, at + rootRotation * (HandGrip.ThumbForward(true, tipTurn) * HandGrip.ThumbCurl(degrees)) * second, onAxis, axis) < reach)
                        {
                            break;
                        }
                        tip = degrees;
                    }
                    Vector3 end = at + rootRotation * (HandGrip.ThumbForward(true, tipTurn) * HandGrip.ThumbCurl(tip)) * second;
                    // Lying on the handle (its knuckle and its end as near it as they can be), on the wrist's side, and as far round under as it goes.
                    Vector3 knuckleOff = Off(at, onAxis, axis), endOff = Off(end, onAxis, axis);
                    float standsOff = Mathf.Max(0.0f, knuckleOff.magnitude - radius - d.Radius) + Mathf.Max(0.0f, endOff.magnitude - radius - d.Radius);
                    float score = -endOff.y / Mathf.Max(endOff.magnitude, 1e-4f) - 40.0f * standsOff - (knuckleOff.x > 0.0f ? 5.0f : 0.0f);
                    if (score > best)
                    {
                        best = score;
                        amounts.ThumbForward = rootTurn;
                        amounts.ThumbRootDegrees = root;
                        amounts.ThumbTipForward = tipTurn;
                        amounts.ThumbTipDegrees = tip;
                    }
                }
            }
        }

        /// <summary>A point's offset from the handle's line.</summary>
        private static Vector3 Off(Vector3 point, Vector3 onAxis, Vector3 axis)
        {
            Vector3 from = point - onAxis;
            return from - axis * Vector3.Dot(from, axis);
        }

        /// <summary>How near a stretch of finger (from <paramref name="a"/> to <paramref name="b"/>) comes to the handle's line, metres.</summary>
        public static float FromTheAxis(Vector3 a, Vector3 b, Vector3 onAxis, Vector3 axis)
        {
            // The stretch laid flat across the line (what is along the line taken off), and the line's point nearest it.
            Vector3 p = Off(a, onAxis, axis), q = Off(b, onAxis, axis);
            Vector3 along = q - p;
            float t = along.sqrMagnitude > 1e-10f ? Mathf.Clamp01(-Vector3.Dot(p, along) / along.sqrMagnitude) : 0.0f;
            return (p + along * t).magnitude;
        }
    }
}
