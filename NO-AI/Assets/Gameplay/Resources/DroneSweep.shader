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
 struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
 V vert(appdata_base v){V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
 float4 frag(V i):SV_Target{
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
