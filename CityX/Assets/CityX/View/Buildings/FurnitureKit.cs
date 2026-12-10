using CityX.World;
using UnityEngine;
using Kind = CityX.World.OldGuysHouse.FurnitureKind;

namespace CityX.View
{
    /// <summary>
    /// LOW-EFFORT FURNITURE (owner, 2026-10-30: "give it some basic furniture as well make low effort models i will replace with better stuff
    /// later"): each piece a few tinted boxes in the house's own material, recognisable at a glance and cheap to replace. A piece's frame: +z its
    /// front, +x its right, y up, at floor level; a piece that stands against a wall has its origin at the middle of its back, a free-standing one
    /// (a table, a chair, the car, a crate) at its middle. Sizes are the 2.6 m player's (real times 1.3).
    /// </summary>
    public static partial class FurnitureKit
    {
        private const int Plaster = (int)WallMaterial.Plaster;
        private const int Metal = (int)WallMaterial.Metal;
        private const int Tile = (int)WallMaterial.Tile;

        /// <summary>A sheet of obscured glass (a shower's screens): the facades' spandrel glass.</summary>
        private const int Glazed = (int)WallMaterial.Spandrel;
        private const int Brick = (int)WallMaterial.Brick;

        private static readonly Color Dark = new Color(0.12f, 0.12f, 0.13f);
        private static readonly Color Paper = new Color(0.95f, 0.94f, 0.90f);
        private static readonly Color Chrome = new Color(0.70f, 0.72f, 0.74f);

        /// <summary>A bathroom's: a shower's tiled back, the frosted glass of its screens, and a bath's curtain.</summary>
        private static readonly Color Tiles = new Color(0.60f, 0.76f, 0.78f), FrostedGlass = new Color(0.80f, 0.89f, 0.91f), Curtain = new Color(0.38f, 0.60f, 0.60f);

        /// <summary>A walk-in shower's front is glass from its left side to here, and open from here on.</summary>
        private const float WayInFrom = -0.3f;
        private static readonly Color PalletWood = new Color(0.66f, 0.53f, 0.36f);
        private static readonly Color Cardboard = new Color(0.62f, 0.50f, 0.34f);

        /// <summary>Adds <paramref name="piece"/> to <paramref name="buffer"/>, turned and moved into the house's frame.</summary>
        /// <summary>The fuse box's lever in the box's own frame: a red handle proud of the face, hinged at its middle (FuseLeverHinge), pointing up.</summary>
        public static readonly Vector3 FuseLeverMin = new Vector3(0.18f, 1.6f, 0.25f);

        public static readonly Vector3 FuseLeverMax = new Vector3(0.28f, 1.95f, 0.33f);

        public static readonly Vector3 FuseLeverHinge = new Vector3(0.23f, 1.775f, 0.29f);

        public static readonly Color FuseLeverRed = new Color(0.75f, 0.15f, 0.10f);

        public static void Add(MeshBuffer buffer, OldGuysHouse.Furniture piece)
        {
            float yaw = piece.Yaw * Mathf.Deg2Rad;
            buffer.SetFrame(piece.Position, Mathf.Cos(yaw), -Mathf.Sin(yaw));
            Build(buffer, piece.Kind, piece.Tint);
            buffer.ClearFrame();
        }

