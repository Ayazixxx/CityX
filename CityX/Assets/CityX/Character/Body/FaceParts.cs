using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The whole of a premade face on a body (docs/FACE_PARTS.md), for everything that dresses one: the player, the copies of others, the creator and the belt.</summary>
    public static class FaceParts
    {
        /// <summary>Gives <paramref name="body"/>, of its species already, every part <paramref name="look"/> has that it can have, and takes off the rest.</summary>
        /// <param name="eyes">What to draw the eyes in on the creator's body; null everywhere else (<see cref="FaceEyes.Wear"/>).</param>
        /// <param name="mouth">And its mouth's own shape (<see cref="FaceMouth.Wear"/>).</param>
        public static void Wear(GameObject body, FaceLook look, Material eyes = null, MouthShape mouth = null)
        {
            FaceMouth.Wear(body, look, mouth);
            FaceNose.Wear(body, look);
            WearEyes(body, look, eyes);
        }

        /// <summary>The eyes alone: the premade ones, or the colour of the one that is a cyclops's head.</summary>
        public static void WearEyes(GameObject body, FaceLook look, Material eyes = null)
        {
            FaceEyes.Wear(body, look, eyes);
            EyeBall.Colour(body, look, eyes);
            HeadSpines.Fit(body);   // (a Cactarian has none where a part of its face lies)
        }
    }
}
