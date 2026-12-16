#ifndef GAME_TOON_FORWARD_PASS_INCLUDED
#define GAME_TOON_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    half3  normalWS   : TEXCOORD2;
    half   fogFactor  : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings ToonVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);

    output.positionCS = positions.positionCS;
    output.positionWS = positions.positionWS;
    output.normalWS = normals.normalWS;
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.fogFactor = ComputeFogFactor(positions.positionCS.z);
    return output;
}

// Hard light/shade split: the core of the cel look.
// The edge is widened to at least about a pixel on screen (fwidth), so small shapes far from
// the camera get a clean edge instead of flickering single-pixel shade specks.
half ToonStep(half value)
{
    half width = max(_ShadeSoftness, fwidth(value) * 0.75h);
    return smoothstep(_ShadeThreshold - width, _ShadeThreshold + width, value);
}

// A punctual or extra directional light, banded like the main light.
half3 ToonAdditionalLight(Light light, half3 normalWS, half3 albedo)
{
    half ndotl = dot(normalWS, light.direction) * 0.5h + 0.5h;
    half lit = ToonStep(ndotl * light.shadowAttenuation);
    // Only the facing is banded; distance falloff stays smooth so torch pools fade out
    // softly instead of ending in a hard ring.
    return albedo * light.color * lit * light.distanceAttenuation;
}

half4 ToonFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    OcclusionFadeClip(input.positionWS, input.positionCS);

    half4 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
    // Calm busy textures: pull each texel toward the texture's average colour (its
    // smallest mip). 1 keeps the texture as authored, 0 makes it a flat colour.
    half3 meanTexel = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, input.uv, 12).rgb;
    half3 albedo = lerp(meanTexel, texel.rgb, _DetailContrast) * _BaseColor.rgb;
    half alpha = texel.a * _BaseColor.a;
    #if defined(_ALPHATEST_ON)
        clip(alpha - _Cutoff);
    #endif

    // Painterly saturation push (Ravenswatch-style colours are rich, not photographic).
    half luma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
    albedo = max(0.0h, lerp(luma.xxx, albedo, _Saturation));

    half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

    InputData inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = viewDirWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    // Main light: half-lambert into a hard step, shadows folded into the same step.
    Light mainLight = GetMainLight(inputData.shadowCoord, input.positionWS, inputData.shadowMask);
    half ndotl = dot(normalWS, mainLight.direction) * 0.5h + 0.5h;
    half lit = ToonStep(ndotl * mainLight.shadowAttenuation);

    half3 ambient = SampleSH(normalWS) * _AmbientStrength;
    half3 color = albedo * (ambient + lerp(_ShadowColor.rgb, mainLight.color, lit));

    #if defined(_ADDITIONAL_LIGHTS)
        uint lightCount = GetAdditionalLightsCount();
        #if USE_CLUSTER_LIGHT_LOOP
            for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
            {
                CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                Light light = GetAdditionalLight(lightIndex, input.positionWS, inputData.shadowMask);
                color += ToonAdditionalLight(light, normalWS, albedo);
            }
        #endif
        LIGHT_LOOP_BEGIN(lightCount)
            Light light = GetAdditionalLight(lightIndex, input.positionWS, inputData.shadowMask);
            color += ToonAdditionalLight(light, normalWS, albedo);
        LIGHT_LOOP_END
    #endif

    // Rim: a thin bright edge on the lit side keeps characters readable on dark ground.
    half fresnel = 1.0h - saturate(dot(normalWS, viewDirWS));
    half rimValue = pow(fresnel, _RimPower);
    half rimWidth = max(0.02h, fwidth(rimValue));
    half rim = smoothstep(_RimThreshold, _RimThreshold + rimWidth, rimValue) * (0.35h + 0.65h * lit);
    color += _RimColor.rgb * _RimColor.a * rim;

    color += _EmissionColor.rgb;
    color = MixFog(color, input.fogFactor);
    return half4(color, alpha);
}

#endif
