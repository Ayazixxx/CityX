using System.Collections.Generic;
using CityX.World;
using CityX.World.Plan;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// What hangs on a building's service walls (World/Buildings/WallFixtures, docs/OPEN_SPACE.md section 12): rainwater pipes, a kitchen's duct,
    /// bulkhead lamps and meter cabinets on the walls that face an alley, a yard or a court. Each stands on a pier between two window
    /// columns and is narrower than one.
    /// </summary>
    public static partial class CityMeshBuilder
    {
        /// <summary>The metals a building's pipes come in: galvanised, black iron, rusted. One to a building, by its seed.</summary>
        private static readonly Color32[] PipeLooks =
        {
            SurfaceLook.Pack(new Color(0.50f, 0.52f, 0.53f), (int)WallMaterial.Metal, 0.3f),
            SurfaceLook.Pack(new Color(0.16f, 0.16f, 0.17f), (int)WallMaterial.Metal, 0.3f),
            SurfaceLook.Pack(new Color(0.42f, 0.25f, 0.17f), (int)WallMaterial.Metal, 0.15f),
        };

        private static readonly Color32 DuctSheet = SurfaceLook.Pack(new Color(0.62f, 0.64f, 0.65f), (int)WallMaterial.Metal, 0.35f);
        private static readonly Color32 DuctStrap = SurfaceLook.Pack(new Color(0.40f, 0.42f, 0.43f), (int)WallMaterial.Metal, 0.3f);
        private static readonly Color32 MeterCabinet = SurfaceLook.Pack(new Color(0.58f, 0.61f, 0.57f), (int)WallMaterial.Metal, 0.2f);
        private static readonly Color32 LampBody = SurfaceLook.Pack(new Color(0.20f, 0.21f, 0.22f), (int)WallMaterial.Metal, 0.3f);
        private static readonly Color32 LampDeadLens = SurfaceLook.Pack(new Color(0.52f, 0.55f, 0.56f), (int)WallMaterial.Plaster, 0.1f);

        /// <summary>How far the far face of a rainwater pipe stands off the wall, and of a duct, metres (their widths are in WallFixtures).</summary>
        internal const float PipeOut = 0.15f, DuctOut = 0.36f;

        /// <summary>How far a duct rises over a roof that has no cornice to stop under, metres: over its parapet by a forearm.</summary>
        internal const float DuctOverRoof = 1.9f;

        /// <summary>A meter cabinet's height and depth, metres.</summary>
        internal const float MeterHeight = 0.75f, MeterDepth = 0.2f;

        /// <summary>A wall lamp's lens: its width, height and how far its face stands off the wall, metres.</summary>
        internal const float WallLampWidth = WallFixtures.LampWidth - 0.12f, WallLampHeight = WallFixtures.LampTall - 0.12f, WallLampOut = 0.18f;

        /// <summary>
        /// The fixtures of one building, into its own frame: <paramref name="top"/> is where a pipe stops (under the cornice, or at the roof's
        /// edge), <paramref name="roofY"/> the roof, and whether a cornice hangs over the wall's head.
        /// </summary>
        private static void AddWallFixtures(CityWorld world, BuildingSite site, MeshBuffer structures, in Glazing glazing, in Wall west, in Wall east, in Wall south,
            float centreX, float centreZ, float roofY, float top, bool cornice)
        {
            List<WallFixture> fixtures = WallFixtures.For(world, site);
            if (fixtures.Count == 0)
            {
                return;
            }
            Color32 saved = structures.Look;
            Color32 pipe = PipeLooks[(int)((uint)site.Seed % (uint)PipeLooks.Length)];
            bool power = PowerGrid.IsOn(site);
            foreach (WallFixture f in fixtures)
            {
                Wall wall = f.Wall == WindowGrid.Wall.West ? west : f.Wall == WindowGrid.Wall.East ? east : south;
                Vector3 outward = WindowGrid.OutwardNormal(f.Wall);
                float u = (f.Wall == WindowGrid.Wall.South ? centreX : centreZ) + f.U;
                switch (f.Kind)
                {
                    case WallFixtureKind.Downpipe:
                        AddDownpipe(structures, wall, outward, u, f.Ground, top, pipe);
                        break;
                    case WallFixtureKind.Duct:
                        AddDuct(structures, wall, outward, u, WallFixtures.WalkedFrom(site, f) + WallFixtures.DuctBottom, cornice ? top - 0.2f : roofY + DuctOverRoof, cornice);
                        break;
                    case WallFixtureKind.MeterBox:
                        AddMeterBox(structures, wall, outward, u, f.Ground, pipe);
                        break;
                    case WallFixtureKind.Lamp:
                    {
                        MeshBuffer lit = f.Lit && power ? glazing.Lit : null;
                        float y = WallFixtures.WalkedFrom(site, f) + WallFixtures.LampHeight;
                        AddWallLamp(structures, lit, wall, outward, u, y);
                        if (lit != null && _litWallLamps != null)
                        {
                            // For the real light lent to the nearest lamps at night (WallLampDirector): under the lens, and which way the wall faces.
                            Vec2 at = WallFixtures.WorldAt(site, f.Wall, f.U, WallLampOut + 0.04), before = WallFixtures.WorldAt(site, f.Wall, f.U, WallLampOut + 1.04);
                            _litWallLamps.Add(new WallLampSite(new Vector3((float)at.X, y - WallLampHeight * 0.5f - 0.02f, (float)at.Y),
                                new Vector3((float)(before.X - at.X), 0.0f, (float)(before.Y - at.Y))));
                        }
                        break;
                    }
                }
            }
            structures.Look = saved;
        }

        /// <summary>A box on a wall: across <paramref name="u0"/>..<paramref name="u1"/>, from <paramref name="y0"/> to <paramref name="y1"/>, standing <paramref name="out0"/>..<paramref name="out1"/> off it.</summary>
        private static void AddOnWall(MeshBuffer buffer, in Wall wall, Vector3 outward, float u0, float u1, float y0, float y1, float out0, float out1, bool underside = true)
        {
            Vector3 a = wall.At(u0, y0) + outward * out0;
            Vector3 b = wall.At(u1, y1) + outward * out1;
            buffer.AddBox(Vector3.Min(a, b), Vector3.Max(a, b), underside);
        }

        /// <summary>A rainwater pipe: a hopper head under the roof's edge, the pipe down the wall on a bracket every other storey, and a shoe turned out at its foot.</summary>
        private static void AddDownpipe(MeshBuffer buffer, in Wall wall, Vector3 outward, float u, float ground, float top, Color32 look)
        {
            if (top - ground < 2.0f)
            {
                return;
            }
            buffer.Look = look;
            float half = WallFixtures.PipeWidth * 0.5f;
            AddOnWall(buffer, wall, outward, u - 0.16f, u + 0.16f, top - 0.26f, top, 0.0f, 0.24f);
            AddOnWall(buffer, wall, outward, u - half, u + half, ground + 0.3f, top - 0.26f, PipeOut - WallFixtures.PipeWidth, PipeOut, false);
            AddOnWall(buffer, wall, outward, u - half, u + half, ground + 0.14f, ground + 0.3f, PipeOut - WallFixtures.PipeWidth, PipeOut + 0.2f);
            for (float y = ground + 2.2f; y < top - 1.0f; y += CellLayout.NominalFloorMetres * 2.0f)
            {
                AddOnWall(buffer, wall, outward, u - half - 0.05f, u + half + 0.05f, y, y + 0.05f, 0.0f, PipeOut + 0.02f);
            }
        }

        /// <summary>
        /// A kitchen's duct up the wall: sheet metal in straps, from over a body's head. Under a cornice it ends in a cowl that blows out
        /// sideways; with none it climbs past the roof's edge and ends in a cap.
        /// </summary>
        private static void AddDuct(MeshBuffer buffer, in Wall wall, Vector3 outward, float u, float bottom, float top, bool cowl)
        {
            if (top - bottom < 3.0f)
            {
                return;
            }
            float half = WallFixtures.DuctWidth * 0.5f;
            buffer.Look = DuctSheet;
            AddOnWall(buffer, wall, outward, u - half, u + half, bottom, top, 0.0f, DuctOut);
            if (cowl)
            {
                AddOnWall(buffer, wall, outward, u - half - 0.04f, u + half + 0.04f, top - 0.42f, top + 0.04f, DuctOut, DuctOut + 0.22f);
            }
            else
            {
                AddOnWall(buffer, wall, outward, u - half - 0.07f, u + half + 0.07f, top, top + 0.1f, -0.02f, DuctOut + 0.07f);
            }
            buffer.Look = DuctStrap;
            for (float y = bottom + 0.5f; y < top - 0.6f; y += 2.6f)
            {
                AddOnWall(buffer, wall, outward, u - half - 0.02f, u + half + 0.02f, y, y + 0.07f, 0.0f, DuctOut + 0.02f);
            }
        }

        /// <summary>A meter cabinet at chest height, its conduit down to the ground.</summary>
        private static void AddMeterBox(MeshBuffer buffer, in Wall wall, Vector3 outward, float u, float ground, Color32 conduit)
        {
            float y0 = ground + WallFixtures.MeterBottom;
            buffer.Look = MeterCabinet;
            AddOnWall(buffer, wall, outward, u - WallFixtures.MeterWidth * 0.5f, u + WallFixtures.MeterWidth * 0.5f, y0, y0 + MeterHeight, 0.0f, MeterDepth);
            buffer.Look = conduit;
            AddOnWall(buffer, wall, outward, u - 0.03f, u + 0.03f, ground + 0.05f, y0, 0.02f, 0.08f, false);
        }

        /// <summary>
        /// A bulkhead lamp: a back plate, a hood over it and the lens. With power the lens is in the lit glass (<paramref name="lit"/>) and comes on at
        /// dusk with the street's lights; without, it is dead glass.
        /// </summary>
        private static void AddWallLamp(MeshBuffer buffer, MeshBuffer lit, in Wall wall, Vector3 outward, float u, float y)
        {
            float halfW = WallLampWidth * 0.5f, halfH = WallLampHeight * 0.5f;
            buffer.Look = LampBody;
            AddOnWall(buffer, wall, outward, u - halfW - 0.04f, u + halfW + 0.04f, y - halfH - 0.04f, y + halfH + 0.04f, 0.0f, 0.06f);
            AddOnWall(buffer, wall, outward, u - halfW - 0.06f, u + halfW + 0.06f, y + halfH + 0.04f, y + halfH + 0.08f, 0.0f, WallLampOut + 0.08f);
            MeshBuffer lens = lit ?? buffer;
            Color32 savedLens = lens.Look;
            lens.Look = lit != null ? CityProps.LampWarm : LampDeadLens;
            AddOnWall(lens, wall, outward, u - halfW, u + halfW, y - halfH, y + halfH, 0.06f, WallLampOut);
            lens.Look = savedLens;
        }
    }
}
