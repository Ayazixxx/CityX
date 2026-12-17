using System.Collections.Generic;
using CityX.Character;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CityX.View
{
    /// <summary>
    /// Draws whom the player sees through walls (<see cref="SeenThroughWalls"/>) as a red outline over the finished picture, before post-processing: their
    /// bodies into a mask, whatever stands before them but the player's own body, then a line and a glow round its edge (Shaders/CityXSeenThroughWalls.shader). It costs nothing while
    /// nobody is seen so. Put on the renderers by SeenThroughWallsSetup.
    /// </summary>
    public sealed class SeenThroughWallsFeature : ScriptableRendererFeature
    {
        [Tooltip("CityX/SeenThroughWalls: the mask, and the outline made of it.")]
        public Material Material;

        private static readonly Color Colour = new Color(2.2f, 0.10f, 0.06f);

        /// <summary>The line's and the glow's reach, pixels on a picture 1080 tall.</summary>
        private const float LineReach = 2.5f, GlowReach = 14.0f;

        private OutlinePass _pass;

        public override void Create()
        {
            _pass = new OutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraData camera = renderingData.cameraData;
            if (Material == null || SeenThroughWalls.Strength <= 0.0f || camera.cameraType != CameraType.Game || !camera.camera.CompareTag("MainCamera"))
            {
                return;
            }
            _pass.Material = Material;
            renderer.EnqueuePass(_pass);
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private const int MaskPass = 0, OwnPass = 1, LinePass = 2;

            private static readonly int ColourId = Shader.PropertyToID("_SeenColour");
            private static readonly int WidthsId = Shader.PropertyToID("_SeenWidths");
            private static readonly int PictureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int ScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

            public Material Material;

            private sealed class Data
            {
                public Material Material;
                public TextureHandle Mask;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                {
                    return;
                }
                RenderTextureDescriptor size = frameData.Get<UniversalCameraData>().cameraTargetDescriptor;
                (size.graphicsFormat, size.depthStencilFormat, size.msaaSamples) = (GraphicsFormat.R8G8_UNorm, GraphicsFormat.None, 1);
                TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, size, "_CityXSeenThroughWalls", true, FilterMode.Bilinear);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("CityX seen through walls: who", out Data data))
                {
                    data.Material = Material;
                    builder.SetRenderAttachment(mask, 0, AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (Data who, RasterGraphContext context) =>
                    {
                        Draw(context, who.Material, SeenThroughWalls.Pieces, MaskPass);
                        Draw(context, who.Material, SeenThroughWalls.Own, OwnPass);
                    });
                }
                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("CityX seen through walls: their outline", out Data data))
                {
                    (data.Material, data.Mask) = (Material, mask);
                    builder.UseTexture(mask);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (Data line, RasterGraphContext context) =>
                    {
                        Block.Clear();
                        Block.SetTexture(PictureId, line.Mask);
                        Block.SetVector(ScaleBiasId, new Vector4(1.0f, 1.0f, 0.0f, 0.0f));
                        Block.SetColor(ColourId, Colour);
                        Block.SetVector(WidthsId, new Vector4(LineReach, GlowReach, SeenThroughWalls.Strength, 0.0f));
                        context.cmd.DrawProcedural(Matrix4x4.identity, line.Material, LinePass, MeshTopology.Triangles, 3, 1, Block);
                    });
                }
            }

            private static void Draw(RasterGraphContext context, Material material, List<SeenThroughWalls.Piece> pieces, int pass)
            {
                foreach (SeenThroughWalls.Piece piece in pieces)
                {
                    for (int part = 0; piece.Renderer != null && piece.Renderer.enabled && part < piece.Parts; part++)
                    {
                        context.cmd.DrawRenderer(piece.Renderer, material, part, pass);
                    }
                }
            }
        }
    }
}
