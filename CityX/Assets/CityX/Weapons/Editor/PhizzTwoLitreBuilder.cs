using CityX.Weapons;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the two-litre PHIZZ (docs/PHIZZ_CAN.md "The two-litre PHIZZ"; owner, 2026-12-10: "make a phizz 2 liter plastic bottle
    /// version, make it drinkable with moving liquid and turn into an empty plastic bottle after"): TwoLitreBottleShape turned at the
    /// small bottles' size, its wall showing the drink in it below a level (BottledDrink), a violet band round its upper body with
    /// PHIZZ's label printed on it front and back, a white screw cap; the cap as it falls; and the bottle emptied (its wall, band and
    /// label, no cap), the thing kept to trade.
    /// </summary>
    public static class PhizzTwoLitreBuilder
    {
        private const int Sides = 30;   // (six to each of the foot's five feet)
        private const float RingEvery = 0.014f;
        private const int PrintColumns = 14;
        private const int PrintRows = 8;

        /// <summary>The band stands this far off the wall, and the print this far (over the band).</summary>
        private const float BandProud = 0.0004f, PrintProud = 0.0009f;

        private const float BandSmoothness = 0.35f;

        [MenuItem("CityX/Rebuild PHIZZ Two Litre")]
        public static void BuildFromMenu() => Build(out _);

        public static GameObject Build(out GameObject empty)
        {
            const string folder = PlasticBottleParts.Folder;
            float scale = TwoLitreBottleShape.Scale;
            float arc = TwoLitreBottleShape.LabelArcDegrees;
            // The band: the wall's own surface between the label's heights, all the way round, a hair off it.
            BottleMesh.Model band = BottleMesh.Turned(new[]
            {
                new Vector2(TwoLitreBottleShape.LabelRadius + BandProud, TwoLitreBottleShape.LabelFrom),
                new Vector2(TwoLitreBottleShape.LabelRadius + BandProud, TwoLitreBottleShape.LabelTo),
            }, Sides, RingEvery);
            return new PlasticBottleParts
            {
                Name = "phizz_two_litre",
                EmptyName = "two_litre_bottle",
                Radius = TwoLitreBottleShape.BodyRadius,
                Height = TwoLitreBottleShape.Height,
                NeckRadius = TwoLitreBottleShape.NeckRadius,
                Scale = scale,
                Mass = PhizzTwoLitre.BottleMass,
                CapColour = PhizzTwoLitre.CapColour,
                Wall = PlasticBottleParts.Save("phizz_two_litre_wall", Footed(BottleMesh.Turned(TwoLitreBottleShape.Profile, Sides, RingEvery)), scale),
                Cap = PlasticBottleParts.Save("phizz_two_litre_cap", BottleMesh.Turned(TwoLitreBottleShape.Cap, Sides, RingEvery), scale),
                Round = new[]
                {
                    ("Band", PlasticBottleParts.Save("phizz_two_litre_band", band, scale),
                        HeldModelBaker.LitMaterial($"{folder}/phizz_two_litre_band.mat", PhizzTwoLitre.BandColour, 0.0f, BandSmoothness)),
                    ("Print", PlasticBottleParts.Save("phizz_two_litre_print", BottleMesh.Joined(Label(90.0f, arc), Label(270.0f, arc)), scale),
                        BottleBuilder.PrintMaterial($"{folder}/phizz_two_litre_print.mat", BottleShape.PhizzLabelPath)),
                },
            }.Build<PhizzTwoLitre>(out empty);
        }

        private static BottleMesh.Model Label(float degrees, float arc) => BottleMesh.Printed(TwoLitreBottleShape.Profile, TwoLitreBottleShape.PrintFrom,
            TwoLitreBottleShape.PrintTo, degrees, arc, PrintProud, PrintColumns, PrintRows, RingEvery * 0.5f);

        /// <summary>The turned wall with its base pressed into feet: drawn up between them (TwoLitreBottleShape.CleftAt).</summary>
        private static BottleMesh.Model Footed(BottleMesh.Model model)
        {
            for (int i = 0; i < model.Vertices.Count; i++)
            {
                Vector3 v = model.Vertices[i];
                v.y += TwoLitreBottleShape.CleftAt(new Vector2(v.x, v.z).magnitude, v.y, Mathf.Atan2(v.z, v.x));
                model.Vertices[i] = v;
            }
            return model;
        }
    }
}
