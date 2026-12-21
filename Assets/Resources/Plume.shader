Shader "Relay/Plume" {
Properties { _Tint ("Tint", Color)=(1,1,1,1) }
SubShader {
Tags {"Queue"="Transparent" "RenderType"="Transparent"}
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off Cull Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Tint;
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;};
V vert(appdata_full v) {
 V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.tint=v.color*_Tint;return o;
}
float hash(float2 p){return frac(sin(dot(p,float2(41.3,72.7)))*17361.7);}
float n(float2 p){
 float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
}
float4 frag(V i):SV_Target {
 float2 p=i.uv*2-1;
 float f=n(p*3)*.65+n(p*8)*.25+n(p*16)*.1;
 float falloff=saturate((1-length(p))*1.6-.3+f*.42);
 return float4(i.tint.rgb*(.65+.65*f),i.tint.a*falloff*falloff);
}
ENDCG
}
}
}
