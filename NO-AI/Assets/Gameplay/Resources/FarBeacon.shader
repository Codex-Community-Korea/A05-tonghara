Shader "Signa/FarBeacon" {
SubShader {
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct IN { float4 pos:POSITION; float4 col:COLOR; float3 normal:NORMAL; };
struct OUT { float4 pos:SV_POSITION; float3 col:TEXCOORD0; };
OUT vert(IN i){
 OUT o;
 o.pos=UnityObjectToClipPos(i.pos);
 float3 w=mul(unity_ObjectToWorld,i.pos).xyz;
 float haze=saturate(.29+distance(w,_WorldSpaceCameraPos)*.003+max(0,9-w.y)*.022);
 float3 base=i.col.rgb*(.79+.21*dot(UnityObjectToWorldNormal(i.normal),normalize(float3(-.7,1,.4))));
 o.col=lerp(base,float3(.66,.76,.8),haze*(1-i.col.a))+i.col.a*float3(.94,.99,1);
 return o;
}
float4 frag(OUT o):SV_Target {return float4(o.col,1);}
ENDCG
}
}
}
