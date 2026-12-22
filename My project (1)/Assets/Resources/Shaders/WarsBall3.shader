// A country ball in 3D: a round flag with eyes. It always looks at you, so x and y of the ball are the picture of the flag.
Shader "Wars/Ball"
{
    Properties
    {
        _MainTex ("Flag", 2D) = "white" {}
        _Eyes ("x, y = where it looks, z = how open the eyes are, w = is it picked", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "WarsLight3.hlsl"
        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Eyes;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref 1 Comp Always Pass Replace } // the names of the countries go behind the balls
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; };

            V Vert(float4 pos : POSITION)
            {
                V o;
                o.os = pos.xyz;
                o.ws = TransformObjectToWorld(pos.xyz);
                o.n = TransformObjectToWorldNormal(normalize(pos.xyz));
                o.cs = TransformWorldToHClip(o.ws);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 p = normalize(i.os), n = normalize(i.n);
                half3 view = normalize(_WorldSpaceCameraPos - i.ws), c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p.xy * 0.52 + 0.5).rgb;
                half edge = fwidth(p.x) + fwidth(p.y), soft = 0.7, shine = 0.5;
                float2 q = float2(abs(p.x - _Eyes.x * 0.12) - 0.3, p.y - 0.18 - _Eyes.y * 0.1) / float2(0.17, 0.235 * max(0.12, _Eyes.z));
                if (p.z < 0)
                {
                    half d = length(q);
                    half rim = saturate((1.26 - d) / max(edge * 5, 0.02)), white = saturate((1 - d) / max(edge * 5, 0.02));
                    c = lerp(c, 0.01, rim);
                    c = lerp(c, 0.95, white);
                }
                half shadow;
                half3 sun, way, lit = W3Lit(c, n, i.ws, 1, soft, shadow, sun, way);
                lit += sun * pow(saturate(dot(n, normalize(way + view))), 40) * shine * 0.6;
                half facing = dot(n, view);
                lit *= smoothstep(0.1, 0.34, facing); // a dark line around it
                return half4(W3Tone(lit) + _Eyes.w * half3(1, 0.75, 0.2) * pow(saturate(1 - facing), 2) * 0.8, 1);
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
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(pos.xyz), TransformObjectToWorldNormal(normalize(pos.xyz)), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
