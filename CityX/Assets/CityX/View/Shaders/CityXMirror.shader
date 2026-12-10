// A MIRROR (docs/BATHROOMS.md): the glass over a basin. While it is the one mirror the reflection is being drawn for (View/Glass/MirrorView.cs:
// a second camera, the player's own turned over in the glass, into _CityXMirrorTex) it shows that picture at each pixel's own place on the
// screen, which is where the mirrored camera drew what the glass shows there; otherwise a plain pale glass. Unlit: what it shows is lit already.
Shader "CityX/Mirror"
{
    Properties
    {
        _Idle ("Glass with no reflection drawn", Color) = (0.60, 0.69, 0.73, 1)
        _Tint ("Tint of the reflection", Color) = (0.92, 0.96, 0.97, 1)
        _Live ("Shows the reflection", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Idle;
            half4 _Tint;
            half _Live;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            half fog : TEXCOORD1;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.fog = ComputeFogFactor(output.positionCS.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog

            TEXTURE2D(_CityXMirrorTex);
            SAMPLER(sampler_CityXMirrorTex);

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 reflection = SAMPLE_TEXTURE2D(_CityXMirrorTex, sampler_CityXMirrorTex, uv).rgb * _Tint.rgb;
                half3 colour = lerp(_Idle.rgb, reflection, saturate(_Live));
                // The idle glass is in the room's air; the reflection has its own air in it already.
                colour = lerp(colour, MixFog(colour, input.fog), 1.0 - saturate(_Live));
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Depth

            half4 Depth(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Normals

            half4 Normals(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
