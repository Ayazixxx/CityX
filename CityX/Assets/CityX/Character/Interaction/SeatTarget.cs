using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A SEAT THAT IS PART OF THE CITY (a bench in the street, a chair on a terrace, the tutorial house's sofa): it names itself when looked
    /// at and E sits down on it (PlayerSitting). It stands at the middle of the seat's front edge, on its top, turned the way a sitter
    /// faces. Furniture that can be carried off answers for itself (HomeThing).
    /// </summary>
    public sealed class SeatTarget : HoverTarget
    {
        /// <summary>How far over the seat's top the point looked at is, metres.</summary>
        private const float LookAbove = 0.25f;

        public string Name = "Seat";

        public override Vector3 Centre => transform.position + Vector3.up * LookAbove;

        public override string Label => Name;

        public override string Keys => "[E] Sit";

        public override float ReachMetres => 2.6f;

        public override float LookDot => 0.7f;

        public override void Use(GameObject player)
        {
            if (player.TryGetComponent(out PlayerSitting sitting))
            {
                sitting.Sit(transform.position, transform.forward);
            }
        }

        public override bool InSight(Transform player) =>
            PlayerSitting.CanSit(player.gameObject) && !PlayerSitting.IsTaken(PlayerSitting.RestOn(transform.position, transform.forward, player.lossyScale.y));
    }
}
