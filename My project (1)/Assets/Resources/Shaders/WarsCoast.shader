// Bright shallow water along the coasts. Overlapping pieces keep the brightest, so no seams show.
Shader "Wars/Coast"
{
    Properties { _Pixels ("Width in pixels", Float) = 40 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off BlendOp Max Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsLine.cginc"

            float4 frag (LineV2f i) : SV_Target
            {
                clip(i.front);
                float close = saturate(1 - WarsLineDistance(i));
                close *= close;
                float3 c = lerp(float3(0, 0.03, 0.09), float3(0.06, 0.3, 0.4), close) * close;
                return float4(c * saturate(i.front * 2), 1);
            }
            ENDCG
        }
    }
}
