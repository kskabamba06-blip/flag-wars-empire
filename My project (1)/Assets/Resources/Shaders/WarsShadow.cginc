// The shadows of the 3D models, for the shaders of the map. URP makes the picture with the shadows; here it is only read.
#ifndef WARS_SHADOW_INCLUDED
#define WARS_SHADOW_INCLUDED
#if defined(_MAIN_LIGHT_SHADOWS)
Texture2D _MainLightShadowmapTexture;
SamplerComparisonState sampler_LinearClampCompare;
float4x4 _MainLightWorldToShadow[5];
float4 _MainLightShadowParams, _MainLightShadowmapSize;
#endif

// 1 = in the sun, less = in the shadow
float WarsSun(float3 world)
{
    #if defined(_MAIN_LIGHT_SHADOWS)
    if (_WarsEye.z < 0.5) return 1;
    float4 at = mul(_MainLightWorldToShadow[0], float4(world, 1));
    if (any(at.xy < 0.001) || any(at.xy > 0.999) || at.z <= 0 || at.z >= 1) return 1;
    float2 step = _MainLightShadowmapSize.xy * 0.75;
    float sum = 0;
    [unroll] for (int k = 0; k < 4; k++) sum += _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy + step * float2((k & 1) * 2 - 1, (k >> 1) * 2 - 1), at.z);
    return lerp(1, sum * 0.25, _MainLightShadowParams.x);
    #else
    return 1;
    #endif
}
#endif
