using System.Collections.Generic;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.World
{
    /// <summary>
    /// One place to sit on a piece of furniture, in the piece's own frame: the middle of its front edge, on the seat's top, and which way
    /// the sitter faces. The front edge, not where the sitter's weight is: a body sits as far back from it as its thighs are long
    /// (PlayerSitting.BackFromEdge), so its knees are past the edge on a deep sofa as on a narrow bench, not through the seat's front.
    /// </summary>
    public readonly struct SeatPlace
    {
        /// <summary>The middle of the place's front edge on the seat's top (x across the piece, y up from its floor, z toward its front).</summary>
        public readonly Vector3 At;

        /// <summary>Degrees the sitter is turned from the piece's own front (+z).</summary>
        public readonly float Yaw;

        public SeatPlace(float x, float height, float z, float yaw = 0.0f)
        {
            At = new Vector3(x, height, z);
            Yaw = yaw;
        }
    }

    /// <summary>
    /// WHERE ONE SITS ON THE FURNITURE (owner, 2026-12-10: "make it so you can press E to sit on chairs/couches/seats"): the places of
    /// each piece of the kit that is a seat, by the shapes FurnitureKit draws (FurnitureSeatTests holds the two together).
    /// </summary>
    public static class FurnitureSeats
    {
        private static readonly SeatPlace[] None = new SeatPlace[0];

        private static readonly Dictionary<Kind, SeatPlace[]> Places = new Dictionary<Kind, SeatPlace[]>
        {
            { Kind.Sofa, new[] { new SeatPlace(-0.525f, 0.70f, 1.12f), new SeatPlace(0.525f, 0.70f, 1.12f) } },   // a cushion each
            { Kind.Armchair, new[] { new SeatPlace(0.0f, 0.55f, 1.1f) } },
            { Kind.Chair, new[] { new SeatPlace(0.0f, 0.64f, 0.28f) } },
            { Kind.Toilet, new[] { new SeatPlace(0.0f, 0.60f, 0.97f) } },
        };

        public static IReadOnlyList<SeatPlace> Of(Kind kind) => Places.TryGetValue(kind, out SeatPlace[] places) ? places : None;

        /// <summary>The places of the piece an item is (HomeFurniture.ItemId); none on what is no furniture.</summary>
        public static IReadOnlyList<SeatPlace> OfItem(string itemId)
        {
            HomeFurniture what = HomeFurniture.Find(itemId);
            return what != null ? Of(what.Kind) : None;
        }

        public static bool IsSeat(Kind kind) => Places.ContainsKey(kind);
    }
}
