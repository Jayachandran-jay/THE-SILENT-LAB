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
                // The 1920 x 1080 master has a fixed sparkle at (1740, 900).
                float2 size=float2(1920,1080);
                float2 p=i.uv*size-float2(1740,180);
                float d=abs(p.x)+abs(p.y);
                half4 src=tex2D(_MainTex,i.uv);
                src.a=1; // The opening is opaque. GUI.color controls the crossfade.
                if(d>=45) return src;
                // Blend across the diamond along the axis with less edge contrast.
                float2 radius=45-abs(p.yx);
                float2 lo=i.uv-(radius+p)/size, hi=i.uv+(radius-p)/size;
                half3 l=tex2D(_MainTex,float2(lo.x,i.uv.y)).rgb;
                half3 r=tex2D(_MainTex,float2(hi.x,i.uv.y)).rgb;
                half3 b=tex2D(_MainTex,float2(i.uv.x,lo.y)).rgb;
                half3 t=tex2D(_MainTex,float2(i.uv.x,hi.y)).rgb;
                float2 f=.5+.5*p/radius;
                float dx=length(r-l)+.025, dy=length(t-b)+.025;
                half3 fill=lerp(lerp(l,r,f.x),lerp(b,t,f.y),dx/(dx+dy));
                return half4(lerp(fill,src.rgb,smoothstep(40,45,d)),src.a);
            }
            ENDCG
        }
    }
}
