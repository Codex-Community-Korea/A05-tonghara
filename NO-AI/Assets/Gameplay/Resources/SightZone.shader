Shader "Signa/SightZone" {
Properties { _Alert("Alert",Range(0,1))=0 }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Alert;
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;};
 V vert(appdata_base a){V o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.world=mul(unity_ObjectToWorld,a.vertex).xz;return o;}
 float4 frag(V i):SV_Target{
 if(i.world.x>=-18.5 && i.world.x<=13.5 && i.world.y>=-11.8 && i.world.y<=16)discard;
 float y=i.uv.y;
 float x=abs(i.uv.x-.5)*2/max(.001,y);
 float edge=smoothstep(.976,.992,max(x,y));
 float scan=smoothstep(.965,1,frac(y-_Time.y*.52));
 float3 tone=lerp(float3(.87,.945,1),float3(1,.48,.048),smoothstep(0,.94,_Alert));
 return float4(tone,.085+edge*.45+scan*.11+_Alert*.12);
 }
 ENDCG
 }
}
}
