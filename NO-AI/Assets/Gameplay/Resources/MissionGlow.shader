Shader "Signa/MissionGlow" {
 SubShader {
  Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
  Cull Off ZWrite Off Blend SrcAlpha One
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 p:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   V vert(appdata_full v) {
    V o; o.p=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; o.color=v.color; return o;
   }
   float4 frag(V i):SV_Target {
    float k=saturate(1-abs(2*i.uv.y-1));
    return float4(i.color.rgb*(.58+1.8*pow(k,5)),i.color.a*k);
   }
   ENDCG
  }
 }
}
