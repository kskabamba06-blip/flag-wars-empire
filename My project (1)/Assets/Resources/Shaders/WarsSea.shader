// The sea under the land, on the flat map and on the globe.
Shader "Wars/Sea"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"
            #include "WarsShadow.cginc"

            struct v2f { float4 pos : SV_POSITION; float2 lonLat : TEXCOORD0; float3 disc : TEXCOORD1; };

            // Waves that are as big on the screen from far away as from close by: two sizes that fade into each other while you zoom.
            float SeaWave(float2 p, float t) { return WarsNoise(p + t * float2(0.5, 0.2)) + 0.5 * WarsNoise(p * 2.3 - t * float2(0.4, 0.7)) + 0.25 * WarsNoise(p * 5.1 + t * float2(0.9, -0.6)); }

            float2 SeaSlope(float2 p, float t)
            {
                float h = SeaWave(p, t);
                return float2(SeaWave(p + float2(0.2, 0), t) - h, SeaWave(p + float2(0, 0.2), t) - h) * 5;
            }

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float front;
                float3 p = WarsProject(vertex.xy, front);
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.lonLat = vertex.xy;
                o.disc = float3(p.xy / max(_WarsGlobeTurn.z, 1), front);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.disc.z);
                float3 c = float3(0.48, 0.73, 0.94);
                if (_WarsReal > 0.5)
                {
                    float4 earth = WarsEarthAt(i.lonLat);
                    float3 painted = lerp(float3(0.006, 0.032, 0.095), float3(0.012, 0.085, 0.19), earth.a);
                    c = lerp(painted, earth.rgb * 1.5 + float3(0, 0.006, 0.016), _WarsPhoto);
                    // Slow, soft waves, only seen up close.
                    float near = saturate(1.2 - 14 * max(fwidth(i.lonLat.x), fwidth(i.lonLat.y)));
                    float2 w = i.lonLat;
                    float wave = WarsNoise(w * 7 + _Time.y * 0.25) * WarsNoise(w * 9 - _Time.y * 0.2);
                    c *= 1 + (wave - 0.25) * 0.4 * near;
                    float3 info = tex2D(_WarsInfo, WarsEarthUv(i.lonLat)).rgb;
                    c *= lerp(1, clamp(info.g * 2, 0.4, 1.6), 0.25);
                    float ice = WarsIceAt(i.lonLat);
                    if (_WarsEye.z > 0.5) // the flat map leans: the sun shines on the waves, and far water has the colour of the sky
                    {
                        float zoom = -log2(max(_WarsEye.w, 0.5) / 60), low = floor(zoom), t = _Time.y * 0.35;
                        float2 slope = lerp(SeaSlope(i.lonLat * exp2(low) * 1.6, t), SeaSlope(i.lonLat * exp2(low + 1) * 1.6, t), zoom - low) * 0.075;
                        slope *= saturate(1.5 - max(fwidth(i.lonLat.x), fwidth(i.lonLat.y)) * exp2(low) * 14); // no sparkling dots where the waves are smaller than a pixel
                        float3 n = normalize(float3(-slope, -1)), view = normalize(_WorldSpaceCameraPos - float3(i.lonLat, 0)), sun = normalize(float3(-0.35, 0.72, -0.6));
                        float3 half1 = normalize(sun + view);
                        float day = 1 - _WarsNight, open = 1 - ice;
                        float glint = pow(saturate(dot(n, half1)), 160) * 0.4 * _WarsEye.y + pow(saturate(dot(n, half1)), 20) * 0.025;
                        float sky = pow(1 - saturate(dot(n, view)), 4);
                        c *= 1 + dot(slope, float2(-0.5, 0.8)) * (0.08 + 0.5 * _WarsEye.y);
                        c += (glint * float3(1, 0.93, 0.78) + sky * float3(0.05, 0.11, 0.2)) * day * open * (0.25 + 0.75 * _WarsEye.y);
                    }
                    // The sea near the poles freezes in winter.
                    c = lerp(c, float3(0.6, 0.69, 0.78) * (0.8 + 0.3 * WarsNoise(w * 2.2) - 0.25 * step(0.93, 1 - abs(WarsNoise(w * 3.1) - WarsNoise(w * 3.7 + 9)))), ice * 0.85);
                    if (_WarsGlobe < 0.5 && _WarsNight > 0.001) c = WarsDark(c, 0, _WarsNight);
                }
                c *= 0.6 + 0.4 * WarsSun(float3(i.lonLat, 0));
                if (_WarsGlobe > 0.5) c = WarsGlobeLight(c, i.disc.xy, i.disc.z, 0.1, 0, WarsClouds(i.lonLat, i.disc.z));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
