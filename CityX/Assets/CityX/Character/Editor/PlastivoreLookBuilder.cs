using System.IO;
using CityX.Character;
using CityX.Core;
using UnityEditor;
using UnityEngine;

namespace CityX.CharacterEditor
{
    /// <summary>
    /// The Plastivores' stand-in look, until the owner paints theirs in the creator (owner, 2026-12-08: "il make the designs later just do pink
    /// plastic shine with white eyes no shine on the eyes for now"): a character save as the owner's own looks are (Character/NpcLooks), its
    /// paint pink plastic all over and two plain white eyes. Its builder is this, so the look can be rebuilt; the owner's own save takes its
    /// place by being saved over <see cref="LookPath"/>.
    /// </summary>
    public static class PlastivoreLookBuilder
    {
        public const string LookPath = "Assets/CityX/Character/NpcLooks/Plastivore.json";
        private const string PlayerPath = "Assets/CityX/Character/Player.prefab";

        public static readonly Color Pink = new Color(0.95f, 0.45f, 0.72f);
        public static readonly PaintFinish Plastic = PaintFinish.Percent(0, 0, 0, plastic: 70);

        /// <summary>
        /// Which way the left eye lies from the head's centre (the body faces +z; each eye on the skull's surface that way), and how big (the
        /// creator's brush slider, 1 to 15).
        /// </summary>
        public static readonly Vector3 LeftEye = new Vector3(-0.3f, 0.12f, 1.0f);
        public const int EyeSize = 8;

        [MenuItem("CityX/Rebuild Plastivore look")]
        public static void Build()
        {
            GameObject body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
            try
            {
                var save = CharacterSave.Create("Plastivore", Pink);
                save.SetPaint(Paint(body));
                File.WriteAllText(LookPath, JsonUtility.ToJson(save, prettyPrint: true));
                AssetDatabase.ImportAsset(LookPath);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        /// <summary>The look's paint on <paramref name="body"/>'s own skin and skull, as the creator would save it.</summary>
        public static byte[] Paint(GameObject body)
        {
            var skin = (SkinnedMeshRenderer)BodySurface.Renderers(body.transform).Find(r => r.name == BodySurface.SkinName);
            Renderer head = BodySurface.Renderers(body.transform).Find(r => r.name == BodySurface.HeadName);
            Mesh headMesh = head.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 headToBody = skin.transform.worldToLocalMatrix * head.transform.localToWorldMatrix;
            var paint = new BodyPaint(Color.white);
            paint.Bind(skin.sharedMesh, headMesh, headToBody);

            paint.BrushFinish = Plastic;
            Vector3 chest = skin.sharedMesh.bounds.center;
            int triangle = paint.FindTriangle(chest, 1.0f);
            paint.BucketFillAt(skin.sharedMesh.vertices[skin.sharedMesh.triangles[triangle * 3]], triangle, Pink);
            paint.Encode();   // (pours the fill to its end)

            paint.BrushFinish = PaintFinish.None;
            Vector3 centre = headToBody.MultiplyPoint3x4(headMesh.bounds.center);
            float radius = headToBody.MultiplyVector(headMesh.bounds.extents).x;
            foreach (Vector3 eye in new[] { LeftEye, Vector3.Scale(LeftEye, new Vector3(-1.0f, 1.0f, 1.0f)) })
            {
                Vector3 on = centre + eye.normalized * radius;
                paint.PaintAt(on, paint.FindTriangle(on, 0.2f), Color.white, EyeSize);
            }
            return paint.Encode();
        }
    }
}
