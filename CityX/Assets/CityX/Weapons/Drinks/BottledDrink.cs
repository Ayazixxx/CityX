using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A DRINK IN A BOTTLE (docs/PHIZZ_CAN.md): the glass PHIZZ bottle (FullBottle) and the plastic one (PhizzPlasticBottle). Its cap is
    /// pulled off with the owner's bottle-opening sound; the drink shows through it as the bottle itself coloured below the drink's
    /// level (CityXLiquid.hlsl: the bottle is opaque, so the game's black line goes round it), which goes down as it is drunk, stays level
    /// as the bottle tips, and moves as the bottle is moved (LiquidSlosh; owner, 2026-12-09: "moving liquid on the inside").
    /// </summary>
    public abstract class BottledDrink : HeldDrink
    {
        [Tooltip("The bottle's wall: coloured below the drink's level (its material has _CITYX_LIQUID on).")]
        public Renderer[] Glass = new Renderer[0];

        [Tooltip("The cap on the bottle, hidden once pulled off.")]
        public GameObject Cap;

        [Tooltip("The cap pulled off: it falls, lies about and goes (DroppedCan).")]
        public GameObject CapPrefab;

        [Tooltip("Played as the cap comes off.")]
        public AudioClip OpenSound;

        private static readonly int LevelId = Shader.PropertyToID("_CityXLiquidLevel");
        private static readonly int TiltId = Shader.PropertyToID("_CityXLiquidTilt");
        private static readonly int ColourId = Shader.PropertyToID("_CityXLiquidColour");

        /// <summary>The drink's level is found from points round the inside of the bottle, this many round, at its foot and at the fill line.</summary>
        private const int LevelPoints = 8;

        private readonly LiquidSlosh _slosh = new LiquidSlosh();
        private MaterialPropertyBlock _block;
        private float _drunk;

        /// <summary>The bottle's inside: its radius and how high it is filled, a real bottle's metres, and how much bigger than real the model is.</summary>
        protected abstract float InsideRadius { get; }
        protected abstract float FillHeight { get; }
        protected abstract float ModelScale { get; }

        /// <summary>The thumb turned round the bottle's side (measured on the skin: CanGripPlayTests).</summary>
        protected override float ThumbTurn => -90.0f;

        protected override float ThumbRootFold => 18.0f;

        protected override float ThumbTipFold => 25.0f;

        /// <summary>The drink's colour.</summary>
        protected virtual Color Liquid => FullBottle.LiquidColour;

        /// <summary>How much is left, 0 empty to 1 full.</summary>
        public float Left => 1.0f - _drunk;

        /// <summary>How the drink's surface leans this moment (LiquidSlosh.Slope).</summary>
        public Vector2 Lean => _slosh.Slope;

        /// <summary>The cap comes off once the left hand has pulled it far enough; it falls away.</summary>
        protected override void ShowOpened(float was, float now)
        {
            bool off = now > 0.5f;
            if (Cap == null || Cap.activeSelf != off)
            {
                return;
            }
            Cap.SetActive(!off);
            if (!off)
            {
                return;
            }
            if (OpenSound != null)
            {
                AudioSource.PlayClipAtPoint(OpenSound, Cap.transform.position);
            }
            if (CapPrefab != null)
            {
                GameObject cap = Instantiate(CapPrefab, Cap.transform.position, Cap.transform.rotation);
                var body = cap.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.linearVelocity = transform.up * 1.2f - transform.right * 0.6f;
                }
            }
        }

        public override void SetDrunk(float drunk)
        {
            _drunk = Mathf.Clamp01(drunk);
        }

        private void LateUpdate()
        {
            _slosh.Step(Middle, Time.deltaTime);
            ShowLevel();
        }

        /// <summary>The middle of the drink, in the world: what its surface leans about.</summary>
        private Vector3 Middle => transform.TransformPoint(Vector3.up * (FillHeight * 0.5f * ModelScale));

        /// <summary>The drink's level, a height in the world: up from the lowest point inside the bottle toward its highest, as much as is left.</summary>
        public float Level
        {
            get
            {
                float scale = ModelScale, radius = InsideRadius * 0.9f;
                float lowest = float.MaxValue, highest = float.MinValue;
                for (int i = 0; i < LevelPoints; i++)
                {
                    float angle = i * Mathf.PI * 2.0f / LevelPoints;
                    var round = new Vector3(Mathf.Cos(angle) * radius, 0.0f, Mathf.Sin(angle) * radius);
                    foreach (float height in new[] { 0.004f, FillHeight })
                    {
                        float y = transform.TransformPoint((round + Vector3.up * height) * scale).y;
                        lowest = Mathf.Min(lowest, y);
                        highest = Mathf.Max(highest, y);
                    }
                }
                return Left <= 0.0f ? float.NegativeInfinity : Mathf.Lerp(lowest, highest, Left);
            }
        }

        private void ShowLevel()
        {
            if (Glass == null || Glass.Length == 0)
            {
                return;
            }
            _block ??= new MaterialPropertyBlock();
            float level = Level;
            Vector3 middle = Middle;
            Vector2 lean = _slosh.Slope;
            foreach (Renderer glass in Glass)
            {
                if (glass == null)
                {
                    continue;
                }
                glass.GetPropertyBlock(_block);
                _block.SetFloat(LevelId, float.IsNegativeInfinity(level) ? -1.0e6f : level);
                _block.SetVector(TiltId, new Vector4(lean.x, lean.y, middle.x, middle.z));
                _block.SetColor(ColourId, Liquid);
                glass.SetPropertyBlock(_block);
            }
        }
    }
}
