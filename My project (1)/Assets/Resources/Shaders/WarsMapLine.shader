// Country borders, province lines and the outline of what is selected. The shape is in WarsLine.cginc.
Shader "Wars/MapLine"
{
    Properties
    {
        _Color ("Colour", Color) = (0,0,0,1)
        _Pixels ("Thickness in pixels", Float) = 2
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
            #include "WarsLine.cginc"

            float4 _Color;

            float4 frag (LineV2f i) : SV_Target
            {
                clip(i.front);
                float halfWidth = _Pixels * 0.5 + 1;
                float edge = saturate((1 - WarsLineDistance(i)) * halfWidth * 0.75);
                return float4(_Color.rgb, _Color.a * edge);
            }
            ENDCG
        }
    }
}
