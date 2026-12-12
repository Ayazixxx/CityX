using CityX.World;
using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// WHAT STANDS ON A ROOF TERRACE (World/Buildings/RoofTerrace, docs/BUILDING_SHAPES.md "Roof terraces"), in boxes like everything of the streets:
    /// sofas, low and cafe tables, beds of dead planting, timber screens, a fire table, a pool, lanterns and the pavilion. Drawn at the
    /// player's size (a 2.6 m body's: a seat 0.6 m up, a table a metre, a roof to walk under at 3.8), each standing at (cx, cz) with its own
    /// +x the way it faces, (cos, sin) on the roof. What glows goes into <c>lit</c>, which is there only on a block with power; without it
    /// the fire is cold stones, the pool standing water and the lanterns dark.
    /// </summary>
    public static partial class CityProps
    {
        private static readonly Color32 Wicker = SurfaceLook.Pack(new Color(0.20f, 0.18f, 0.17f), (int)WallMaterial.Metal, 0.6f);
        private static readonly Color32 DeadLeaf = SurfaceLook.Pack(new Color(0.36f, 0.30f, 0.22f), (int)WallMaterial.Concrete, 0.8f);
        private static readonly Color32 PavilionGlass = SurfaceLook.Pack(new Color(0.50f, 0.64f, 0.72f), (int)WallMaterial.Spandrel, 0.05f);
        private static readonly Color32 PoolWater = SurfaceLook.Pack(new Color(0.22f, 0.62f, 0.66f), (int)WallMaterial.Spandrel, 0.0f);
        private static readonly Color32 DarkPane = SurfaceLook.Pack(new Color(0.70f, 0.68f, 0.60f), (int)WallMaterial.Plaster, 0.2f);
        private static readonly Color32 ColdStones = SurfaceLook.Pack(new Color(0.22f, 0.21f, 0.20f), (int)WallMaterial.Stone, 0.7f);
        private static readonly Color32 StandingWater = SurfaceLook.Pack(new Color(0.13f, 0.17f, 0.15f), (int)WallMaterial.Spandrel, 0.5f);
        private static readonly Color32 FireGlow = SurfaceLook.PackFloodlit(new Color(1.0f, 0.55f, 0.12f));
        private static readonly Color32 PoolGlow = SurfaceLook.PackFloodlit(new Color(0.25f, 0.95f, 0.9f));

        /// <summary>The dry growth of a green roof: the lawns' straw, greyer.</summary>
        public static readonly Color32 DrySedum = SurfaceLook.Pack(new Color(0.52f, 0.49f, 0.31f), SurfaceLook.Earth, 0.6f);

        /// <summary>Cushions by the terrace's kind: sand in a garden, red round the fire, charcoal by the pool.</summary>
        public static Color32 Cushion(RoofTerraceKind kind)
        {
            switch (kind)
            {
                case RoofTerraceKind.FireLounge: return SurfaceLook.Pack(new Color(0.72f, 0.10f, 0.12f), (int)WallMaterial.Plaster, 0.3f);
                case RoofTerraceKind.PoolLounge: return SurfaceLook.Pack(new Color(0.24f, 0.24f, 0.26f), (int)WallMaterial.Plaster, 0.3f);
                default: return SurfaceLook.Pack(new Color(0.80f, 0.74f, 0.60f), (int)WallMaterial.Plaster, 0.4f);
            }
        }

        /// <summary>A terrace's paving by its kind: pale stone slabs, a timber deck, dark stone.</summary>
        public static Color32 TerracePaving(RoofTerraceKind kind)
        {
            switch (kind)
            {
                case RoofTerraceKind.FireLounge: return Wood;
                case RoofTerraceKind.PoolLounge: return Stone;
                default: return PaleStone;
            }
        }

        /// <summary>A box of a piece: its middle (lx, lz) off the piece's own, in the piece's frame.</summary>
        private static void Part(MeshBuffer b, float cx, float cz, float cos, float sin, float lx, float lz, float hx, float hz, float y0, float y1, bool bottom = false)
        {
            AddTurnedBox(b, cx + lx * cos - lz * sin, cz + lx * sin + lz * cos, hx, hz, cos, sin, y0, y1, bottom);
        }

        /// <summary>A sofa of three seats, 2.6 m long and a metre deep: a wicker frame with arms and a back, a cushion to each seat and behind it.</summary>
        public static void AddSofa(MeshBuffer b, float cx, float cz, float y, float cos, float sin, Color32 cushion)
        {
            Color32 saved = b.Look;
            b.Look = Wicker;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, 0.5f, 1.3f, y, y + 0.38f);
            Part(b, cx, cz, cos, sin, -0.4f, 0.0f, 0.1f, 1.3f, y + 0.38f, y + 1.15f);
            Part(b, cx, cz, cos, sin, 0.1f, -1.2f, 0.4f, 0.1f, y + 0.38f, y + 0.85f);
            Part(b, cx, cz, cos, sin, 0.1f, 1.2f, 0.4f, 0.1f, y + 0.38f, y + 0.85f);
            b.Look = cushion;
            for (int seat = -1; seat <= 1; seat++)
            {
                Part(b, cx, cz, cos, sin, 0.1f, seat * 0.73f, 0.38f, 0.34f, y + 0.38f, y + 0.6f);
                Seat(b, SeatSites.Sofa, cx, cz, cos, sin, 0.48f, seat * 0.73f, y + 0.6f, 1.0f, 0.0f);
                Part(b, cx, cz, cos, sin, -0.22f, seat * 0.73f, 0.08f, 0.32f, y + 0.6f, y + 1.05f);
            }
            b.Look = saved;
        }

        /// <summary>A low table before a sofa: a timber top on a dark block.</summary>
        public static void AddLowTable(MeshBuffer b, float cx, float cz, float y, float cos, float sin)
        {
            Color32 saved = b.Look;
            b.Look = Wicker;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, 0.3f, 0.5f, y, y + 0.5f);
            b.Look = Wood;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, 0.4f, 0.6f, y + 0.5f, y + 0.56f, true);
            b.Look = saved;
        }

        /// <summary>A cafe table a metre high: a square top on one leg and a foot.</summary>
        public static void AddCafeTable(MeshBuffer b, float cx, float cz, float y)
        {
            Color32 saved = b.Look;
            b.Look = DarkMetal;
            AddTurnedBox(b, cx, cz, 0.28f, 0.28f, 1.0f, 0.0f, y, y + 0.05f);
            AddTurnedBox(b, cx, cz, 0.04f, 0.04f, 1.0f, 0.0f, y + 0.05f, y + 1.0f);
            b.Look = White;
            AddTurnedBox(b, cx, cz, 0.45f, 0.45f, 1.0f, 0.0f, y + 1.0f, y + 1.05f, true);
            b.Look = saved;
        }

        /// <summary>
        /// A bed of planting: a long concrete planter with what grew in it, dead: a bush of dry twigs every stride along it.
        /// <paramref name="halfDepth"/> is along the piece's +x, <paramref name="halfLength"/> across it.
        /// </summary>
        public static void AddPlantBed(MeshBuffer b, float cx, float cz, float y, float cos, float sin, float halfDepth, float halfLength, int seed, bool twigs)
        {
            AddPlanter(b, cx, cz, y, halfDepth, halfLength, 0.6f, cos, sin);
            if (!twigs)
            {
                return;
            }
            Color32 saved = b.Look;
            b.Look = DeadLeaf;
            int bushes = Mathf.Max(1, Mathf.FloorToInt(halfLength * 2.0f / 0.9f));
            for (int k = 0; k < bushes; k++)
            {
                float lz = -halfLength + (k + 0.5f) * (halfLength * 2.0f / bushes);
                var foot = new Vector3(cx - lz * sin, y + 0.5f, cz + lz * cos);
                int stems = 3 + (int)(Hash(seed, k, 83) % 3u);
                for (int s = 0; s < stems; s++)
                {
                    float yaw = Unit(seed, k * 8 + s, 89) * 6.2831853f;
                    float lean = 0.15f + 0.3f * Unit(seed, k * 8 + s, 97);
                    float tall = 0.45f + 0.5f * Unit(seed, k * 8 + s, 101);
                    AddBeam(b, foot, foot + new Vector3(Mathf.Cos(yaw) * lean, tall, Mathf.Sin(yaw) * lean), 0.02f);
                }
            }
            b.Look = saved;
        }

        /// <summary>A square planter with a small dead tree in it: the plazas' dead tree at half its size.</summary>
        public static void AddTerraceShrub(MeshBuffer b, float cx, float cz, float y, int seed, bool twigs)
        {
            AddPlanter(b, cx, cz, y, 0.6f, 0.6f, 0.7f);
            if (!twigs)
            {
                return;
            }
            int from = b.Vertices.Count;
            var foot = new Vector3(cx, y + 0.6f, cz);
            AddDeadTree(b, cx, cz, foot.y, seed);
            // (What the buffer holds is already where its frame put it: so is the point it shrinks about.)
            Grow(b, from, b.FramePoint(foot), 0.5f);
        }

        /// <summary>A timber screen two metres high behind a sofa: slats between two posts. <paramref name="halfLength"/> is across the piece's +x.</summary>
        public static void AddScreen(MeshBuffer b, float cx, float cz, float y, float cos, float sin, float halfLength)
        {
            Color32 saved = b.Look;
            b.Look = DarkMetal;
            Part(b, cx, cz, cos, sin, 0.0f, -halfLength + 0.04f, 0.05f, 0.04f, y, y + 2.0f);
            Part(b, cx, cz, cos, sin, 0.0f, halfLength - 0.04f, 0.05f, 0.04f, y, y + 2.0f);
            b.Look = Wood;
            for (int k = 0; k < 8; k++)
            {
                float h = y + 0.3f + k * 0.22f;
                Part(b, cx, cz, cos, sin, 0.0f, 0.0f, 0.025f, halfLength - 0.08f, h, h + 0.14f, true);
            }
            b.Look = saved;
        }

        /// <summary>
        /// The fire table: a stone plinth under a broad timber top with a trough down its middle, burning along its length where the block
        /// has power (into <paramref name="lit"/>, which shows by night: by day it is its bed of stones) and cold where it has not.
        /// <paramref name="halfLength"/> is along the piece's +x.
        /// </summary>
        public static void AddFireTable(MeshBuffer b, MeshBuffer lit, float cx, float cz, float y, float cos, float sin, float halfLength, float halfWidth)
        {
            Color32 saved = b.Look;
            b.Look = PaleStone;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - 0.12f, halfWidth - 0.12f, y, y + 0.62f);
            b.Look = Wood;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfLength, halfWidth, y + 0.62f, y + 0.75f, true);
            b.Look = DarkMetal;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - 0.5f, 0.32f, y + 0.75f, y + 0.79f);
            b.Look = ColdStones;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - 0.6f, 0.22f, y + 0.79f, y + 0.85f);
            if (lit != null)
            {
                Color32 savedLit = lit.Look;
                lit.Look = FireGlow;
                // The flames: a low bed of them, and a taller tongue every stride.
                Part(lit, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - 0.65f, 0.16f, y + 0.85f, y + 1.0f);
                for (float lx = -halfLength + 1.0f; lx <= halfLength - 1.0f; lx += 0.8f)
                {
                    Part(lit, cx, cz, cos, sin, lx, 0.0f, 0.12f, 0.08f, y + 1.0f, y + 1.3f);
                }
                lit.Look = savedLit;
            }
            b.Look = saved;
        }

        /// <summary>
        /// The pool: a raised basin of dark stone with water to near its rim, lit from under where the block has power (into
        /// <paramref name="lit"/>) and standing dark where it has not. <paramref name="halfLength"/> is along the piece's +x.
        /// </summary>
        public static void AddTerracePool(MeshBuffer b, MeshBuffer lit, float cx, float cz, float y, float cos, float sin, float halfLength, float halfWidth)
        {
            const float rim = 0.25f, height = 0.55f;
            Color32 saved = b.Look;
            b.Look = DarkStone;
            Part(b, cx, cz, cos, sin, 0.0f, -halfWidth + rim * 0.5f, halfLength, rim * 0.5f, y, y + height);
            Part(b, cx, cz, cos, sin, 0.0f, halfWidth - rim * 0.5f, halfLength, rim * 0.5f, y, y + height);
            Part(b, cx, cz, cos, sin, -halfLength + rim * 0.5f, 0.0f, rim * 0.5f, halfWidth - rim, y, y + height);
            Part(b, cx, cz, cos, sin, halfLength - rim * 0.5f, 0.0f, rim * 0.5f, halfWidth - rim, y, y + height);
            // The water: kept clear where there is power, and glowing over that by night; standing dark where there is none.
            b.Look = lit != null ? PoolWater : StandingWater;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - rim, halfWidth - rim, y, y + height - 0.1f);
            if (lit != null)
            {
                Color32 savedLit = lit.Look;
                lit.Look = PoolGlow;
                Part(lit, cx, cz, cos, sin, 0.0f, 0.0f, halfLength - rim, halfWidth - rim, y + height - 0.1f, y + height - 0.09f);
                lit.Look = savedLit;
            }
            b.Look = saved;
        }

        /// <summary>A lantern on the deck: a dark frame 0.7 m high round a pane that glows where the block has power.</summary>
        public static void AddLantern(MeshBuffer b, MeshBuffer lit, float cx, float cz, float y)
        {
            Color32 saved = b.Look;
            b.Look = DarkMetal;
            AddTurnedBox(b, cx, cz, 0.2f, 0.2f, 1.0f, 0.0f, y, y + 0.08f);
            AddTurnedBox(b, cx, cz, 0.2f, 0.2f, 1.0f, 0.0f, y + 0.62f, y + 0.7f, true);
            b.Look = DarkPane;
            AddTurnedBox(b, cx, cz, 0.16f, 0.16f, 1.0f, 0.0f, y + 0.08f, y + 0.62f);
            if (lit != null)
            {
                Color32 savedPane = lit.Look;
                lit.Look = LampWarm;
                AddTurnedBox(lit, cx, cz, 0.17f, 0.17f, 1.0f, 0.0f, y + 0.08f, y + 0.62f);
                lit.Look = savedPane;
            }
            b.Look = saved;
        }

        /// <summary>
        /// The pavilion on a roof: a glass room open all along its front (its folding wall stood open), a flat roof over it on dark posts, a
        /// bar along its back wall, and a canopy of beams standing out in front on two posts. <paramref name="halfDepth"/> is along the piece's
        /// +x (its open front), <paramref name="halfWidth"/> across; <paramref name="height"/> is to the underside of its roof.
        /// </summary>
        public static void AddPavilion(MeshBuffer b, MeshBuffer lit, float cx, float cz, float y, float cos, float sin, float halfDepth, float halfWidth,
            float height, float canopy)
        {
            Color32 saved = b.Look;
            Vector3 P(float lx, float lz, float h) => new Vector3(cx + lx * cos - lz * sin, y + h, cz + lx * sin + lz * cos);

            // The posts: the four corners, and along the back and the front every bay.
            b.Look = DarkMetal;
            int bays = Mathf.Max(2, Mathf.RoundToInt(halfWidth * 2.0f / 2.6f));
            for (int k = 0; k <= bays; k++)
            {
                float lz = -halfWidth + 0.08f + k * (halfWidth * 2.0f - 0.16f) / bays;
                Part(b, cx, cz, cos, sin, -halfDepth + 0.08f, lz, 0.08f, 0.08f, y, y + height);
                Part(b, cx, cz, cos, sin, halfDepth - 0.08f, lz, 0.08f, 0.08f, y, y + height);
            }

            // Its glass: the back wall whole, the side walls back from the open front.
            b.Look = PavilionGlass;
            Part(b, cx, cz, cos, sin, -halfDepth + 0.08f, 0.0f, 0.03f, halfWidth - 0.16f, y + 0.12f, y + height);
            float side = halfDepth * 0.6f;
            Part(b, cx, cz, cos, sin, -halfDepth + side, -halfWidth + 0.08f, side - 0.16f, 0.03f, y + 0.12f, y + height);
            Part(b, cx, cz, cos, sin, -halfDepth + side, halfWidth - 0.08f, side - 0.16f, 0.03f, y + 0.12f, y + height);
            b.Look = DarkMetal;
            Part(b, cx, cz, cos, sin, -halfDepth + 0.08f, 0.0f, 0.05f, halfWidth - 0.16f, y, y + 0.12f);
            // A rail across the glass at a body's waist and at a door's head, as the folding wall's leaves have.
            foreach (float rail in new[] { 1.3f, 2.9f })
            {
                if (rail < height - 0.3f)
                {
                    Part(b, cx, cz, cos, sin, -halfDepth + 0.08f, 0.0f, 0.045f, halfWidth - 0.16f, y + rail, y + rail + 0.06f, true);
                }
            }

            // The bar along the back.
            b.Look = Wicker;
            Part(b, cx, cz, cos, sin, -halfDepth + 1.0f, 0.0f, 0.3f, halfWidth * 0.6f, y, y + 1.1f);
            b.Look = Wood;
            Part(b, cx, cz, cos, sin, -halfDepth + 1.0f, 0.0f, 0.38f, halfWidth * 0.6f + 0.08f, y + 1.1f, y + 1.16f, true);

            // The roof, a little proud all round, and the light under it.
            b.Look = White;
            Part(b, cx, cz, cos, sin, 0.0f, 0.0f, halfDepth + 0.35f, halfWidth + 0.35f, y + height, y + height + 0.3f, true);
            if (lit != null)
            {
                Color32 savedLit = lit.Look;
                lit.Look = LampWarm;
                Part(lit, cx, cz, cos, sin, -halfDepth * 0.2f, 0.0f, 0.08f, halfWidth * 0.7f, y + height - 0.06f, y + height - 0.01f, true);
                lit.Look = savedLit;
            }

            // The canopy: beams out from the roof's front edge to a beam on two posts.
            b.Look = DarkMetal;
            float reach = halfDepth + canopy;
            AddBeam(b, P(reach - 0.1f, -halfWidth + 0.1f, 0.0f), P(reach - 0.1f, -halfWidth + 0.1f, height), 0.07f);
            AddBeam(b, P(reach - 0.1f, halfWidth - 0.1f, 0.0f), P(reach - 0.1f, halfWidth - 0.1f, height), 0.07f);
            AddBeam(b, P(reach - 0.1f, -halfWidth, height + 0.08f), P(reach - 0.1f, halfWidth, height + 0.08f), 0.08f);
            b.Look = White;
            int beams = Mathf.Max(3, Mathf.RoundToInt(halfWidth * 2.0f / 1.1f));
            for (int k = 0; k <= beams; k++)
            {
                float lz = -halfWidth + k * halfWidth * 2.0f / beams;
                AddBeam(b, P(halfDepth, lz, height + 0.2f), P(reach, lz, height + 0.2f), 0.05f);
            }
            b.Look = saved;
        }
    }
}
