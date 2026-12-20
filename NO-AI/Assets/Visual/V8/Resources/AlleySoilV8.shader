Shader "Signa/V8/AlleySoil" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   struct data { float4 pos:SV_POSITION; float3 tint:COLOR; UNITY_FOG_COORDS(0) float3 world:TEXCOORD1; float3 normal:TEXCOORD2; float3 eye:TEXCOORD3; float3 actual:TEXCOORD4; };
   data vert(appdata_full i) {
     data o;
     o.pos=UnityObjectToClipPos(i.vertex);
     float3 p=mul(unity_ObjectToWorld,i.vertex).xyz;
     // Remapped forest mesh keeps the authored mud/asphalt coordinates in UV1.
     o.world=i.texcoord1.z < -4 ? i.texcoord1.xyz : p;
     o.eye=_WorldSpaceCameraPos.xyz-p;
     o.actual=p;
     o.normal=UnityObjectToWorldNormal(i.normal);
     o.tint=i.color.rgb;
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   float hash2(float2 p) {
     float3 a=frac(p.xyx*float3(.1031,.103,.0973));
     a+=dot(a,a.yzx+33.33);
     return frac((a.x+a.y)*a.z);
   }
   float noise2(float2 p) {
     float2 i=floor(p), f=frac(p);
     f=f*f*(3-2*f);
     return lerp(lerp(hash2(i),hash2(i+float2(1,0)),f.x),
       lerp(hash2(i+float2(0,1)),hash2(i+1),f.x),f.y);
   }
   fixed4 frag(data i):SV_Target {
     float3 p=i.world, n=i.normal;
     float3 c=i.tint*(float3(.55,.63,.68)+.44*saturate(dot(n,float3(.4,.75,-.55)))+.08*n.y);
     if(abs(p.y-2.027)<.002 && n.y>.9) {
       float2 q=i.actual.xz;
       float warp=noise2(q*1.65)+.38*noise2(q*7.6)-.69;
       float grit=noise2(q*42);
       float road=smoothstep(-12,-7.6,p.z+warp*2.4+abs(p.x)*.35);
       float3 tar=float3(.235,.275,.294)+.088*warp+.044*(grit-.5);
       c=lerp(c*(.88+warp*.24),tar,road);
       float2 joints=abs(frac((q+warp*.036)*float2(.54,.44)+float2(.5,.12))-.5);
       float crack=abs(frac(.76*p.x+.38*p.z+warp*.5)-.5);
       float aa=max(.003,fwidth(crack)*.8);
       float cut=(1-smoothstep(.001,.001+aa,crack))*smoothstep(.34,.69,noise2(q*2.7));
       float seam=1-smoothstep(.002,.002+aa,min(joints.x,joints.y));
       float wet=smoothstep(.055,.22,warp+.11*grit)*smoothstep(-15,-9,p.z);
       float3 v=normalize(i.eye);
       float shine=pow(saturate(1-v.y),2)*smoothstep(.55,1,abs(v.z));
       c=lerp(c,c*.61+float3(.38,.48,.53)*shine,wet);
       c*=1-road*(.54*cut+.32*seam);
       float edge=1-smoothstep(.04,.48,min(abs(i.actual.x+4.475),abs(i.actual.x+1.525))+.16*warp);
       float soil=edge*smoothstep(7.95,8.6,i.actual.z)*(1-smoothstep(14.1,15.8,i.actual.z));
       c=lerp(c,float3(.224,.201,.149)*(.72+grit*.44),soil);
       c*=.8+.21*smoothstep(8,16,i.actual.z);
     }
     #ifndef UNITY_COLORSPACE_GAMMA
     c=GammaToLinearSpace(c);
     #endif
     UNITY_APPLY_FOG(i.fogCoord,c);
     return fixed4(c,1);
   }
   ENDCG
  }
 }
}
