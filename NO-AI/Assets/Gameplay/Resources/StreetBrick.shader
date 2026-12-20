Shader "Signa/StreetBrick" {
SubShader { Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V {float4 p:SV_POSITION; float3 c:COLOR;float3 world:TEXCOORD0;};
V vert(appdata_full i){
 V o;
 o.p=UnityObjectToClipPos(i.vertex);
 o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
 float3 n=UnityObjectToWorldNormal(i.normal);
 float light=.65+.35*saturate(dot(normalize(float3(-.4,1,.52)),n));
 o.c=(i.color.b>.8 || i.color.r>.8) ? float3(1,.375,.052) : i.color.rgb*light*.77;
 return o;
}
float4 frag(V i):SV_Target {
 float d=distance(i.world,_WorldSpaceCameraPos);
 float grit=frac(sin(dot(floor(i.world*15),float3(7.13,43.5,22.3)))*4321.21);
 return float4(lerp(i.c*(.96+.08*grit),float3(.27,.39,.51),smoothstep(4,78,d)),1);
}
ENDCG
}
UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
}
