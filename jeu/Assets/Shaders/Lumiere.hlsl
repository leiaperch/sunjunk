#ifndef COOP_LUMIERE
#define COOP_LUMIERE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Couleurs globales, réglées par Mood.
float4 _CoopSky, _CoopGround, _CoopSun, _CoopHaze, _CoopRim;
float4 _CoopHazeRange;

float CoopShadow(float3 positionWS)
{
    float4 coord = TransformWorldToShadowCoord(positionWS);
    float s = MainLightRealtimeShadow(coord);
    return lerp(s, 1.0h, GetMainLightShadowFade(positionWS));
}

float3 CoopLight(float3 n, float3 positionWS)
{
    Light sun = GetMainLight();
    float lit = smoothstep(-0.12h, 0.75h, dot(n, sun.direction)) * CoopShadow(positionWS);
    float3 fill = lerp(_CoopGround.rgb, _CoopSky.rgb, n.y * 0.5h + 0.5h);
    return fill + _CoopSun.rgb * lit;
}

float3 CoopHaze(float3 colour, float3 positionWS)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    float k = saturate((d - _CoopHazeRange.x) * _CoopHazeRange.y);
    return lerp(colour, _CoopHaze.rgb, k * k * _CoopHaze.a);
}

float CoopHash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float CoopNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(CoopHash(i), CoopHash(i + float2(1, 0)), f.x), lerp(CoopHash(i + float2(0, 1)), CoopHash(i + 1), f.x), f.y);
}
#endif
