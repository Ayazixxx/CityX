using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// THE GRIT (owner, 2026-12-09: "improve upon the textures of the city make them look cooler look at half life textures keep that
    /// early 2000s game look"). What Half-Life's walls have that a clean procedural material has not, laid over each of ours:
    ///
    /// - PAINTED-IN DEPTH: every joint has a lit edge over it and a shadowed one under it, as if a lamp stood up and to the left;
    /// - WEAR THAT TELLS OF WATER AND TIME: rust weeping from a bolt, dirt run down from a seam, stains, cracks, a patch mended in a
    ///   different stuff, a tile gone from the wall;
    /// - PANELS THAT DIFFER: one pour, one plate, one block a shade off its neighbour;
    /// - THE MEANS OF 1998: texels the size of a fingertip (a tile is drawn on a grid of <see cref="TexelsAcross"/>, whatever size it is
    ///   stored at) and colours stepped down to a short palette with a dither.
    ///
    /// Each tile keeps the average colour it had before (<see cref="MeanBefore"/>), so a building tinted over it is the colour it was.
    /// The set before this one is kept in SourceArt/CityTextures (FacadeTextureBuilder.RestoreKept puts it back).
    /// </summary>
    public static partial class FacadeTextures
    {
        /// <summary>The grid a tile is drawn on: a quarter of the texels the atlas stores, each four times the size.</summary>
        public const int TexelsAcross = 256;

        /// <summary>How many steps each colour channel is brought down to (a dither between them).</summary>
        public const int PaletteSteps = 40;

        /// <summary>Each slice's average colour in the set before the grit (measured from its atlas, 2026-12-09), which the grit keeps.</summary>
        private static readonly Color[] MeanBefore =
        {
            new Color(0.481f, 0.477f, 0.462f), new Color(0.520f, 0.313f, 0.259f), new Color(0.748f, 0.737f, 0.696f), new Color(0.459f, 0.459f, 0.459f),
            new Color(0.564f, 0.542f, 0.508f), new Color(0.777f, 0.777f, 0.759f), new Color(0.221f, 0.242f, 0.270f), new Color(0.157f, 0.157f, 0.164f),
            new Color(0.576f, 0.573f, 0.558f), new Color(0.202f, 0.202f, 0.210f), new Color(0.376f, 0.341f, 0.292f), new Color(0.361f, 0.353f, 0.342f),
            new Color(0.355f, 0.365f, 0.349f), new Color(0.276f, 0.306f, 0.358f), new Color(0.437f, 0.407f, 0.306f), new Color(0.237f, 0.295f, 0.236f),
        };

        /// <summary>
        /// The pavement, the road and the setts: the clean look they had before the grit (owner, 2026-12-11: "return the street textures to
        /// the previous version before i had fable improve the textures. just the streets").
        /// </summary>
        public static bool IsStreet(int slice) => slice == 8 || slice == 9 || slice == 11;

        private static readonly Color Rust = new Color(0.40f, 0.21f, 0.10f);
        private static readonly Color Damp = new Color(0.20f, 0.21f, 0.16f);

        // ---------------------------------------------------------------- the wear, material by material

        private static void Weather(int slice, float u, float v, int px, int py, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            switch (slice)
            {
                case 0: ConcreteWear(u, v, tx, ty, ref r, ref g, ref b, ref s, ref h); break;
                case 2: PlasterWear(u, v, ref r, ref g, ref b, ref s, ref h); break;
                case 3: MetalWear(u, v, tx, ty, ref r, ref g, ref b, ref s, ref h); break;
                case 4: StoneWear(u, v, tx, ty, ref r, ref g, ref b, ref s, ref h); break;
                case 5: CeramicWear(u, v, tx, ty, ref r, ref g, ref b, ref s, ref h); break;
                case 6: SpandrelWear(u, v, tx, ty, ref r, ref g, ref b, ref s); break;
                case 7: RoofWear(u, v, tx, ty, ref r, ref g, ref b, ref s, ref h); break;
                case 8: PavingWear(u, v, tx, ref r, ref g, ref b, ref s, ref h); break;
                case 9: AsphaltWear(u, v, ref r, ref g, ref b, ref s, ref h); break;
                case 10: Shade(ref r, ref g, ref b, 1.0f - 0.22f * Smooth(0.52f, 0.72f, Fbm(u, v, 2, 2, 4, 401))); break;
                case 11: SettsWear(u, v, ref r, ref g, ref b, ref s); break;
                default: BrickWear(u, v, slice == 1, ref r, ref g, ref b, ref s, ref h); break;
            }
        }

        private static void ConcreteWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            // One pour a shade off the next: panels a metre across, two up.
            float mu = u * tx, mv = v * ty * 0.5f;
            int panelX = FloorMod(Mathf.FloorToInt(mu), Mathf.RoundToInt(tx)), panelY = FloorMod(Mathf.FloorToInt(mv), Mathf.RoundToInt(ty * 0.5f));
            Shade(ref r, ref g, ref b, 0.90f + 0.20f * Hash(panelX, panelY, 301));
            Bevel(mu - Mathf.Floor(mu), mv - Mathf.Floor(mv), 1.0f, 2.0f, 0.012f, 0.028f, ref r, ref g, ref b, ref h);

            // Rust weeping from the tie holes: two across a panel, three up it, two in five of them.
            float xm = Mathf.Repeat(u * tx, 0.5f) - 0.25f, ym = Mathf.Repeat(v * ty, 2.0f);
            int holeX = FloorMod(Mathf.FloorToInt(u * tx / 0.5f), Mathf.RoundToInt(tx / 0.5f));
            for (int k = 0; k < 3; k++)
            {
                float drop = 0.4f + 0.6f * k - ym;
                if (drop < 0.0f) drop += 2.0f;
                float chance = Hash(holeX, panelY * 3 + k, 303);
                float length = 0.18f + 0.5f * Hash(holeX, panelY * 3 + k, 305);
                if (chance > 0.4f || drop > length) continue;
                float width = 0.012f + drop * 0.035f;
                float weep = (1.0f - Smooth(width * 0.4f, width, Mathf.Abs(xm))) * (1.0f - drop / length);
                Stain(ref r, ref g, ref b, Rust, weep * 0.6f);
                s -= weep * 0.08f;
            }

            // Dirt run down from the top of each lift, damp in blotches, and a crack or two.
            Stain(ref r, ref g, ref b, Damp, Drips(u, v, 44, Mathf.RoundToInt(ty * 0.5f), 307) * 0.30f);
            Shade(ref r, ref g, ref b, 1.0f - 0.10f * Smooth(0.54f, 0.72f, Fbm(u, v, 2, 2, 4, 309)));
            float crack = Cracks(u, v, 6, 311, 313);
            Shade(ref r, ref g, ref b, 1.0f - 0.22f * crack);
            h -= 2.0f * crack;
        }

        private static void BrickWear(float u, float v, bool house, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            const int bricksAcross = 9, courses = 28;
            float cv = v * courses;
            int course = Mathf.FloorToInt(cv);
            float fv = cv - course;
            float uu = u * bricksAcross + ((course & 1) != 0 ? 0.5f : 0.0f);
            int brick = FloorMod(Mathf.FloorToInt(uu), bricksAcross);
            float fu = uu - Mathf.Floor(uu);
            float d = Mathf.Min(Mathf.Min(fu, 1.0f - fu) * 0.225f, Mathf.Min(fv, 1.0f - fv) * 0.075f);
            float mortar = 1.0f - Smooth(0.0042f, 0.0062f, d);
            float face = 1.0f - mortar;

            // Bricks further apart in tone, a few blackened; a brick's top lit and its foot in shadow; the odd face spalled away.
            float tone = Hash(course, brick, 321);
            Shade(ref r, ref g, ref b, Mathf.Lerp(1.0f, (tone > 0.93f ? 0.55f : 0.84f + 0.32f * tone), face));
            float lit = Smooth(0.72f, 0.88f, fv) * face, shadow = (1.0f - Smooth(0.10f, 0.26f, fv)) * face;
            Shade(ref r, ref g, ref b, 1.0f + 0.10f * lit - 0.14f * shadow);
            if (Hash(course, brick, 323) < 0.07f)
            {
                float spall = Smooth(0.50f, 0.62f, ValueNoise(u, v, 54, 56, 325)) * face;
                Shade(ref r, ref g, ref b, 1.0f - 0.38f * spall);
                h -= 2.5f * spall;
            }

            // A house's joints are dirty; a patch laid later in newer brick; soot run down the wall.
            if (house)
            {
                Shade(ref r, ref g, ref b, 1.0f - mortar * (0.22f + 0.2f * Fbm(u, v, 5, 5, 3, 327)));
                bool mended = course >= 9 && course <= 14 && brick >= 2 && brick <= 4;
                if (mended)
                {
                    r = Mathf.Lerp(r, r * 1.22f + 0.03f, face);
                    g = Mathf.Lerp(g, g * 1.10f + 0.03f, face);
                    b = Mathf.Lerp(b, b * 1.05f + 0.03f, face);
                }
            }
            Shade(ref r, ref g, ref b, 1.0f - 0.26f * Drips(u, v, 30, 1, 329));
            Shade(ref r, ref g, ref b, 1.0f - 0.08f * Smooth(0.55f, 0.75f, Fbm(u, v, 2, 2, 4, 331)));
        }

        private static void PlasterWear(float u, float v, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            // Water marks and damp, and hairline cracks. (Nothing a wall shows once: a tile is laid a hundred times over a big wall, and a
            // patch of fallen render or a crack with a shape was seen as wallpaper, rendered 2026-12-09.)
            Stain(ref r, ref g, ref b, new Color(0.46f, 0.40f, 0.30f), Drips(u, v, 26, 1, 341) * 0.26f);
            Shade(ref r, ref g, ref b, 1.0f - 0.07f * Smooth(0.54f, 0.74f, Fbm(u, v, 2, 2, 4, 343)));
            float crack = Cracks(u, v, 5, 345, 347);
            Shade(ref r, ref g, ref b, 1.0f - 0.20f * crack);
            h -= 2.0f * crack;
            // A band of soot and splash along the foot of every lift of render, and the trowel's passes across it.
            Shade(ref r, ref g, ref b, 1.0f + (Fbm(u, v, 2, 40, 2, 349) - 0.5f) * 0.07f);
        }

        private static void MetalWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            // Plates half a metre across and a metre up, one a shade off the next, their seams lit on one side and dark on the other.
            float mu = u * tx / 0.5f, mv = v * ty;
            int plateX = FloorMod(Mathf.FloorToInt(mu), Mathf.RoundToInt(tx / 0.5f)), plateY = FloorMod(Mathf.FloorToInt(mv), Mathf.RoundToInt(ty));
            Shade(ref r, ref g, ref b, 0.90f + 0.20f * Hash(plateX, plateY, 361));
            float fu = mu - Mathf.Floor(mu), fv = mv - Mathf.Floor(mv);
            Bevel(fu, fv, 0.5f, 1.0f, 0.008f, 0.02f, ref r, ref g, ref b, ref h);

            // A row of rivets either side of each joint, every 125 mm: a lit dome with a shadow under it.
            float alongRivets = Mathf.Repeat(u * tx, 0.125f) - 0.0625f;
            float jointDist = Mathf.Min(fv, 1.0f - fv);
            float acrossRivets = jointDist - 0.045f;
            float dome = 1.0f - Smooth(0.008f, 0.013f, Mathf.Sqrt(alongRivets * alongRivets + acrossRivets * acrossRivets));
            float under = 1.0f - Smooth(0.008f, 0.014f, Mathf.Sqrt((alongRivets - 0.004f) * (alongRivets - 0.004f) + (acrossRivets + (fv < 0.5f ? 0.005f : -0.005f)) * (acrossRivets + (fv < 0.5f ? 0.005f : -0.005f))));
            Shade(ref r, ref g, ref b, 1.0f - 0.30f * Mathf.Max(0.0f, under - dome) + 0.22f * dome);
            h += 2.5f * dome;

            // Rust: blooming out of the joints, and run down from the rivets.
            float bloom = Smooth(0.50f, 0.74f, Fbm(u, v, 6, 6, 4, 363)) * (1.0f - Smooth(0.0f, 0.22f, jointDist));
            float run = Drips(u, v, Mathf.RoundToInt(tx / 0.125f), Mathf.RoundToInt(ty), 365);
            float rust = Mathf.Clamp01(bloom * 0.8f + run * 0.55f);
            Stain(ref r, ref g, ref b, Rust, rust * 0.7f);
            s -= rust * 0.3f;
            Shade(ref r, ref g, ref b, 1.0f + (Fbm(u, v, 3, 70, 2, 367) - 0.5f) * 0.10f);
        }

        private static void StoneWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            const int across = 4, rowsUp = 8;
            float cv = v * rowsUp;
            int row = Mathf.FloorToInt(cv);
            float fv = cv - row;
            float uu = u * across + ((row & 1) != 0 ? 0.5f : 0.0f);
            int block = FloorMod(Mathf.FloorToInt(uu), across);
            float fu = uu - Mathf.Floor(uu);
            float wide = tx / across, tall = ty / rowsUp;
            Shade(ref r, ref g, ref b, 0.93f + 0.14f * Hash(row, block, 371));
            Bevel(fu, fv, wide, tall, 0.006f, 0.022f, ref r, ref g, ref b, ref h);

            // Corners knocked off, dirt in toward the joints, and what the rain has run down the face.
            float cornerX = Mathf.Min(fu, 1.0f - fu) * wide, cornerY = Mathf.Min(fv, 1.0f - fv) * tall;
            int corner = (fu < 0.5f ? 0 : 1) + (fv < 0.5f ? 0 : 2);
            if (Hash(row * 4 + corner, block, 373) < 0.22f)
            {
                float chip = 1.0f - Smooth(0.025f, 0.05f, cornerX + cornerY);
                Shade(ref r, ref g, ref b, 1.0f - 0.45f * chip);
                h -= 4.0f * chip;
            }
            Shade(ref r, ref g, ref b, 1.0f - 0.16f * (1.0f - Smooth(0.0f, 0.05f, Mathf.Min(cornerX, cornerY))));
            Stain(ref r, ref g, ref b, Damp, Drips(u, v, 22, 2, 375) * 0.26f);
            Shade(ref r, ref g, ref b, 1.0f - 0.12f * Smooth(0.55f, 0.75f, Fbm(u, v, 2, 2, 4, 377)));
        }

        private static void CeramicWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            const int count = 16;
            float cu = u * count, cv = v * count;
            int tileX = FloorMod(Mathf.FloorToInt(cu), count), tileY = FloorMod(Mathf.FloorToInt(cv), count);
            float fu = cu - Mathf.Floor(cu), fv = cv - Mathf.Floor(cv);
            float d = Mathf.Min(Mathf.Min(fu, 1.0f - fu) * (tx / count), Mathf.Min(fv, 1.0f - fv) * (ty / count));
            float grout = 1.0f - Smooth(0.0010f, 0.0022f, d);
            float face = 1.0f - grout;

            // A pillowed glaze: each tile lit along its top and left, dark along its foot and right.
            float lit = (1.0f - Smooth(0.06f, 0.20f, Mathf.Min(fu, 1.0f - fv))) * face;
            float dark = (1.0f - Smooth(0.06f, 0.20f, Mathf.Min(1.0f - fu, fv))) * face;
            Shade(ref r, ref g, ref b, 1.0f + 0.07f * lit - 0.12f * dark);

            // Old tiles gone yellow, a few put in later that do not match, a few gone and the bed showing; filth in the grout and out of it.
            float kind = Hash(tileX, tileY, 381);
            if (kind < 0.14f)
            {
                Stain(ref r, ref g, ref b, new Color(0.80f, 0.72f, 0.48f), 0.30f * face);
            }
            else if (kind < 0.19f)
            {
                Stain(ref r, ref g, ref b, new Color(0.52f, 0.58f, 0.60f), 0.55f * face);
            }
            else if (kind < 0.215f)
            {
                float rough = Fbm(u, v, 40, 40, 2, 383);
                r = Mathf.Lerp(r, 0.40f + rough * 0.12f, face);
                g = Mathf.Lerp(g, 0.38f + rough * 0.12f, face);
                b = Mathf.Lerp(b, 0.34f + rough * 0.11f, face);
                s = Mathf.Lerp(s, 0.05f, face);
                h -= 2.5f * face;
            }
            Shade(ref r, ref g, ref b, 1.0f - grout * (0.30f + 0.3f * Fbm(u, v, 6, 6, 3, 385)));
            Shade(ref r, ref g, ref b, 1.0f - 0.20f * (1.0f - Smooth(0.0f, 0.012f, d)) * Smooth(0.45f, 0.7f, Fbm(u, v, 4, 4, 3, 387)));
            Stain(ref r, ref g, ref b, Damp, Drips(u, v, 32, 1, 389) * 0.16f);
        }

        private static void SpandrelWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s)
        {
            int panelX = FloorMod(Mathf.FloorToInt(u * tx / 1.6f), Mathf.RoundToInt(tx / 1.6f)), panelY = FloorMod(Mathf.FloorToInt(v * ty / 1.6f), Mathf.RoundToInt(ty / 1.6f));
            Shade(ref r, ref g, ref b, 0.86f + 0.28f * Hash(panelX, panelY, 411));
            // Dust run down the glass from each joint: pale on a dark pane.
            float dust = Drips(u, v, 30, Mathf.RoundToInt(ty / 1.6f), 413);
            Stain(ref r, ref g, ref b, new Color(0.45f, 0.44f, 0.40f), dust * 0.30f);
            s -= dust * 0.35f;
        }

        private static void RoofWear(float u, float v, float tx, float ty, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            // Tar swabbed along the seams, never straight; sheets laid at different times; rings where puddles dried.
            float seam = Mathf.Min(EdgeDist(u * tx), EdgeDist(v * ty));
            float tar = (1.0f - Smooth(0.02f, 0.07f, seam + (Fbm(u, v, 24, 24, 2, 421) - 0.5f) * 0.05f));
            Shade(ref r, ref g, ref b, 1.0f - 0.45f * tar);
            s += tar * 0.2f;
            int sheetX = FloorMod(Mathf.FloorToInt(u * tx), Mathf.RoundToInt(tx)), sheetY = FloorMod(Mathf.FloorToInt(v * ty), Mathf.RoundToInt(ty));
            Shade(ref r, ref g, ref b, 0.82f + 0.36f * Hash(sheetX, sheetY, 423));
            float puddle = Fbm(u, v, 3, 3, 3, 425);
            float ring = Smooth(0.58f, 0.61f, puddle) - Smooth(0.62f, 0.66f, puddle);
            Shade(ref r, ref g, ref b, 1.0f + 0.28f * ring - 0.12f * Smooth(0.64f, 0.70f, puddle));
        }

        private static void PavingWear(float u, float v, float tx, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            int count = Mathf.RoundToInt(tx / (float)CityX.World.Sidewalks.FlagMetres);
            float cu = u * count, cv = v * count;
            int flagX = FloorMod(Mathf.FloorToInt(cu), count), flagY = FloorMod(Mathf.FloorToInt(cv), count);
            float fu = cu - Mathf.Floor(cu), fv = cv - Mathf.Floor(cv);
            float flag = tx / count;
            float d = Mathf.Min(Mathf.Min(fu, 1.0f - fu), Mathf.Min(fv, 1.0f - fv)) * flag;

            // Flags that differ, one of them poured again since; dirt worked in beside the joints; oil, more gum. (No cracks: there are
            // four flags to a tile, and a crack was seen again in every fourth flag down the street.)
            Shade(ref r, ref g, ref b, (flagX == 1 && flagY == 0 ? 1.10f : 0.93f + 0.12f * Hash(flagX, flagY, 431)));
            Shade(ref r, ref g, ref b, 1.0f - 0.15f * (1.0f - Smooth(0.0f, 0.09f, d)));
            float oil = Smooth(0.63f, 0.74f, Fbm(u, v, 3, 3, 4, 437));
            Shade(ref r, ref g, ref b, 1.0f - 0.13f * oil);
            s += oil * 0.12f;
            Shade(ref r, ref g, ref b, 1.0f - 0.5f * Dots(u, v, 26, 0.07f, 0.22f, 439));
        }

        private static void AsphaltWear(float u, float v, ref float r, ref float g, ref float b, ref float s, ref float h)
        {
            // Cracks poured with tar (black, and shining), and oil where cars stood.
            float crack = Cracks(u, v, 6, 441, 443);
            float sealed_ = Cracks(u, v, 4, 445, 447);
            Shade(ref r, ref g, ref b, 1.0f - 0.32f * crack - 0.28f * sealed_);
            s += sealed_ * 0.35f;
            h -= 2.0f * crack;
            float oil = Smooth(0.64f, 0.74f, Fbm(u, v, 4, 4, 3, 451));
            Shade(ref r, ref g, ref b, 1.0f - 0.22f * oil);
            s += oil * 0.25f;
            Shade(ref r, ref g, ref b, 0.90f + 0.20f * Fbm(u, v, 2, 2, 3, 453));
        }

        private static void SettsWear(float u, float v, ref float r, ref float g, ref float b, ref float s)
        {
            // Green in the joints where nobody walks, and a wheel's worn way down the middle.
            float moss = Smooth(0.52f, 0.70f, Fbm(u, v, 3, 3, 4, 461));
            float dark = 1.0f - Smooth(0.10f, 0.30f, (r + g + b) / 3.0f);   // (the joints are the dark of the tile)
            Stain(ref r, ref g, ref b, new Color(0.17f, 0.24f, 0.11f), moss * (0.25f + 0.6f * dark));
            Shade(ref r, ref g, ref b, 0.86f + 0.28f * Fbm(u, v, 2, 2, 3, 463));
            s += (1.0f - moss) * 0.06f;
        }

        // ---------------------------------------------------------------- the shapes the wear is made of

        private static void Shade(ref float r, ref float g, ref float b, float by)
        {
            r *= by;
            g *= by;
            b *= by;
        }

        private static void Stain(ref float r, ref float g, ref float b, Color with, float amount)
        {
            amount = Mathf.Clamp01(amount);
            r = Mathf.Lerp(r, with.r, amount);
            g = Mathf.Lerp(g, with.g, amount);
            b = Mathf.Lerp(b, with.b, amount);
        }

        /// <summary>
        /// A panel's edges painted as if lit from up and to the left: a pale line inside its top and left edges, a dark one inside its
        /// foot and right. <paramref name="fu"/>, <paramref name="fv"/> are 0..1 across and up the panel, which is this wide and tall
        /// in metres; the lines start <paramref name="from"/> in from the edge (past the joint) and are <paramref name="to"/> wide.
        /// </summary>
        private static void Bevel(float fu, float fv, float wide, float tall, float from, float to, ref float r, ref float g, ref float b, ref float h)
        {
            float left = fu * wide, right = (1.0f - fu) * wide, foot = fv * tall, top = (1.0f - fv) * tall;
            float lit = Mathf.Max(Band(top, from, to), Band(left, from, to));
            float dark = Mathf.Max(Band(foot, from, to), Band(right, from, to));
            Shade(ref r, ref g, ref b, 1.0f + 0.13f * lit - 0.17f * dark);
            h += 0.8f * lit - 0.8f * dark;
        }

        private static float Band(float distance, float from, float to) =>
            Smooth(from * 0.6f, from, distance) * (1.0f - Smooth(from, to, distance));

        /// <summary>
        /// Dirt run down a wall, 0..1: in a third of <paramref name="columns"/> columns across the tile, a streak from the top of each
        /// of <paramref name="bands"/> bands up it, each its own length and width, fading as it falls. Whole numbers of both, so it wraps.
        /// </summary>
        private static float Drips(float u, float v, int columns, int bands, int seed)
        {
            float fv = v * bands;
            int band = Mathf.FloorToInt(fv);
            float below = 1.0f - (fv - band);
            float fu = u * columns;
            int column = Mathf.FloorToInt(fu);
            fu -= column;
            column = FloorMod(column, columns);
            band = FloorMod(band, bands);
            if (Hash(column, band, seed) > 0.34f)
            {
                return 0.0f;
            }
            float length = 0.25f + 0.70f * Hash(column, band, seed + 1);
            if (below > length)
            {
                return 0.0f;
            }
            float width = 0.35f + 0.6f * Hash(column, band, seed + 2);
            float across = 1.0f - Smooth(width * 0.45f, width, Mathf.Abs(fu - 0.5f) * 2.0f);
            float fall = 1.0f - below / length;
            return across * fall * (0.6f + 0.4f * Hash(column, band, seed + 3));
        }

        /// <summary>
        /// Cracks, 0..1: the thin ridges of a noise of <paramref name="cells"/> cells, in short lengths (a finer noise breaks them: a
        /// ridge left whole closes into a loop, which is seen as a drawing, and seen again in every tile).
        /// </summary>
        private static float Cracks(float u, float v, int cells, int seed, int patchSeed)
        {
            float ridge = 1.0f - Mathf.Abs(Fbm(u, v, cells, cells, 4, seed) * 2.0f - 1.0f);
            return Smooth(0.982f, 0.996f, ridge) * Smooth(0.50f, 0.58f, Fbm(u, v, cells * 2, cells * 2, 2, patchSeed));
        }

        // ---------------------------------------------------------------- the means of 1998

        private static readonly float[] Bayer =
        {
            0.0f / 16.0f, 8.0f / 16.0f, 2.0f / 16.0f, 10.0f / 16.0f, 12.0f / 16.0f, 4.0f / 16.0f, 14.0f / 16.0f, 6.0f / 16.0f,
            3.0f / 16.0f, 11.0f / 16.0f, 1.0f / 16.0f, 9.0f / 16.0f, 15.0f / 16.0f, 7.0f / 16.0f, 13.0f / 16.0f, 5.0f / 16.0f,
        };

        /// <summary>A drawn tile brought back to the average colour its slice had before the grit, and its colours stepped down to a short palette.</summary>
        private static void Finish(Tile tile, int slice, int texel)
        {
            int count = tile.R.Length, size = tile.Size;
            double r = 0.0, g = 0.0, b = 0.0;
            for (int i = 0; i < count; i++)
            {
                r += tile.R[i];
                g += tile.G[i];
                b += tile.B[i];
            }
            Color mean = MeanBefore[slice];
            float scaleR = mean.r / Mathf.Max(1e-4f, (float)(r / count)), scaleG = mean.g / Mathf.Max(1e-4f, (float)(g / count)), scaleB = mean.b / Mathf.Max(1e-4f, (float)(b / count));
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    float dither = Bayer[(y / texel % 4) * 4 + x / texel % 4] - 0.5f;
                    tile.R[i] = Step(tile.R[i] * scaleR, dither);
                    tile.G[i] = Step(tile.G[i] * scaleG, dither);
                    tile.B[i] = Step(tile.B[i] * scaleB, dither);
                }
            }
        }

        private static float Step(float value, float dither) =>
            Mathf.Clamp01(Mathf.Floor(Mathf.Clamp01(value) * PaletteSteps + 0.5f + dither) / PaletteSteps);
    }
}
