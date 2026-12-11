using System.Collections.Generic;
using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE LIGHT SWITCHES NEAR THE PLAYER, AS THINGS E WORKS (LightSwitchTarget): one of these in the scene (on the CityStreamer), not a
    /// component on every switch. There is a switch in every room of every building, found from the plan (World.RoomLighting); a few times a
    /// second the handful within a few steps of the player are stood as targets, each of which names itself when looked at ("Light switch",
    /// [E] On or Off) and is not there for a look that a wall is in the way of. The switch flips in every building; the room lights up only
    /// where the building has power (World.PowerGrid): elsewhere it clicks and nothing happens.
    ///
    /// Until 2026-12-11 a switch had no prompt and was found only on the press itself, by reach and a wide cone with no thought for walls:
    /// one in the next room answered, and the door beside it answered instead as often as not (owner: "they should not be flickable
    /// through walls ive been having that glitch as well as the doors opening when im trying to flip the lightswitch and vise versa").
    /// </summary>
    public sealed class LightSwitchInteractor : MonoBehaviour
    {
        /// <summary>How far from the player's feet a switch may be to be flipped, metres (it is <see cref="RoomLighting.SwitchHeight"/> up its wall).</summary>
        public const float ReachMetres = 2.8f;

        /// <summary>How far above or below the switch the player's own switch height may be (a different floor is not reachable).</summary>
        public const float ReachUpDown = 1.6f;

        /// <summary>How directly it must be looked at (the cosine of 8 degrees): a plate a hand wide beside a door, which is the next thing along.</summary>
        public const float LookDot = 0.99f;

        /// <summary>How far round the player switches are stood, how many at most, and how often they are looked for, seconds.</summary>
        public const float StandWithin = 5.0f;

        public const int Most = 8;

        public const float LookEvery = 0.25f;

        /// <summary>How far off its wall the point looked at is, metres: in the room's air, where a look from inside the room reaches it.</summary>
        public const float OffTheWall = 0.08f;

        private static readonly List<(BuildingSite Site, RoomLightPlan Plan)> Found = new List<(BuildingSite, RoomLightPlan)>();

        private readonly List<LightSwitchTarget> _targets = new List<LightSwitchTarget>();
        private float _wait;

        /// <summary>The last switch flipped (for tests and the HUD), and whether its building had power.</summary>
        public RoomKey LastFlipped { get; private set; }
        public bool LastHadPower { get; private set; }

        private void Update()
        {
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0.0f)
            {
                return;
            }
            _wait = LookEvery;
            GameObject player = LocalPlayerBody.Find();
            Stand(player != null ? player.transform.position : (Vector3?)null);
        }

        /// <summary>Stands the switches near <paramref name="feet"/> at once (none: no switches). Public for tests and captures.</summary>
        public void Stand(Vector3? feet)
        {
            Found.Clear();
            CityWorld world = CurrentWorld.Instance;
            if (feet.HasValue && world != null)
            {
                Near(world, feet.Value, Found);
            }
            int count = Mathf.Min(Found.Count, Most);
            for (int i = 0; i < count; i++)
            {
                if (i == _targets.Count)
                {
                    var made = new GameObject("Light switch");
                    made.transform.SetParent(transform, false);
                    LightSwitchTarget target = made.AddComponent<LightSwitchTarget>();
                    target.Owner = this;
                    _targets.Add(target);
                }
                (BuildingSite site, RoomLightPlan plan) = Found[i];
                _targets[i].Site = site;
                _targets[i].Plan = plan;
                _targets[i].transform.position = SwitchPoint(site, plan) + Facing(site, plan) * OffTheWall;
                _targets[i].gameObject.SetActive(true);
            }
            for (int i = count; i < _targets.Count; i++)
            {
                _targets[i].gameObject.SetActive(false);
            }
        }

        internal void Flip(BuildingSite site, RoomLightPlan plan)
        {
            RoomLights.Flip(plan.Key);
            LastFlipped = plan.Key;
            LastHadPower = PowerGrid.IsOn(site);
            PositionalSound.Play(SwitchClick.Clip, SwitchPoint(site, plan), 0.7f, RoomLights.IsOn(plan.Key) ? 1.0f : SwitchClick.OffPitch, 0.0f, 12.0f);
        }

        /// <summary>Where a room's switch is, in the world.</summary>
        public static Vector3 SwitchPoint(BuildingSite site, RoomLightPlan plan)
        {
            site.LocalToWorld(plan.Switch.x, plan.Switch.z, out double wx, out double wz);
            return new Vector3((float)wx, plan.Switch.y, (float)wz);
        }

        /// <summary>The way a room's switch faces (into its room), in the world.</summary>
        public static Vector3 Facing(BuildingSite site, RoomLightPlan plan)
        {
            return Quaternion.Euler(0.0f, CityMeshBuilder.YawDegreesOf(site), 0.0f) * plan.SwitchFacing;
        }

        /// <summary>
        /// The switches within <see cref="StandWithin"/> of somebody standing at <paramref name="feet"/>, on their own floor, nearest first: of
        /// the building they stand in (a little margin: they may be right by the front door), and in one with a floor plan the rooms of
        /// the storey they are on (its stairwells came with the building).
        /// </summary>
        public static void Near(CityWorld world, Vector3 feet, List<(BuildingSite Site, RoomLightPlan Plan)> into)
        {
            if (!world.TryBuildingAt(feet + Vector3.up * 0.5f, out BuildingSite site, 0.5))
            {
                return;
            }
            Add(site, RoomLighting.PlansFor(site), feet, into);
            InteriorPlan interior = InteriorPlan.For(site);
            if (interior != null)
            {
                Add(site, RoomLighting.PlansFor(site, RoomLighting.StoreyAt(site, interior, feet.y)), feet, into);
            }
            into.Sort((a, b) => (SwitchPoint(a.Site, a.Plan) - feet).sqrMagnitude.CompareTo((SwitchPoint(b.Site, b.Plan) - feet).sqrMagnitude));
        }

        private static void Add(BuildingSite site, List<RoomLightPlan> plans, Vector3 feet, List<(BuildingSite, RoomLightPlan)> into)
        {
            foreach (RoomLightPlan plan in plans)
            {
                Vector3 at = SwitchPoint(site, plan);
                if (Mathf.Abs(at.y - (feet.y + RoomLighting.SwitchHeight)) <= ReachUpDown
                    && new Vector2(at.x - feet.x, at.z - feet.z).sqrMagnitude <= StandWithin * StandWithin)
                {
                    into.Add((site, plan));
                }
            }
        }
    }
}
