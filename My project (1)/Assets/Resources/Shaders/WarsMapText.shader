// Country names lying on the map: white letters with a black edge, on the flat map and on the globe.
Shader "Wars/MapText"
{
    Properties
    {
        _MainTex ("Letters", 2D) = "white" {}
        _PixelsPerDegree ("Pixels per degree", Float) = 12
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref 1 Comp NotEqual }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"

            sampler2D _MainTex;
            float _PixelsPerDegree;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 look : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0, float2 size : TEXCOORD1)
            {
                v2f o;
                float front;
                float3 p = WarsProject(vertex.xy, front);
                if (_WarsGlobe < 0.5) p.z = -tex2Dlod(_WarsInfo, float4(vertex.xy / float2(360, 180) + 0.5, 0, 5.5)).r * _WarsLift.x; // letters follow only the soft form of the land
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = uv;
                float tall = size.x * _PixelsPerDegree; // pixels
                // Too small to read: hidden. Up close a giant name would cover the land, so it fades away.
                o.look = float3(size.y, saturate((tall - 6) / 3) * (1 - smoothstep(0.05, 0.11, tall / _ScreenParams.y)), front);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.look.z - 0.02);
                float grey = i.look.x * 0.97 + 0.012;
                return float4(grey, grey, grey, tex2D(_MainTex, i.uv).a * i.look.y);
            }
            ENDCG
        }
    }
}
