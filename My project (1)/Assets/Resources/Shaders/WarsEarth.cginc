// The look of the real Earth, shared by the land, sea and war map shaders. EarthBackdrop sets these.
#ifndef WARS_EARTH_INCLUDED
#define WARS_EARTH_INCLUDED

sampler2D _WarsEarth;    // the whole world, longitude across and latitude up
#ifndef WARS_PROJECTION_INCLUDED
sampler2D _WarsInfo;     // red = height (1 = 8 km), green = sunlight and shadow on the mountains (half = flat), blue = city lights
#endif
sampler2D _WarsLakes;    // the lakes: the shore is at half
float _WarsBlurry;       // the mip level of the Earth where one pixel is about 2 degrees
float _WarsPhoto;        // 1 = a satellite photo (land and sea), 0 = painted land with sea depth in alpha
float _WarsReal;         // 1 = realistic, 0 = plain colours
float _WarsSnow;         // 0 = no seasons, otherwise 1 + how much winter it is in the north (0 = July, 1 = January)
float _WarsNight;        // 0 = day, 1 = night
float _WarsLights;       // how many city lights there are: none long ago, all of them today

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

float2 WarsEarthUv(float2 lonLat) { return lonLat / float2(360, 180) + 0.5; }
float4 WarsEarthAt(float2 lonLat) { return tex2D(_WarsEarth, WarsEarthUv(lonLat)); }

// Fine grain, so land does not look blurry up close. It fades out when zoomed out. size = degrees in one pixel.
float WarsGrainFor(float2 lonLat, float size)
{
    float near = saturate(1.2 - 12 * size), closer = saturate(1.2 - 40 * size);
    float grain = (WarsNoise(lonLat * 5) * 0.6 + WarsNoise(lonLat * 13) * 0.4 - 0.5) * 0.28 * near;
    return 1 + grain + (WarsNoise(lonLat * 31) * 0.5 + WarsNoise(lonLat * 67) * 0.5 - 0.5) * 0.22 * closer;
}

float WarsGrain(float2 lonLat) { return WarsGrainFor(lonLat, max(fwidth(lonLat.x), fwidth(lonLat.y))); }

float WarsSquare(float x) { return x * x; }

// How white the ground is, from 0 to 1. The snow comes down from the pole and the mountains in winter.
float WarsSnowAt(float2 lonLat, float height)
{
    if (_WarsSnow < 0.5) return 0;
    float winter = saturate(_WarsSnow - 1);
    if (lonLat.y < 0) winter = 1 - winter; // July is winter in the south
    float far = abs(lonLat.y);
    float snowLine = lerp(80, 47, winter); // snow lies on flat land above this latitude
    if (lonLat.y > 0)
    {
        // The warm Atlantic keeps the west of Europe green, and so does the Pacific on the coast of America. Asia is cold.
        snowLine += winter * 9 * exp(-WarsSquare((lonLat.x - 2) / 16));
        snowLine += winter * 7 * exp(-WarsSquare((lonLat.x + 127) / 8));
        snowLine -= winter * 3 * exp(-WarsSquare((lonLat.x - 100) / 45));
    }
    float cold = far + height * 8 * lerp(6.2, 8.5, winter) + (WarsNoise(lonLat * 0.7) + WarsNoise(lonLat * 2.3) * 0.6 + WarsNoise(lonLat * 8) * 0.3 - 0.95) * 3.5;
    return smoothstep(snowLine - 2.5, snowLine + 4, cold);
}

// The frozen sea near the poles. The warm Gulf Stream keeps it far from Norway.
float WarsIceAt(float2 lonLat)
{
    if (_WarsSnow < 0.5) return 0;
    float winter = saturate(_WarsSnow - 1);
    bool north = lonLat.y > 0;
    if (!north) winter = 1 - winter;
    float edge = north ? lerp(83, 70, winter) + 9 * exp(-WarsSquare((lonLat.x - 12) / 32)) - winter * 8 * exp(-WarsSquare((lonLat.x + 75) / 22)) : lerp(71, 61, winter);
    float bays = WarsNoise(lonLat * 0.25) * 4 + WarsNoise(lonLat * 0.9) * 2 + WarsNoise(lonLat * 4) * 0.8 - 3.4;
    return smoothstep(edge - 0.6, edge + 1.2, abs(lonLat.y) + bays);
}

