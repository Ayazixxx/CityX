// THE THICK BLACK LINES of the cel look (owner, 2026-10-24: "I want to make my game cel shaded like jet set radio with thick black lines",
// "players and buildings and terrain, everything"). A full-screen pass (URP Full Screen Pass renderer feature, put on by OutlineSetup)
// after the opaque world is drawn and before the glass and the air (CityXHaze), finding edges in the depth and the normals the frame already
// has (the screen-space ambient occlusion makes the depth-normals prepass). Edge detection over the whole picture, not a shell drawn round
// each model: it needs nothing per model and holds at a building's sharp corners, where a shell splits (Ameye, "5 ways to draw an outline").
// Where a line is and how much of one is CityXOutlineInk.hlsl's to say; with CITYX_TOON off, or a strength of 0, the picture is handed back
// untouched.
Shader "CityX/Outline"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "CityXOutline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ CITYX_TOON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "CityXOutlineInk.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
                return half4(lerp(scene.rgb, _CityXOutlineColor.rgb, CityXOutlineInk(input.texcoord)), scene.a);
            }
            ENDHLSL
        }
    }
}
