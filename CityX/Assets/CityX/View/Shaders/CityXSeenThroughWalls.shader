// WHO IS SEEN THROUGH WALLS, as a red outline (SeenThroughWallsFeature; the cyclops's glowing eye, docs/SPECIES.md; owner, 2026-12-16: "people through
// walls and hidden individuals are visible with a red aura outline").
//   Pass 0: their bodies drawn flat into a mask, whatever stands before them.
//   Pass 1: the player's own body beside it, which the outline goes behind.
//   Pass 2: over the whole picture, a line round the mask's edge and a glow falling away outside it, past 1 so that the game's bloom takes it up. What is
//     inside the edge is left as it is.
Shader "CityX/SeenThroughWalls"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Name "Mask"
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return 1.0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Own"
            ColorMask G
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return 1.0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _SeenColour;      // rgb: the line's colour
            float4 _SeenWidths;      // x: how far the line reaches out of the edge, y: how far the glow does (pixels on a picture 1080 tall), z: strength

            static const int Round = 12;

            // How much of somebody there is on a ring round here.
            float Ring(float2 uv, float pixels, float turned)
            {
                float most = 0.0;
                [unroll] for (int i = 0; i < Round; i++)
                {
                    float angle = (i + turned) * 6.2831853 / Round;
                    float2 at = uv + float2(cos(angle), sin(angle)) * pixels * _ScreenSize.y / 1080.0 * _ScreenSize.zw;
                    most = max(most, SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, at, 0).r);
                }
                return most;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 here = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rg;   // somebody seen, the player's own body
                float line_ = Ring(uv, _SeenWidths.x, 0.0);
                float glow = 0.0;
                [unroll] for (int i = 1; i <= 4; i++)
                {
                    glow += Ring(uv, _SeenWidths.y * i * 0.25, i * 0.25) * 0.25;
                }
                float seen = (line_ + glow * glow * 0.45) * (1.0 - here.r) * (1.0 - here.g);
                return half4(_SeenColour.rgb * seen * _SeenWidths.z, 0.0);
            }
            ENDHLSL
        }
    }
}
