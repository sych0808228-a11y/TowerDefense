Shader "Relay/Steel" {
Properties { _Color ("Color", Color)=(1,1,1,1) _Glow ("Glow", Float)=0 _Surface ("Surface", Float)=0 }
SubShader {
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Glow,_Surface;
struct v2f {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1;};
v2f vert(appdata_base v) {
 v2f o; o.pos=UnityObjectToClipPos(v.vertex);
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.n=UnityObjectToWorldNormal(v.normal);return o;
}
float hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
float noise(float2 p){
 float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
}
fixed4 frag(v2f i):SV_Target {
 float3 n=normalize(i.n);
 float3 key=normalize(float3(-.6,.85,-.35));
 float3 view=normalize(float3(-.15,1,-.8));
 float rim=pow(1-saturate(dot(view,n)),3);
 float grain=hash(floor(i.world.xz*53));
 float diffuse=.45+.59*saturate(dot(n,key));
 float3 rgb=_Color.rgb*(diffuse+grain*.08)+float3(.025,.055,.075)*rim;
 rgb+=pow(saturate(dot(n,normalize(view+key))),24)*.15;
 rgb=lerp(rgb,_Color.rgb,_Glow);
 float2 p=i.world.xz;
 float grime=noise(p*.8)*.48+noise(p*4)*.26+noise(p*19)*.26;
 if(_Surface>0.5){
    rgb*=.52+grime*.72;
    float2 tile=frac(p/float2(3.0,2.4)+.5);
    float2 edge=min(tile,1-tile);
    float seam=min(edge.x,edge.y);
    rgb*=1-.39*(1-smoothstep(.002,.009,seam));
    rgb+=.041*(1-smoothstep(.007,.015,seam));
    rgb*=1-.55*(1-smoothstep(.01,.021,length(edge-.033)));
    float2 center=p-float2(11.9,0);
    float d=length(center);
    rgb+=float3(.02,.38,.38)*exp(-d*d*.16);
    rgb+=float3(.7,.47,.2)*(1-smoothstep(.02,.05,abs(d-2.25)))*step(.45,frac(atan2(center.x,center.y)*18));
    rgb+=float3(.38,.09,.03)*exp(-length(float2(p.x+13,abs(p.y)-4))*.95);
    rgb+=float3(.29,.12,.02)*exp(-abs(abs(p.y)-7.35)*1.5)*pow(max(0,cos((p.x)*1.0472)),5);
    rgb*=1-.54*smoothstep(6.4,8,abs(p.y));
 }else if(_Glow<.5){
    rgb*=.8+grime*.37;
    rgb+=float3(.06,.095,.11)*max(0,n.z)*.6;
    rgb+=float3(.14,.08,.04)*max(0,-n.x)*.5;
 }
 return float4(rgb,1);
}
ENDCG
}
}
}
