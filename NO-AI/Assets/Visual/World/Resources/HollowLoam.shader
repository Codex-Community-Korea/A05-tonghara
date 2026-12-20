Shader "Signa/HollowLoam"
{
 SubShader {
  Tags {"Queue"="Geometry" "RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Back
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   struct App { float4 vertex:POSITION; float3 normal:NORMAL; float4 path:TEXCOORD0; };
   struct Data { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float4 path:TEXCOORD1; float3 n:TEXCOORD2; UNITY_FOG_COORDS(3) };
   Data vert(App v){
     Data o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);
     o.path=v.path;
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   float hash2(float2 p){
     float3 a=frac(p.xyx*float3(.1031,.103,.0973));
     a+=dot(a,a.yzx+33.33);
     return frac((a.x+a.y)*a.z);
   }
   float noise2(float2 q){
     float2 a=floor(q), f=frac(q);
     f=f*f*(3-2*f);
     return lerp(lerp(hash2(a),hash2(a+float2(1,0)),f.x),
                 lerp(hash2(a+float2(0,1)),hash2(a+1),f.x),f.y);
   }
   half4 frag(Data i):SV_Target {
     float3 p=i.p;
     float2 uv=p.xz+float2(.34,-.19)*p.y;
     float2 drift=uv+float2(.048,.021)*sin(_Time.y*1.56+uv.x*.92+uv.y*.56);
     float shade=noise2(drift*1.17+float2(.42,2.1));
     float frond=noise2(drift*float2(6.7,4.3)+shade);
     float spot=.55*shade+.30*frond+.15*noise2(drift*19);
     float fade=.061+min(.13,fwidth(spot));
     float sun=smoothstep(.553-fade,.553+fade,spot);
     float patchiness=noise2(uv*.62)+.48*noise2(uv*2.88);
     float scuff=noise2(uv*float2(9,13)+patchiness);
     float footprint=max(length(ddx(uv)),length(ddy(uv)));
     float grain=lerp(noise2(uv*63),.5,smoothstep(.012,.067,footprint));
     float d=i.path.x+.42*(patchiness-.73)+.17*(scuff-.5)+.09*(grain-.5);
     float track=1-smoothstep(.57,1.24,d);
     float sward=smoothstep(.67,1.62,d);
     float rut=1-smoothstep(.02,.26,abs(d-.45));
     float openSky=i.path.y*(1-.78*i.path.w);
     float exposure=lerp(sun,.66+.31*sun,openSky);
     float3 grass=lerp(float3(.19,.256,.145),float3(.407,.469,.228),saturate(.78*patchiness+.22*openSky));
     float3 bank=lerp(float3(.226,.238,.18),grass,smoothstep(.28,.85,i.n.y));
     float3 moss=lerp(bank,grass,.37+.23*scuff);
     float3 clay=lerp(float3(.299,.25,.193),float3(.488,.39,.277),saturate(scuff*.47+patchiness*.44));
     float3 albedo=lerp(float3(.256,.237,.148),moss,sward);
     albedo=lerp(albedo,clay*(.95+.095*rut),track);
     albedo*=.78+.27*grain+.11*scuff;
     float3 n=normalize(i.n);
     float sunFace=saturate(dot(n,normalize(float3(-.58,.78,-.27))));
     float3 light=float3(.68,.77,.84)+float3(.79,.68,.42)*exposure*(.38+.74*sunFace);
     float3 col=albedo*light+float3(.045,.037,.014)*exposure;
     float3 view=normalize(_WorldSpaceCameraPos.xyz-p);
     float ripple=noise2(uv*float2(6,32)+float2(.03,.017)*_Time.y);
     float water=smoothstep(.48,.74,i.path.z+.22*(scuff-.5)+.16*(patchiness-.68));
     float puddle=track*smoothstep(1.13,1.33,patchiness+.22*rut)*.47;
     float fresnel=pow(1-saturate(dot(n,view)),3);
     float3 sky=lerp(float3(.207,.278,.233),float3(.714,.814,.818),saturate(fresnel+.28*sun+.18*ripple));
     col=lerp(col,sky,saturate(water+puddle)*(.52+.45*ripple));
     col+=float3(.23,.216,.157)*water*sun*smoothstep(.63,.81,ripple);
     float farHill=smoothstep(13,39,length(p-_WorldSpaceCameraPos.xyz));
     col=lerp(col,float3(.574,.679,.654),farHill*.55);
     #ifndef UNITY_COLORSPACE_GAMMA
      col=GammaToLinearSpace(col);
     #endif
     UNITY_APPLY_FOG(i.fogCoord,col);
     return half4(col,1);
   }
   ENDCG
  }
 }
}
