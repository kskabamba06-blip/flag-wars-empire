// The sea under the land, on the flat map and on the globe.
Shader "Wars/Sea"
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
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"

            struct v2f { float4 pos : SV_POSITION; float2 lonLat : TEXCOORD0; float3 disc : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float front;
                float3 p = WarsProject(vertex.xy, front);
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.lonLat = vertex.xy;
                o.disc = float3(p.xy / max(_WarsGlobeTurn.z, 1), front);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.disc.z);
                float3 c = float3(0.48, 0.73, 0.94);
                if (_WarsReal > 0.5)
                {
                    float4 earth = WarsEarthAt(i.lonLat);
                    float3 painted = lerp(float3(0.006, 0.032, 0.095), float3(0.012, 0.085, 0.19), earth.a);
                    c = lerp(painted, earth.rgb * 1.5 + float3(0, 0.006, 0.016), _WarsPhoto);
                    // Slow, soft waves, only seen up close.
                    float near = saturate(1.2 - 14 * max(fwidth(i.lonLat.x), fwidth(i.lonLat.y)));
                    float wave = WarsNoise(i.lonLat * 7 + _Time.y * 0.25) * WarsNoise(i.lonLat * 9 - _Time.y * 0.2);
                    c = lerp(c, float3(0.014, 0.07, 0.12), 0.45 * _WarsPhoto);
    c *= 1 + (wave - 0.25) * 0.5 * near;
                }
                if (_WarsGlobe > 0.5) c = WarsGlobeLight(c, i.disc.xy, i.disc.z, 0.06);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
