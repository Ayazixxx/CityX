using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Character
{
    /// <summary>
    /// Whom this machine's player sees through walls just now, as a red outline (the cyclops's <see cref="GlowingEyeAbility"/>; drawn by View's
    /// SeenThroughWallsFeature). Only on their own screen: nobody else is shown or told it.
    /// </summary>
    public static class SeenThroughWalls
    {
        /// <summary>One thing drawn of somebody, of how many parts.</summary>
        public readonly struct Piece
        {
            public readonly Renderer Renderer;
            public readonly int Parts;

            public Piece(Renderer renderer, int parts)
            {
                Renderer = renderer;
                Parts = parts;
            }
        }

        /// <summary>How long the outlines take to come and to go, seconds.</summary>
        private const float FadeSeconds = 0.35f;

        public static readonly List<Piece> Pieces = new List<Piece>();

        /// <summary>The body of whoever sees them, which hides the outlines behind it.</summary>
        public static readonly List<Piece> Own = new List<Piece>();

        private static readonly List<Renderer> Found = new List<Renderer>();

        private static readonly List<Material> Worn = new List<Material>();

        private static bool _on;

        /// <summary>When it was last turned on or off, and how strong it was then.</summary>
        private static float _since, _from;

        /// <summary>How strongly they show, 0 (not at all) to 1.</summary>
        public static float Strength => Mathf.MoveTowards(_from, _on ? 1.0f : 0.0f, (Time.time - _since) / FadeSeconds);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Pieces.Clear();
            Own.Clear();
            (_on, _since, _from) = (false, 0.0f, 0.0f);
        }

        public static void Show(bool on)
        {
            if (on != _on)
            {
                (_from, _since, _on) = (Strength, Time.time, on);
            }
        }

        /// <summary>Finds everybody alive within <paramref name="metres"/> of <paramref name="eye"/>, whose own body is left out: players, enemies, whoever walks the street.</summary>
        public static void LookFrom(Transform eye, float metres)
        {
            Pieces.Clear();
            Own.Clear();
            Add(eye, Own);
            AddAll<PlayerVitals>(eye, metres);
            AddAll<Civilian>(eye, metres);
            AddAll<UniqueNpc>(eye, metres);
            AddAll<Wraith>(eye, metres);
            AddAll<CrimsonClaw>(eye, metres);
        }

        private static void AddAll<T>(Transform eye, float metres) where T : Component
        {
            foreach (T body in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                bool dead = body is PlayerVitals vitals ? vitals.IsDead : body is IDamageable target && !target.IsAlive;
                if (!dead && body.transform != eye && (body.transform.position - eye.position).sqrMagnitude <= metres * metres)
                {
                    Add(body, Pieces);
                }
            }
        }

        /// <summary>
        /// All that is drawn of <paramref name="body"/>, with what it wears and holds, put in <paramref name="pieces"/>. What is see-through is light and smoke round it and is left out, but
        /// for a body that is see-through itself (a Phantom, somebody camouflaged).
        /// </summary>
        private static void Add(Component body, List<Piece> pieces)
        {
            int before = pieces.Count;
            body.GetComponentsInChildren(false, Found);
            Add(pieces, false);
            if (pieces.Count == before)
            {
                Add(pieces, true);
            }
            Found.Clear();
        }

        private static void Add(List<Piece> pieces, bool seeThrough)
        {
            foreach (Renderer renderer in Found)
            {
                if (!renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
                {
                    continue;
                }
                renderer.GetSharedMaterials(Worn);
                if (Worn.Count > 0 && Worn[0] != null && Worn[0].renderQueue >= (int)RenderQueue.Transparent == seeThrough)
                {
                    pieces.Add(new Piece(renderer, Worn.Count));
                }
            }
            Worn.Clear();
        }
    }
}
