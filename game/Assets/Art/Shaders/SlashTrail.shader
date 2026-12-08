// Ribbon for BladeTrail. UV x = age (0 newest, 1 oldest), UV y = 0 at the blade base, 1 at
// the tip. Bright core along the newest edge and toward the tip, fading with age into the
// tint colour: a painted crescent rather than a soft smear.
Shader "Game/SlashTrail"
{
    Properties
    {
        [HDR] _CoreColor("Core Color", Color) = (2.2, 2.0, 1.7, 1)
        [HDR] _TintColor("Edge Tint", Color) = (1.2, 0.45, 0.15, 1)
        _AgePower("Age Fade Power", Range(0.3, 4)) = 1.4
        _CoreWidth("Core Width", Range(0.01, 1)) = 0.35
        _Opacity("Opacity", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _TintColor;
                half _AgePower;
                half _CoreWidth;
                half _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half age = saturate(input.uv.x);
                half along = saturate(input.uv.y);
                half life = pow(1.0h - age, _AgePower);
                // Crescent: the band is wide at the newest edge and retreats toward the tip
                // as it ages, so old samples leave only a thin sliver at the outer edge.
                half inner = lerp(0.25h, 0.9h, age);
                half bladeMask = smoothstep(inner, inner + 0.12h, along);
                // Hard-edged white cutting edge along the tip: cel look, not a soft gradient.
                half core = step(1.0h - _CoreWidth * (1.0h - age), along);
                half3 c = lerp(_TintColor.rgb, _CoreColor.rgb, core);
                half alpha = life * bladeMask * _Opacity;
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
