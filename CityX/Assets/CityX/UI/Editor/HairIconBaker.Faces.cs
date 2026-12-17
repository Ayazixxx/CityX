using System;
using CityX.Character;
using CityX.Core;
using CityX.UI;
using UnityEditor;
using UnityEngine;

namespace CityX.UIEditor
{
    /// <summary>
    /// The FACE tab's pictures (FaceIcons), taken as the hairstyles' are: the creator's white head with each part at rest, seen level, the part
    /// filling the picture and the pixels half the size, or a row of teeth is a smudge.
    ///
    ///     Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.UIEditor.HairIconBaker.BakeFacesAndRebuild
    /// </summary>
    public static partial class HairIconBaker
    {
        private const int FacePixels = 64;

        /// <summary>The piece of the face a kind's pictures are of, from the head's middle, metres: the widest mouth, and the chin under it; both eyes; the
        /// nose; one eye, for its pupil.</summary>
        private static readonly Bounds MouthBox = new Bounds(new Vector3(0.0f, -0.09f, 0.22f), new Vector3(0.58f, 0.44f, 0.1f)),
            EyesBox = new Bounds(new Vector3(0.0f, 0.035f, 0.28f), new Vector3(0.42f, 0.34f, 0.1f)),
            NoseBox = new Bounds(new Vector3(0.0f, -0.026f, 0.3f), new Vector3(0.16f, 0.145f, 0.1f)),
            PupilBox = new Bounds(new Vector3(0.083f, 0.03f, 0.28f), new Vector3(0.19f, 0.19f, 0.1f));

        /// <summary>The pupils there is a picture of: the one a player draws has a pencil on its tile instead (ToolIcons).</summary>
        private static readonly FacePart[] PupilsPictured = Array.FindAll(Pupils.All, pupil => pupil.Key != Pupils.Drawn);

        public static string FacePathFor(string kind, string key) => ResourcesFolder + "/" + FaceIcons.Folder + "/" + FaceIcons.NameOf(kind, key) + ".png";

        [MenuItem("CityX/Bake Face Icons")]
        public static void BakeFaces()
        {
            CharacterCreator creator = OpenTheCreator();
            if (creator == null)
            {
                return;
            }
            EnsureFolder(FaceIcons.Folder);
            try
            {
                Bake(creator, FacePage.MouthKey, Mouths.All, MouthBox, creator.SetMouth);
                Bake(creator, FacePage.EyesKey, Eyes.All, EyesBox, creator.SetEyes);
                Bake(creator, FacePage.NoseKey, Noses.All, NoseBox, creator.SetNose);
                Bake(creator, FacePage.PupilKey, PupilsPictured, PupilBox, pupil =>
                {
                    creator.SetEyes(Eyes.Round);
                    creator.SetPupil(pupil);
                });
            }
            finally
            {
                creator.gameObject.SetActive(false);
            }
            foreach (FacePart part in Mouths.All) Import(FacePathFor(FacePage.MouthKey, part.Key), seeThrough: false);
            foreach (FacePart part in Eyes.All) Import(FacePathFor(FacePage.EyesKey, part.Key), seeThrough: false);
            foreach (FacePart part in Noses.All) Import(FacePathFor(FacePage.NoseKey, part.Key), seeThrough: false);
            foreach (FacePart part in PupilsPictured) Import(FacePathFor(FacePage.PupilKey, part.Key), seeThrough: false);
        }

        /// <summary>A picture of each of a kind's parts, worn alone.</summary>
        private static void Bake(CharacterCreator creator, string kind, FacePart[] parts, Bounds box, Action<string> wear)
        {
            Transform facing = creator.Hair.transform;
            var at = new Bounds(creator.HeadRenderer.bounds.center + facing.rotation * box.center, box.size);
            Pose pose = Framing(at, facing.forward, FieldOfView, elevation: 0.0f);
            creator.Camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            creator.SetFace(FaceLook.None);
            Photograph(FacePixels, (shoot, write) =>
            {
                foreach (FacePart part in parts)
                {
                    wear(part.Key);
                    write(shoot(creator.Camera), FacePathFor(kind, part.Key));
                }
            });
            creator.SetFace(FaceLook.None);
        }

        /// <summary>The pictures baked, and the title rebuilt so its FACE tab carries them: one editor start.</summary>
        public static void BakeFacesAndRebuild()
        {
            BakeFaces();
            TitleScreenBuilder.Build();
        }
    }
}
