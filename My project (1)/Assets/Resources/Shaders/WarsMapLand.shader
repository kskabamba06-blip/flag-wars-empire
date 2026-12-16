// Land in the map editor: real ground washed with the country's colour, or with its flag stretched over it.
Shader "Wars/MapLand"
{
    Properties
    {
        _MainTex ("Flag", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _UseFlag ("Use flag", Float) = 0
        _Glow ("Brighten", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _UseFlag, _Glow;

            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 disc : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                float front;
                float3 p = WarsProject(vertex.xy, front);
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = float4(uv, vertex.xy);
                o.disc = float3(p.xy / max(_WarsGlobeTurn.z, 1), front);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.disc.z);
                float4 flag = tex2D(_MainTex, i.uv.xy);
                float3 tint = lerp(_Color.rgb, lerp(_Color.rgb, flag.rgb, flag.a), _UseFlag);
                float3 c = WarsLand(tint, i.uv.zw, lerp(0.34, 0.85, _UseFlag));
                if (_WarsGlobe > 0.5) c = WarsGlobeLight(c, i.disc.xy, i.disc.z, 0, 0, 0);
                return float4(lerp(c, float3(1,1,1), _Glow), 1);
            }
            ENDCG
        }
    }
}
