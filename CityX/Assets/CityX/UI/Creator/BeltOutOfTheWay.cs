using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The belt taken out of the picture while the creator's camera is under it (ConveyorBelt.ShowTo): a drag down beside the body sinks
    /// the camera under its feet to paint the soles (CharacterCreator.View), and there the belt is all it would see. After every Update,
    /// so the camera is where this frame's drag left it.
    /// </summary>
    public sealed class BeltOutOfTheWay : MonoBehaviour
    {
        [Header("Wired by CharacterCreatorBuilder")]
        public ConveyorBelt Belt;

        [Tooltip("The creator's own camera.")]
        public Camera View;

        private void LateUpdate()
        {
            if (Belt != null && View != null)
            {
                // The wider view of the belt's end is never under it.
                Belt.ShowTo(View.enabled ? View.transform.position : Belt.transform.position + Vector3.up);
            }
        }
    }
}
