#if UNITY_EDITOR
using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>What the captures of the premade face parts share: an empty place with the game's sun, a camera, and a blank body with a face.</summary>
    internal sealed class FaceStage
    {
        private readonly Light _sun;
        private readonly Camera _camera;

        public FaceStage()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 60;
            View.CelShading.Set(true);
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.intensity = 1.3f;
            _sun.shadows = LightShadows.Soft;
            _sun.transform.rotation = Quaternion.Euler(40.0f, 150.0f, 0.0f);
            _camera = new GameObject("Cam").AddComponent<Camera>();
            _camera.fieldOfView = 30.0f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
        }

        /// <summary>A body of <paramref name="species"/> in its own colours with <paramref name="face"/>, standing still.</summary>
        public GameObject Stand(string species, FaceLook face)
        {
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"));
            player.GetComponent<PlayerInputReader>().enabled = false;
            player.GetComponent<PlayerLocomotion>().enabled = false;
            var paint = new BodyPaint(CharacterCreator.EraseColour);
            paint.StandOn(SpeciesPaint.Of(species));
            var save = new CharacterSave { Name = "Face", Species = species, Face = face };
            save.SetPaint(paint.Encode());
            player.GetComponent<CharacterIdentity>().ApplyLook(save);
            return player;
        }

        /// <summary>The head of <paramref name="player"/> from in front, from the side, and from where the game is played.</summary>
        public void Shoot(GameObject player, string name)
        {
            Vector3 at = BodySurface.Head(player.transform).transform.position;
            Transform body = player.transform;
            void From(string view, Vector3 place, Vector3 look) => BuildingShapeCapture.Shoot(_camera, BuildingShapeCapture.ShotsFolder, name + view, place, look);
            From("-front", at + body.forward * 1.7f, at);
            From("-side", at + body.forward * 1.3f + body.right * 1.1f, at);
            From("-far", at + body.forward * 5.0f + body.right * 1.5f, at + Vector3.down * 0.5f);
        }

        /// <summary>The face of <paramref name="player"/> filling the picture: from in front, from its left side and from below.</summary>
        public void ShootClose(GameObject player, string name)
        {
            Transform body = player.transform;
            Vector3 at = BodySurface.Head(body).transform.position + body.forward * FusedBodyShape.HeadRadius;
            void From(string view, Vector3 off) => BuildingShapeCapture.Shoot(_camera, BuildingShapeCapture.ShotsFolder, name + view, at + off, at);
            From("-close", body.forward * 0.9f);
            From("-profile", -body.right * 0.9f);
            From("-below", (body.forward - body.right * 0.4f - body.up * 0.8f) * 0.7f);
        }

        public void Close()
        {
            Object.Destroy(_camera.gameObject);
            Object.Destroy(_sun.gameObject);
        }
    }
}
#endif
