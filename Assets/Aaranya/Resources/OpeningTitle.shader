Shader "Aaranya/OpeningTitle"
{
    Properties { _MainTex("Frame", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 frag(v2f_img i) : SV_Target
            {
                half3 c=tex2D(_MainTex,i.uv).rgb;
                half peak=max(c.r,max(c.g,c.b));
                half alpha=smoothstep(.013,.24,peak);
                return half4(c,alpha);
            }
            ENDCG
        }
    }
}
