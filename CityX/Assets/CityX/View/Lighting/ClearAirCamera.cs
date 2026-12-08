using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.View
{
    /// <summary>
    /// A camera that draws without the city's haze (CityHaze), whatever the scene it is in has set: the creator's two cameras stand in the
    /// title scene, whose night air is laid over every camera's picture, and it turned their daylight sky to black. The haze is switched
    /// off as this camera starts to draw and put back when it has drawn. So is the sky that metal mirrors (SkyMirror): under this camera's
    /// daylight a body's metal paint mirrors a day sky, not the title's night.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ClearAirCamera : MonoBehaviour
    {
        private Camera _camera;
        private Vector4 _was;
        private SkyMirror.Sky _mirrored;
        private bool _cleared;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            RenderPipelineManager.endCameraRendering -= After;
            PutBack();
        }

        private void Before(ScriptableRenderContext context, Camera drawing)
        {
            if (drawing != _camera || _cleared)
            {
                return;
            }
            _was = CityHaze.Drawn;
            CityHaze.Drawn = Vector4.zero;
            _mirrored = SkyMirror.Drawn;
            SkyMirror.Clear();
            _cleared = true;
        }

        private void After(ScriptableRenderContext context, Camera drawing)
        {
            if (drawing == _camera)
            {
                PutBack();
            }
        }

        private void PutBack()
        {
            if (_cleared)
            {
                CityHaze.Drawn = _was;
                SkyMirror.Drawn = _mirrored;
                _cleared = false;
            }
        }
    }
}
