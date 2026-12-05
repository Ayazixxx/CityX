using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// A MONORAIL CAR AS BOXES (docs/LAYERED_CITY_PLAN.md, "the inside of a car": pale grey walls and ceiling, one long light strip, yellow
    /// poles, blue benches along the sides under the windows, a strip of advertisement panels over them, pale grey sliding doors, a
    /// mid-grey floor). In the car's own frame: +z along the train, +x to its right, y up from the top of the beam it sits astride; its
    /// middle at the origin. The body is one mesh; what is solid of it is given as boxes, for colliders that cost nothing to move.
    /// </summary>
    public static class MonorailCarKit
    {
        public const float HalfWidth = 1.8f, HalfLength = (float)MonorailTimetable.CarLength * 0.5f;

        /// <summary>
        /// The floor over the beam's top (a platform's height), the room over the floor, and how thick the walls and the roof are. Sized
        /// for the 2.6 m body with something on its back (owner, 2026-12-04: "a bit cramped ... i had to crouch to walk through the entrance").
        /// </summary>
        public const float Floor = (float)StationShape.CarFloor, InsideHeight = 3.7f, Wall = 0.08f, RoofThickness = 0.2f;

        /// <summary>The doors: two a side, their middles this far either way from the car's, half this wide, this high.</summary>
        public const float DoorAt = 3.0f, DoorHalf = 1.0f, DoorHeight = 3.3f;

        /// <summary>The windows: from this far over the floor to this far.</summary>
        private const float SillHeight = 1.35f, HeadHeight = 2.8f;

        /// <summary>The benches: how high the seat is, how deep, and how far in from the wall the poles and the hand rails are.</summary>
        private const float SeatHeight = 0.7f, SeatDepth = 0.6f, PoleIn = 0.62f, RailIn = 0.9f;

        public static float RoofTop => Floor + InsideHeight + RoofThickness;

        private static readonly Color Body = new Color(0.86f, 0.87f, 0.88f), Dark = new Color(0.20f, 0.21f, 0.23f), Stripe = new Color(0.77f, 0.24f, 0.20f),
            Inside = new Color(0.80f, 0.81f, 0.82f), FloorGrey = new Color(0.45f, 0.46f, 0.48f), Seat = new Color(0.22f, 0.38f, 0.68f),
            Pole = new Color(0.92f, 0.78f, 0.16f), Lamp = new Color(0.98f, 0.98f, 0.95f);

        /// <summary>The filler advertisements over the windows, until the owner's own pictures go there.</summary>
        private static readonly Color[] Adverts =
        {
            new Color(0.22f, 0.55f, 0.32f), new Color(0.93f, 0.90f, 0.78f), new Color(0.90f, 0.55f, 0.18f), new Color(0.30f, 0.45f, 0.75f),
        };

        private static Color32 Look(Color colour, bool metal = true) =>
            SurfaceLook.Pack(colour, metal ? (int)WallMaterial.Metal : (int)WallMaterial.Plaster, 0.3f, indoors: false);

        /// <summary>The car's body into <paramref name="b"/>, and what is solid of it into <paramref name="solids"/> (centre, size).</summary>
        public static void Build(MeshBuffer b, List<(Vector3 Centre, Vector3 Size)> solids)
        {
            float w = HalfWidth, l = HalfLength, top = Floor + InsideHeight;
            void Box(float x0, float y0, float z0, float x1, float y1, float z1, Color colour, bool solid = false)
            {
                var min = new Vector3(Mathf.Min(x0, x1), y0, Mathf.Min(z0, z1));
                var max = new Vector3(Mathf.Max(x0, x1), y1, Mathf.Max(z0, z1));
                b.Look = Look(colour);
                b.AddBox(min, max, true);
                if (solid)
                {
                    solids.Add(((min + max) * 0.5f, max - min));
                }
            }

            // What it rides on: the frame over the beam, the skirts down either side of it.
            Box(-w, 0.25f, -l, w, Floor - 0.04f, l, Dark, solid: true);
            Box(-w, Floor - 0.04f, -l, w, Floor, l, FloorGrey);
            Box(-w, -0.85f, -l + 0.4f, -0.85f, 0.25f, l - 0.4f, Dark);
            Box(0.85f, -0.85f, -l + 0.4f, w, 0.25f, l - 0.4f, Dark);
            // The roof, a light strip under it down the middle, a rail to hold either side of that.
            Box(-w, top, -l, w, top + RoofThickness, l, Body, solid: true);
            Box(-0.14f, top - 0.04f, -l + 0.5f, 0.14f, top, l - 0.5f, Lamp);
            Box(-(w - RailIn) - 0.02f, top - 0.42f, -l + 0.5f, -(w - RailIn) + 0.02f, top - 0.38f, l - 0.5f, Dark);
            Box(w - RailIn - 0.02f, top - 0.42f, -l + 0.5f, w - RailIn + 0.02f, top - 0.38f, l - 0.5f, Dark);

            // The sides: between the doors and from the doors to the ends, a wall with a band of windows; over each doorway a lintel.
            float[] from = { -l, -DoorAt + DoorHalf, DoorAt + DoorHalf }, to = { -DoorAt - DoorHalf, DoorAt - DoorHalf, l };
            for (int side = -1; side <= 1; side += 2)
            {
                float outer = side * w, inner = side * (w - Wall);
                for (int s = 0; s < 3; s++)
                {
                    Box(inner, Floor, from[s], outer, Floor + SillHeight, to[s], Body);
                    Box(inner, Floor + HeadHeight, from[s], outer, top, to[s], Body);
                    // Posts between the panes, a pane a metre and a half or so wide.
                    int panes = Mathf.Max(1, Mathf.RoundToInt((to[s] - from[s]) / 1.5f));
                    for (int k = 0; k <= panes; k++)
                    {
                        float z = Mathf.Lerp(from[s] + 0.06f, to[s] - 0.06f, k / (float)panes);
                        Box(inner, Floor + SillHeight, z - 0.06f, outer, Floor + HeadHeight, z + 0.06f, Body);
                    }
                    // Outside, the line's stripe; inside, the advertisements over the windows and a bench under them.
                    Box(outer, Floor + 0.7f, from[s], outer + side * 0.012f, Floor + 1.0f, to[s], Stripe);
                    for (int k = 0; k < panes; k++)
                    {
                        float z0 = Mathf.Lerp(from[s], to[s], k / (float)panes) + 0.08f, z1 = Mathf.Lerp(from[s], to[s], (k + 1) / (float)panes) - 0.08f;
                        Box(inner - side * 0.015f, Floor + HeadHeight + 0.1f, z0, inner, top - 0.12f, z1, Adverts[(s * 2 + k + (side > 0 ? 1 : 0)) % Adverts.Length]);
                    }
                    Box(inner - side * SeatDepth, Floor + SeatHeight - 0.25f, from[s] + 0.12f, inner, Floor + SeatHeight, to[s] - 0.12f, Seat, solid: true);
                    Box(inner - side * 0.09f, Floor + SeatHeight, from[s] + 0.12f, inner, Floor + SillHeight, to[s] - 0.12f, Seat);
                    solids.Add((new Vector3(side * (w - Wall * 0.5f), Floor + InsideHeight * 0.5f, (from[s] + to[s]) * 0.5f), new Vector3(Wall, InsideHeight, to[s] - from[s])));
                }
                foreach (float door in new[] { -DoorAt, DoorAt })
                {
                    Box(inner, Floor + DoorHeight, door - DoorHalf, outer, top, door + DoorHalf, Body, solid: true);
                    // A yellow pole inside each jamb.
                    foreach (float jamb in new[] { door - DoorHalf - 0.1f, door + DoorHalf + 0.1f })
                    {
                        Box(side * (w - PoleIn) - 0.025f, Floor, jamb - 0.025f, side * (w - PoleIn) + 0.025f, top, jamb + 0.025f, Pole);
                    }
                }
            }
            // The ends: a wall with a window.
            for (int end = -1; end <= 1; end += 2)
            {
                float outer = end * l, inner = end * (l - Wall);
                Box(-w, Floor, inner, w, Floor + SillHeight, outer, Body);
                Box(-w, Floor + HeadHeight, inner, w, top, outer, Body);
                Box(-w, Floor + SillHeight, inner, -w + 0.5f, Floor + HeadHeight, outer, Body);
                Box(w - 0.5f, Floor + SillHeight, inner, w, Floor + HeadHeight, outer, Body);
                solids.Add((new Vector3(0.0f, Floor + InsideHeight * 0.5f, end * (l - Wall * 0.5f)), new Vector3(2.0f * w, InsideHeight, Wall)));
            }
            b.Look = SurfaceLook.Default;
        }

        /// <summary>
        /// THE JOINT BETWEEN TWO CARS, in the frame of the car behind it: a dark bellows from that car's end to the next one's, as high
        /// as the roofs and all of it solid, so a run along the roofs has something under it the whole way (owner, 2026-12-04: stepping
        /// between the cars dropped a body into the gap, where the train then hit it).
        /// </summary>
        public static void BuildJoint(MeshBuffer b, List<(Vector3 Centre, Vector3 Size)> solids)
        {
            const int Ribs = 3;
            const float In = 0.14f, Fold = 0.07f;
            float z0 = HalfLength, gap = (float)MonorailTimetable.CarGap, half = HalfWidth - In;
            b.Look = Look(Dark);
            for (int r = 0; r < Ribs; r++)
            {
                // (The ribs' sides fold in and out; their top is one level with the roofs.)
                float rib = half - (r % 2 == 0 ? 0.0f : Fold);
                b.AddBox(new Vector3(-rib, JointBottom, z0 + gap * r / Ribs), new Vector3(rib, RoofTop, z0 + gap * (r + 1) / Ribs), true);
            }
            b.Look = SurfaceLook.Default;
            solids.Add((new Vector3(0.0f, (JointBottom + RoofTop) * 0.5f, z0 + gap * 0.5f), new Vector3(2.0f * half, RoofTop - JointBottom, gap)));
            // Under the feet it reaches into both cars' roofs (it is as thin as they are, so nothing of it shows or stands in a car):
            // round a bend or over a crest the two cars' ends open a crack beside it.
            solids.Add((new Vector3(0.0f, RoofTop - RoofThickness * 0.5f, z0 + gap * 0.5f), new Vector3(2.0f * half, RoofThickness, gap + 2.0f * JointIntoTheRoofs)));
        }

        /// <summary>A joint's top plate lies this far into the roof of the car at either end of it.</summary>
        private const float JointIntoTheRoofs = 0.5f;

        /// <summary>A joint's underside, over the beam: the height of the cars' frames.</summary>
        private const float JointBottom = 0.25f;

        /// <summary>
        /// The glass in the car's windows (for the city's glass material: clear, a room behind it): a pane along each stretch of its
        /// sides between the doors and across each end, in the middle of the wall's thickness.
        /// </summary>
        public static void BuildGlass(MeshBuffer b)
        {
            const float Thin = 0.012f;
            float w = HalfWidth, l = HalfLength, y0 = Floor + SillHeight, y1 = Floor + HeadHeight;
            b.Look = SurfaceLook.PackGlass(GlassTint, 0, 0.0f, clear: true);
            float[] from = { -l, -DoorAt + DoorHalf, DoorAt + DoorHalf }, to = { -DoorAt - DoorHalf, DoorAt - DoorHalf, l };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (w - Wall * 0.5f);
                for (int s = 0; s < 3; s++)
                {
                    b.AddBox(new Vector3(x - Thin, y0, from[s] + 0.06f), new Vector3(x + Thin, y1, to[s] - 0.06f), true);
                }
            }
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * (l - Wall * 0.5f);
                b.AddBox(new Vector3(-w + 0.5f, y0, z - Thin), new Vector3(w - 0.5f, y1, z + Thin), true);
            }
            b.Look = SurfaceLook.Default;
        }

        /// <summary>Which of the city's glass tints the cars' windows are.</summary>
        private const int GlassTint = 1;

        /// <summary>
        /// The advertisement panels over the windows, in order (as Build paints them): the middle of each one's face, which side of the
        /// car it is on (+1 its right, -1 its left: it is seen from the other), how wide and how high.
        /// </summary>
        public static void AdvertPanels(List<(Vector3 Middle, int Side, float Width, float Height)> into)
        {
            float w = HalfWidth, l = HalfLength, top = Floor + InsideHeight;
            float y0 = Floor + HeadHeight + 0.1f, y1 = top - 0.12f;
            float[] from = { -l, -DoorAt + DoorHalf, DoorAt + DoorHalf }, to = { -DoorAt - DoorHalf, DoorAt - DoorHalf, l };
            for (int side = -1; side <= 1; side += 2)
            {
                float face = side * (w - Wall - 0.015f);
                for (int s = 0; s < 3; s++)
                {
                    int panes = Mathf.Max(1, Mathf.RoundToInt((to[s] - from[s]) / 1.5f));
                    for (int k = 0; k < panes; k++)
                    {
                        float z0 = Mathf.Lerp(from[s], to[s], k / (float)panes) + 0.08f, z1 = Mathf.Lerp(from[s], to[s], (k + 1) / (float)panes) - 0.08f;
                        into.Add((new Vector3(face, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), side, z1 - z0, y1 - y0));
                    }
                }
            }
        }

        /// <summary>A door's leaf about the middle of its foot: pale grey, a dark window in it.</summary>
        public static void BuildDoorLeaf(MeshBuffer b)
        {
            const float T = 0.03f;
            b.Look = Look(Inside);
            b.AddBox(new Vector3(-T, 0.0f, -DoorHalf), new Vector3(T, DoorHeight, DoorHalf), true);
            b.Look = Look(Dark);
            b.AddBox(new Vector3(-T - 0.006f, SillHeight + 0.1f, -DoorHalf + 0.22f), new Vector3(T + 0.006f, HeadHeight - 0.1f, DoorHalf - 0.22f), true);
            b.Look = SurfaceLook.Default;
        }
    }
}
