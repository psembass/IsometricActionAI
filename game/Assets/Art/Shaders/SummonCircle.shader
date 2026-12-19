// Summon circle under a wave enemy (SummonCircle, enemy-summon spec). Drawn on a horizontal quad from its UVs,
// no texture: a flickering fire ring, a thinner inner ring, a hexagram and six rune dots.
// _Progress draws the outer ring in around the circle and then brings up the sigil; _Flash adds a white-hot
// burst when the enemy appears; _Alpha fades everything. Additive, so it glows on the dark floor.
Shader "Game/SummonCircle"
{
    Properties
    {
        [HDR] _Color("Ring Color", Color) = (2.4, 0.55, 0.08, 1)
        [HDR] _SigilColor("Sigil Color", Color) = (2.0, 0.22, 0.04, 1)
        [HDR] _FlashColor("Flash Color", Color) = (3.0, 2.0, 1.2, 1)
        _RingRadius("Ring Radius (uv)", Range(0.5, 1)) = 0.9
        _RingWidth("Ring Width (uv)", Range(0.005, 0.2)) = 0.05
        _InnerRadius("Inner Ring Radius (uv)", Range(0.3, 1)) = 0.76
        _InnerWidth("Inner Ring Width (uv)", Range(0.005, 0.1)) = 0.022
        _LineWidth("Sigil Line Width (uv)", Range(0.005, 0.1)) = 0.02
        _FlickerSpeed("Flicker Speed", Range(0, 20)) = 6
        _Progress("Progress", Range(0, 1)) = 1
        _Flash("Flash", Range(0, 1)) = 0
        _Alpha("Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-5" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _SigilColor;
                half4 _FlashColor;
                float _RingRadius;
                float _RingWidth;
                float _InnerRadius;
                float _InnerWidth;
                float _LineWidth;
                float _FlickerSpeed;
                half _Progress;
                half _Flash;
                half _Alpha;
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

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Soft band of half-width w around distance 0, squared for a hot core.
            float Band(float d, float w)
            {
                float b = saturate(1.0 - abs(d) / w);
                return b * b;
            }

            float SegmentDistance(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                return length(pa - ba * h);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float2 dir = p / max(r, 1e-4);
                float t = _Time.y * _FlickerSpeed;

                // Fire flicker along the circumference (sampled on the direction, so there is no seam).
                float flicker = ValueNoise(dir * 5.0 + float2(t, -t * 0.7));
                float flicker2 = ValueNoise(dir * 11.0 - float2(t * 1.3, t));

                // Reveal: angle 0..1 clockwise from the top; the ring is complete at Progress ~0.85.
                float angle01 = frac(atan2(p.x, p.y) / 6.2831853 + 1.0);
                float ringReveal = saturate((_Progress * 1.18 - angle01) / 0.06);
                float sigilReveal = saturate((_Progress - 0.25) / 0.75);

                // Outer fire ring: a hot band plus flame tongues licking outward.
                float ringW = _RingWidth * (0.75 + 0.6 * flicker);
                float ring = Band(r - _RingRadius, ringW);
                float outside = max(r - _RingRadius, 0.0);
                float tongues = saturate(1.0 - outside / (0.12 * (0.3 + flicker2))) * step(_RingRadius, r) * 0.6;
                float inner = Band(r - _InnerRadius, _InnerWidth) * 0.8;
                float rings = (ring + tongues + inner) * ringReveal;

                // Hexagram inscribed in the inner ring: two triangles on six points (90 + 60k degrees).
                float rc = _InnerRadius;
                float2 v0 = float2(0.0, 1.0) * rc;
                float2 v1 = float2(-0.8660254, 0.5) * rc;
                float2 v2 = float2(-0.8660254, -0.5) * rc;
                float2 v3 = float2(0.0, -1.0) * rc;
                float2 v4 = float2(0.8660254, -0.5) * rc;
                float2 v5 = float2(0.8660254, 0.5) * rc;
                float dA = min(SegmentDistance(p, v0, v2), min(SegmentDistance(p, v2, v4), SegmentDistance(p, v4, v0)));
                float dB = min(SegmentDistance(p, v1, v3), min(SegmentDistance(p, v3, v5), SegmentDistance(p, v5, v1)));
                float lines = Band(min(dA, dB), _LineWidth);

                // Six rune dots between the rings, offset 30 degrees from the star points.
                float dotRadius = (_RingRadius + _InnerRadius) * 0.5;
                float sector = floor(angle01 * 6.0) + 0.5;
                float dotAngle = sector / 6.0 * 6.2831853;
                float2 dotCentre = float2(sin(dotAngle), cos(dotAngle)) * dotRadius;
                float dots = Band(length(p - dotCentre), _LineWidth * 2.5) * 1.5;

                float sigil = (lines + dots) * sigilReveal * (0.75 + 0.35 * flicker2);

                // Faint warm fill so the inside reads as one shape.
                float disc = step(r, _RingRadius);
                float fill = disc * (0.02 + 0.08 * r * r) * sigilReveal;

                half3 c = _Color.rgb * (rings + fill) + _SigilColor.rgb * sigil;
                float flashShape = saturate(rings + sigil + disc * (1.0 - r) * 0.8);
                c += _FlashColor.rgb * _Flash * flashShape;
                c *= _Alpha * step(r, 1.0);
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
