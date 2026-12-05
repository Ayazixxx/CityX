using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityX.Tests
{
    /// <summary>
    /// A flat floor of its own for a test of the body in the real scene: high over the city, the scene's player set down on it. What a world's
    /// seed stands round its spawn is none of such a test's business: seed 33294469 lands the player on a floor a third of a metre over the
    /// paving and three metres from its edge, and crouch walking off it the body dropped to the ledge, a coat's skirt with it.
    /// </summary>
    internal static class ClearFloor
    {
        /// <summary>Over the tallest roofs and far under the sky hub's island, metres over where the player stood; and how wide it is.</summary>
        private const float OverTheCity = 400.0f, Size = 120.0f;

        /// <summary>Lays the floor in <paramref name="scene"/> (it goes when the scene is unloaded) and stands the player in its middle.</summary>
        public static void Under(GameObject player, Scene scene)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ClearFloor";
            SceneManager.MoveGameObjectToScene(floor, scene);
            Vector3 top = player.transform.position + Vector3.up * OverTheCity;
            floor.transform.position = top + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(Size, 1.0f, Size);
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.position = top + Vector3.up * 0.02f;
            if (controller != null) controller.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
