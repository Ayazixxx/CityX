using CityX.Character;
using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A SHOWER THAT IS PART OF A BUILDING, NOT A PIECE OF FURNITURE TO CARRY OFF (the tutorial house's bath): it names itself when looked
    /// at and E turns its water on and off (ShowerSpray). On this machine only, as everything of the tutorial house is: each player
    /// plays it alone. The city's showers are furniture and answer for themselves (HomeThing, World.RunningWater).
    /// </summary>
    public sealed class ShowerTap : HoverTarget
    {
        /// <summary>The valve is looked at about here, over the piece's floor.</summary>
        private const float LookHeight = 1.5f;

        public string Name = "Shower";

        private ShowerSpray _spray;

        /// <summary>Stands a tap at <paramref name="piece"/>, which is where the furniture's own frame is.</summary>
        public static ShowerTap On(GameObject piece, ShowerFitting fitting, string name)
        {
            var tap = piece.AddComponent<ShowerTap>();
            tap.Name = name;
            tap._spray = ShowerSpray.On(piece, fitting, null);
            return tap;
        }

        public bool Running => _spray != null && _spray.Running;

        public override Vector3 Centre => transform.TransformPoint(new Vector3(_spray.Fitting.Rose.x, LookHeight, _spray.Fitting.Rose.z));

        public override string Label => Name;

        public override string Keys => Running ? "[E] Turn off the water" : "[E] Turn on the water";

        public override void Use(GameObject player)
        {
            _spray.Run(!_spray.Running);
            PositionalSound.Play(SwitchClick.Clip, Centre, 0.5f, _spray.Running ? 1.0f : SwitchClick.OffPitch, 0.0f, 10.0f);
        }
    }
}