// Real land with a wash of the country's colour over it.
float3 WarsLand(float3 tint, float2 lonLat, float strength)
{
    if (_WarsReal < 0.5) return tint;
    float3 earth = WarsEarthAt(lonLat).rgb;
    earth = lerp(earth, pow(earth, 0.75) * 1.25, _WarsPhoto) * WarsGrain(lonLat); // the photo's forests are very dark
    earth *= float3(1.07, 1.01, 0.92); // warm sunlight
    float light = dot(earth, float3(0.3, 0.59, 0.11));
    return lerp(earth, tint * (0.3 + 1.5 * light), strength);
}

// Night: everything is dark blue, and the cities shine.
float3 WarsDark(float3 c, float lights, float night)
{
    float grey = dot(c, float3(0.3, 0.59, 0.11));
    float3 dark = lerp(c, grey, 0.45) * float3(0.1, 0.13, 0.22);
    lights = saturate((lights - 0.04) * 1.2) * _WarsLights;
    dark += lights * float3(1.35, 0.85, 0.38) + lights * lights * float3(0.7, 0.75, 0.7);
    return lerp(c, dark, night);
}

// Sunlight and air on the globe. disc = position on the globe's face, from -1 to 1.
float3 WarsGlobeLight(float3 c, float2 disc, float front, float shine, float lights, float cloud)
{
    if (_WarsReal < 0.5) return c;
    float3 n = normalize(float3(disc, max(front, 0)));
    float3 sun = normalize(float3(-0.5, 0.35, 0.62));
    float up = dot(n, sun), day = saturate(up * 1.2 + 0.1);
    float glint = pow(saturate(dot(reflect(-sun, n), float3(0, 0, 1))), 30) * shine * (1 - cloud);
    float air = pow(1 - saturate(front), 2.5);
    c = lerp(c, float3(0.8, 0.83, 0.88), cloud);
    float3 lit = c * (0.02 + 1.15 * day) * lerp(float3(1.25, 0.85, 0.6), float3(1, 1, 1), saturate(up * 3 + 0.3)); // the evening is orange
    lit = lerp(WarsDark(c, lights * (1 - cloud * 0.8), 1) * 0.6, lit, smoothstep(-0.12, 0.14, up));
    return lit + glint * float3(0.5, 0.47, 0.4) + air * float3(0.1, 0.3, 0.75) * (0.1 + day);
}

// Thin clouds that drift round the globe.
float WarsClouds(float2 lonLat, float front)
{
    if (_WarsReal < 0.5) return 0;
    float lat = radians(lonLat.y), lon = radians(lonLat.x) + _Time.y * 0.004;
    float3 p = float3(cos(lat) * cos(lon), cos(lat) * sin(lon), sin(lat)); // on a ball, so there is no seam and no squeezing at the poles
    float2 a = p.xy * 2.2 + p.z * float2(3.1, 1.7), b = p.yz * 2.6 + p.x * float2(1.3, 2.9);
    float2 bend = float2(WarsNoise(a * 1.5 + 7), WarsNoise(b * 1.5 + 3)) * 1.6;
    float n = WarsNoise(a * 2 + bend) * 0.5 + WarsNoise(b * 4.3 + bend * 1.7) * 0.28 + WarsNoise(a * 9 + bend * 3) * 0.14 + WarsNoise(b * 21 + bend * 4) * 0.08;
    float belt = 0.06 * cos(lat * 6) ; // more clouds at the equator and around 60 degrees
    return smoothstep(0.52, 0.8, n + belt) * 0.75 * saturate(front * 3);
}
#endif
