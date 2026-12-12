// Paints a believable Earth once, when no satellite photo is installed:
// deserts, forests, ice and shaded mountains in the colour, and sea depth in alpha.
Shader "Hidden/Wars/EarthPaint"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsEarth.cginc"

            float Layers(float2 p)
            {
                float sum = 0, size = 0.5;
                for (int i = 0; i < 6; i++) { sum += WarsNoise(p) * size; p = p * 2.03 + 17.1; size *= 0.5; }
                return sum;
            }

            // A soft oval patch: x and y are its middle, z and w its half sizes in degrees.
            float Patch(float2 p, float4 o) { float2 d = (p - o.xy) / o.zw; return exp(-dot(d, d) * 1.2); }

            // A soft line of mountains between two points.
            float Range(float2 p, float2 a, float2 b, float width)
            {
                float2 d = b - a;
                float2 q = (p - a - d * saturate(dot(p - a, d) / dot(d, d))) / width;
                return exp(-dot(q, q));
            }

            float Mountains(float2 p)
            {
                float m = Range(p, float2(-125, 58), float2(-106, 34), 5) + Range(p, float2(-104, 27), float2(-92, 15), 2.5);
                m += Range(p, float2(-78, 4), float2(-69, -18), 3) + Range(p, float2(-69, -18), float2(-72, -50), 2.2);
                m += Range(p, float2(6, 45), float2(15, 47), 1.8) + Range(p, float2(60, 50), float2(60, 68), 1.6);
                m += Range(p, float2(38, 42), float2(50, 36), 2) + Range(p, float2(50, 33), float2(60, 28), 2.5);
                m += Range(p, float2(72, 36), float2(95, 29), 3.5) + Patch(p, float4(88, 33, 11, 4)) * 0.8;
                m += Range(p, float2(75, 42), float2(95, 48), 2.5) + Range(p, float2(38, 4), float2(38, 13), 3);
                m += Range(p, float2(-6, 32), float2(7, 35), 1.6) + Range(p, float2(7, 61), float2(17, 68), 2);
                m += Range(p, float2(100, 60), float2(155, 66), 5) * 0.7 + Range(p, float2(146, -37), float2(148, -22), 1.5) * 0.5;
                m += Range(p, float2(28, -30), float2(32, -22), 2) * 0.6 + Range(p, float2(168, -45), float2(172, -42), 1.2);
                return saturate(m);
            }

            float Height(float2 p, float mountains)
            {
                float ridges = 1 - abs(Layers(p * 0.42) * 2 - 1);
                return Layers(p * 0.25) * 0.25 + ridges * ridges * (0.18 + mountains * 1.5);
            }

            float4 frag (v2f_img i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(360, 180);
                float2 wobble = float2(Layers(p * 0.12), Layers(p * 0.12 + 50)) * 9 - 4.5;
                float2 q = p + wobble;
                float patchy = Layers(p * 0.35 + 9);

                float dry = Patch(q, float4(8, 24, 27, 9)) + Patch(q, float4(47, 24, 13, 10)) + Patch(q, float4(62, 34, 12, 8));
                dry += Patch(q, float4(62, 43, 14, 5)) + Patch(q, float4(86, 40, 13, 4)) + Patch(q, float4(106, 43, 13, 4));
                dry += Patch(q, float4(131, -25, 14, 8)) + Patch(q, float4(19, -24, 6, 7)) + Patch(q, float4(-110, 33, 9, 7));
                dry += Patch(q, float4(-69, -24, 3, 9)) + Patch(q, float4(-69, -43, 4, 7)) + Patch(q, float4(72, 27, 5, 4)) + Patch(q, float4(47, 6, 5, 6)) * 0.7;
                dry = saturate(dry * (0.75 + 0.5 * patchy));
                float wet = Patch(q, float4(-62, -4, 15, 11)) + Patch(q, float4(20, 0, 13, 6)) + Patch(q, float4(112, 2, 25, 11)) + Patch(q, float4(97, 20, 7, 7)) * 0.7;

                float3 grass = lerp(float3(0.42, 0.46, 0.25), float3(0.32, 0.42, 0.2), patchy);
                float3 jungle = lerp(float3(0.1, 0.25, 0.1), float3(0.16, 0.32, 0.13), patchy);
                float3 taiga = lerp(float3(0.15, 0.24, 0.15), float3(0.24, 0.31, 0.2), patchy);
                float3 sand = lerp(float3(0.75, 0.6, 0.39), float3(0.88, 0.76, 0.55), patchy);
                float3 tundra = lerp(float3(0.44, 0.42, 0.33), float3(0.55, 0.53, 0.45), patchy);
                float north = abs(q.y);

                float3 c = grass;
                c = lerp(c, taiga, smoothstep(46, 55, north));
                c = lerp(c, jungle, saturate(wet * 1.2));
                c = lerp(c, sand, smoothstep(0.15, 0.65, dry));
                c = lerp(c, tundra, smoothstep(64, 70, north));

                // Light from the north-west, as on a printed relief map.
                float m = Mountains(p + wobble * 0.25);
                const float gap = 0.12;
                float h = Height(p, m);
                float slope = (Height(p + float2(gap, 0), m) - h) - (Height(p + float2(0, gap), m) - h);
                c = lerp(c, float3(0.42, 0.36, 0.29), saturate(m * 0.7) * smoothstep(0.1, 0.7, h));
                float ice = saturate(smoothstep(74, 79, north) + Patch(p, float4(-41, 73, 13, 10)) * 2.2 - 0.35);
                float snow = smoothstep(1.0, 1.3, h + m * 0.3 + north * 0.004);
                c = lerp(c, float3(0.93, 0.95, 0.98), max(ice, snow * 0.9));
                c *= clamp(1 + slope * 5, 0.5, 1.5);

                float depth = saturate(Layers(p * 0.06 + 3) * 1.5 - 0.3 + (Layers(p * 0.5) - 0.5) * 0.3);
                return float4(GammaToLinearSpace(saturate(c)), depth);
            }
            ENDCG
        }
    }
}
