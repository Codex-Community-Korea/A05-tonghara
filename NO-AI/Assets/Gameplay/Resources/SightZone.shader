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
 // Reinforce both straight sides as well as the curved range limit.
 float angle=x*y;
 float aa=clamp(fwidth(angle),.001,.014);
 float edge=1-smoothstep(.009,.016+aa,(1-x)*y);
 float arc=smoothstep(.976,.989,y);
 float scan=1-smoothstep(.002,.021,abs(y-frac(_Time.y*.43)));
 float alert=smoothstep(0,.88,_Alert);
 float3 tone=lerp(float3(.86,.953,1),float3(1,.47,.041),alert);
 float ink=max(edge,arc);
 float fill=lerp(.23,.36,alert) + .055*y;
 return float4(lerp(tone,float3(1,.975,.89),ink*(.34-.24*alert)),saturate(fill+ink*.61+scan*.14));
 }
 ENDCG
 }
}
}
