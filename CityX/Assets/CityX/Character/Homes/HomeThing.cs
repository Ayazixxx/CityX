using System.Collections.Generic;
using CityX.Items;
using CityX.World;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A piece of furniture standing in the world (docs/HOMES.md), found or somebody's: what it is called when looked at and what E does. One's own:
    /// E looks into it (opening its doors and drawers), E held takes it up. A found bed: E makes the room one's own. Anything found: E held takes it.
    /// A seat, anybody's: E sits down on it (FurnitureSeats, PlayerSitting). A shower, anybody's: E turns its water on and off for everyone
    /// (ShowerFittings, RunningWater).
    /// </summary>
    public sealed class HomeThing : HoverTarget
    {
        public RoomKey Room;

        /// <summary>Its number: its home's (HomePiece.Id), or of the found.</summary>
        public int Piece;

        public string ItemId;

        /// <summary>Whose it is (a character's id and name); empty for found.</summary>
        public string OwnerId = string.Empty, OwnerName = string.Empty;

        /// <summary>The middle of its front, in its own frame.</summary>
        public Vector3 LookPoint;

        /// <summary>Its doors, drawers and lids, opened while somebody here looks into it.</summary>
        public readonly List<LootContainer> Parts = new List<LootContainer>();

        private static RaycastHit[] Hits = new RaycastHit[16];

        private bool IsFound => string.IsNullOrEmpty(OwnerId);

        private bool IsMine => OwnerId == Homes.Me;

        private bool IsBed => HomeFurniture.Find(ItemId)?.IsBed ?? false;

        /// <summary>Its water, when it is a shower (RunningWater: the same for everybody in a session).</summary>
        public TapKey Tap => new TapKey(Room, Piece);

        private bool HasShower => ShowerFittings.TryGetItem(ItemId, out _);

        /// <summary>Where one sits on it, in its own frame; none on what is no seat.</summary>
        private IReadOnlyList<SeatPlace> Seats => FurnitureSeats.OfItem(ItemId);

        public override Vector3 Centre => transform.TransformPoint(LookPoint);

        public override string Label => IsFound || IsMine ? FurnitureItems.NameOf(ItemId) : $"{FurnitureItems.NameOf(ItemId)} ({OwnerName}'s)";

        public override string Keys
        {
            get
            {
                if (Seats.Count > 0) return IsFound || IsMine ? "[E] Sit     [hold E] Take" : "[E] Sit";
                if (HasShower)
                {
                    string water = RunningWater.IsOn(Tap) ? "[E] Turn off the water" : "[E] Turn on the water";
                    return IsFound || IsMine ? water + "     [hold E] Take" : water;
                }
                if (!IsFound && !IsMine) return string.Empty;
                if (IsFound && IsBed) return Homes.Mine == null ? "[E] Claim this room     [hold E] Take" : "[hold E] Take";
                return !IsFound && FurnitureItems.SlotsOf(ItemId) > 0 ? "[E] Open     [hold E] Take" : "[hold E] Take";
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            HomeStorage.Toggled += OnToggled;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            HomeStorage.Toggled -= OnToggled;
        }

        public override void Use(GameObject player)
        {
            if (Seats.Count > 0)
            {
                SitDown(player);
            }
            else if (HasShower)
            {
                RunningWater.Turn(Tap);
                AudioSource.PlayClipAtPoint(SwitchClick.Clip, Centre, 0.5f);
            }
            else if (IsFound && IsBed)
            {
                Homes.Claim(Room, Piece);
            }
            else if (IsMine && FurnitureItems.SlotsOf(ItemId) > 0)
            {
                HomeStorage.Open(player.GetComponent<Inventory>(), transform, Room, Piece, ItemId);
            }
        }

        /// <summary>Sits <paramref name="player"/> on the free place of it nearest to where they stand.</summary>
        private void SitDown(GameObject player)
        {
            if (!PlayerSitting.CanSit(player))
            {
                return;
            }
            bool any = false;
            Vector3 best = default, facing = default;
            float nearest = float.MaxValue;
            foreach (SeatPlace place in Seats)
            {
                Vector3 front = transform.TransformPoint(place.At), faces = transform.rotation * Quaternion.Euler(0.0f, place.Yaw, 0.0f) * Vector3.forward;
                float away = (front - player.transform.position).sqrMagnitude;
                if (away < nearest && !PlayerSitting.IsTaken(PlayerSitting.RestOn(front, faces, player.transform.lossyScale.y)))
                {
                    any = true;
                    nearest = away;
                    best = front;
                    facing = faces;
                }
            }
            if (any)
            {
                player.GetComponent<PlayerSitting>().Sit(best, facing);
            }
        }

        public override void Hold(GameObject player)
        {
            var bag = player.GetComponent<Inventory>();
            if (bag != null && (IsFound || IsMine))
            {
                Homes.TakeUp(bag, IsFound ? HomeAsk.TakeFound : HomeAsk.TakeUp, Room, Piece, ItemId);
            }
        }

        /// <summary>Nothing but itself between the body's eyes and its front: a wardrobe is not named through the wall.</summary>
        public override bool InSight(Transform player)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            Vector3 eyes = player.position + Vector3.up * ((locomotion != null ? locomotion.StandingHeight : 2.6f) * LootSearcher.EyeShare);
            Vector3 to = Centre - eyes;
            int count = CityX.Core.Casts.Ray(eyes, to.normalized, ref Hits, to.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = Hits[i].transform;
                if (!hit.IsChildOf(player) && !hit.IsChildOf(transform) && hit.GetComponentInParent<HomeThing>() == null)
                {
                    return false;
                }
            }
            return true;
        }

        private void OnToggled(HomeStorage storage, bool open)
        {
            if (storage.Thing != transform)
            {
                return;
            }
            foreach (LootContainer part in Parts)
            {
                if (open) part.Open();
                else part.Close();
            }
        }
    }
}
