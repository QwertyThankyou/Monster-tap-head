Shader "Hidden/Garden/CoreOpacity"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 frag(v2f_img i) : SV_Target
            {
                half4 color = tex2D(_MainTex, i.uv);
                color.a *= smoothstep(0.35h, 0.75h, color.a);
                return color;
            }
            ENDCG
        }
    }
}
