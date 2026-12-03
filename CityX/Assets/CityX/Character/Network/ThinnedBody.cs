using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Character
{
    /// <summary>How much of a body's shadow is drawn.</summary>
    public enum ShadowShare
    {
        Whole,

        /// <summary>The body, its clothes and what it holds; not the small pieces (hair, a beard, shoes), each a draw of its own in every cascade.</summary>
        BigPieces,

        None,
    }

    /// <summary>
    /// A body drawn and posed less than in full, and given back what was taken off it: another player's copy in a crowd (CrowdDetail), an enemy
    /// far off or out of sight (NpcDetail). Its pieces' shadows; the last-frame shape its skinned meshes keep for motion vectors, which nothing in
    /// the game draws with (the cameras smooth edges with SMAA, the motion blur is at nothing) and which doubled the bending of every body
    /// (measured: 3.9 ms a frame for 50); and every part of it that does less further down the tiers (<see cref="ICrowdDetailed"/>).
    /// </summary>
    public sealed class ThinnedBody
    {
        /// <summary>How often a body's renderers are gathered again (clothes and things held come and go), seconds.</summary>
        private const float RegatherEvery = 1.0f;

        /// <summary>A piece whose box is at least this far from middle to corner, metres, is a big one.</summary>
        private const float BigPiece = 0.35f;

        /// <summary>
        /// Not bent while unseen, a skinned mesh is taken to fill a box this far from its root bone each way, metres: no pose reaches out of it, so
        /// nothing of the body is left out as it comes on the screen.
        /// </summary>
        private const float RoomyMetres = 3.0f;

        private readonly GameObject _body;
        private float _gatheredAt = float.NegativeInfinity;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly Dictionary<Renderer, ShadowCastingMode> _shadowsWere = new Dictionary<Renderer, ShadowCastingMode>();
        private readonly List<Renderer> _gone = new List<Renderer>();
        private readonly List<SkinnedMeshRenderer> _bending = new List<SkinnedMeshRenderer>();
        private readonly HashSet<SkinnedMeshRenderer> _notBent = new HashSet<SkinnedMeshRenderer>();
        private readonly List<ICrowdDetailed> _parts = new List<ICrowdDetailed>();

        public ThinnedBody(GameObject body)
        {
            _body = body;
        }

        /// <summary>Whether it is time to gather its pieces again, though nothing about it has changed.</summary>
        public bool IsDue => Time.time - _gatheredAt >= RegatherEvery;

        /// <summary>
        /// The body at <paramref name="tier"/> with <paramref name="shadows"/> of its shadow. <paramref name="bentUnseen"/> false: its skinned
        /// meshes are not bent while it is off the screen (they are, as a rule, so that a limb flung out of a mesh's own box is never left out).
        /// </summary>
        public void Show(CrowdTier tier, ShadowShare shadows, bool bentUnseen = true, bool motionVectors = false)
        {
            _gatheredAt = Time.time;
            _renderers.Clear();
            _body.GetComponentsInChildren(_renderers);
            foreach (Renderer r in _renderers)
            {
                if (shadows == ShadowShare.Whole || (shadows == ShadowShare.BigPieces && IsBig(r)))
                {
                    if (_shadowsWere.TryGetValue(r, out ShadowCastingMode was) && r.shadowCastingMode == ShadowCastingMode.Off)
                    {
                        r.shadowCastingMode = was;
                    }
                    _shadowsWere.Remove(r);
                }
                else if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    _shadowsWere[r] = r.shadowCastingMode;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            ForgetTheGone();
            _bending.Clear();
            _body.GetComponentsInChildren(true, _bending);
            foreach (SkinnedMeshRenderer skinned in _bending)
            {
                skinned.skinnedMotionVectors = motionVectors;
                BendUnseen(skinned, bentUnseen || tier != CrowdTier.Unseen);
            }
            _parts.Clear();
            _body.GetComponentsInChildren(true, _parts);
            foreach (ICrowdDetailed part in _parts)
            {
                part.ShowAt(tier);
            }
        }

        private static bool IsBig(Renderer piece) => piece is SkinnedMeshRenderer || piece.bounds.extents.magnitude >= BigPiece;

        private static readonly System.Predicate<SkinnedMeshRenderer> IsGone = skinned => skinned == null;

        /// <summary>Those destroyed since (a piece of clothing taken off), forgotten.</summary>
        private void ForgetTheGone()
        {
            _notBent.RemoveWhere(IsGone);
            if (_shadowsWere.Count == 0)
            {
                return;
            }
            _gone.Clear();
            foreach (Renderer r in _shadowsWere.Keys)
            {
                if (r == null) _gone.Add(r);
            }
            foreach (Renderer r in _gone) _shadowsWere.Remove(r);
        }

        private void BendUnseen(SkinnedMeshRenderer skinned, bool bends)
        {
            if (bends)
            {
                if (_notBent.Remove(skinned))
                {
                    skinned.updateWhenOffscreen = true;   // (and its box is worked out from its bones again)
                }
            }
            else if (skinned.updateWhenOffscreen && _notBent.Add(skinned))
            {
                skinned.updateWhenOffscreen = false;
                Transform root = skinned.rootBone != null ? skinned.rootBone : skinned.transform;
                skinned.localBounds = new Bounds(Vector3.zero, Vector3.one * (2.0f * RoomyMetres / Mathf.Max(0.01f, root.lossyScale.x)));
            }
        }
    }
}
