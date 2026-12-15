using CityX.Character;
using CityX.Core;
using CityX.UI;
using UnityEditor;
using UnityEngine;

namespace CityX.UIEditor
{
    /// <summary>
    /// The FACE tab's pictures (FaceIcons), taken as the hairstyles' are: the creator's white head with each mouth at rest, seen level, the mouth
    /// filling the picture and the pixels half the size, or a row of teeth is a smudge.
    ///
    ///     Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.UIEditor.HairIconBaker.BakeFacesAndRebuild
    /// </summary>
    public static partial class HairIconBaker
    {
        private const int FacePixels = 64;

        /// <summary>The piece of the face a mouth's picture is of, from the head's middle, metres: the widest mouth, and the chin under it.</summary>
        private static readonly Vector3 MouthAt = new Vector3(0.0f, -0.09f, 0.22f), MouthBox = new Vector3(0.58f, 0.44f, 0.1f);

        public static string MouthPathFor(string mouth) => ResourcesFolder + "/" + FaceIcons.Folder + "/" + FaceIcons.NameOfMouth(mouth) + ".png";

        [MenuItem("CityX/Bake Face Icons")]
        public static void BakeFaces()
        {
            CharacterCreator creator = OpenTheCreator();
            if (creator == null)
            {
                return;
            }
            Transform facing = creator.Hair.transform;
            var mouthBox = new Bounds(creator.HeadRenderer.bounds.center + facing.rotation * MouthAt, MouthBox);
            Pose pose = Framing(mouthBox, facing.forward, FieldOfView, elevation: 0.0f);
            creator.Camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            EnsureFolder(FaceIcons.Folder);
            try
            {
                Photograph(FacePixels, (shoot, write) =>
                {
                    foreach (Mouths.Entry mouth in Mouths.All)
                    {
                        creator.SetMouth(mouth.Key);
                        write(shoot(creator.Camera), MouthPathFor(mouth.Key));
                    }
                });
            }
            finally
            {
                creator.gameObject.SetActive(false);
            }
            foreach (Mouths.Entry mouth in Mouths.All)
            {
                Import(MouthPathFor(mouth.Key), seeThrough: false);
            }
        }

        /// <summary>The pictures baked, and the title rebuilt so its FACE tab carries them: one editor start.</summary>
        public static void BakeFacesAndRebuild()
        {
            BakeFaces();
            TitleScreenBuilder.Build();
        }
    }
}
