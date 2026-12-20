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
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base a){V o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;return o;}
 float4 frag(V i):SV_Target{
 float y=i.uv.y;
 float x=abs(i.uv.x-.5)*2/max(.001,y);
 float edge=smoothstep(.976,.992,max(x,y));
 float scan=smoothstep(.965,1,frac(y-_Time.y*.52));
 return float4(1,lerp(.57,.035,_Alert),.045,.16+edge*.55+scan*.15+_Alert*.15);
 }
 ENDCG
 }
}
}
