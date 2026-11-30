using CityX.Weapons;
using CityX.Wearables;
using UnityEditor;
using UnityEngine;

namespace CityX.WeaponsEditor
{
    /// <summary>
    /// Builds the jetpack prefab (docs/JETPACK_MODEL.md): the owner's twin rocket pack (owner, 2026-11-30, Meshy's "Twin Rocket Pack"), its bracket
    /// with the gate turned away from the wearer; a flame under each nozzle; the engine and wind loops; and its two brown shoulder straps, made on
    /// the body it is worn on (BackStraps).
    /// </summary>
    public static class JetpackBuilder
    {
        private const string PrefabPath = "Assets/CityX/Weapons/Jetpack.prefab";

        /// <summary>
        /// WAV, not the original MP3 -- Bug report: "the jetpack
        /// has been sounding choppy for awhile." The original
        /// jetpack_thrust_loop.mp3 (0.86s) had no seamless loop point at
        /// all -- MP3 encoding also pads real, measured leading silence
        /// (LAME encoder delay, confirmed directly building the wind loop
        /// -- see WindClipPath's own doc comment), which on a clip this
        /// short repeats often enough for the resulting click/gap to read
        /// as constant "chugging" rather than a rare, easy-to-miss pop.
        /// Rebuilt with the exact same sample-aligned self-crossfade
        /// technique as the wind loop and re-exported as WAV -- no codec
        /// framing delay, so the loop point stays exactly what it was built
        /// to be. The old .mp3 is gone; nothing else in the project
        /// referenced it directly by path except this constant.
        /// </summary>
        private const string ThrustClipPath = "Assets/CityX/Weapons/Audio/jetpack_thrust_loop.wav";

        /// <summary>
        /// WAV, not MP3 -- see Jetpack.WindAudio's own doc comment for why:
        /// this clip was built as a seamless loop with an exact crossfade
        /// at the splice point, and MP3 encoding pads a real, measured gap
        /// of silence at the start of the file that would reintroduce a
        /// click on every loop.
        /// </summary>
        private const string WindClipPath = "Assets/CityX/Weapons/Audio/jetpack_wind_loop.wav";

        /// <summary>The model, made by SourceArt/Jetpack/jetpack_build.py from Meshy's "Twin Rocket Pack": its middle at the origin, up +Y, the side on the
        /// wearer's back +Z, in three parts of one colour each.</summary>
        public const string SourcePath = "Assets/CityX/Weapons/Jetpack/Jetpack.glb";
        private const string Folder = "Assets/CityX/Weapons/Jetpack";

        public static readonly string[] Parts = { "Shell", "Cones", "Rings" };

        public static readonly Color Steel = new Color(0.74f, 0.75f, 0.78f);
        public static readonly Color Red = new Color(0.80f, 0.06f, 0.05f);
        public static readonly Color Dark = new Color(0.08f, 0.08f, 0.09f);

        /// <summary>The straps' leather: the brown of the owner's picture.</summary>
        public static readonly Color Leather = new Color(0.40f, 0.25f, 0.14f);

        /// <summary>Where the right strap goes into the right tank, in the pack's frame: high on its inner side, and low on its outer side.</summary>
        public static readonly Vector3 StrapTopEnd = new Vector3(0.18f, 0.21f, 0.0f);
        public static readonly Vector3 StrapBottomEnd = new Vector3(0.23f, -0.25f, 0.0f);

        /// <summary>
        /// The pack is this much bigger than the model is made (owner, 2026-11-30: "make the jetpack 1.1x bigger adjust the the straps as needed
        /// dont scale them up just make them longer or shorter"): the pack and its flames scaled, its front kept on the back; the straps are
        /// made on the body to its tanks wherever they now are, at their own width and thickness.
        /// </summary>
        public const float PackScale = 1.1f;

        /// <summary>The nozzles are the dark rings' part below this height in the pack's frame (a flame comes out under each).</summary>
        private const float NozzlesBelow = -0.30f;

