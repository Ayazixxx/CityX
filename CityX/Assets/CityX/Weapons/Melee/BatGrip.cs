using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// THE HANDS ON A BAT'S HANDLE (docs/BAT_SWINGS.md; owner, 2026-11-27, of a close picture of the fist: "its not gripping the bat properly, make the
    /// thumb wrap around the other side like an actual grip, its just in a gripping position with the thumb clipping through"). The handle lies across
    /// the palm and the fingers close over its far side, as round every handle (HandGrip's wrap). The thumb, modelled lying out along the handle,
    /// folded across the palm into the wood; here it goes down the near side of the handle instead, opposite the fingers, and bends on round under it.
    /// Its turns are the ones that lay it on a handle the bat's thickness without going into it (worked out on the hand's own shape,
    /// FusedBodyShape.Digits; BatGripTests measures it).
    /// </summary>
    public sealed class BatGrip : MonoBehaviour, IHandGripStyle
    {
        /// <summary>The thumb's root bone: swung round from along the handle to across it on the wrist's side, and folded down past it, degrees.</summary>
        public const float ThumbRootForwardDegrees = -150.0f;
        public const float ThumbRootDegrees = 70.0f;

        /// <summary>Its tip bone: bent on round under the handle.</summary>
        public const float ThumbTipForwardDegrees = -45.0f;
        public const float ThumbTipDegrees = 35.0f;

        public FingerAmounts StrongHandGrip => Wrapped;

        public FingerAmounts SupportHandGrip => Wrapped;

        /// <summary>Both fists hold it the same way.</summary>
        public static FingerAmounts Wrapped => new FingerAmounts(1.0f, 1.0f, 1.0f, 1.0f, 1.0f, ThumbRootForwardDegrees)
        {
            Authored = 1.0f,
            IndexRootDegrees = HandGrip.FingerProximalDegrees,
            IndexTipDegrees = HandGrip.FingerIntermediateDegrees,
            FingerRootDegrees = HandGrip.FingerProximalDegrees,
            FingerTipDegrees = HandGrip.FingerIntermediateDegrees,
            ThumbRootDegrees = ThumbRootDegrees,
            ThumbTipDegrees = ThumbTipDegrees,
            ThumbTipForward = ThumbTipForwardDegrees,
        };
    }
}
