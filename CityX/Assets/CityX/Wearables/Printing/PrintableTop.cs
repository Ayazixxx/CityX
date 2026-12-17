using CityX.Character;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A TOP A DESIGN CAN BE PRESSED ON at the heat press (docs/HEAT_PRESS.md): the T-Shirts and the Hoodies. Its front and back lie on its
    /// texture as seen straight from that side (ShirtPrintLayout.FrontPiece and BackPiece), where the builder measured them
    /// (<see cref="FrontMiddleUv"/>, <see cref="BackMiddleUv"/>, <see cref="UvPerMetre"/>). It carries a pressed design by id in its instance
    /// data and is drawn with the design over its own cloth (<see cref="PrintedShirt"/>), worn, on another player's copy, and lying on the
    /// ground. A design this machine does not have yet is fetched (DesignLibrary) and shows when it arrives.
    /// </summary>
    public abstract class PrintableTop : SkinnedGarment, IPrintable
    {
        [SerializeField] private string _itemId;

        [Tooltip("Where the middle of the chest lies on the texture (ShirtPrintBaker.FitSide), for a pressed design.")]
        public Vector2 FrontMiddleUv;

        [Tooltip("Where the middle of the back lies on the texture.")]
        public Vector2 BackMiddleUv;

        [Tooltip("How far one metre along the cloth goes on the texture.")]
        public float UvPerMetre;

        /// <summary>The item a top of this kind is when its builder has not said which.</summary>
        protected abstract string DefaultItemId { get; }

        public override string ItemId => string.IsNullOrEmpty(_itemId) ? DefaultItemId : _itemId;

        /// <summary>Makes this top the given item (each colour's or print's builder).</summary>
        public void SetItemId(string itemId) => _itemId = itemId;

        public string DesignId { get; private set; } = string.Empty;

        /// <summary>Whether the design on it is drawn (false while it is being fetched).</summary>
        public bool ShowsDesign => _printed != null;

        private Material _printed;

        protected override Material WornMaterial => _printed != null ? _printed : GarmentMaterial;

        protected override void TakeInstanceData(ItemInstanceData data) => ShowDesign(data.DesignId);

        public override ItemInstanceData GetInstanceData() =>
            DesignId.Length > 0 ? new ItemInstanceData { DesignId = DesignId } : ItemInstanceData.None;

        public void ShowDesign(string designId)
        {
            designId = designId ?? string.Empty;
            if (designId == DesignId)
            {
                return;
            }
            DesignId = designId;
            _printed = null;
            Redraw();
            if (designId.Length == 0)
            {
                return;
            }
            DesignLibrary.Get(designId, blob =>
            {
                if (this == null || DesignId != designId)
                {
                    return;   // taken off, or another design since
                }
                if (!CityX.Core.HiddenPictures.Has(CityX.Core.HiddenPictures.Shirt(designId)))
                {
                    _printed = PrintedShirt.MaterialFor(this, designId, blob);
                    Redraw();
                }
            });
        }

        private void OnEnable()
        {
            CityX.Core.HiddenPictures.Changed += HideIfReported;
        }

        private void OnDisable()
        {
            CityX.Core.HiddenPictures.Changed -= HideIfReported;
        }

        /// <summary>A design this player reported shows as plain cloth on their screen (docs/REPORTS.md).</summary>
        private void HideIfReported()
        {
            if (_printed != null && CityX.Core.HiddenPictures.Has(CityX.Core.HiddenPictures.Shirt(DesignId)))
            {
                _printed = null;
                Redraw();
            }
        }

        /// <summary>The worn skin, and the top lying on the ground, in the material it should have now.</summary>
        private void Redraw()
        {
            ShowWorn(GarmentMesh, WornMaterial);
            if (GroundPreview == null)
            {
                return;
            }
            foreach (Renderer renderer in GroundPreview.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterial = WornMaterial;
            }
        }
    }
}
