// The look of the real Earth, shared by the land, sea and war map shaders. EarthBackdrop sets these.
#ifndef WARS_EARTH_INCLUDED
#define WARS_EARTH_INCLUDED

sampler2D _WarsEarth;    // the whole world, longitude across and latitude up
float _WarsPhoto;        // 1 = a satellite photo (land and sea), 0 = painted land with sea depth in alpha
float _WarsReal;         // 1 = realistic, 0 = plain colours

float WarsHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float WarsNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(WarsHash(i), WarsHash(i + float2(1, 0)), f.x),
                lerp(WarsHash(i + float2(0, 1)), WarsHash(i + float2(1, 1)), f.x), f.y);
}

float4 WarsEarthAt(float2 lonLat) { return tex2D(_WarsEarth, lonLat / float2(360, 180) + 0.5); }

// Fine grain, so land does not look blurry up close. It fades out when zoomed out.
float WarsGrain(float2 lonLat)
{
    float near = saturate(1.2 - 12 * max(fwidth(lonLat.x), fwidth(lonLat.y)));
    return 1 + (WarsNoise(lonLat * 5) * 0.6 + WarsNoise(lonLat * 13) * 0.4 - 0.5) * 0.35 * near;
}

// Real land with a wash of the country's colour over it.
float3 WarsLand(float3 tint, float2 lonLat, float strength)
{
    if (_WarsReal < 0.5) return tint;
    float3 earth = WarsEarthAt(lonLat).rgb;
    earth = lerp(earth, pow(earth, 0.75) * 1.25, _WarsPhoto) * WarsGrain(lonLat); // the photo's forests are very dark
    float light = dot(earth, float3(0.3, 0.59, 0.11));
    return lerp(earth, tint * (0.3 + 1.5 * light), strength);
}

// Sunlight and air on the globe. disc = position on the globe's face, from -1 to 1.
float3 WarsGlobeLight(float3 c, float2 disc, float front, float shine)
{
    if (_WarsReal < 0.5) return c;
    float3 n = normalize(float3(disc, max(front, 0)));
    float3 sun = normalize(float3(-0.45, 0.4, 0.8));
    float day = saturate(dot(n, sun) * 1.25 + 0.12);
    float glint = pow(saturate(dot(reflect(-sun, n), float3(0, 0, 1))), 30) * shine;
    float air = pow(1 - saturate(front), 2.5);
    return c * (0.06 + 1.1 * day) + glint * float3(0.5, 0.47, 0.4) + air * float3(0.1, 0.3, 0.75) * (0.15 + day);
}
#endif
