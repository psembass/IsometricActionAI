// Additive glow for hit sparks and flashes. Draws a soft disc from the quad's UVs, so no
// texture is needed; stretched-billboard particles turn the disc into a spark streak.
Shader "Game/SoftAdditive"
{
    Properties
    {
        [HDR] _TintColor("Tint", Color) = (1, 1, 1, 1)
        _Falloff("Edge Falloff", Range(0.5, 8)) = 2
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half _Falloff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half d = saturate(1.0h - length(input.uv * 2.0 - 1.0));
                half glow = pow(d, _Falloff);
                half3 c = _TintColor.rgb * input.color.rgb * input.color.a * glow;
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
