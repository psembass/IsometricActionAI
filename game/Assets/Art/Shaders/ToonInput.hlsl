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

#endif
