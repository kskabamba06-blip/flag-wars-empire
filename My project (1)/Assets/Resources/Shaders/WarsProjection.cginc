// Flat map or globe. The map editor sets these for every Wars shader at once.
#ifndef WARS_PROJECTION_INCLUDED
#define WARS_PROJECTION_INCLUDED

float _WarsGlobe;        // 0 = flat map, 1 = globe
float4 _WarsGlobeTurn;   // x = longitude and y = latitude in the middle of the view (radians), z = radius
float4 _WarsLift;        // x = how many degrees a mountain of 8 km sticks out of the flat map, y = how blurry the heights are
float4 _WarsEye;         // x = from the camera to the middle of the view, y = how much it leans (0 to 1), z = 1 on the flat map, w = half the height of the view
sampler2D _WarsInfo;     // red = height (1 = 8 km), green = sunlight and shadow on the mountains (half = flat), blue = city lights

// From 0 (the sea) to 1 (8 km)
float WarsHeight(float2 lonLat) { return max(0, tex2Dlod(_WarsInfo, float4(lonLat / float2(360, 180) + 0.5, 0, _WarsLift.y)).r - 0.016); }

// Turns (longitude, latitude) in degrees into a map position. front < 0 means the far side of the globe.
float3 WarsProject(float2 lonLat, out float front)
{
    front = 1;
    if (_WarsGlobe < 0.5) return float3(lonLat, _WarsLift.x > 0 ? -WarsHeight(lonLat) * _WarsLift.x : 0);
    float lon = radians(lonLat.x) - _WarsGlobeTurn.x;
    float lat = radians(lonLat.y);
    float sinMid = sin(_WarsGlobeTurn.y), cosMid = cos(_WarsGlobeTurn.y);
    front = sinMid * sin(lat) + cosMid * cos(lat) * cos(lon);
    return float3(cos(lat) * sin(lon), cosMid * sin(lat) - sinMid * cos(lat) * cos(lon), 0) * _WarsGlobeTurn.z;
}
#endif
