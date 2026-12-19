// Full-screen ink outline for the cel-shaded look. Used by a URP Full Screen Pass
// renderer feature (injection: before post-processing, requirements: Depth + Normal).
// Draws dark lines where the camera depth jumps (silhouettes) or the surface normal
// turns sharply (creases), so every mesh gets outlines without per-material work.
Shader "Game/InkOutline"
{
    Properties
    {
        _InkColor("Ink Color", Color) = (0.05, 0.04, 0.07, 1)
        _Thickness("Thickness (px at 1080p)", Range(0.5, 4)) = 1.5
        _DepthThreshold("Depth Threshold (m)", Range(0.01, 2)) = 0.25
        _NormalThreshold("Normal Threshold", Range(0.01, 1)) = 0.4
        _Opacity("Opacity", Range(0, 1)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "InkOutline"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            half4 _InkColor;
            float _Thickness;
            float _DepthThreshold;
            float _NormalThreshold;
            half _Opacity;

            // Eye-space depth in metres for both orthographic and perspective cameras.
            float EyeDepth(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        raw = 1.0 - raw;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                // Line width scales with resolution so it looks the same at 720p and 4K.
                float px = _Thickness * max(1.0, _ScreenParams.y / 1080.0);
                float2 texel = px / _ScreenParams.xy;

                float2 o0 = float2( texel.x,  texel.y);
                float2 o1 = float2(-texel.x,  texel.y);

                float dc = EyeDepth(uv);
                float d0 = EyeDepth(uv + o0);
                float d1 = EyeDepth(uv - o0);
                float d2 = EyeDepth(uv + o1);
                float d3 = EyeDepth(uv - o1);

                // Roberts-cross style: compare opposite neighbours, take the larger jump.
                float depthDelta = max(abs(d0 - d1), abs(d2 - d3));
                // Allow more slack far away and on surfaces seen at a grazing angle.
                // Soft thresholds instead of a hard step: a pixel the edge only grazes gets partial
                // ink, so diagonal lines come out smooth instead of stair-stepped.
                float depthTh = _DepthThreshold * (1.0 + dc * 0.02);
                float depthEdge = smoothstep(depthTh * 0.5, depthTh, depthDelta);

                float3 n0 = SampleSceneNormals(uv + o0);
                float3 n1 = SampleSceneNormals(uv - o0);
                float3 n2 = SampleSceneNormals(uv + o1);
                float3 n3 = SampleSceneNormals(uv - o1);
                float normalDelta = max(1.0 - dot(n0, n1), 1.0 - dot(n2, n3));
                float normalEdge = smoothstep(_NormalThreshold * 0.7, _NormalThreshold, normalDelta);

                // Nothing behind the far plane (sky) gets crease lines from empty normals.
                float farFade = 1.0 - step(_ProjectionParams.z * 0.99, dc);
                float edge = saturate(max(depthEdge, normalEdge * farFade)) * _Opacity;

                return half4(lerp(scene.rgb, _InkColor.rgb, edge), scene.a);
            }
            ENDHLSL
        }
    }
}
