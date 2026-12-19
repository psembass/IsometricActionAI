#ifndef GAME_TOON_INPUT_INCLUDED
#define GAME_TOON_INPUT_INCLUDED

// Shared per-material data for Game/ToonLit. Every pass includes this file so the
// UnityPerMaterial buffer is identical in all passes (SRP Batcher compatible).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _ShadowColor;
    half4 _RimColor;
    half4 _EmissionColor;
    half _ShadeThreshold;
    half _ShadeSoftness;
    half _AmbientStrength;
    half _RimPower;
    half _RimThreshold;
    half _Cutoff;
    half _Saturation;
    half _DetailContrast;
CBUFFER_END

// Wall fade (dungeon-scene design.md decision 15). Globals set by OcclusionFadeCenter:
// xyz of the centre in world space; radius, soft edge width and margin in metres.
// Game.Visuals.OcclusionFade computes the same amount on the CPU; keep the two in step.
float4 _OcclusionFadeCenter;
float4 _OcclusionFadeParams;

static const float OcclusionBayer4x4[16] =
{
     0.0,  8.0,  2.0, 10.0,
    12.0,  4.0, 14.0,  6.0,
     3.0, 11.0,  1.0,  9.0,
    15.0,  7.0, 13.0,  5.0
};

// Discards the pixel, by an ordered dither, where it stands between the camera and the
// fade centre. Only materials with _OCCLUSION_FADE on do anything.
void OcclusionFadeClip(float3 positionWS, float4 positionCS)
{
    #if defined(_OCCLUSION_FADE)
        float radius = _OcclusionFadeParams.x;
        float3 forward = IsPerspectiveProjection()
            ? normalize(_OcclusionFadeCenter.xyz - _WorldSpaceCameraPos)
            : GetViewForwardDir();
        float3 offset = positionWS - _OcclusionFadeCenter.xyz;
        float alongTowardCamera = -dot(offset, forward);
        float distanceFromLine = length(offset + alongTowardCamera * forward);
        float inner = min(max(0.0, radius - max(0.0, _OcclusionFadeParams.y)), radius - 0.0001);
        float amount = (radius > 0.0 && alongTowardCamera > _OcclusionFadeParams.z)
            ? 1.0 - smoothstep(inner, radius, distanceFromLine)
            : 0.0;
        uint2 cell = uint2(positionCS.xy) % 4u;
        float threshold = (OcclusionBayer4x4[cell.y * 4u + cell.x] + 0.5) / 16.0;
        clip(threshold - amount);
    #endif
}

#endif
