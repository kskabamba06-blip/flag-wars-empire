// Paints every 3D model of the game. The model says what each part is made of (Mat in Shape.cs), and the pattern is worked out here: bricks, tiles, windows, wood.
Shader "Wars/Solid"
{
    Properties
    {
        _Tint ("Paint", Color) = (1, 1, 1, 1)
        _Tint2 ("Skin", Color) = (0.9, 0.7, 0.55, 1)
        _Life ("Walk: step, how much, seed, light", Vector) = (0, 0, 0, 0)
    }
    HLSLINCLUDE
    #include "WarsLight3.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        half4 _Tint2;
        float4 _Life;
    CBUFFER_END
    #ifdef INSTANCING_ON
    UNITY_INSTANCING_BUFFER_START(Each)
        UNITY_DEFINE_INSTANCED_PROP(half4, _EachTint)
        UNITY_DEFINE_INSTANCED_PROP(half4, _EachTint2)
        UNITY_DEFINE_INSTANCED_PROP(float4, _EachLife)
    UNITY_INSTANCING_BUFFER_END(Each)
    #define TINT UNITY_ACCESS_INSTANCED_PROP(Each, _EachTint)
    #define TINT2 UNITY_ACCESS_INSTANCED_PROP(Each, _EachTint2)
    #define LIFE UNITY_ACCESS_INSTANCED_PROP(Each, _EachLife)
    #else
    #define TINT _Tint
    #define TINT2 _Tint2
    #define LIFE _Life
    #endif

    struct A
    {
        float4 pos : POSITION;
        float3 n : NORMAL;
        half4 color : COLOR;
        float4 look : TEXCOORD0;
        float4 limb : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    // Arms and legs swing, and leaves move in the wind.
    void Move(inout A v, out float3 ws, out float3 n)
    {
        float3 p = v.pos.xyz;
        n = v.n;
        float4 life = LIFE;
        if (v.limb.z != 0)
        {
            float a = v.limb.z * sin(life.x + v.limb.w) * life.y, s = sin(a), c = cos(a);
            float2 q = p.yz - v.limb.xy;
            p.yz = v.limb.xy + float2(q.x * c - q.y * s, q.x * s + q.y * c);
            n.yz = float2(n.y * c - n.z * s, n.y * s + n.z * c);
        }
        ws = TransformObjectToWorld(p);
        int kind = (int)(v.color.a * 255 + 0.5);
        if (kind == 8 && _W3Wet.z < 0.5)
        {
            float t = _W3Look.w, up = saturate(p.y * 0.12);
            ws.x += (sin(t * 1.3 + ws.z * 0.35 + ws.x * 0.2) + 0.4 * sin(t * 3.1 + ws.x)) * 0.14 * up;
            ws.z += sin(t * 1.1 + ws.x * 0.3) * 0.08 * up;
        }
        n = TransformObjectToWorldNormal(n);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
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
            #pragma multi_compile_instancing

            struct V
            {
                float4 cs : SV_POSITION;
                half4 color : COLOR;
                float4 look : TEXCOORD0;
                float3 ws : TEXCOORD1;
                half3 n : TEXCOORD2;
                half4 tint : TEXCOORD3;
                nointerpolation float2 what : TEXCOORD4; // the material and its number are the same all over a face
            };

            V Vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 n;
                int kind = (int)(v.color.a * 255 + 0.5);
                Move(v, o.ws, n);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = n;
                o.color = half4(v.color.rgb * (v.color.rgb * (v.color.rgb * 0.305306011 + 0.682171111) + 0.012522878), v.color.a);
                o.tint = kind == 18 ? TINT2 : TINT;
                if (kind == 11 || kind == 12 || kind == 18) o.color.rgb *= o.tint.rgb;
                o.look = v.look;
                o.what = float2(kind, v.look.z + 0.01);
                return o;
            }

            // 1 inside a box of this half size around the middle, with soft edges that are one pixel wide
            half Inside(float2 from, float2 size, float2 fw)
            {
                float2 d = 0.5 - (abs(from) - size) / max(fw, 0.0001);
                return saturate(d.x) * saturate(d.y);
            }

            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.ws), c = i.color.rgb, glow = 0;
                int kind = (int)(i.what.x + 0.5);
                float2 uv = i.look.xy, fw = fwidth(uv);
                float more = i.what.y;
                half ao = i.look.w, soft = 0, shine = 0, mirror = 0, close = saturate(1.6 - max(fw.x, fw.y) * 7);

                [branch] if (kind == 1) // bricks
                {
                    float2 b = float2(uv.x / 0.62, uv.y / 0.27);
                    float row = floor(b.y);
                    b.x += 0.5 * fmod(abs(row), 2);
                    half r = W3Hash(float2(floor(b.x), row));
                    half2 e = abs(frac(b) - 0.5);
                    half line1 = 1 - saturate(0.5 - (e.x - 0.455) / max(fw.x / 0.62, 0.001)) * saturate(0.5 - (e.y - 0.42) / max(fw.y / 0.27, 0.001));
                    c *= lerp(1, (0.8 + 0.4 * r), close);
                    c = lerp(c, c * 1.25 + 0.06, line1 * close * 0.8);
                }
                else if (kind == 2 || kind == 16) // walls full of windows
                {
                    float2 cell = floor(uv), f = frac(uv);
                    float seed = floor(more), style = floor(frac(more) * 10 + 0.5);
                    half r = W3Hash(cell + seed * 3.17), r2 = W3Hash(cell * 1.7 + seed + 5.1);
                    float2 size = kind == 16 ? (style > 0.5 ? float2(0.5, 0.33) : float2(0.455, 0.44)) : style > 1.5 ? float2(0.38, 0.36) : style > 0.5 ? float2(0.24, 0.38) : float2(0.27, 0.3);
                    float2 from = f - float2(0.5, kind == 16 ? 0.5 : 0.53);
                    half glass = Inside(from, size, fw), frame = Inside(from, size + 0.05, fw) - glass;
                    half far = saturate(max(fw.x, fw.y) * 1.7 - 0.45);
                    half3 sky = W3Sky(reflect(-view, n));
                    half fresnel = 0.3 + 0.7 * pow(1 - saturate(dot(n, view)), 3);
                    half3 pane = kind == 16 ? c * (0.25 + sky * (0.75 + fresnel)) : lerp(half3(0.05, 0.08, 0.12), sky * 0.75, fresnel) + 0.05 * r;
                    if (kind == 2)
                    {
                        pane = lerp(pane, lerp(half3(0.75, 0.68, 0.58), half3(0.5, 0.6, 0.72), r2) * 0.6, step(0.62, r) * step(from.y, -0.02 + 0.2 * r2) * 0.8); // curtains
                        half bar = saturate(0.5 - (abs(from.x) - 0.012) / max(fw.x, 0.001));
                        pane = lerp(pane, 0.75, bar * (1 - far) * 0.8);
                    }
                    half3 wall = c;
                    if (kind == 16) wall = style > 0.5 ? c * 0.8 + 0.12 : c * 0.35;
                    else wall *= 1 - 0.1 * saturate(0.5 - (f.y - 0.05) / max(fw.y, 0.001)) * (1 - far); // the floor lines
                    half3 sharp = lerp(wall, kind == 16 ? wall : half3(0.85, 0.84, 0.8) * (0.6 + 0.4 * dot(c, 0.33)), frame * 0.9);
                    sharp = lerp(sharp, pane, glass);
                    half part = kind == 16 ? 0.8 : 4 * size.x * size.y;
                    c = lerp(sharp, lerp(wall, pane, part), far);
                    half lit = step(r2, kind == 16 ? 0.52 : 0.5) * _W3Look.z;
                    half3 warm = lerp(half3(1, 0.45, 0.13), half3(1, 0.76, 0.42), r) * (kind == 16 ? half3(0.86, 1, 1.25) : 1);
                    glow = warm * lerp(glass * lit, part * 0.5 * _W3Look.z, far) * (0.42 + 0.75 * r);
                    c *= 1 - saturate(glow.r) * 0.6;
                }
                else if (kind == 3) // roof tiles
                {
                    float2 b = float2(uv.x / 0.42, uv.y / 0.4);
                    float row = floor(b.y);
                    b.x += 0.5 * fmod(abs(row), 2);
                    half r = W3Hash(float2(floor(b.x), row));
                    half2 f = frac(b);
                    c *= lerp(1, (0.84 + 0.3 * r) * (0.72 + 0.4 * f.y) * (0.9 + 0.12 * sin(f.x * 3.14)), close);
                }
                else if (kind == 4) // boards
                {
                    float b = uv.x / 0.34;
                    half r = W3Hash(float2(floor(b), 3)), f = frac(b);
                    half gap = saturate(0.5 - (abs(f - 0.5) - 0.455) / max(fw.x / 0.34, 0.001));
                    c *= lerp(1, (0.82 + 0.3 * r) * (0.9 + 0.2 * W3Noise(float2(uv.x * 22, uv.y * 1.6 + r * 9))) * lerp(0.5, 1, gap), close);
                }
                else if (kind == 5) // stone blocks
                {
                    float2 b = float2(uv.x / 1.15, uv.y / 0.6);
                    float row = floor(b.y);
                    b.x += 0.37 * row;
                    half r = W3Hash(float2(floor(b.x), row));
                    half2 e = abs(frac(b) - 0.5);
                    half line1 = saturate(0.5 - (e.x - 0.475) / max(fw.x / 1.15, 0.001)) * saturate(0.5 - (e.y - 0.455) / max(fw.y / 0.6, 0.001));
                    c *= lerp(1, (0.84 + 0.28 * r) * lerp(0.62, 1, line1) * (0.93 + 0.14 * W3Noise(uv * 5)), saturate(close * 1.4));
                }
                else if (kind == 6) // iron sheets
                {
                    c *= lerp(0.9, 0.78 + 0.26 * (0.5 + 0.5 * sin(uv.x * 14)), saturate(1.4 - fw.x * 4));
                    shine = 0.25;
                }
                else if (kind == 7) // glass
                {
                    half r = W3Hash(float2(floor(more * 31.7), 4.2));
                    half3 sky = W3Sky(reflect(-view, n));
                    half fresnel = 0.25 + 0.75 * pow(1 - saturate(dot(n, view)), 3);
                    c = lerp(c * 0.22, sky, fresnel * 0.8);
                    half lit = more >= 1 ? step(r, 0.7) * _W3Look.z : 0;
                    glow = half3(1, 0.72, 0.36) * lit * 0.95;
                    shine = 1;
                }
                else if (kind == 8) // leaves
                {
                    soft = 0.55;
                    c *= 0.86 + 0.28 * W3Noise(i.ws.xz * 1.7 + i.ws.y * 1.3);
                    glow = c * pow(saturate(dot(-view, normalize(_W3Way.xyz))), 3) * _W3Glow.rgb * _W3Glow.a * 0.25;
                }
                else if (kind == 9) glow = c * _W3Look.z * max(1.2, more); // lamps
                else if (kind == 10) glow = c * (more > 0 ? more : 1.6) * (0.9 + 0.1 * sin(_W3Look.w * 11 + i.ws.x * 3)); // fire
                else if (kind == 11) { shine = 0.9; mirror = 0.18; } // paint
                else if (kind == 13) { shine = 0.7; mirror = 0.28; } // metal
                else if (kind == 14) // roads: across is in metres from the middle, along is in metres
                {
                    half grain = W3Noise(i.ws.xz * 3.1) * 0.5 + W3Hash(floor(i.ws.xz * 9)) * 0.5;
                    if (more < 0.5) c *= 0.82 + 0.25 * W3Rough(i.ws.xz * 0.9) + 0.12 * grain; // a dirt road
                    else
                    {
                        c *= 0.86 + 0.22 * grain * close + 0.12 * W3Noise(i.ws.xz * 0.25);
                        half white = 0;
                        if (more < 1.5) white = saturate(0.5 - (abs(uv.x) - 0.1) / max(fw.x, 0.001)) * saturate(0.5 - (abs(frac(uv.y / 5) - 0.5) - 0.27) / max(fw.y / 5, 0.001)) + saturate(0.5 - (abs(abs(uv.x) - 3.15) - 0.08) / max(fw.x, 0.001)) * 0.8;
                        else if (more > 2.5) white = saturate(0.5 - (abs(frac(uv.x / 1.1) - 0.5) - 0.27) / max(fw.x / 1.1, 0.001)); // for people on foot
                        c = lerp(c, 0.72, saturate(white) * 0.82);
                    }
                }
                else if (kind == 15) // earth and plants of a field
                {
                    c *= 0.8 + 0.35 * W3Noise(i.ws.xz * 2.3) + 0.1 * W3Hash(floor(i.ws.xz * 7));
                    soft = 0.3;
                }
                else if (kind == 17) // snow
                {
                    soft = 0.45;
                    c *= 0.94 + 0.1 * W3Noise(i.ws.xz * 0.9);
                    glow = step(0.996, W3Hash(floor(i.ws.xz * 14) + floor(view.xz * 9))) * 0.35 * (1 - _W3Look.y) * close;
                }
                else if (kind == 19) c *= 0.75 + 0.45 * W3Noise(float2(uv.x * 9, uv.y * 1.1)); // straw
                else if (kind == 20) // paving stones
                {
                    float2 b = i.ws.xz / 1.3;
                    half2 e = abs(frac(b) - 0.5), w = fwidth(b);
                    half line1 = saturate(0.5 - (e.x - 0.47) / max(w.x, 0.001)) * saturate(0.5 - (e.y - 0.47) / max(w.y, 0.001));
                    c *= lerp(1, (0.93 + 0.12 * W3Hash(floor(b))) * lerp(0.8, 1, line1), saturate(1.5 - w.x * 4));
                }
                else if (kind == 21) glow = c * (0.75 + 0.25 * sin(_W3Look.w * 2.3 + uv.y * 3)) * (0.4 + 0.9 * _W3Look.z); // screens
                else if (kind == 22) glow = c * step(0.5, frac(_W3Look.w * 0.6 + more)) * (0.4 + 2.2 * _W3Look.y); // warning lights
                else if (kind == 0) c *= 0.965 + 0.07 * W3Noise(i.ws.xz * 1.3 + i.ws.y * 1.1);

                if (_W3Wet.y > 0 && _W3Wet.z < 0.5 && i.ws.y > 2.4 && (kind == 3 || kind == 6 || kind == 0 || kind == 19)) // snow lies on the roofs
                {
                    half snow = saturate((n.y - 0.45) * 5) * saturate((W3Rough(i.ws.xz * 0.55 + i.ws.y * 0.2) - 0.3) * 6) * _W3Wet.y;
                    c = lerp(c, half3(0.86, 0.91, 0.97), snow);
                    shine *= 1 - snow;
                    soft = max(soft, 0.3 * snow);
                }
                half shadow;
                half3 sun, way;
                half3 lit3 = W3Lit(c, n, i.ws, ao, soft, shadow, sun, way);
                if (shine > 0)
                {
                    half3 h = normalize(way + view);
                    lit3 += sun * (pow(saturate(dot(n, h)), 60) * shine * shadow * 0.8);
                    lit3 = lerp(lit3, W3Sky(reflect(-view, n)) * ao, mirror * (0.35 + 0.65 * pow(1 - saturate(dot(n, view)), 3)));
                }
                return half4(W3Tone(W3Hazy(lit3, i.ws)) + glow * saturate(1.15 - length(_WorldSpaceCameraPos - i.ws) * _W3Haze.a), 1);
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
            #pragma target 3.0
            #pragma multi_compile_instancing
            float3 _LightDirection;

            float4 Vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws, n;
                Move(v, ws, n);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
                return ApplyShadowClamping(cs);
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            float4 Vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws, n;
                Move(v, ws, n);
                return TransformWorldToHClip(ws);
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
