// Many small pictures or words of the screen in one go. The colour of the corners is in the right (linear) numbers already.
Shader "Wars/Batch"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Words ("1 = letters: only the alpha counts", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Words;
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION, float4 color : COLOR, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(vertex); o.color = color; o.uv = uv; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                if (_Words > 0.5) c.rgb = 1;
                return c * i.color;
            }
            ENDCG
        }
    }
}
