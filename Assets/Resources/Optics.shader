Shader "Relay/Optics" {
Properties {
 _MainTex ("Source", 2D) = "black" {}
 _Bloom ("Glow", 2D) = "black" {}
}
SubShader {
Cull Off ZWrite Off ZTest Always
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex, _Bloom;
float4 _Axis;
fixed4 bright(v2f_img i):SV_Target {
 float3 c=tex2D(_MainTex,i.uv).rgb;
 return float4(c*smoothstep(.79,1,max(max(c.r,c.g),c.b)),1);
}
fixed4 blur(v2f_img i):SV_Target {
 float2 u=i.uv,d=_Axis.xy;
 return tex2D(_MainTex,u)*.24+(tex2D(_MainTex,u+d*1.35)+tex2D(_MainTex,u-d*1.35))*.32+
 (tex2D(_MainTex,u+d*3.1)+tex2D(_MainTex,u-d*3.1))*.06;
}
fixed4 grade(v2f_img i):SV_Target {
 float3 c=tex2D(_MainTex,i.uv).rgb;
 c+=tex2D(_Bloom,i.uv).rgb*.49;
 c=(c-.22)*1.13+.22;
 c+=float3(.012,.024,.038)*(1-c);
 return float4(c,1);
}
ENDCG
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment bright
ENDCG
}
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment blur
ENDCG
}
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment grade
ENDCG
}
}
}
