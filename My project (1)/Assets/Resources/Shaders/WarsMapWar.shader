// Land in the war game: real ground washed with the ruler's colour, which comes from the mesh's vertex colours.
Shader "Wars/MapWar"
{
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
            #include "WarsEarth.cginc"

            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 lonLat : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION, float4 color : COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.color = color;
                o.lonLat = vertex.xy;
                return o;
            }

            float4 frag (v2f i) : SV_Target { return float4(WarsLand(i.color.rgb, i.lonLat, 0.55), i.color.a); }
            ENDCG
        }
    }
}
