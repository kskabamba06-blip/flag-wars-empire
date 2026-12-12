// Stars, and the blue glow of air around the globe.
Shader "Wars/Space"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"

            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = vertex.xy;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 c = float3(0.002, 0.003, 0.009);
                float2 s = i.screen.xy / i.screen.w * float2(_ScreenParams.x / _ScreenParams.y, 1) * 55;
                float2 cell = floor(s);
                float luck = WarsHash(cell + 3.7);
                float2 star = float2(WarsHash(cell + 11.3), WarsHash(cell + 29.1)) * 0.8 + 0.1;
                float size = lerp(0.04, 0.09, frac(luck * 57));
                c += smoothstep(size, 0, length(frac(s) - star)) * step(0.78, luck) * lerp(0.15, 0.9, frac(luck * 91));

                float2 p = i.world / max(_WarsGlobeTurn.z, 1);
                float d = length(p);
                float sun = saturate(dot(p / max(d, 0.001), normalize(float2(-0.45, 0.4))) * 0.5 + 0.55);
                c += float3(0.1, 0.32, 0.85) * exp(-max(d - 1, 0) * 26) * sun * 0.8 * _WarsReal;
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
