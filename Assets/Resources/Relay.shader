Shader "Relay/Steel" {
Properties { _Color ("Color", Color)=(1,1,1,1) _Glow ("Glow", Float)=0 _Surface ("Surface", Float)=0 }
SubShader {
Pass {
Tags { "LightMode"="ForwardBase" }
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fwdbase
#pragma target 3.0
#include "UnityCG.cginc"
#include "AutoLight.cginc"
float4 _Color;
float _Glow,_Surface;
float _RelayNight;
float4 _BattleLights[5];
struct v2f {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; float2 uv:TEXCOORD3; SHADOW_COORDS(2)};
v2f vert(appdata_base v) {
 v2f o; o.pos=UnityObjectToClipPos(v.vertex);
 o.uv=v.texcoord.xy;
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.n=UnityObjectToWorldNormal(v.normal);TRANSFER_SHADOW(o);
 return o;
}
float hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
float noise(float2 p){
 float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
}
fixed4 frag(v2f i):SV_Target {
 float3 n=normalize(i.n);
 float3 key=normalize(_WorldSpaceLightPos0.xyz);
 float3 view=normalize(UNITY_MATRIX_V[2].xyz);
 float shade=SHADOW_ATTENUATION(i);
 float2 p=i.world.xz;
 float2 q=p+i.world.y*float2(.37,1);
 float grit=hash(floor(q*80));
 float grime=noise(q*.8)*.48+noise(q*4)*.26+noise(q*19)*.26;
 float3 base=_Color.rgb;
 float3 normal=normalize(n+float3(ddx(grime),0,ddy(grime))*.46);
 float facing=saturate(dot(normal,key));
 float3 sun=float3(1,.79,.57)*shade;
 float3 sky=float3(.43,.58,.72)*(.76+.24*n.y);
 float3 rgb=base*(sky+sun*facing*1.25)*(.85+grit*.16+grime*.22);
 float rim=pow(1-saturate(dot(view,n)),4);
 rgb+=float3(.08,.12,.17)*rim;
 rgb+=sun*pow(saturate(dot(normal,normalize(view+key))),28)*.52;
 if(_Surface>2.5){
    float lane=abs(abs(i.uv.x+.025*(grime-.5))-.46);
    rgb*=.68+.21*grime+.06*grit;
    rgb*=1-(1-smoothstep(.058,.17,lane))*(.12+.09*step(.5,frac(i.uv.y*8)));
    rgb*=1-.24*smoothstep(.73,1,abs(i.uv.x));
 }else if(_Surface>1.5){
    float rock=noise(q*2+grime)*.65+noise(q*12)*.35;
    rgb*=.52+rock*.8;
    rgb+=.075*smoothstep(.47,.52,rock)*facing;
 }else if(_Surface>0.5){
    float cracks=noise(p*2.7+grime*.32);
    rgb*=.48+grime*.64;
    rgb*=1-.32*(1-smoothstep(.001,.012,abs(cracks-.57)))*smoothstep(.48,.75,grime);
    rgb+=float3(.19,.109,.063)*smoothstep(.47,.8,grime);
    rgb+=float3(.088,.13,.18)*(1-smoothstep(.23,.36,grime));
    float dust=noise(p*.54+grime*.22);
    rgb+=float3(.15,.077,.034)*dust;
    rgb*=.86+.25*noise(p*15);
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
 float2 lamp=float2(frac((p.x+3)/6)*6-3,abs(p.y)-7.2);
 rgb+=float3(.43,.21,.054)*exp(-dot(lamp,lamp)*1.3);
 rgb+=float3(.4,.055,.012)*exp(-length(float2(p.x+12.3,abs(p.y)-4))*1.3);
 float2 core=p-float2(12,0);
 rgb+=float3(.015,.25,.32)*exp(-dot(core,core)*.19);
 if(_RelayNight>.5){
   float2 delta=float2(p.x+12,abs(p.y)-4);
   float angle=.38*sin(_Time.y*.76+sign(p.y));
   float width=abs(delta.y-angle*delta.x);
   float beam=(1-smoothstep(.04,.44,width/max(.01,delta.x)))*saturate(delta.x)*saturate(1-delta.x/17);
   float light=exp(-dot(lamp,lamp)*.46)+exp(-dot(core,core)*.089);
   rgb*=float3(.36,.52,.78)+light*.52+beam*.67;
   rgb+=float3(.09,.15,.19)*beam;
 }
 [unroll] for(int k=0;k<5;k++){
   float4 flash=_BattleLights[k];
   float2 delta=p-flash.xy;
   rgb+=float3(.72,.37,.09)*flash.w*saturate(1-dot(delta,delta)/max(.01,flash.z*flash.z));
 }
 rgb=lerp(rgb,_Color.rgb,_Glow);
 float2 uv=i.pos.xy/_ScreenParams.xy-.5;
 rgb*=1-.68*dot(uv,uv);
 return float4(rgb,1);
}
ENDCG
}
UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
}
