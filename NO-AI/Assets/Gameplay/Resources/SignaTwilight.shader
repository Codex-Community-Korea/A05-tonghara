Shader "Hidden/SignaTwilight" {
Properties { _MainTex ("Frame", 2D) = "white" {} }
SubShader { Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 _MainTex_TexelSize;
float _Threat;
sampler2D _Amber;
float4 _Amber_TexelSize;
float3 glow(float2 p){
 float3 c=tex2D(_MainTex,p).rgb;
 return c*smoothstep(.62,1,dot(c,float3(.28,.61,.11)));
}
float4 frag(v2f_img i):SV_Target {
 float2 p=i.uv;
 float3 c=tex2D(_MainTex,p).rgb;
 float2 d=_MainTex_TexelSize.xy*4;
 float3 halo=glow(p+d)+glow(p-d)+glow(p+float2(d.x,-d.y))+glow(p-float2(d.x,-d.y));
 float l=dot(c,float3(.25,.65,.1));
 float accent=smoothstep(.04,.27,c.r-c.g);
 c=lerp(l.xxx,c,.77+.23*accent);
 c=c*float3(.97,1,1.02)+float3(.006,.013,.016)*(1-l)+halo*.029;
 c*=1-.36*dot(p-.5,p-.5);
 c=lerp(tex2D(_MainTex,p).rgb,c,.48);
 // The street stays cool. Neon, warning lights and navigation marks retain their colour.
 float3 raw=tex2D(_MainTex,p).rgb;
 float amber=smoothstep(.62,.95,raw.r)*smoothstep(.17,.45,raw.r-raw.g)*smoothstep(.065,.22,raw.g-raw.b);
 float colour=max(max(raw.r,raw.g),raw.b)-min(min(raw.r,raw.g),raw.b);
 float signal=smoothstep(.25,.56,colour)*smoothstep(.5,.92,max(max(raw.r,raw.g),raw.b));
 float3 night=c*float3(.49,.59,.71)+float3(.006,.009,.014);
 night=lerp(night,c,.19*smoothstep(.1,.38,l)*(1-smoothstep(.45,.8,l)));
 c=lerp(night,raw,signal);
 c=lerp(c,float3(1,.46,.082),amber);
 float2 r=_Amber_TexelSize.xy*1.45;
 float bloom=tex2D(_Amber,p).r*.32;
 bloom+=.17*(tex2D(_Amber,p+r).r+tex2D(_Amber,p-r).r+tex2D(_Amber,p+r*float2(1,-1)).r+tex2D(_Amber,p-r*float2(1,-1)).r);
 c+=bloom*float3(.56,.177,.027);
 float2 edge=abs(p*2-1);
 float mask=smoothstep(.53,1.03,max(edge.x,edge.y));
 c=lerp(c,float3(.82,.012,.006),mask*_Threat*.82);
 return float4(c,1);
}
ENDCG
}
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment fragAmber
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 _MainTex_TexelSize;
float source(float2 uv){
 float3 v=tex2D(_MainTex,uv).rgb;
 return smoothstep(.6,.94,v.r)*smoothstep(.15,.4,v.r-v.g)*smoothstep(.075,.21,v.g-v.b);
}
half4 fragAmber(v2f_img i):SV_Target {
 float2 o=_MainTex_TexelSize.xy;
 float2 q=o*float2(-1,1);
 float a=(source(i.uv+o)+source(i.uv-o)+source(i.uv+q)+source(i.uv-q))*.25;
 return half4(a,0,0,1);
}
ENDCG
}
}
}
