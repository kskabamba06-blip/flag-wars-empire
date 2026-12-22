// The light of everything that is 3D: the sun or the moon with its shadows, light from the sky, haze and the look of the sky. Stage3D sets these numbers.
#ifndef WARS_LIGHT3_INCLUDED
#define WARS_LIGHT3_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half4 _W3SkyTop;   // the sky above you; a = stars
half4 _W3SkyLow;   // the sky at the horizon
half4 _W3Above;    // the light that comes from the sky
half4 _W3Below;    // the light that comes back from the ground
half4 _W3Haze;     // a = how thick it is, for each metre
half4 _W3Glow;     // the light around the sun
float4 _W3Way;     // the way to the sun, also when it is behind the ground
float4 _W3Look;    // x = how bright the picture is, y = night (0 to 1), z = lamps (0 to 1), w = the time in seconds
float4 _W3Wet;     // x = how far away the haze starts, y = snow on the roofs (0 to 1), z = 1 on the world map, where up is -z, w = 1 for the pictures in the windows, which have a light of their own

float W3Up(float3 v) { return _W3Wet.z > 0.5 ? -v.z : v.y; }

float W3Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float W3Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(W3Hash(i), W3Hash(i + float2(1, 0)), f.x), lerp(W3Hash(i + float2(0, 1)), W3Hash(i + float2(1, 1)), f.x), f.y);
}

float W3Rough(float2 p) { return W3Noise(p) * 0.5 + W3Noise(p * 2.13 + 7.7) * 0.3 + W3Noise(p * 4.37 + 3.1) * 0.2; }

half3 W3Sky(float3 way)
{
    half up = saturate(W3Up(way));
    half3 c = lerp(_W3SkyLow.rgb, _W3SkyTop.rgb, pow(up, 0.55));
    half near = saturate(dot(way, normalize(_W3Way.xyz)));
    c += _W3Glow.rgb * (pow(near, 6) * 0.25 + pow(near, 60) * 0.5) * _W3Glow.a;
    return c;
}

half W3Shadow(float3 ws, out half3 sun, out half3 way)
{
    if (_W3Wet.w > 0.5) { sun = half3(1.2, 1.12, 0.98); way = normalize(_W3Way.xyz); return 1; }
    Light l = GetMainLight(TransformWorldToShadowCoord(ws), ws, half4(1, 1, 1, 1));
    sun = l.color;
    way = l.direction;
    return l.shadowAttenuation;
}

// soft: leaves and snow get light from the side too
half3 W3Lit(half3 albedo, half3 n, float3 ws, half ao, half soft, out half shadow, out half3 sun, out half3 way)
{
    shadow = W3Shadow(ws, sun, way);
    half d = saturate((dot(n, way) + soft) / (1 + soft));
    half3 around = lerp(_W3Below.rgb, _W3Above.rgb, W3Up(n) * 0.5 + 0.5) * ao;
    return albedo * (sun * (d * shadow) + around);
}

half3 W3Hazy(half3 c, float3 ws)
{
    float3 way = ws - _WorldSpaceCameraPos;
    float far = length(way);
    half h = 1 - exp(-max(0, far - _W3Wet.x) * _W3Haze.a);
    half near = saturate(dot(way / far, normalize(_W3Way.xyz)));
    return lerp(c, _W3Haze.rgb + _W3Glow.rgb * _W3Glow.a * near * near * near * 0.35, h);
}

half3 W3Tone(half3 c)
{
    c *= _W3Look.x;
    return c < 0.55 ? c : 0.55 + 0.45 * (1 - exp((0.55 - c) / 0.45)); // strong colours stay as they are, and very bright ones never turn into white spots
}
#endif
