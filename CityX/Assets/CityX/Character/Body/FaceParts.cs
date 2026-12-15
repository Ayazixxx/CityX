using CityX.Core;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>The whole of a premade face on a body (docs/FACE_PARTS.md), for everything that dresses one: the player, the copies of others, the creator and the belt.</summary>
    public static class FaceParts
    {
        /// <summary>Gives <paramref name="body"/>, of its species already, every part <paramref name="look"/> has that it can have, and takes off the rest.</summary>
        public static void Wear(GameObject body, FaceLook look)
        {
            FaceMouth.Wear(body, look);
            FaceEyes.Wear(body, look);
        }
    }
}
