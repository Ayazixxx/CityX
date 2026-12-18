using System.Collections.Generic;
using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>Something worn that draws the body's skin in its own way (cut where clothes hide it, a stub under a cloak) and keeps the whole one by.</summary>
    public interface IKeepsWholeSkin
    {
        /// <summary>The whole skin it keeps; null while it keeps none (it is not worn).</summary>
        Mesh WholeSkin { get; }

        /// <summary>The body's whole skin has just become <paramref name="whole"/>, and the renderer draws it: kept, and drawn this thing's way again.</summary>
        void SkinBecame(Mesh whole);
    }

    /// <summary>
    /// A body shown as its species (owner, 2026-12-15: "make the species select in the creator with the lizard people, humans, and plastivores"):
    /// a human is the body as it is built, a Plastivore the same one starved to its bones, a lizard person the same one with pointed
    /// fingertips, scales under its paint and a tail, a robot metal shells and joints round the same one drawn in to a thin core, a cyclops bare
    /// slimy meat with an eyeball for a head (EyeBall), a Cactarian a ribbed cactus with spines all over it (HeadSpines has its head's), a Phantom the same one
    /// with a tail of wisps for legs, a Beast the same one in a coat of fur (HeadSpines has its head's). Put on whatever
    /// shows a character: the one played, another player's copy, the belt's figures, the creator's. Sits on the skin, which every one of those has.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeciesBody : MonoBehaviour
    {
        public const string ScalesKeyword = "_CITYX_SCALES";
        public const string ScalesProperty = "_ScalesMap";

        /// <summary>A Phantom's tail is drawn by the body's own shader, parted into tongues that are waved, thinning away to nothing (CityXWisp.hlsl).</summary>
        public const string WispKeyword = "_CITYX_WISP";
        private const string CutKeyword = "_ALPHATEST_ON";

        private const string LizardResource = "Species/LizardBody";
        private const string RobotResource = "Species/RobotBody";
        private const string CyclopsResource = "Species/CyclopsBody";
        private const string PlastivoreResource = "Species/PlastivoreBody";
        private const string CactarianResource = "Species/CactarianBody";
        private const string PhantomResource = "Species/PhantomBody";
        private const string BeastResource = "Species/BeastBody";
        private const string CactarianHeadResource = "Species/CactarianHead";
        private const string BeastHeadResource = "Species/BeastHead";
        private const string ScalesResource = "Species/LizardScales";
        private const string FleshResource = "Species/CyclopsFlesh";
        private const string BonesResource = "Species/PlastivoreBones";
        private const string HumanResource = "Species/HumanSkin";
        private const string RibsResource = "Species/CactarianSkin";
        private const string FleeceResource = "Species/BeastSkin";
        private const string WispDepthResource = "Species/PhantomWispDepth";
        private const string TailAnchor = "hips";

        /// <summary>How far round the hips a species' parts can reach, metres: they are never left out for being off the screen while an end is on it.</summary>
        private const float PartsRoom = 2.4f;

        // Serialized, so a body copied as it stands (ReDraw's, a figure's) knows what it is wearing.
        [SerializeField, HideInInspector] private string _species = Species.Human;
        [SerializeField, HideInInspector] private Mesh _built;
        [SerializeField, HideInInspector] private SkinnedMeshRenderer _skin;
        [SerializeField, HideInInspector] private SkinnedMeshRenderer _parts;
        [SerializeField, HideInInspector] private SkinnedMeshRenderer _thinning;

        /// <summary>The skins made for a species, one for each body mesh, shared by every body of it.</summary>
        private static readonly Dictionary<(Mesh Built, string Species), Mesh> Skins = new Dictionary<(Mesh, string), Mesh>();

        /// <summary>The parts' meshes, one for each species that has any.</summary>
        private static readonly Dictionary<string, Mesh> PartMeshes = new Dictionary<string, Mesh>();

        /// <summary>A body has just become another species: what is worn on it that the new one has no place for sees to itself (trousers and shoes on a Phantom).</summary>
        public static event System.Action<GameObject> Became;

        public string Kind => _species;

        /// <summary>The body's mesh as it was built, whatever species it is shown as.</summary>
        public Mesh Built => _built;

        /// <summary>What this species has beyond the skin (a tail, a robot's joints, the veins under a cyclops's eye); null for one that has nothing.</summary>
        public SkinnedMeshRenderer Parts => _parts;

        /// <summary>The parts' whole mesh (what is drawn may be a cut copy, under clothes), and for each of its triangles the one of the skin it lies by.</summary>
        public Mesh WholeParts => _parts != null && PartMeshes.TryGetValue(_species, out Mesh mesh) ? mesh : null;
        public int[] PartsLieBy => _parts != null ? Data.PartsLieBy : System.Array.Empty<int>();

        /// <summary>
        /// The body that what is worn is shaped to (a cape, a pack's straps): <paramref name="whole"/>, the skin itself, but for a robot the body
        /// as it was built, which its shells follow: its skin is only the core inside them.
        /// </summary>
        public static Mesh ShapeOf(SkinnedMeshRenderer skin, Mesh whole)
        {
            return skin != null && skin.TryGetComponent(out SpeciesBody worn) && worn._species == Species.Robot ? worn._built : whole;
        }

        /// <summary>The file of what is different about a species' body; null for a human's.</summary>
        private static string ResourceOf(string species)
        {
            switch (species)
            {
                case Species.Lizard: return LizardResource;
                case Species.Robot: return RobotResource;
                case Species.Cyclops: return CyclopsResource;
                case Species.Plastivore: return PlastivoreResource;
                case Species.Cactarian: return CactarianResource;
                case Species.Phantom: return PhantomResource;
                case Species.Beast: return BeastResource;
                default: return null;
            }
        }

        /// <summary>The picture of what a species has under its paint (CityXScales.hlsl): scales, slimy flesh, the bones showing through, a human's
        /// soft lines of chest, belly and back (SourceArt/HumanSkin), the grooves between a Cactarian's ribs, a Beast's fleece and the lines of its bare belly; null for a robot's bare core and a Phantom.</summary>
        private static Texture2D ScalesOf(string species)
        {
            switch (species)
            {
                case Species.Lizard: return Resources.Load<Texture2D>(ScalesResource);
                case Species.Cyclops: return Resources.Load<Texture2D>(FleshResource);
                case Species.Plastivore: return Resources.Load<Texture2D>(BonesResource);
                case Species.Human: return Resources.Load<Texture2D>(HumanResource);
                case Species.Cactarian: return Resources.Load<Texture2D>(RibsResource);
                case Species.Beast: return Resources.Load<Texture2D>(FleeceResource);
                default: return null;
            }
        }

        private SpeciesBodyData Data => SpeciesBodyData.Load(ResourceOf(_species));

        /// <summary>What <paramref name="body"/> is shown as (human when nothing has said otherwise).</summary>
        public static string Of(GameObject body)
        {
            SpeciesBody worn = On(body);
            return worn != null ? worn._species : Species.Human;
        }

        /// <summary>The species component of <paramref name="body"/>; null on a body that has only ever been human.</summary>
        public static SpeciesBody On(GameObject body)
        {
            SkinnedMeshRenderer skin = body != null ? BodySurface.Skin(body.transform) : null;
            return skin != null ? skin.GetComponent<SpeciesBody>() : null;
        }

        /// <summary>
        /// Shows <paramref name="body"/> as <paramref name="species"/> (human for one nobody knows). Put it on before the paint: parts that
        /// have just grown wear the colours the skin has.
        /// </summary>
        public static void Wear(GameObject body, string species)
        {
            species = Species.OrHuman(species);
            SkinnedMeshRenderer skin = body != null ? BodySurface.Skin(body.transform) : null;
            if (skin == null || skin.sharedMesh == null)
            {
                return;
            }
            SpeciesBody worn = skin.GetComponent<SpeciesBody>();
            if (worn == null)
            {
                if (species == Species.Human)
                {
                    ShowScalesOn(body.transform, species);   // (a body that was never anything else has no need of this component)
                    return;
                }
                worn = skin.gameObject.AddComponent<SpeciesBody>();
                worn._skin = skin;
            }
            worn.Become(species, body.transform);
        }

        private void Become(string species, Transform body)
        {
            if (species == _species)
            {
                return;
            }
            var keepers = Keepers(body);
            if (_built == null)
            {
                IKeepsWholeSkin keeper = keepers.Find(k => k.WholeSkin != null);
                _built = keeper != null ? keeper.WholeSkin : _skin.sharedMesh;
            }
            string resource = ResourceOf(species);
            if (resource != null && (SpeciesBodyData.Load(resource) == null || !SpeciesBodyData.Load(resource).Fits(_built)))
            {
                Debug.LogError($"CityX: {resource} was made for another build of the body (its folder in SourceArt says how it is made again).");
                species = Species.Human;
            }
            _species = species;
            if (body.TryGetComponent(out PlayerVitals vitals))
            {
                vitals.BecameSpecies(species);
            }
            if (body.TryGetComponent(out TailShield shield))
            {
                shield.BecameSpecies(species);
            }

            LoseParts();
            ShowScalesOn(body, species);
            if (species != Species.Human && Data.HasParts)
            {
                GrowParts();
            }
            EyeBall.Wear(body, species == Species.Cyclops, _parts);
            HeadSpines.Wear(body, species == Species.Cactarian ? CactarianHeadResource : species == Species.Beast ? BeastHeadResource : null, lined: species == Species.Beast);

            // The skin last: whatever is worn hides of the parts what it hides of the skin, once both are there.
            Mesh whole = SkinOf(species);
            _skin.sharedMesh = whole;
            foreach (IKeepsWholeSkin keeper in keepers)
            {
                if (keeper.WholeSkin != null)
                {
                    keeper.SkinBecame(whole);
                }
            }
            Became?.Invoke(body.gameObject);
        }

        /// <summary>Everything worn that keeps the whole skin by, what sits on the skin itself first: the others drew over what that left.</summary>
        private List<IKeepsWholeSkin> Keepers(Transform body)
        {
            var keepers = new List<IKeepsWholeSkin>(_skin.GetComponents<IKeepsWholeSkin>());
            foreach (IKeepsWholeSkin keeper in body.GetComponentsInChildren<IKeepsWholeSkin>(true))
            {
                if (!keepers.Contains(keeper))
                {
                    keepers.Add(keeper);
                }
            }
            return keepers;
        }

        private Mesh SkinOf(string species)
        {
            if (species == Species.Human)
            {
                return _built;
            }
            if (!Skins.TryGetValue((_built, species), out Mesh skin) || skin == null)
            {
                Skins[(_built, species)] = skin = Data.BodyFrom(_built);
            }
            return skin;
        }

        private static void ShowScalesOn(Transform body, string species)
        {
            foreach (Renderer surface in BodySurface.Renderers(body))
            {
                if (surface.sharedMaterial != null && !ShowsScales(surface.sharedMaterial, species))   // (an enemy's own skin is made with them, and stays the one all of its kind share)
                {
                    ShowScales(surface.material, species);
                }
            }
        }

        private static bool ShowsScales(Material material, string species)
        {
            Texture2D picture = ScalesOf(species);
            return material.IsKeywordEnabled(ScalesKeyword) == (picture != null) && (picture == null || material.GetTexture(ScalesProperty) == picture);
        }

        /// <summary>Gives a body's material what the species has under its paint, or takes away what another had.</summary>
        public static void ShowScales(Material material, string species)
        {
            Texture2D picture = ScalesOf(species);
            if (picture != null)
            {
                material.SetTexture(ScalesProperty, picture);
                material.EnableKeyword(ScalesKeyword);
            }
            else
            {
                material.DisableKeyword(ScalesKeyword);
            }
        }

        private void GrowParts()
        {
            SpeciesBodyData data = Data;
            Transform[] bodyBones = _skin.bones;
            Matrix4x4[] bodyBinds = _built.bindposes;
            int own = data.TailBones;
            var bones = new Transform[data.BodyBones.Length + own];
            var binds = new Matrix4x4[bones.Length];
            Transform anchor = null;
            Matrix4x4 anchorBind = Matrix4x4.identity;
            for (int i = 0; i < data.BodyBones.Length; i++)
            {
                int at = System.Array.FindIndex(bodyBones, b => b != null && b.name == data.BodyBones[i]);
                if (at < 0)
                {
                    return;   // a skeleton that is not the body's
                }
                bones[i] = bodyBones[at];
                binds[i] = bodyBinds[at];
                if (bodyBones[at].name == TailAnchor)
                {
                    anchor = bodyBones[at];
                    anchorBind = bodyBinds[at];
                }
            }
            if (anchor == null)
            {
                return;
            }

            var joints = new Vector3[own];
            System.Array.Copy(data.TailJoints, joints, own);
            Vector3[] local = HangingChain.LocalPositions(data.TailJoints, anchorBind);
            Transform parent = anchor;
            for (int k = 0; k < own; k++)
            {
                var bone = new GameObject($"TailBone{k + 1}").transform;
                bone.SetParent(parent, false);
                bone.localPosition = local[k];
                bones[data.BodyBones.Length + k] = parent = bone;
            }
            HangingChain.Bindposes(joints, anchorBind).CopyTo(binds, data.BodyBones.Length);
            if (!PartMeshes.TryGetValue(_species, out Mesh mesh) || mesh == null)
            {
                PartMeshes[_species] = mesh = data.Parts(binds);
            }

            var holder = new GameObject(BodySurface.PartsName) { layer = _skin.gameObject.layer };
            holder.transform.SetParent(_skin.transform.parent, false);
            _parts = holder.AddComponent<SkinnedMeshRenderer>();
            _parts.sharedMesh = mesh;
            _parts.bones = bones;
            _parts.rootBone = anchor;
            _parts.localBounds = new Bounds(Vector3.zero, Vector3.one * (2.0f * PartsRoom));
            _parts.quality = _skin.quality;
            _parts.shadowCastingMode = _skin.shadowCastingMode;
            _parts.renderingLayerMask = _skin.renderingLayerMask;
            _parts.sharedMaterial = _skin.sharedMaterial;   // the skin's own, scales and paint and all, until it is next painted
            if (_species == Species.Cyclops || _species == Species.Cactarian)
            {
                DrawNoLinesOn(_parts.material);
            }
            if (_species == Species.Phantom)
            {
                DrawAsWisps(_parts.material, thinning: false);
                _thinning = Instantiate(_parts, holder.transform.parent);   // (its mesh, bones and paint; made before anything else is put on the holder)
                _thinning.name = BodySurface.ThinningName;
                _thinning.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Material seenThrough = _thinning.material;
                DrawAsWisps(seenThrough, thinning: true);
                // (The paint goes on a renderer's first material; the second marks the tail's depth before that one draws: CityXWispDepth.)
                _thinning.sharedMaterials = new[] { seenThrough, Resources.Load<Material>(WispDepthResource) };
            }

            if (own == 0)
            {
                return;
            }
            var chain = new Transform[own];
            System.Array.Copy(bones, data.BodyBones.Length, chain, 0, own);
            holder.AddComponent<TailSway>().Hang(anchor, chain, local[own], anchorBind);
            if (_species == Species.Phantom)
            {
                // Mist comes off the tail about where its tongues are thinnest: two thirds of the way down its bones.
                TailMist.Hang(chain[own * 2 / 3], Vector3.zero, _parts);
            }
        }

        /// <summary>The game's black lines are drawn from a picture of how far off everything is and which way it faces (CityXOutline): left out of
        /// it, a thing is drawn without any. A cyclops's veins and a Cactarian's spines are finer than two lines, so with them they were all black. (A Beast's
        /// locks keep theirs: each faces the way the skin under it does, so there is no fold between two for a line, only the coat's ragged outline.)</summary>
        internal static void DrawNoLinesOn(Material material)
        {
            material.SetShaderPassEnabled("DepthNormals", false);
            material.SetShaderPassEnabled("DepthOnly", false);
        }

        /// <summary>
        /// The body's material as a Phantom's tail wears it (CityXWisp.hlsl): parted into tongues that are waved, and thinning away to nothing.
        /// Two draw the one mesh. The solid one draws what is still whole, among the solid things, under the game's black lines, which it has
        /// run on down the tail and thin away with it; the cut is that, and its shadow's. The <paramref name="thinning"/> one draws the rest
        /// with the see-through things, after the lines, both sides of it.
        /// </summary>
        public static void DrawAsWisps(Material material, bool thinning)
        {
            material.EnableKeyword(WispKeyword);
            if (!thinning)
            {
                material.EnableKeyword(CutKeyword);
                material.SetShaderPassEnabled("DepthOnly", false);   // (where only depth is asked for, a tail that is half not there is better left out)
                return;
            }
            SeeThroughMaterial.Apply(material, additive: false);
            material.SetOverrideTag("RenderType", "Transparent");
            DrawNoLinesOn(material);
        }

        private void LoseParts()
        {
            if (_parts == null)
            {
                return;
            }
            if (_parts.TryGetComponent(out TailSway tail) && tail.Root != null)
            {
                Remove(tail.Root.gameObject);
            }
            Remove(_parts.gameObject);
            _parts = null;
            if (_thinning != null)
            {
                Remove(_thinning.gameObject);
                _thinning = null;
            }
        }

        /// <summary>
        /// Takes away something a species or a face put on the body. Destroy waits for the end of the frame: renamed, nothing that looks for it
        /// by its name before then finds it (what paints the body, what clears a Cactarian's spines from under a face).
        /// </summary>
        internal static void Remove(GameObject gone)
        {
            gone.name += " (gone)";
            if (Application.isPlaying)
            {
                Destroy(gone);
            }
            else
            {
                DestroyImmediate(gone);
            }
        }
    }
}
