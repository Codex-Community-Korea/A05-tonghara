Shader "Signa/DroneSweep" {
Properties { _Alert("Alert",Range(0,1))=0 }
SubShader {
 Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Alert;
 struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0;float2 world:TEXCOORD1; };
 V vert(appdata_base v){V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.world=mul(unity_ObjectToWorld,v.vertex).xz;return o;}
 float4 frag(V i):SV_Target{
 if(i.world.x>=-18.5 && i.world.x<=13.5 && i.world.y>=-11.8 && i.world.y<=16)discard;
 float t=i.uv.y;
 float rim=1-smoothstep(.009,.035,min(t,1-t));
 float a=frac(i.uv.x-_Time.y*.28);
 float beam=pow(a,18);
 float ticks=step(.76,frac(i.uv.x*60))*step(.91,t);
 float3 base=lerp(float3(.07,.83,1),float3(1,.085,.025),_Alert);
 return float4(base,.14+rim*.61+beam*.33+ticks*.36);
 }
 ENDCG
 }
}
}
