// Ground marker for enemy attacks (AttackTelegraph). UV y runs from the enemy (0) to the far
// edge of the hitbox (1). A faint area with a hard border shows the reach at once; a solid fill
// grows from the enemy to the far edge as the wind-up runs (_Progress), so the player reads
// "when" as well as "where". _Flash lights the whole area during the hit frames.
Shader "Game/TelegraphDecal"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1.6, 0.18, 0.08, 1)
        [HDR] _FlashColor("Flash Color", Color) = (3, 1.4, 0.8, 1)
        _AreaAlpha("Area Alpha", Range(0, 1)) = 0.18
        _FillAlpha("Fill Alpha", Range(0, 1)) = 0.45
        _Border("Border Width (uv)", Range(0.005, 0.2)) = 0.04
        _Progress("Progress", Range(0, 1)) = 0
        _Flash("Flash", Range(0, 1)) = 0
        _Alpha("Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                half4 _Color;
                half4 _FlashColor;
                half _AreaAlpha;
                half _FillAlpha;
                half _Border;
                half _Progress;
                half _Flash;
                half _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half edge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                half border = step(edge, _Border);
                half fill = step(uv.y, _Progress);
                // The leading edge of the fill is a bright line, like a fuse burning outward.
                half front = step(abs(uv.y - _Progress), _Border * 0.75h) * step(0.001h, _Progress) * (1.0h - _Flash);

                half alpha = max(max(_AreaAlpha, fill * _FillAlpha), max(border, front) * 0.9h);
                half3 color = _Color.rgb * (1.0h + front * 0.8h);
                color = lerp(color, _FlashColor.rgb, _Flash);
                alpha = lerp(alpha, 0.75h, _Flash);
                return half4(color, alpha * _Alpha);
            }
            ENDHLSL
        }
    }
}
