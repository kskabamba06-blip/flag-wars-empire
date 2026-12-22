// Smoke, fire, sparks, dust and pools of light: soft round pictures that always look at you. The colour is already multiplied by alpha, so alpha 0 only adds light.
Shader "Wars/Puff"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "WarsLight3.hlsl"
            struct A { float4 pos : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; }; // uv.z = form (0 soft ball, 1 smoke, 2 ring), uv.w = number
            struct V { float4 cs : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };

            V Vert(A v)
            {
                V o;
                o.cs = TransformWorldToHClip(TransformObjectToWorld(v.pos.xyz));
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 p = i.uv.xy * 2 - 1;
                half d = length(p), a;
                if (i.uv.z < 0.5) { a = saturate(1 - d); a = a * a * (3 - 2 * a); }
                else if (i.uv.z < 1.5)
                {
                    half r = W3Rough(p * 1.6 + i.uv.w * 7.3);
                    a = saturate((1 - d) * 1.7 - (1 - r) * 0.75);
                    a = saturate(a * 1.5);
                }
                else a = saturate(1 - abs(d - 0.8) * 6);
                return i.color * a;
            }
            ENDHLSL
        }
    }
}