        private static void B(MeshBuffer b, float x0, float y0, float z0, float x1, float y1, float z1, Color tint, int slice = Plaster)
        {
            b.Look = SurfaceLook.Pack(tint, slice, 0.1f, true);
            b.AddBox(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)), true);
        }

        /// <summary>A shower's riser up the back wall from <paramref name="from"/>, its arm out over where one stands and the rose at the end of it (ShowerFittings).</summary>
        private static void Rose(MeshBuffer b, ShowerFitting fitting, float from)
        {
            Vector3 rose = fitting.Rose;
            B(b, rose.x - 0.02f, from, 0.02f, rose.x + 0.02f, rose.y + 0.08f, 0.06f, Chrome, Metal);
            B(b, rose.x - 0.02f, rose.y + 0.04f, 0.06f, rose.x + 0.02f, rose.y + 0.08f, rose.z, Chrome, Metal);
            B(b, rose.x - 0.16f, rose.y, rose.z - 0.16f, rose.x + 0.16f, rose.y + 0.04f, rose.z + 0.16f, Chrome, Metal);
        }

        private static Color Shade(Color c, float by) => Color.Lerp(c, Color.black, by);

        private static Color Tint(Color c, float by) => Color.Lerp(c, Color.white, by);

        private static void Build(MeshBuffer b, Kind kind, Color c)
        {
            if (BuildCarcass(b, kind, c))
            {
                return;   // a piece that opens: its carcass here, its doors, drawers and lids as parts of their own (FurnitureKit.Containers.cs)
            }
            switch (kind)
            {
                case Kind.Car:
                    B(b, -1.1f, 0.45f, -2.8f, 1.1f, 1.45f, 2.8f, c, Metal);
                    B(b, -0.95f, 1.45f, -1.4f, 0.95f, 2.25f, 1.2f, Shade(c, 0.25f), Metal);
                    B(b, -0.9f, 1.55f, 1.15f, 0.9f, 2.15f, 1.25f, Dark, Metal);             // windscreen
                    foreach (float x in new[] { -1.15f, 0.85f })
                    foreach (float z in new[] { -1.9f, 1.6f })
                        B(b, x, 0, z, x + 0.3f, 0.9f, z + 0.9f, Dark, Metal);
                    B(b, -1.0f, 0.75f, 2.8f, -0.6f, 1.0f, 2.82f, Paper, Metal);              // headlamps
                    B(b, 0.6f, 0.75f, 2.8f, 1.0f, 1.0f, 2.82f, Paper, Metal);
                    break;
                case Kind.Shelves:
                    B(b, -1.1f, 0, 0, -1.05f, 2.4f, 0.6f, c, Metal);
                    B(b, 1.05f, 0, 0, 1.1f, 2.4f, 0.6f, c, Metal);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 0.15f + i * 0.72f;
                        B(b, -1.05f, y, 0, 1.05f, y + 0.04f, 0.6f, c, Metal);
                        B(b, -0.9f + i * 0.3f, y + 0.04f, 0.1f, -0.4f + i * 0.3f, y + 0.4f, 0.5f, new Color(0.62f, 0.50f, 0.34f));   // boxes
                    }
                    break;
                case Kind.OilDrum:
                    B(b, -0.4f, 0, -0.28f, 0.4f, 1.2f, 0.28f, c, Metal);
                    B(b, -0.28f, 0, -0.4f, 0.28f, 1.2f, 0.4f, c, Metal);
                    break;
                case Kind.Manhole:
                    B(b, -0.55f, 0, -0.38f, 0.55f, 0.025f, 0.38f, c, Metal);
                    B(b, -0.38f, 0, -0.55f, 0.38f, 0.025f, 0.55f, c, Metal);
                    break;
                case Kind.FuseBox:
                    B(b, -0.4f, 1.3f, 0, 0.4f, 2.4f, 0.25f, c, Metal);
                    // Its lever is a piece of its own on a hinge (OldGuysHouseBuilder.FuseBox, FuseBoxSwitch): FuseLeverMin to FuseLeverMax.
                    B(b, -0.05f, 0, 0.02f, 0.05f, 1.3f, 0.08f, Dark, Metal);                // the cable down the wall
                    break;
                case Kind.Boiler:
                    B(b, -0.45f, 0.6f, 0, 0.45f, 2.2f, 0.7f, c, Metal);
                    B(b, -0.3f, 0, 0.2f, -0.22f, 0.6f, 0.28f, Chrome, Metal);
                    B(b, 0.22f, 0, 0.2f, 0.3f, 0.6f, 0.28f, Chrome, Metal);
                    break;
                case Kind.Sofa:
                    B(b, -1.3f, 0, 0, 1.3f, 0.55f, 1.15f, Shade(c, 0.15f));
                    B(b, -1.3f, 0.55f, 0, 1.3f, 1.25f, 0.35f, c);
                    B(b, -1.3f, 0.55f, 0.35f, -1.05f, 0.85f, 1.15f, c);
                    B(b, 1.05f, 0.55f, 0.35f, 1.3f, 0.85f, 1.15f, c);
                    B(b, -1.03f, 0.55f, 0.37f, -0.02f, 0.7f, 1.12f, Tint(c, 0.12f));       // cushions
                    B(b, 0.02f, 0.55f, 0.37f, 1.03f, 0.7f, 1.12f, Tint(c, 0.12f));
                    break;
                case Kind.Armchair:
                    B(b, -0.6f, 0, 0, 0.6f, 0.55f, 1.1f, Shade(c, 0.15f));
                    B(b, -0.6f, 0.55f, 0, 0.6f, 1.3f, 0.32f, c);
                    B(b, -0.6f, 0.55f, 0.32f, -0.42f, 0.85f, 1.1f, c);
                    B(b, 0.42f, 0.55f, 0.32f, 0.6f, 0.85f, 1.1f, c);
                    break;
                case Kind.CoffeeTable:
                    B(b, -0.8f, 0.55f, -0.45f, 0.8f, 0.62f, 0.45f, c);
                    foreach (float x in new[] { -0.72f, 0.65f })
                    foreach (float z in new[] { -0.38f, 0.31f })
                        B(b, x, 0, z, x + 0.07f, 0.55f, z + 0.07f, Shade(c, 0.2f));
                    break;
                case Kind.Fireplace:
                    B(b, -1.1f, 0, 0, 1.1f, 1.5f, 0.5f, c, Brick);
                    B(b, -0.6f, 0.12f, 0.49f, 0.6f, 1.0f, 0.52f, Dark, Brick);              // the hearth's mouth
                    B(b, -1.3f, 1.5f, 0, 1.3f, 1.6f, 0.6f, new Color(0.40f, 0.27f, 0.16f));   // the mantel
                    B(b, -0.9f, 1.6f, 0, 0.9f, 9.6f, 0.35f, Shade(c, 0.08f), Brick);         // the chimney breast, up to the living room's ceiling
                    B(b, -1.2f, 0, 0.5f, 1.2f, 0.08f, 1.1f, Shade(c, 0.2f), Brick);          // the hearth
                    break;
                case Kind.Rug:
                    B(b, -1.5f, 0.005f, -1.1f, 1.5f, 0.025f, 1.1f, c);
                    B(b, -1.3f, 0.025f, -0.9f, 1.3f, 0.03f, 0.9f, Tint(c, 0.25f));
                    break;
                case Kind.Bottle:
                    B(b, -0.06f, 0, -0.06f, 0.06f, 0.3f, 0.06f, c);
                    B(b, -0.025f, 0.3f, -0.025f, 0.025f, 0.42f, 0.025f, c);
                    break;
                case Kind.KnifeBlock:
                    // The kitchen knife itself is an item standing in the front slot (OldGuysHouse.Items); two more handles behind it.
                    B(b, -0.09f, 0, -0.12f, 0.09f, 0.30f, 0.12f, c);
                    B(b, -0.045f, 0.30f, -0.09f, -0.015f, 0.42f, -0.06f, Dark);
                    B(b, 0.015f, 0.30f, -0.09f, 0.045f, 0.40f, -0.06f, Dark);
                    break;
                case Kind.DiningTable:
                    B(b, -0.6f, 0.9f, -1.1f, 0.6f, 0.98f, 1.1f, c);
                    foreach (float x in new[] { -0.55f, 0.47f })
                    foreach (float z in new[] { -1.05f, 0.97f })
                        B(b, x, 0, z, x + 0.08f, 0.9f, z + 0.08f, Shade(c, 0.15f));
                    break;
                case Kind.Chair:
                    B(b, -0.28f, 0.58f, -0.28f, 0.28f, 0.64f, 0.28f, c);
                    foreach (float x in new[] { -0.26f, 0.21f })
                    foreach (float z in new[] { -0.26f, 0.21f })
                        B(b, x, 0, z, x + 0.05f, 0.58f, z + 0.05f, Shade(c, 0.15f));
                    B(b, -0.28f, 0.64f, -0.28f, 0.28f, 1.35f, -0.23f, c);
                    break;
                case Kind.Television:
                    B(b, -0.7f, 0, 0, 0.7f, 0.7f, 0.6f, new Color(0.40f, 0.27f, 0.16f));
                    B(b, -0.6f, 0.7f, 0.02f, 0.6f, 1.55f, 0.55f, c);
                    B(b, -0.48f, 0.8f, 0.55f, 0.48f, 1.45f, 0.57f, new Color(0.20f, 0.24f, 0.26f));   // the screen
                    break;
                case Kind.PalletRack:   // a warehouse's racking: two frames, beams at three heights, a pallet of boxes in every bay
                {
                    var beam = new Color(0.85f, 0.45f, 0.12f);
                    foreach (float x in new[] { -1.5f, 1.42f })
                    {
                        B(b, x, 0, 0, x + 0.08f, 4.6f, 0.08f, c, Metal);
                        B(b, x, 0, 1.02f, x + 0.08f, 4.6f, 1.1f, c, Metal);
                        B(b, x, 2.2f, 0.08f, x + 0.08f, 2.28f, 1.02f, c, Metal);
                    }
                    for (int level = 0; level < 3; level++)
                    {
                        float y = 0.1f + level * 1.5f;
                        if (level > 0)
                        {
                            B(b, -1.42f, y - 0.12f, 0, 1.42f, y, 0.08f, beam, Metal);
                            B(b, -1.42f, y - 0.12f, 1.02f, 1.42f, y, 1.1f, beam, Metal);
                        }
                        for (int bay = 0; bay < 2; bay++)
                        {
                            float x = bay == 0 ? -1.36f : 0.06f;
                            float load = 0.55f + 0.3f * ((level * 2 + bay) % 3);
                            B(b, x, y, 0.04f, x + 1.3f, y + 0.12f, 1.06f, PalletWood);
                            B(b, x + 0.06f, y + 0.12f, 0.1f, x + 1.24f, y + 0.12f + load, 1.0f, (level + bay) % 2 == 0 ? Cardboard : Shade(Cardboard, 0.12f));
                        }
                    }
                    break;
                }
                case Kind.Pallet:   // a pallet set down with what came on it
                    B(b, -0.65f, 0, -0.55f, 0.65f, 0.14f, 0.55f, PalletWood);
                    B(b, -0.58f, 0.14f, -0.48f, 0.58f, 0.78f, 0.48f, Cardboard);
                    B(b, -0.58f, 0.78f, -0.48f, 0.08f, 1.35f, 0.48f, Shade(Cardboard, 0.12f));
                    break;
                case Kind.Lathe:   // a machine tool: a bed on two pedestals, the headstock and its chuck, the tailstock, the slide between
                    B(b, -1.2f, 0, 0.02f, -0.55f, 0.95f, 0.72f, c, Metal);
                    B(b, 0.75f, 0, 0.1f, 1.2f, 0.95f, 0.68f, c, Metal);
                    B(b, -1.2f, 0.95f, 0.14f, 1.2f, 1.12f, 0.66f, Shade(c, 0.2f), Metal);
                    B(b, -1.2f, 1.12f, 0.1f, -0.55f, 1.65f, 0.7f, c, Metal);
                    B(b, -0.55f, 1.22f, 0.28f, -0.38f, 1.52f, 0.52f, Chrome, Metal);
                    B(b, -0.38f, 1.32f, 0.36f, 0.72f, 1.42f, 0.44f, Chrome, Metal);
                    B(b, 0.72f, 1.12f, 0.24f, 1.05f, 1.5f, 0.56f, c, Metal);
                    B(b, -0.1f, 1.12f, 0.16f, 0.3f, 1.3f, 0.78f, Dark, Metal);
                    break;
                case Kind.Mailbox:   // one box on the wall: its flap, its slot, its lock
                    B(b, -0.25f, 0, 0, 0.25f, 0.4f, 0.16f, c, Metal);
                    B(b, -0.2f, 0.27f, 0.16f, 0.2f, 0.31f, 0.17f, Dark, Metal);
                    B(b, -0.04f, 0.09f, 0.16f, 0.04f, 0.15f, 0.18f, Chrome, Metal);
                    break;
                case Kind.MailboxBank:   // rows of small doors in one frame, a slot in each
                    B(b, -0.8f, 0, 0, 0.8f, 1.2f, 0.2f, Shade(c, 0.3f), Metal);
                    for (int row = 0; row < 4; row++)
                    {
                        for (int column = 0; column < 5; column++)
                        {
                            float x = -0.76f + column * 0.304f, y = 0.04f + row * 0.29f;
                            B(b, x, y, 0.2f, x + 0.28f, y + 0.26f, 0.215f, c, Metal);
                            B(b, x + 0.04f, y + 0.19f, 0.215f, x + 0.24f, y + 0.21f, 0.22f, Dark, Metal);
                        }
                    }
                    break;
                case Kind.Radiator:
                    for (int i = 0; i < 10; i++)
                    {
                        float x = -0.7f + i * 0.15f;
                        B(b, x, 0.15f, 0.02f, x + 0.1f, 0.95f, 0.14f, c, Metal);
                    }
                    break;
                case Kind.Toilet:
                    B(b, -0.3f, 0.55f, 0, 0.3f, 1.05f, 0.25f, c, Tile);
                    B(b, -0.25f, 0, 0.2f, 0.25f, 0.55f, 0.95f, c, Tile);
                    B(b, -0.27f, 0.55f, 0.2f, 0.27f, 0.6f, 0.97f, Shade(c, 0.1f), Tile);
                    break;
                case Kind.Bathtub:
                {
                    // A bath to stand in under its shower: a rim round a floor (not a block: the body steps over the rim), the rose on a
                    // riser at its back, and a curtain half drawn along its front, on a rail over a 2.6 m body's head.
                    float rim = ShowerFittings.BathRim, rail = ShowerFittings.BathRail;
                    ShowerFittings.TryGet(kind, out ShowerFitting bath);
                    B(b, -1.1f, 0, 0, 1.1f, bath.Floor, 0.95f, Shade(c, 0.06f), Tile);
                    B(b, -1.1f, bath.Floor, 0, 1.1f, rim, 0.1f, c, Tile);
                    B(b, -1.1f, bath.Floor, 0.85f, 1.1f, rim, 0.95f, c, Tile);
                    B(b, -1.1f, bath.Floor, 0.1f, -1.0f, rim, 0.85f, c, Tile);
                    B(b, 1.0f, bath.Floor, 0.1f, 1.1f, rim, 0.85f, c, Tile);
                    Rose(b, bath, rim);
                    B(b, bath.Rose.x - 0.1f, 0.9f, 0, bath.Rose.x + 0.1f, 1.0f, 0.1f, Chrome, Metal);              // the taps
                    B(b, bath.Rose.x - 0.03f, 0.76f, 0, bath.Rose.x + 0.03f, 0.81f, 0.18f, Chrome, Metal);         // the spout
                    B(b, -1.1f, rail - 0.04f, 0.88f, 1.1f, rail, 0.92f, Chrome, Metal);                            // the rail, and its ends to the wall
                    B(b, -1.1f, rail - 0.04f, 0, -1.06f, rail, 0.88f, Chrome, Metal);
                    B(b, 1.06f, rail - 0.04f, 0, 1.1f, rail, 0.88f, Chrome, Metal);
                    for (int pleat = 0; pleat < 9; pleat++)
                    {
                        // The curtain, drawn back over the end away from the rose: pleats standing forward and back by turns.
                        float x = -1.08f + pleat * 0.11f, z = (pleat & 1) == 0 ? 0.89f : 0.86f;
                        B(b, x, 0.4f, z, x + 0.11f, rail - 0.04f, z + 0.04f, (pleat & 1) == 0 ? Curtain : Shade(Curtain, 0.14f));
                    }
                    break;
                }
                case Kind.Shower:
                {
                    // A walk-in shower: a tray, a tiled back, a glass screen down each side and across half the front; the rest of the
                    // front is the way in, a body's width and more.
                    float wide = ShowerFittings.ShowerHalfWidth, deep = ShowerFittings.ShowerDepth, tall = ShowerFittings.ShowerHeight, glass = tall - 0.2f;
                    ShowerFittings.TryGet(kind, out ShowerFitting shower);
                    B(b, -wide, 0, 0, wide, 0.1f, deep, c, Tile);
                    B(b, -wide + 0.08f, 0.1f, 0.08f, wide - 0.08f, shower.Floor, deep - 0.08f, Shade(c, 0.08f), Tile);
                    B(b, shower.Rose.x - 0.07f, shower.Floor, shower.Rose.z - 0.07f, shower.Rose.x + 0.07f, shower.Floor + 0.006f, shower.Rose.z + 0.07f, Dark, Metal);   // the drain
                    B(b, -wide, 0.1f, 0, wide, tall, 0.05f, Tiles, Tile);
                    B(b, -wide, 0.1f, 0.05f, -wide + 0.03f, glass, deep, FrostedGlass, Glazed);
                    B(b, wide - 0.03f, 0.1f, 0.05f, wide, glass, deep, FrostedGlass, Glazed);
                    B(b, -wide, 0.1f, deep - 0.03f, WayInFrom, glass, deep, FrostedGlass, Glazed);
                    foreach (float x in new[] { -wide, WayInFrom - 0.03f, wide - 0.05f })
                    {
                        B(b, x, 0.1f, deep - 0.05f, x + 0.05f, glass + 0.05f, deep, Chrome, Metal);
                    }
                    B(b, -wide, glass, deep - 0.05f, wide, glass + 0.05f, deep, Chrome, Metal);
                    Rose(b, shower, 1.3f);
                    B(b, shower.Rose.x - 0.07f, 1.5f, 0.05f, shower.Rose.x + 0.07f, 1.64f, 0.11f, Chrome, Metal);   // the valve
                    break;
                }
                case Kind.CoatRack:
                    B(b, -0.04f, 0, -0.04f, 0.04f, 2.3f, 0.04f, c);
                    B(b, -0.3f, 0, -0.3f, 0.3f, 0.05f, 0.3f, c);
                    B(b, -0.3f, 1.2f, -0.12f, 0.1f, 2.15f, 0.12f, new Color(0.30f, 0.32f, 0.25f));   // a coat
                    break;
                case Kind.Plant:
                    B(b, -0.25f, 0, -0.25f, 0.25f, 0.5f, 0.25f, new Color(0.72f, 0.42f, 0.30f));
                    B(b, -0.45f, 0.5f, -0.4f, 0.4f, 1.3f, 0.45f, c);
                    B(b, -0.25f, 1.2f, -0.25f, 0.3f, 1.7f, 0.2f, Tint(c, 0.15f));
                    break;
                case Kind.SmallTable:
                    B(b, -0.5f, 0.85f, 0, 0.5f, 0.9f, 0.5f, c);
                    foreach (float x in new[] { -0.46f, 0.4f })
                    foreach (float z in new[] { 0.04f, 0.4f })
                        B(b, x, 0, z, x + 0.06f, 0.85f, z + 0.06f, Shade(c, 0.15f));
                    break;
                case Kind.Bed:
                case Kind.DoubleBed:
                    float w = kind == Kind.Bed ? 0.8f : 1.1f, length = kind == Kind.Bed ? 2.6f : 2.7f;
                    B(b, -w, 0, 0, w, 0.45f, length, new Color(0.40f, 0.27f, 0.16f));
                    B(b, -w + 0.05f, 0.45f, 0.05f, w - 0.05f, 0.7f, length - 0.05f, Paper);
                    B(b, -w + 0.04f, 0.7f, 0.8f, w - 0.04f, 0.78f, length - 0.04f, c);        // the blanket
                    B(b, -w + 0.15f, 0.7f, 0.15f, w - 0.15f, 0.85f, 0.65f, Paper);             // the pillow
                    B(b, -w, 0, 0, w, 1.3f, 0.1f, new Color(0.40f, 0.27f, 0.16f));           // the headboard
                    break;
                case Kind.Bookcase:
                    B(b, -0.7f, 0, 0, 0.7f, 2.6f, 0.06f, c);
                    B(b, -0.7f, 0, 0, -0.65f, 2.6f, 0.45f, c);
                    B(b, 0.65f, 0, 0, 0.7f, 2.6f, 0.45f, c);
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 0.1f + i * 0.5f;
                        B(b, -0.65f, y, 0, 0.65f, y + 0.04f, 0.45f, c);
                        float x = -0.62f;
                        for (int k = 0; k < 6; k++)
                        {
                            float bw = 0.12f + ((i * 7 + k * 3) % 4) * 0.03f;
                            Color book = Color.HSVToRGB(((i * 5 + k * 3) % 11) / 11.0f, 0.45f, 0.55f);
                            B(b, x, y + 0.04f, 0.06f, x + bw, y + 0.34f + (k % 3) * 0.04f, 0.4f, book);
                            x += bw + 0.02f;
                            if (x > 0.5f) break;
                        }
                    }
                    break;
                case Kind.GlassCase:
                    // A pedestal and a cushion; the wand lies on it (OldGuysHouse.Items). Its glass is drawn by the house builder, with nothing solid.
                    B(b, -0.35f, 0, -0.35f, 0.35f, 1.05f, 0.35f, c);
                    B(b, -0.4f, 1.05f, -0.4f, 0.4f, 1.1f, 0.4f, Shade(c, 0.2f));
                    B(b, -0.28f, 1.1f, -0.16f, 0.28f, 1.14f, 0.16f, new Color(0.55f, 0.12f, 0.15f));
                    break;
                case Kind.Poster:
                    B(b, -0.45f, -0.6f, 0, 0.45f, 0.6f, 0.02f, c);
                    B(b, -0.3f, -0.3f, 0.02f, 0.3f, 0.35f, 0.025f, new Color(0.85f, 0.25f, 0.15f));
                    break;
                case Kind.Drawing:
                    // The grandson's drawing: a tree, a path, the house.
                    B(b, -0.4f, -0.3f, 0, 0.4f, 0.3f, 0.015f, c);
                    B(b, -0.25f, -0.25f, 0.015f, -0.2f, 0.1f, 0.02f, new Color(0.40f, 0.25f, 0.12f));
                    B(b, -0.35f, 0.05f, 0.015f, -0.08f, 0.25f, 0.02f, new Color(0.30f, 0.60f, 0.25f));
                    B(b, -0.3f, -0.05f, 0.015f, -0.14f, 0.06f, 0.02f, new Color(0.60f, 0.40f, 0.20f));
                    B(b, -0.14f, -0.02f, 0.015f, 0.2f, 0.0f, 0.02f, new Color(0.45f, 0.30f, 0.15f));
                    B(b, 0.2f, -0.25f, 0.015f, 0.35f, 0.05f, 0.02f, new Color(0.85f, 0.85f, 0.85f));
                    break;
                case Kind.CeilingLamp:
                    B(b, -0.02f, -0.6f, -0.02f, 0.02f, 0, 0.02f, Dark);
                    B(b, -0.3f, -0.9f, -0.3f, 0.3f, -0.6f, 0.3f, c);
                    break;
            }
        }
    }
}
