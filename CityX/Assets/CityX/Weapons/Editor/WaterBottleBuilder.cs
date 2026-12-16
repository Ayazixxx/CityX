using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the water bottle (docs/PHIZZ_CAN.md "The water bottle"): WaterBottleShape turned, its label (SourceArt/WaterBottle/water_label.ps1) all the
    /// way round the panel, printed twice so it is read from either side, and a white cap.
    /// </summary>
    public static class WaterBottleBuilder
    {
        private const string LabelPath = PlasticBottleParts.Folder + "/WaterLabel.png";
        private const int Sides = 24;
        private const float RingEvery = 0.008f;   // (closer than the other bottles': its grooves are narrow)
        private const int PrintColumns = 12, PrintRows = 2;
        private const float PrintProud = 0.0006f;

        [MenuItem("CityX/Rebuild Water Bottle")]
        public static void BuildFromMenu() => Build(out _);

        public static GameObject Build(out GameObject empty)
        {
            float scale = WaterBottleShape.Scale;
            return new PlasticBottleParts
            {
                Name = "water_bottle",
                EmptyName = "empty_water_bottle",
                Radius = WaterBottleShape.LabelRadius,
                Height = WaterBottleShape.Height,
                NeckRadius = WaterBottleShape.NeckRadius,
                Scale = scale,
                Mass = WaterBottle.BottleMass,
                CapColour = WaterBottle.CapColour,
                Wall = PlasticBottleParts.Save("water_bottle_wall", BottleMesh.Turned(WaterBottleShape.Profile, Sides, RingEvery), scale),
                Cap = PlasticBottleParts.Save("water_bottle_cap", BottleMesh.Turned(WaterBottleShape.Cap, Sides, RingEvery), scale),
                Round = new[]
                {
                    ("Print", PlasticBottleParts.Save("water_bottle_print", BottleMesh.Joined(HalfRound(90.0f), HalfRound(270.0f)), scale),
                        BottleBuilder.PrintMaterial($"{PlasticBottleParts.Folder}/water_bottle_print.mat", LabelPath)),
                },
            }.Build<WaterBottle>(out empty);
        }

        private static BottleMesh.Model HalfRound(float degrees) => BottleMesh.Printed(WaterBottleShape.Profile, WaterBottleShape.LabelFrom,
            WaterBottleShape.LabelTo, degrees, 180.0f, PrintProud, PrintColumns, PrintRows, RingEvery);
    }
}
