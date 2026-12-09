using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// What a patch of paint is made of, beside its colour (owner, 2026-12-08, after ModNation Racers' creator: "id like to be able to paint
    /// yellow teeth and then use the metallic slider to make them shiny"): how much it is metal, rubber, cloth and plastic, each 0 to 255. The
    /// sliders mix, as that game's do. Kept for every texel of the paint atlas in a second picture, the finish map
    /// (<see cref="BodyPaint.Finish"/>), its red, green, blue and alpha these four; the body's shader lights by it (Shaders/CityXFinish.hlsl).
    /// docs/PAINT_FINISH.md.
    /// </summary>
    public readonly struct PaintFinish : System.IEquatable<PaintFinish>
    {
        public readonly byte Metal;
        public readonly byte Rubber;
        public readonly byte Cloth;
        public readonly byte Plastic;

        /// <summary>Plain paint, as all paint was before there were finishes.</summary>
        public static readonly PaintFinish None = default;

        /// <summary>
        /// The finish map on a material, the creator's picture of what its select tool has picked (<see cref="BodyPaint.Picked"/>), and the
        /// switch that has the shader read them (see CityXFinish.hlsl for why it is this name): <see cref="Lit"/> for the map alone,
        /// <see cref="LitAndPicked"/> for both.
        /// </summary>
        public const string MapProperty = "_FinishMap";
        public const string PickedProperty = "_FinishPick";
        public const string OnProperty = "_ClearCoatMask";
        public const float Lit = 1.0f, LitAndPicked = 2.0f;

        public PaintFinish(byte metal, byte rubber, byte cloth, byte plastic = 0)
        {
            Metal = metal;
            Rubber = rubber;
            Cloth = cloth;
            Plastic = plastic;
        }

        public bool IsNone => Metal == 0 && Rubber == 0 && Cloth == 0 && Plastic == 0;

        /// <summary>A finish from the creator's sliders, each 0 to 100.</summary>
        public static PaintFinish Percent(int metal, int rubber, int cloth, int plastic = 0)
        {
            return new PaintFinish(FromPercent(metal), FromPercent(rubber), FromPercent(cloth), FromPercent(plastic));
        }

        public int MetalPercent => ToPercent(Metal);
        public int RubberPercent => ToPercent(Rubber);
        public int ClothPercent => ToPercent(Cloth);
        public int PlasticPercent => ToPercent(Plastic);

        private static byte FromPercent(int percent) => (byte)((Mathf.Clamp(percent, 0, 100) * 255 + 50) / 100);

        private static int ToPercent(byte amount) => (amount * 100 + 127) / 255;

        /// <summary>This finish as a texel of the finish map.</summary>
        public Color32 Texel() => new Color32(Metal, Rubber, Cloth, Plastic);

        public static PaintFinish Of(Color32 texel) => new PaintFinish(texel.r, texel.g, texel.b, texel.a);

        /// <summary>
        /// Has a body's material light by a finish map, or by none (<paramref name="finish"/> null: plain paint). <paramref name="picked"/>
        /// is the creator's alone: what its select tool has picked, to be shown.
        /// </summary>
        public static void Wear(Material material, Texture finish, Texture picked = null)
        {
            if (material == null || !material.HasProperty(MapProperty))
            {
                return;
            }
            material.SetTexture(MapProperty, finish);
            material.SetTexture(PickedProperty, picked);
            material.SetFloat(OnProperty, finish == null ? 0.0f : picked != null ? LitAndPicked : Lit);
        }

        public bool Equals(PaintFinish other) => Metal == other.Metal && Rubber == other.Rubber && Cloth == other.Cloth && Plastic == other.Plastic;

        public override bool Equals(object other) => other is PaintFinish finish && Equals(finish);

        public override int GetHashCode() => Metal | (Rubber << 8) | (Cloth << 16) | (Plastic << 24);

        public static bool operator ==(PaintFinish a, PaintFinish b) => a.Equals(b);

        public static bool operator !=(PaintFinish a, PaintFinish b) => !a.Equals(b);
    }
}
