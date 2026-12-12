// Flat map or globe. The map editor sets these for every Wars shader at once.
#ifndef WARS_PROJECTION_INCLUDED
#define WARS_PROJECTION_INCLUDED

float _WarsGlobe;        // 0 = flat map, 1 = globe
float4 _WarsGlobeTurn;   // x = longitude and y = latitude in the middle of the view (radians), z = radius

// Turns (longitude, latitude) in degrees into a map position. front < 0 means the far side of the globe.
float3 WarsProject(float2 lonLat, out float front)
{
    front = 1;
    if (_WarsGlobe < 0.5) return float3(lonLat, 0);
    float lon = radians(lonLat.x) - _WarsGlobeTurn.x;
    float lat = radians(lonLat.y);
    float sinMid = sin(_WarsGlobeTurn.y), cosMid = cos(_WarsGlobeTurn.y);
    front = sinMid * sin(lat) + cosMid * cos(lat) * cos(lon);
    return float3(cos(lat) * sin(lon), cosMid * sin(lat) - sinMid * cos(lat) * cos(lon), 0) * _WarsGlobeTurn.z;
}
#endif
