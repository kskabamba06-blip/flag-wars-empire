// Lines with the same thickness on screen at any zoom, and round ends.
// Each piece is a quad: both corners of an end share a position and are pushed sideways here.
#ifndef WARS_LINE_INCLUDED
#define WARS_LINE_INCLUDED

float _Pixels;

// across = -1 to 1 sideways, along and len are in half-thicknesses
struct LineV2f { float4 pos : SV_POSITION; float front : TEXCOORD0; float3 shape : TEXCOORD1; };

// vertex = this end, other = the far end, side.x = -1 or 1, side.y = 1 at the first end and -1 at the last
LineV2f vert (float4 vertex : POSITION, float2 other : TEXCOORD0, float2 side : TEXCOORD1)
{
    LineV2f o;
    float otherFront;
    float4 a = UnityObjectToClipPos(float4(WarsProject(vertex.xy, o.front), 1));
    float4 b = UnityObjectToClipPos(float4(WarsProject(other, otherFront), 1));
    float2 along = (b.xy / b.w - a.xy / a.w) * _ScreenParams.xy * 0.5; // pixels
    float len = length(along);
    along = len > 1e-4 ? along / len : float2(1, 0);
    // Lines lie on the land: they are pulled a little towards the camera, so no hill between their two ends hides them.
    if (_WarsGlobe < 0.5)
    {
        float3 at = WarsProject(vertex.xy, otherFront);
        at += normalize(_WorldSpaceCameraPos - at) * _WarsEye.x * 0.02;
        float4 closer = mul(UNITY_MATRIX_VP, float4(at, 1));
        a.z = closer.z / closer.w * a.w;
        len = b.w > 0.001 && a.w > 0.001 ? len : 0;
    }
    float halfWidth = _Pixels * 0.5 + 1; // one extra pixel for smooth edges
    float2 push = float2(-along.y, along.x) * side.x * side.y - along;
    a.xy += push * halfWidth * 2 / _ScreenParams.xy * a.w;
    float l = len / halfWidth;
    o.pos = a;
    o.shape = float3(side.x, side.y > 0 ? -1 : l + 1, l);
    return o;
}

// 0 in the middle of the line, 1 at its edge.
float WarsLineDistance(LineV2f i)
{
    return length(float2(i.shape.x, i.shape.y - clamp(i.shape.y, 0, i.shape.z)));
}
#endif
