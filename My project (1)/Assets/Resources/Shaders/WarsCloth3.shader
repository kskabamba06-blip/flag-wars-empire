// A flag that waves in the wind. The picture of the flag goes from the pole (u = 0) to its free end.
Shader "Wars/Cloth"
{
    Properties
    {
        _MainTex ("Flag", 2D) = "white" {}
        _Wind ("x = how strong, y = phase", Vector) = (1, 0, 0, 0)
    }
    HLSLINCLUDE
    #include "WarsLight3.hlsl"
    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        float4 _Wind;
    CBUFFER_END
    #ifdef INSTANCING_ON
    UNITY_INSTANCING_BUFFER_START(Each)
        UNITY_DEFINE_INSTANCED_PROP(float4, _EachPart) // where the flag is in the big picture with all flags
    UNITY_INSTANCING_BUFFER_END(Each)
    #define PART UNITY_ACCESS_INSTANCED_PROP(Each, _EachPart)
    #else
    #define PART float4(0, 0, 1, 1)
    #endif
    struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

    float3 Wave(float3 p, float2 uv, out float3 n)
    {
        float t = _W3Look.w * 5 + _Wind.y, a = t - uv.x * 7 + uv.y * 1.2;
        float far = uv.x * _Wind.x;
        n = normalize(float3(cos(a) * 0.55 * far, 0, -1));
        p.z += sin(a) * 0.085 * far;
        p.y -= uv.x * uv.x * 0.09 * (1.2 - _Wind.x) + sin(a * 0.7) * 0.02 * far;
        return p;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; };

            V Vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 n;
                o.ws = TransformObjectToWorld(Wave(v.pos.xyz, v.uv, n));
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldDir(n);
                float4 part = PART;
                o.uv = part.xy + v.uv * part.zw;
                return o;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, n = normalize(i.n);
                half shadow;
                half3 sun, way, view = normalize(_WorldSpaceCameraPos - i.ws);
                if (dot(n, view) < 0) n = -n;
                half3 lit = W3Lit(c, n, i.ws, 1, 0.8, shadow, sun, way);
                return half4(W3Tone(W3Hazy(lit, i.ws)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            float4 Vert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 n;
                float3 ws = TransformObjectToWorld(Wave(v.pos.xyz, v.uv, n));
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, _LightDirection, _LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
