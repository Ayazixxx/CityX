using System;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// CARRIED BY WHAT IT STANDS ON (a monorail car, View/Streets/MonorailTrains; docs/LAYERED_CITY_PLAN.md). The body's lean, its feet, its
    /// fists, a vault and a climb all work from where the body was a frame ago and from spots in the world they hold on to. A car moving
    /// at 17 m/s under a body standing still is no sprint of the body's, and the sill it vaults is going with it: whatever carries a body
    /// says by how much, each frame, and all of those go along.
    /// </summary>
    public sealed partial class PlayerLocomotion
    {
        /// <summary>The body was carried this far by what it stands on: whatever holds a spot in the world moves it by as much.</summary>
        public event Action<Vector3> WasCarried;

        /// <summary>How far the body has been carried by what it stands on in all (for tests).</summary>
        public Vector3 CarriedSoFar { get; private set; }

        /// <summary>Moves the body by <paramref name="moved"/> as what it stands on did: no step of its own, no fall, no teleport.</summary>
        public void CarriedBy(Vector3 moved)
        {
            transform.position += moved;
            Physics.SyncTransforms();   // a raw position write is invisible to the controller's next Move without this
            NoteCarried(moved);
        }

        /// <summary>
        /// The body has ALREADY been moved by <paramref name="moved"/> with what it stands on (another player's copy, which the network puts
        /// where its owner is): nothing of it is to be read as the body's own motion.
        /// </summary>
        public void NoteCarried(Vector3 moved)
        {
            CarriedSoFar += moved;
            _footIkLastPosition += moved;
            _leanLastPosition += moved;
            _feet.Carry(moved);
            _footwork.Carry(moved);
            _stairSteps.Carry(moved);
            _leftPlant.Carry(moved);
            _rightPlant.Carry(moved);
            _glide.Carry(moved.y);
            _stairRun.Carry(moved.y);
            _climbStepper.Carry(moved);
            _climbWallPoint += moved;
            _ledgeLip += moved;
            _stepUpFace += moved;
            _stepUpTopY += moved.y;
            WasCarried?.Invoke(moved);
        }
    }
}
