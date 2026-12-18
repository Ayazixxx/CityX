using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// THE HOVER (Hover): a body with no legs (a Phantom) floats. Its legs' blend is held at the idle however it goes (the walk and the run bob
    /// the hips and pump the arms: PlayerLocomotion.Tick), nothing places its feet or hears them (the foot IK, FootLanded), and here it is lifted,
    /// bobs and trails its arms; it leans into its speed with the body's own lean (PlayerLocomotion.Lean.cs). All from what every machine
    /// knows, the species and the body's measured motion, so another player's copy floats the same with nothing sent.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>Whether the body has legs to walk on (SpeciesTraits.HasLegs): a Phantom has a tail.</summary>
        public bool HasLegs { get; private set; } = true;

        /// <summary>The body's travel over the ground, eased (Hover.EaseSeconds): what it leans and trails its arms by.</summary>
        private Vector3 _hoverVelocity;

        private void OnEnable()
        {
            SpeciesBody.Became += SpeciesChanged;
            SpeciesChanged(gameObject);
        }

        private void OnDisable()
        {
            SpeciesBody.Became -= SpeciesChanged;
        }

        // (Any body's: a species is put on rarely, and asking our own is cheaper than working out whose it was.)
        private void SpeciesChanged(GameObject body)
        {
            HasLegs = SpeciesTraits.HasLegs(SpeciesBody.Of(gameObject));
        }

        /// <summary>Its travel, eased, from what ApplyBodyLean measured; and how far it leans into it, as an extra lean along it (degrees).</summary>
        private Vector3 HoverLean(Vector3 flatVelocity, float deltaTime)
        {
            if (HasLegs)
            {
                return Vector3.zero;
            }
            _hoverVelocity = Vector3.Lerp(_hoverVelocity, flatVelocity, deltaTime > 0.0f ? 1.0f - Mathf.Exp(-deltaTime / Hover.EaseSeconds) : 0.0f);
            float speed = _hoverVelocity.magnitude;
            return speed > 1e-3f ? _hoverVelocity / speed * Hover.Lean(speed, SprintSpeed) : Vector3.zero;
        }

        /// <summary>
        /// The body lifted over where its feet would stand and bobbing, its arms trailing: after the feet (it has none to place) and before every
        /// pose that takes an arm (a gun's, a sword's, a spell's), which have it as they would anyway.
        /// </summary>
        private void ApplyHover()
        {
            // (Not by OnItsFeet: another player's copy, moved by the network, has no controller of its own, and floats all the same.)
            if (HasLegs || IsSitting || InCarSeat || PushUpOwnsTheBody || _climbWallWeight > 0.01f || _ledgeHandsWeight > 0.01f || _ladderBlend > 0.0f)
            {
                return;
            }
            // Each body at its own place in the bob, so two side by side do not rise and sink together.
            float time = Time.time + (GetInstanceID() & 255) * (Hover.BobSeconds / 256.0f);
            _animator.transform.localPosition += Vector3.up * Hover.Height(time);
            float forward = Vector3.Dot(_hoverVelocity, transform.forward);
            Vector3 right = transform.right;
            if (_leftUpperArm != null)
            {
                _leftUpperArm.rotation = Quaternion.AngleAxis(Hover.Arm(forward, SprintSpeed, time, right: false), right) * _leftUpperArm.rotation;
            }
            if (_rightUpperArm != null)
            {
                _rightUpperArm.rotation = Quaternion.AngleAxis(Hover.Arm(forward, SprintSpeed, time, right: true), right) * _rightUpperArm.rotation;
            }
        }
    }
}
