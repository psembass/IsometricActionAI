// Ghost copy left behind by a fast move (DashAfterimages). Flat tint with a brighter
// silhouette edge, additive, faded by _Fade (1 new, 0 gone). No depth write, so the ink
// outline pass does not see it and it never hides the character.
Shader "Game/Afterimage"
{
    Properties
    {
        [HDR] _Color("Body Tint", Color) = (0.25, 0.45, 1.0, 1)
        [HDR] _EdgeColor("Edge Tint", Color) = (0.9, 1.3, 2.2, 1)
        _EdgePower("Edge Power", Range(0.5, 8)) = 2.5
        _Opacity("Opacity", Range(0, 1)) = 0.55
        _Fade("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back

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
                half4 _EdgeColor;
                half _EdgePower;
                half _Opacity;
                half _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 v = normalize(input.viewDirWS);
                half edge = pow(1.0h - saturate(dot(n, v)), _EdgePower);
                // Two flat bands instead of a gradient, to stay with the cel look.
                half band = step(0.35h, edge);
                half3 c = lerp(_Color.rgb, _EdgeColor.rgb, band);
                half alpha = _Opacity * _Fade * lerp(0.45h, 1.0h, band);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
