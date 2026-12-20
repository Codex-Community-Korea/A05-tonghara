Shader "Signa/V8/AlleySoil" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   struct data { float4 pos:SV_POSITION; float3 tint:COLOR; UNITY_FOG_COORDS(0) };
   data vert(appdata_full i) {
     data o;
     o.pos=UnityObjectToClipPos(i.vertex);
     float3 n=UnityObjectToWorldNormal(i.normal);
     o.tint=i.color.rgb*(float3(.62,.68,.73)+.45*saturate(dot(n,normalize(float3(.4,.75,-.55))))+.1*n.y);
     #ifndef UNITY_COLORSPACE_GAMMA
     o.tint=GammaToLinearSpace(o.tint);
     #endif
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   fixed4 frag(data i):SV_Target {
     fixed4 col=fixed4(i.tint,1);
     UNITY_APPLY_FOG(i.fogCoord,col);
     return col;
   }
   ENDCG
  }
 }
}
