Shader "Signa/Sunbank"
{
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   Cull Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   struct Vary {
    float4 pos:SV_POSITION;
    float3 worldPos:TEXCOORD0;
    float4 color:COLOR;
    UNITY_FOG_COORDS(1)
   };
   Vary vert(float4 vertex:POSITION,float4 color:COLOR)
   {
    Vary o;
    float3 p=mul(unity_ObjectToWorld,vertex).xyz;
    float breeze=sin(dot(p.xz,float2(.92,.56))+_Time.y*1.56)+.37*sin(3.8*p.z+_Time.y*3.1);
    p.xz+=float2(.043,.019)*breeze*color.a;
    o.worldPos=p;
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    o.color=color;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   float h(float2 v){
    float3 a=frac(v.xyx*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
   }
   float stains(float2 q){
    float2 f=frac(q),p=floor(q); f=f*f*(3-2*f);
    return lerp(lerp(h(p),h(p+float2(1,0)),f.x),lerp(h(p+float2(0,1)),h(p+1),f.x),f.y);
   }
   half4 frag(Vary i):SV_Target {
    float3 p=i.worldPos;
    float3 n=normalize(cross(ddy(p),ddx(p)));
    float2 q=float2(p.z+p.x,p.y+.41*p.x-.24*p.z);
    float shade=stains(q*2.15);
    float grit=stains(q*42);
    float damp=stains(float2(q.x*7,p.y*1.84));
    float m=shade*.54+grit*.22+damp*.24;
    float plant=saturate(i.color.a*5);
    float3 albedo=i.color.rgb*(.72+.48*grit+.22*(shade-.5));
    float moss=smoothstep(.49,.69,m+.08*n.y+.07*(1-smoothstep(.1,.48,p.y)));
    float stone=step(.19,i.color.g)*(1-plant)*(1-smoothstep(2.72,3.15,p.y));
    albedo=lerp(albedo,float3(.255,.335,.156)*(.72+.55*grit),moss*stone*.92);
    float3 l=normalize(UnityWorldSpaceLightDir(p));
    float canopy=smoothstep(.14,.86,stains(p.xz*1.1+p.y*.27+float2(.032*_Time.y,0)));
    float3 indirect=lerp(float3(.43,.51,.55),float3(.74,.81,.86),n.y*.5+.5);
    float3 c=albedo*(indirect+_LightColor0.rgb*(.15+.66*saturate(dot(n,l)))*(.48+.52*canopy));
    c*=.71+.29*smoothstep(.01,.66,p.y);
    c+=float3(.112,.122,.043)*i.color.a*canopy;
    // Fade leaves at the lens. Never discard a wall or a road marking.
    if(i.color.a>.01){
     float fade=smoothstep(.32,1.04,distance(p,_WorldSpaceCameraPos.xyz));
     clip(fade-.001-.998*frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837)))));
    }
    #ifndef UNITY_COLORSPACE_GAMMA
    c=GammaToLinearSpace(c);
    #endif
    UNITY_APPLY_FOG(i.fogCoord,c);
    return half4(c,1);
   }
   ENDCG
  }
 }
}
