// Additive glowing ring drawn from the quad's UVs, so no texture is needed. Used for the parry shockwave:
// a horizontal billboard particle that grows and fades. The particle colour's alpha scales the glow.
Shader "Game/SoftRing"
{
    Properties
    {
        [HDR] _TintColor("Tint", Color) = (1, 1, 1, 1)
        _Radius("Ring Radius", Range(0.1, 1)) = 0.8
        _Width("Ring Width", Range(0.01, 0.5)) = 0.12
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
                half _Radius;
                half _Width;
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
                half r = length(input.uv * 2.0 - 1.0);
                half band = saturate(1.0h - abs(r - _Radius) / _Width);
                half glow = band * band;
                half3 c = _TintColor.rgb * input.color.rgb * input.color.a * glow;
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
