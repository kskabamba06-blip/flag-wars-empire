// The sky over the flat map: 0 = shadows of the clouds on the ground, 1 = the clouds, 2 = haze far away and a warm light.
Shader "Wars/Cloud"
{
    Properties { _Part ("Part", Float) = 0 _Test ("Depth test", Float) = 4 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [_Test] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"

            sampler2D _WarsSoft;
            float4 _WarsSky; // x = how high the clouds are, y = how many there are, z = how far the map is turned, w = the small copy of the heights that is 256 wide
            float _WarsNight, _Part;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; float4 screen : TEXCOORD1; };

            // Clouds in groups with open sky between them. They drift to the east.
            float Clouds(float2 p, float blur)
            {
                float t = _Time.y;
                blur += 1.3 * saturate((_WarsEye.w - 14) / 30); // smooth from far away
                // The hills in the picture stand in rows. Bent and turned, no straight edge can be seen.
                float2 bend = float2(tex2Dbias(_WarsSoft, float4(p.yx * 0.0065 + 0.17, 0, blur + 3)).r, tex2Dbias(_WarsSoft, float4(p * 0.0065 + 0.63, 0, blur + 3)).r) - 0.5;
                // Most clouds are over the sea, so that the countries can be seen. Bent like the clouds and without a hard end, or the squares of the small picture can be seen.
                float land = tex2Dlod(_WarsInfo, float4((p + bend * 7) / float2(360, 180) + 0.5, 0, _WarsSky.w)).r;
                land /= land + 0.02;
                p = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) + bend * 22;
                float groups = tex2Dbias(_WarsSoft, float4(p * 0.0042 + float2(-t * 0.00006, 0.31), 0, blur)).r;
                float form = tex2Dbias(_WarsSoft, float4(p * 0.0125 + float2(-t * 0.00044, 0), 0, blur + 1.6)).r;
                float fine = tex2Dbias(_WarsSoft, float4(p * 0.041 + float2(-t * 0.00094, t * 0.0002), 0, blur + 1.8)).r;
                float tiny = tex2Dbias(_WarsSoft, float4(p * 0.19 + float2(-t * 0.002, 0.4), 0, blur + 1.8)).r;
                float much = form * 0.7 + fine * 0.22 + tiny * 0.08 * saturate(1.6 - _WarsEye.w / 20) + 0.04 * saturate(_WarsEye.w / 20 - 0.6) + (groups - 0.5) * 0.7 - 0.71;
                return smoothstep(-0.02, 0.26, much - land * 0.1);
            }

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float front;
                if (_Part > 1.5) { o.pos = float4(vertex.xy, 0.5, 1); o.at = float2(vertex.x, vertex.y * _ProjectionParams.x); o.screen = o.pos; return o; }
                float3 p = _Part < 0.5 ? WarsProject(vertex.xy, front) : mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.at = p.xy;
                o.screen = o.pos;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float day = 1 - _WarsNight;
                if (_Part < 0.5) // the sun stands in the north west, so the shadows fall to the south east
                {
                    float a = Clouds(i.at + float2(-0.66, 0.55) * _WarsSky.x, 1.5) * _WarsSky.y;
                    return float4(0, 0.004, 0.012, 1) * a * 0.34 * (0.3 + 0.7 * day);
                }
                if (_Part < 1.5)
                {
                    float a = Clouds(i.at, 0), to = Clouds(i.at + float2(-0.5, 0.42) * (0.4 + 0.02 * _WarsEye.w), 1);
                    float lit = saturate(0.8 + (a - to) * 0.9 - a * 0.12);
                    float3 c = lerp(lerp(float3(0.42, 0.5, 0.64), float3(1.08, 1.03, 0.95), lit), float3(0.05, 0.07, 0.13), _WarsNight);
                    float edge = saturate((1 - max(abs(i.screen.x), abs(i.screen.y)) / i.screen.w) * 40 + 1);
                    a *= _WarsSky.y * 0.66 * edge * (0.55 + 0.45 * a);
                    return float4(c * a, a);
                }
                // How far the ground is under this pixel, compared with the middle of the view.

                float2 look = i.at * float2(_ScreenParams.x / _ScreenParams.y, 1) * 0.268; // the tangent of 15 degrees
                float lean = _WarsEye.y * 0.8727, down = cos(lean) - look.y * sin(lean);
                float away = cos(lean) / max(down, 0.08); // 1 in the middle
                float haze = 1 - exp(-max(0, away - 1.08) * 1.15);
                float sun = saturate(0.55 - look.x * 1.1); // brighter towards the sun
                float3 air = lerp(lerp(float3(0.36, 0.5, 0.68), float3(0.86, 0.74, 0.56), sun * 0.75), float3(0.02, 0.035, 0.08), _WarsNight);
                haze *= 0.72 * saturate(1.35 - _WarsEye.w / 75);
                return float4(air * haze, haze);
            }
            ENDCG
        }
    }
}
