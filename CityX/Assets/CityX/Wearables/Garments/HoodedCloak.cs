using System.Collections.Generic;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// A full-length hooded robe, and the first Unity wearable that is a
    /// single continuous skinned drape rather than a set of rigid pieces.
    /// Ported from wearables/hooded_cloak.gd. Covers the whole body in one
    /// mesh, so there is no rigid-piece seam to hide.
    ///
    /// HIDES THE BODY UNDERNEATH but for its hands, its feet and a collar under the chin -- exactly what shows anyway -- the way the Godot
    /// original's set_body_stubs_only(true) does. That class's own comment names why this is not optional for a full-coverage garment: "rigid
    /// cloth over a mesh that moves on its own will always let a limb through somewhere, and no amount of fitting fixes that." What is left is
    /// told by the copy FusedBodyBuilder.BuildStub bakes, and hidden as any garment hides skin (WornBodyCover), so it holds for every species.
    /// </summary>
    public sealed class HoodedCloak : SkinnedGarment
    {
        public override string ItemId => ItemRegistry.HoodedCloak;

        [Tooltip("Baked by FusedBodyBuilder -- hands, feet and a chest collar only: what of the body the cloak leaves showing. Set by SkinnedGarmentBuilder.BuildCloak.")]
        public Mesh BodyStubMesh;

        /// <summary>
        /// hooded_cloak.gd's own SLEEVE_ARM_ROTATION_DEGREES.Z -- a pure
        /// spread, arrived at there by tuning it live against the real mesh
        /// and pasted in once it looked right, not derived from anything
        /// measurable here. THE PIECE THIS PORT WAS MISSING ENTIRELY: the
        /// sleeve mesh is baked (build_cloak.py) against the character's
        /// rest pose, but hooded_cloak.gd never LEAVES the arms at rest
        /// while worn -- character.gd's own set_worn_arm_pose() folds this
        /// spread into the body's skin for as long as the cloak stays on,
        /// which is what actually opens the sleeve tube enough for the real,
        /// animated arm to move through it without visibly poking through
        /// the cloth or crumpling the tube's own geometry against a limb
        /// sitting closer to the body than the sleeve was authored for.
        /// Without it, the arms swing at their normal, tighter locomotion
        /// angles while the sleeves stay shaped for a wider stance -- which
        /// is exactly what "sleeves are fucked up" looks like.
        /// </summary>
        private const float SleeveArmSpreadDegrees = 15.0f;

        /// <summary>The shoulders, on the body as it is modelled (arms down): how high they start, above the elbows, and how far out from the neck, metres.</summary>
        private const float ShouldersAbove = 1.5f;
        private const float ShouldersOutside = 0.2f;

        private SkinnedMeshRenderer _bodySkin;
        private byte[] _hidden;
        private int _hiddenTriangles;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;
        private Animator _animator;
        private Quaternion _leftUpperArmBase = Quaternion.identity;
        private Quaternion _rightUpperArmBase = Quaternion.identity;
        private GrappleSwing _swing;
        private bool _hiddenForSwing;

        /// <summary>The masks made from the stubs, one for each body they were baked from.</summary>
        private static readonly Dictionary<(Mesh Body, Mesh Stub), byte[]> Masks = new Dictionary<(Mesh, Mesh), byte[]>();

        protected override void OnEquipped(GameObject player)
        {
            _bodySkin = BodySurface.Skin(player.transform);
            if (_bodySkin != null && BodyStubMesh != null)
            {
                // The stub is of the body as built; a species' skin has the same triangles in the same order.
                SpeciesBody species = _bodySkin.GetComponent<SpeciesBody>();
                Mesh built = species != null && species.Built != null ? species.Built : WornBodyCover.Whole(_bodySkin);
                if (!Masks.TryGetValue((built, BodyStubMesh), out _hidden))
                {
                    Masks[(built, BodyStubMesh)] = _hidden = HiddenOf(built);
                }
                _hiddenTriangles = (int)(built.GetIndexCount(0) / 3);
                WornBodyCover.Hide(_bodySkin, this, _hidden, _hiddenTriangles);
            }

            _animator = player.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            _swing = player.GetComponent<GrappleSwing>();
        }

        /// <summary>
        /// All of <paramref name="built"/> but its stub, and of that not the shoulders either: the stub keeps their ends with the collar, and they
        /// came through beside the hood when the arms hung down.
        /// </summary>
        private byte[] HiddenOf(Mesh built)
        {
            byte[] hidden = BodyCover.AllBut(built, BodyStubMesh);
            BodyCover.HideWhere(hidden, built, middle => middle.y > ShouldersAbove && Mathf.Abs(middle.x) > ShouldersOutside);
            return hidden;
        }

        /// <summary>
        /// Re-applied every frame in LateUpdate, AFTER the Animator's own
        /// evaluation for that frame (Unity runs Animator updates between
        /// Update and LateUpdate) -- PistolWeapon.UpdateHeldPose's own
        /// comment covers the same reasoning for the same reason: a
        /// MonoBehaviour cannot set a bone's rotation once at equip time and
        /// have it stick, because the very next Animator update overwrites
        /// it with whatever the current locomotion clip says.
        ///
        /// SKIPPED ENTIRELY WHILE A GRAPPLE SWING OWNS THE ARM -- see
        /// UpdateSwingHiding's own doc comment for why the cloak has nothing
        /// to show during a swing at all, let alone a 15 degree spread on
        /// top of whatever GrappleSwing's own reach pose just set.
        /// </summary>
        private void LateUpdate()
        {
            UpdateSwingHiding();
            if (_swing == null || !_swing.IsActive)
            {
                ApplySleeveArmSpread();
            }
        }

        /// <summary>
        /// PUBLIC FOR THE SAME REASON ApplySleeveArmSpread IS -- LateUpdate
        /// never runs outside Play Mode, and GrapplingHookBuilder's own
        /// CaptureSwingWithCloak (an EditMode batch render) needs to drive
        /// this by hand to actually show whether the hide-while-swinging fix
        /// works, the same gap that let the sleeve-crumple bug this exists
        /// to fix go unnoticed in the first place.
        ///
        /// THE SLEEVE MESH CANNOT FOLLOW A GRAPPLE SWING'S OWN REACH POSE --
        /// confirmed directly by rendering one (GrapplingHookBuilder's own
        /// CaptureSwingWithCloak): baked and weighted against ordinary
        /// locomotion's narrow arm range (plus this file's own fixed 15
        /// degree spread), the tube crumples into a flat, wing-shaped mess
        /// at the shoulder when the arm reaches GrappleSwing's own ~150
        /// degrees for the rope -- a real bug report ("the body stays still
        /// and starts stretching") that survived a full audit of the
        /// swing's own pose code because the bug was never in the body at
        /// all. No amount of re-weighting fixes a rigid cone stretched that
        /// far without real cloth simulation, so this hides the cloak's own
        /// worn skin for the swing's duration instead, and shows the body
        /// it hid, as OnUnequipped does,
        /// just triggered by the swing starting or ending rather than by
        /// the garment itself going on or off.
        /// </summary>
        public void UpdateSwingHiding()
        {
            bool swinging = _swing != null && _swing.IsActive;
            if (swinging == _hiddenForSwing)
            {
                return;
            }
            _hiddenForSwing = swinging;

            SetSkinVisible(!swinging);
            if (_hidden != null)
            {
                if (swinging)
                {
                    WornBodyCover.Show(_bodySkin, this);
                }
                else
                {
                    WornBodyCover.Hide(_bodySkin, this, _hidden, _hiddenTriangles);
                }
            }
        }

        /// <summary>
        /// PUBLIC BECAUSE LATEUPDATE IS NOT AVAILABLE OUTSIDE PLAY MODE --
        /// same reasoning PlayerLocomotion.Bind's own doc comment gives:
        /// SkinnedGarmentBuilder's capture tool equips a cloak in the editor,
        /// never entering play mode, so nothing would ever call LateUpdate
        /// and this correction would silently never run there, which is
        /// exactly the gap that let a rigging bug like this one go
        /// unnoticed. Signs are opposite between the two arms -- matching
        /// PistolBuilder's own PoseArmsDown, which needs +78/-78 for the two
        /// sides to hang symmetrically down from a T-pose, so a spread in
        /// the opposite direction along that same axis needs the opposite
        /// pair of signs too.
        ///
        /// COMPOSES OFF A BASE RE-CAPTURED ONLY WHILE THE ANIMATOR IS LIVE,
        /// not off the bone's own current value -- see
        /// PlayerLocomotion.ApplyCastingPose's own doc comment for the full
        /// mechanism, since this used to be the exact same bug: multiplying
        /// the spread onto arm.localRotation every frame is only safe
        /// because the Animator overwrites this same bone with the clean
        /// clip pose earlier in the very same frame, every frame, while it
        /// is enabled. Bug report: wearing the cloak while opening
        /// the dev console (which disables the Animator the same way
        /// Ragdoll.Activate and GrappleSwing.Attach already do, for its own
        /// unrelated reason -- see DevConsoleView.Open's own comment) left
        /// the arms compounding this spread every frame with nothing to
        /// reset them, spinning them away until the console closed and
        /// re-enabled the Animator -- "stretched out for a sec... until I
        /// left console," with no grapple and no fireball cast involved at
        /// all.
        /// </summary>
        public void ApplySleeveArmSpread()
        {
            bool animatorLive = _animator != null && _animator.enabled;
            if (_leftUpperArm != null)
            {
                if (animatorLive)
                {
                    _leftUpperArmBase = _leftUpperArm.localRotation;
                }
                _leftUpperArm.localRotation = _leftUpperArmBase * Quaternion.Euler(0.0f, 0.0f, -SleeveArmSpreadDegrees);
            }
            if (_rightUpperArm != null)
            {
                if (animatorLive)
                {
                    _rightUpperArmBase = _rightUpperArm.localRotation;
                }
                _rightUpperArm.localRotation = _rightUpperArmBase * Quaternion.Euler(0.0f, 0.0f, SleeveArmSpreadDegrees);
            }
        }

        protected override void OnUnequipped()
        {
            WornBodyCover.Show(_bodySkin, this);
            _bodySkin = null;
            _hidden = null;
            // Stops LateUpdate from applying one more frame of spread after
            // unequip has already started -- clear_worn_top()'s own
            // "restores the normal stance" from the Godot original.
            _leftUpperArm = null;
            _rightUpperArm = null;
            _animator = null;
            _swing = null;
            _hiddenForSwing = false;
        }
    }
}
