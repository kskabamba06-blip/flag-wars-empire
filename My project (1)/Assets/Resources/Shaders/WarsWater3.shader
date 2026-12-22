// Water with small waves, the sky in it, and foam at the shore. Vertex colour: red = how close the shore is, green = ice floes.
Shader "Wars/Water3"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.05, 0.25, 0.38, 1)
        _Shallow ("Shallow", Color) = (0.2, 0.55, 0.6, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "WarsLight3.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 color : COLOR; };
            struct V { float4 cs : SV_POSITION; half4 color : COLOR; float3 ws : TEXCOORD0; };

            V Vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.color = v.color;
                return o;
            }

            float Wave(float2 p, float t)
            {
                return W3Noise(p * 0.35 + float2(t * 0.35, t * 0.12)) + 0.5 * W3Noise(p * 0.9 - float2(t * 0.3, -t * 0.5)) + 0.22 * W3Noise(p * 2.3 + float2(-t * 0.7, t * 0.6));
            }

            half4 Frag(V i) : SV_Target
            {
                float2 p = i.ws.xz;
                float t = _W3Look.w, e = 0.35, px = max(fwidth(p.x), fwidth(p.y));
                float h = Wave(p, t);
                float2 slope = float2(Wave(p + float2(e, 0), t) - h, Wave(p + float2(0, e), t) - h) / e;
                half3 n = normalize(half3(-slope.x * 0.32, 1, -slope.y * 0.32) + half3(0, px * 1.5, 0));
                half3 view = normalize(_WorldSpaceCameraPos - i.ws);
                half shore = i.color.r, shadow;
                half3 sun, way, base = lerp(_Deep.rgb, _Shallow.rgb, saturate(shore * 1.1 + (h - 0.8) * 0.15));
                half3 lit = W3Lit(base, half3(0, 1, 0), i.ws, 1, 0, shadow, sun, way);
                half fresnel = 0.05 + 0.95 * pow(1 - saturate(dot(n, view)), 4);
                half3 way2 = reflect(-view, n);
                way2.y = abs(way2.y);
                lit = lerp(lit, W3Sky(way2), saturate(fresnel));
                half3 half1 = normalize(way + view);
                lit += sun * shadow * pow(saturate(dot(n, half1)), 240) * 2.2;
                half foam = saturate((sin(shore * 26 - t * 1.6 + 3 * W3Noise(p * 0.7)) * 0.5 + 0.35) * saturate(shore * 3 - 1.7)) * saturate(W3Noise(p * 1.9 + t * 0.2) * 2 - 0.4);
                foam = max(foam, saturate(shore * 9 - 8.1));
                foam = max(foam, step(0.93, h / 1.72 + 0.12 * W3Noise(p * 3)) * 0.35);
                lit = lerp(lit, half3(0.92, 0.96, 1) * (sun * shadow * 0.8 + _W3Above.rgb), foam * 0.85);
                return half4(W3Tone(W3Hazy(lit, i.ws)), 1);
            }
            ENDHLSL
        }
    }
}
