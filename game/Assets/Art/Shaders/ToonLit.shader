// Cel-shaded URP surface for characters and environment (art direction: Ravenswatch-like).
// Hard light/shade split from the main light and shadows, banded torch lights, tinted
// shadow colour, rim light and a saturation push. Outlines come from the full-screen
// Game/InkOutline pass, which reads the depth and normals this shader writes.
// WebGL 2 safe: no compute, no geometry shaders.
Shader "Game/ToonLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ShadowColor("Shadow Color (multiplies albedo)", Color) = (0.28, 0.3, 0.45, 1)
        _ShadeThreshold("Shade Threshold", Range(0, 1)) = 0.5
        _ShadeSoftness("Shade Softness", Range(0.001, 0.5)) = 0.02
        _AmbientStrength("Ambient Strength", Range(0, 2)) = 0.6
        _Saturation("Saturation", Range(0, 2)) = 1.15
        _DetailContrast("Texture Detail Contrast", Range(0, 1)) = 1
        _RimColor("Rim Color (alpha = strength)", Color) = (1, 0.9, 0.75, 0)
        _RimPower("Rim Power", Range(0.5, 8)) = 3
        _RimThreshold("Rim Threshold", Range(0, 1)) = 0.3
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        [Toggle(_OCCLUSION_FADE)] _OcclusionFade("Occlusion Fade (walls that hide the player)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0 // fwidth antialiasing of the toon step
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _OCCLUSION_FADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "ToonInput.hlsl"
            #include "ToonForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonDepthVertex
            #pragma fragment ToonDepthFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _OCCLUSION_FADE
            #pragma multi_compile_instancing
            #include "ToonInput.hlsl"
            #include "ToonDepthPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonDepthVertex
            #pragma fragment ToonDepthNormalsFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _OCCLUSION_FADE
            #pragma multi_compile_instancing
            #include "ToonInput.hlsl"
            #include "ToonDepthPasses.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
