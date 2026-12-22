// The sky: its colours, the sun or the moon, stars and soft clouds.
Shader "Wars/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Background" "Queue" = "Geometry+30" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "WarsLight3.hlsl"
            struct V { float4 cs : SV_POSITION; float3 way : TEXCOORD0; };

            V Vert(float4 pos : POSITION)
            {
                V o;
                o.way = pos.xyz;
                float4 cs = TransformWorldToHClip(_WorldSpaceCameraPos + pos.xyz * 100);
                #if UNITY_REVERSED_Z
                cs.z = cs.w * 0.000001;
                #else
                cs.z = cs.w * 0.999999;
                #endif
                o.cs = cs;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 way = normalize(i.way), sun = normalize(_W3Way.xyz);
                half3 c = W3Sky(way);
                half night = _W3Look.y;
                float2 s = way.xz / (abs(way.y) + 0.35) * 60;
                half star = step(0.992, W3Hash(floor(s))) * saturate(1 - length(frac(s) - 0.5) * 3.2);
                half3 extra = star * _W3SkyTop.a * saturate(way.y * 4) * (0.5 + 0.5 * sin(_W3Look.w * 2 + W3Hash(floor(s) + 1) * 40));
                half disc = smoothstep(0.9988, 0.9992, dot(way, sun));
                float3 moon = normalize(float3(-0.45, 0.42, 0.8));
                half m = dot(way, moon);
                half face = smoothstep(0.9990, 0.9993, m) * night;
                extra += disc * half3(1.6, 1.4, 1.0) * (1 - night) + face * half3(0.9, 0.94, 1.05) * (0.75 + 0.35 * W3Noise(way.xy * 260));
                extra += pow(saturate(m), 180) * 0.22 * night * half3(0.6, 0.7, 1);
                // clouds
                float2 p = way.xz / max(0.06, way.y + 0.1) * 1.5 + float2(_W3Look.w * 0.012, 0);
                half cloud = saturate((W3Rough(p) * 0.65 + W3Rough(p * 2.7 + 4) * 0.35 - 0.5) * 3.4) * saturate(way.y * 7);
                half3 white = _W3Above.rgb * 1.1 + _W3Glow.rgb * 0.7;
                c = lerp(c, white, cloud * 0.7);
                return half4(W3Tone(c) + extra * (1 - cloud * 0.8), 1);
            }
            ENDHLSL
        }
    }
}
