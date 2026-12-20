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
 float2 edge=abs(p*2-1);
 float mask=smoothstep(.53,1.03,max(edge.x,edge.y));
 c=lerp(c,float3(.82,.012,.006),mask*_Threat*.82);
 return float4(c,1);
}
ENDCG
}
}
}
