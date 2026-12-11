using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A LIGHT SWITCH THE PLAYER IS NEAR (LightSwitchInteractor stands it): it names itself when looked at and E flips it, by the same look
    /// as every other thing E works (ItemInspector), so what the prompt names is what the press does. It stands a little off the wall in
    /// front of its plate, and a wall between it and the player's eyes hides it: a switch is flipped from its own room.
    /// </summary>
    public sealed class LightSwitchTarget : HoverTarget
    {
        public const string Name = "Light switch";

        internal LightSwitchInteractor Owner;
        internal BuildingSite Site;
        internal RoomLightPlan Plan;

        /// <summary>The room it lights.</summary>
        public RoomKey Room => Plan.Key;

        public override Vector3 Centre => transform.position;

        public override string Label => Name;

        public override string Keys => RoomLights.IsOn(Plan.Key) ? "[E] Off" : "[E] On";

        public override float ReachMetres => LightSwitchInteractor.ReachMetres;

        public override float LookDot => LightSwitchInteractor.LookDot;

        public override void Use(GameObject player) => Owner.Flip(Site, Plan);

        public override bool InSight(Transform player) => InteractionReach.EyesSee(player, Centre, transform);
    }
}