        [MenuItem("CityX/Rebuild Jetpack")]
        public static GameObject Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/CityX/Weapons", "Jetpack");
            }
            Material[] materials =
            {
                HeldModelBaker.LitMaterial($"{Folder}/JetpackShell.mat", Steel, 0.85f, 0.55f),
                HeldModelBaker.LitMaterial($"{Folder}/JetpackCones.mat", Red, 0.1f, 0.45f),
                HeldModelBaker.LitMaterial($"{Folder}/JetpackRings.mat", Dark, 0.6f, 0.35f),
            };
            Material leather = HeldModelBaker.LitMaterial($"{Folder}/JetpackStraps.mat", Leather, 0.0f, 0.2f);
            var root = new GameObject("Jetpack");
            try
            {
                // The model under a child of its own, which the straps push back off thick clothes; its flames go with it.
                var pack = new GameObject("Pack").transform;
                pack.SetParent(root.transform, false);
                var bounds = new Bounds();
                Mesh rings = null;
                for (int i = 0; i < Parts.Length; i++)
                {
                    HeldModelBaker.LoadPart(SourcePath, Parts[i], out Vector3[] vertices, out Vector3[] normals, out int[] triangles, out Vector2[] uv);
                    Mesh mesh = HeldModelBaker.Save($"{Folder}/Jetpack{Parts[i]}.asset", $"Jetpack{Parts[i]}", vertices, normals, triangles, uv);
                    HeldModelBaker.Part(pack, Parts[i], mesh, materials[i]);
                    if (i == 0) bounds = mesh.bounds;
                    else bounds.Encapsulate(mesh.bounds);
                    if (Parts[i] == "Rings") rings = mesh;
                }
                pack.localScale = Vector3.one * PackScale;
                pack.localPosition = Vector3.back * (bounds.max.z * (PackScale - 1.0f));   // grown about its middle, its front would sink into the back

                // A flame under each nozzle, pointed straight down (the way Jetpack pushes).
                var flames = new FlameStreamLook[2];
                for (int side = 0; side < 2; side++)
                {
                    var flameObject = new GameObject(side == 0 ? "Flame" : "TwinFlame");
                    flameObject.transform.SetParent(pack, false);
                    flameObject.transform.localPosition = Nozzle(rings, side == 0 ? -1.0f : 1.0f) + Vector3.down * 0.02f;
                    flameObject.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                    flames[side] = FlamethrowerBuilder.BuildStream(flameObject.transform, Jetpack.FlameReach, Jetpack.FlameScale);
                    flames[side].Soots = false;
                }

                var pickupTrigger = root.AddComponent<SphereCollider>();
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = Jetpack.InteractRange;

                var jetpack = root.AddComponent<Jetpack>();
                jetpack.FlameEffect = flames[0];
                jetpack.TwinFlame = flames[1];
                jetpack.ThrustAudio = BuildThrustAudio(root);
                jetpack.WindAudio = BuildWindAudio(root);

                var straps = root.AddComponent<BackStraps>();
                straps.Pack = pack;
                straps.Leather = leather;
                straps.TopEnd = StrapTopEnd;
                straps.BottomEnd = StrapBottomEnd;
                straps.FrontMiddle = new Vector3(0.0f, bounds.center.y, bounds.max.z);
                straps.FrontHalfWidth = bounds.extents.x * PackScale;   // (the rest of the front is read through the pack's own scale)
                straps.FrontBottom = bounds.min.y - bounds.center.y;
                straps.FrontTop = bounds.max.y - bounds.center.y;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"CityX: jetpack written to {PrefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The bottom middle of the nozzle on one side (<paramref name="side"/> -1 or 1 across): the middle of the rings' points low down on it.</summary>
        private static Vector3 Nozzle(Mesh rings, float side)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            float lowest = float.MaxValue;
            foreach (Vector3 v in rings.vertices)
            {
                if (v.y > NozzlesBelow || v.x * side <= 0.0f) continue;
                sum += v;
                count++;
                lowest = Mathf.Min(lowest, v.y);
            }
            Vector3 middle = sum / Mathf.Max(1, count);
            return new Vector3(middle.x, lowest, middle.z);
        }

        /// <summary>
        /// Directly on the root, not a positioned child the way Flame is --
        /// spatialBlend 0 makes it non-positional (the sound of THIS BODY
        /// thrusting, heard from inside it), matching PlayerAudio's own
        /// AddLoop reasoning for footsteps/ambience, so there is no 3D
        /// position for it to need. Jetpack.Tick starts/stops this by
        /// calling Play()/Stop() directly, the same way it already does for
        /// FlameEffect.
        /// </summary>
        private static AudioSource BuildThrustAudio(GameObject root)
        {
            var source = root.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ThrustClipPath);
            if (source.clip == null)
            {
                Debug.LogWarning($"CityX: {ThrustClipPath} missing -- jetpack will thrust silently.");
            }
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0.0f;
            return source;
        }

        /// <summary>
        /// A SEPARATE AudioSource from ThrustAudio, not the same one with a
        /// swapped clip -- Jetpack.Tick starts/stops each independently
        /// (ThrustAudio on thrustHeld alone, this on thrustHeld AND
        /// boostHeld), so an ordinary unboosted thrust needs ThrustAudio's
        /// own engine loop to keep playing uninterrupted while this one
        /// stays silent. Requested: "add this wind noise as a looping
        /// sound when flying through the air at shift speed using
        /// jetpack." Same non-positional spatialBlend reasoning as
        /// BuildThrustAudio -- the sound of air rushing past THIS BODY,
        /// not a positioned effect.
        /// </summary>
        private static AudioSource BuildWindAudio(GameObject root)
        {
            var source = root.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(WindClipPath);
            if (source.clip == null)
            {
                Debug.LogWarning($"CityX: {WindClipPath} missing -- boosted jetpack flight will have no wind.");
            }
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0.0f;
            return source;
        }
    }
}
