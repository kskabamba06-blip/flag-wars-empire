// The ground around the town: sand, grass or snow. Vertex colour: red = trodden earth, green = field grass, blue = wet shore, alpha = rock.
Shader "Wars/Ground"
{
    Properties
    {
        _Base ("Ground", Color) = (0.87, 0.72, 0.47, 1)
        _Second ("Second colour", Color) = (0.8, 0.62, 0.37, 1)
        _Grass ("Grass", Color) = (0.42, 0.6, 0.27, 1)
        _Rock ("Rock", Color) = (0.55, 0.45, 0.36, 1)
        _Kind ("x = how green, y = 0 sand 1 grass 2 snow", Vector) = (0, 0, 0, 0)
    }
    HLSLINCLUDE
    #include "WarsLight3.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _Base, _Second, _Grass, _Rock;
        float4 _Kind;
    CBUFFER_END
    struct A { float4 pos : POSITION; float3 n : NORMAL; half4 color : COLOR; };
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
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
            struct V { float4 cs : SV_POSITION; half4 color : COLOR; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; };

            V Vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.color = v.color;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float2 p = i.ws.xz;
                float px = max(fwidth(p.x), fwidth(p.y));
                half fine = saturate(1.5 - px * 5), big = W3Rough(p * 0.035), mid = W3Rough(p * 0.21 + 3.3), small = W3Noise(p * 2.7) * fine + 0.5 * (1 - fine);
                half3 c = lerp(_Base.rgb, _Second.rgb, saturate(big * 1.5 - 0.35 + (mid - 0.5) * 0.7));
                c *= 0.88 + 0.16 * small + 0.1 * mid;
                half soft = 0.12, glow = 0, steep = saturate((0.86 - n.y) * 5);
                if (_Kind.y < 0.5) // the wind makes ripples in the sand
                {
                    float w = p.y * 1.5 + p.x * 0.5 + 5 * W3Noise(p * 0.12) + 1.6 * W3Noise(p * 0.5);
                    half lines = 0.5 + 0.5 * sin(w * 3.2);
                    c *= 1 + (lines - 0.5) * 0.13 * saturate(1.4 - px * 3) * (1 - steep);
                    n = normalize(n + half3(0.25, 0, 0.75) * cos(w * 3.2) * 0.1 * saturate(1.4 - px * 3));
                }
                if (_Kind.y > 1.5) soft = 0.4;

                half green = saturate((mid * 0.6 + big * 0.55 + small * 0.1 - 1.12 + _Kind.x * 0.95) * 5); // more green land grows from patches
                green = max(green, i.color.g) * (1 - steep);
                half3 grass = _Grass.rgb * (0.72 + 0.42 * mid + 0.22 * (small - 0.5) + 0.3 * (big - 0.5));
                grass = lerp(grass, grass * half3(1.35, 1.2, 0.7), saturate(W3Rough(p * 0.09 + 9.1) * 2.4 - 1.25));
                c = lerp(c, grass, green * 0.95);
                half speck = step(0.985, W3Hash(floor(p * 1.7))) * green * fine; // little flowers
                c = lerp(c, lerp(half3(0.95, 0.9, 0.5), half3(0.95, 0.55, 0.6), W3Hash(floor(p * 1.7) + 3)), speck * step(length(frac(p * 1.7) - 0.5), 0.22) * 0.9);

                half3 rock = _Rock.rgb * (0.7 + 0.5 * W3Rough(float2(p.x * 0.3 + p.y * 0.3, i.ws.y * 0.9))) * (0.62 + 0.75 * W3Rough(float2(p.x * 0.02 + p.y * 0.013, i.ws.y * 0.07 + p.x * 0.006)));
                c = lerp(c, rock, saturate(steep + i.color.a));
                if (_Kind.y > 0.5 && _Kind.y < 1.5) c = lerp(c, half3(0.88, 0.92, 0.97), saturate((i.ws.y - 74 - 26 * mid - 14 * big) * 0.09) * saturate(n.y * 2.4 - 0.75)); // snow on the mountain tops
                half trodden = saturate(i.color.r * 1.5 - 0.35 + (mid - 0.5) * 0.7);
                c = lerp(c, lerp(c, _Second.rgb * 0.82, 0.75) * (0.9 + 0.2 * small), trodden);
                if (_Kind.y < 1.5 && _W3Wet.y > 0.01 && _W3Wet.z < 0.5) // snow in the winter
                {
                    c = lerp(c, half3(0.9, 0.94, 0.98) * (0.9 + 0.12 * small), saturate((mid * 0.7 + big * 0.6 + small * 0.15 - 1.5 + _W3Wet.y * 1.45) * 3.5) * (1 - trodden * 0.7) * saturate(n.y * 3 - 1.4));
                    soft = lerp(soft, 0.4, _W3Wet.y);
                }
                c = lerp(c, c * 0.6, i.color.b); // wet

                half shadow;
                half3 sun, way;
                half3 lit = W3Lit(c, n, i.ws, 1, soft, shadow, sun, way);
                if (_Kind.y > 1.5) lit += step(0.9965, W3Hash(floor(p * 11))) * shadow * sun * 0.9 * fine; // snow sparkles
                return half4(W3Tone(W3Hazy(lit, i.ws)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float3 _LightDirection;
            float4 Vert(A v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.pos.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.n), _LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
