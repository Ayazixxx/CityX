using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the plastic PHIZZ bottle (docs/PHIZZ_CAN.md "The plastic PHIZZ bottle"; owner, 2026-12-09: "make a plastic bottle version of
    /// phizz complete with drinking animation and moving liquid on the inside. reuse the same opening sound from the glass bottle for
    /// now"): PlasticBottleShape turned at the soda bottle's size, standing on its foot at the origin as a drink is held, its wall showing
    /// the drink in it below a level (_CITYX_LIQUID, BottledDrink), PHIZZ's label printed front and back on its panel, a yellow screw cap;
    /// the cap as it falls; and the bottle emptied (its wall and label, no cap), the thing kept to trade.
    /// </summary>
    public static class PhizzPlasticBottleBuilder
    {
        private const int Sides = 20;
        private const float RingEvery = 0.012f;
        private const int PrintColumns = 14;
        private const int PrintRows = 8;
        private const float PrintProud = 0.0004f;

        [MenuItem("CityX/Rebuild PHIZZ Plastic Bottle")]
        public static void BuildFromMenu() => Build(out _);

        public static GameObject Build(out GameObject empty)
        {
            float scale = PlasticBottleShape.Scale;
            float arc = PlasticBottleShape.LabelArcDegrees;
            return new PlasticBottleParts
            {
                Name = "phizz_plastic_bottle",
                EmptyName = "plastic_bottle",
                Radius = PlasticBottleShape.LabelRadius,
                Height = PlasticBottleShape.Height,
                NeckRadius = PlasticBottleShape.NeckRadius,
                Scale = scale,
                Mass = PhizzPlasticBottle.BottleMass,
                CapColour = PhizzPlasticBottle.CapColour,
                Wall = PlasticBottleParts.Save("phizz_plastic_bottle_wall", BottleMesh.Turned(PlasticBottleShape.Profile, Sides, RingEvery), scale),
                Cap = PlasticBottleParts.Save("phizz_plastic_bottle_cap", BottleMesh.Turned(PlasticBottleShape.Cap, Sides, RingEvery), scale),
                Round = new[]
                {
                    ("Print", PlasticBottleParts.Save("phizz_plastic_bottle_print", BottleMesh.Joined(Label(90.0f, arc), Label(270.0f, arc)), scale),
                        BottleBuilder.PrintMaterial($"{PlasticBottleParts.Folder}/phizz_plastic_bottle_print.mat", BottleShape.PhizzLabelPath)),
                },
            }.Build<PhizzPlasticBottle>(out empty);
        }

        private static BottleMesh.Model Label(float degrees, float arc) => BottleMesh.Printed(PlasticBottleShape.Profile, PlasticBottleShape.LabelFrom,
            PlasticBottleShape.LabelTo, degrees, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f);
    }
}
