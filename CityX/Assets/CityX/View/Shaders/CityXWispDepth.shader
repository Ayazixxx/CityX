// A PHANTOM'S TAIL, WHERE IT IS SEEN THROUGH, MARKS ITS DEPTH FIRST (CityXWisp.hlsl has the tail; SpeciesBody puts this on beside the
// see-through material). What is seen through is drawn in the order its triangles come, not nearest last: a tongue behind another, or the
// tail's far end behind its near, was drawn over what was in front of it, and showed as planks and a hard line where the solid tail became
// see-through (owner, 2026-12-18). With its depth marked before its colour, only the nearest of it is drawn, as one skin: wherever there
// is much of it, that is, and a hair behind where it is, so the colour that follows is never behind its own mark. Drawn just before the
// see-through things, after the game's black lines; no colour.
Shader "CityX/WispDepth"
{
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WispDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ZWrite On
            ColorMask 0
            Cull Off
            Offset 1, 1

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define _CITYX_WISP
            #include "CityXWisp.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 paint : TEXCOORD0;
                float2 place : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 paintAndPlace : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetVertexPositionInputs(CityXWispWaved(input.positionOS.xyz, input.paint, input.place)).positionCS;
                output.paintAndPlace = float4(input.paint, input.place);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half left;
                clip(CityXWispWhole(input.paintAndPlace.xy, input.paintAndPlace.zw, left) - CITYX_WISP_HIDES);
                return 0;
            }
            ENDHLSL
        }
    }
}
