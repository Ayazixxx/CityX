// A BODY THAT CAN HARDLY BE SEEN (CamouflageLook: the lizard's camouflage, docs/SPECIES.md; owner, 2026-12-16: "some type of camouflage invisible mode
// type thing"). What stands behind the body, bent where its surface turns away from the eye, so that only its edges tell, with a ripple running over it and
// a faint green light along the edges. _Shimmer says how much of all that there is. Drawn with the see-through things: no depth, no shadow and no black
// line of the cel look.
Shader "CityX/Camouflage"
{
    Properties
    {
        _Shimmer("How much it shimmers", Range(0.0, 1.0)) = 0.2
        _Bend("How far it bends what is behind it (share of the picture's height)", Float) = 0.035
        _Light("The light along its edges", Color) = (0.45, 1.0, 0.55, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Camouflage"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Shimmer;
            float _Bend;
            float4 _Light;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 toCamera = normalize(GetWorldSpaceViewDir(input.positionWS));
                float edge = 1.0 - saturate(dot(normal, toCamera));
                edge *= edge;

                // Ripples running down the body, so that it wavers as it moves and where it stands.
                float3 at = input.positionWS * 9.0;
                float ripple = sin(at.y * 1.7 + _Time.y * 2.6 + sin(at.x * 1.3 + _Time.y)) * sin(at.z * 1.1 + at.x * 0.9 - _Time.y * 1.7);

                float2 screen = input.positionCS.xy * _ScreenSize.zw;
                float2 turned = mul((float3x3)UNITY_MATRIX_V, normal).xy;
                turned.y *= _ProjectionParams.x < 0.0 ? -1.0 : 1.0;
                float2 bend = turned * (edge + 0.12 * ripple) * _Bend * (0.5 + 0.5 * _Shimmer) * float2(_ScreenSize.y * _ScreenSize.z, 1.0);
                float3 behind = SampleSceneColor(saturate(screen + bend));

                float lit = (edge * edge * 0.8 + 0.08 * max(0.0, ripple)) * _Shimmer;
                float shows = saturate(edge * (0.35 + 0.65 * _Shimmer) + 0.25 * _Shimmer);
                return half4(behind + _Light.rgb * lit, shows);
            }
            ENDHLSL
        }
    }
}
