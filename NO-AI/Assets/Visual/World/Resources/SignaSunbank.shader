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
    float seed=floor(color.a*255+.5);
    if(seed>=222 && seed<=243){
      float phase=seed-222;
      float fall=frac(.067*_Time.y+phase*.618034);
      float theta=phase*5.73+fall*13.2;
      p.y+=(1-fall)*(2.7+.48*cos(phase))+.044*sin(theta*3);
      p.xz+=float2(.43*sin(theta),.38*cos(theta*.77));
      color.a=0;
    }else{
      float gust=1+.31*sin(1.12*_Time.y+.65*p.z-.2*p.x);
      p.xz+=float2(.043,.019)*breeze*color.a*gust;
    }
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
    // Suppress sparkling grain on fine branches at distance.
    float footprint=max(length(ddx(q)),length(ddy(q)));
    grit=lerp(grit,.5,smoothstep(.013,.05,footprint));
    float m=shade*.54+grit*.22+damp*.24;
    float plant=saturate(i.color.a*5);
    float3 albedo=i.color.rgb*(.72+.48*grit+.22*(shade-.5));
    float moss=smoothstep(.59,.78,m+.08*n.y+.07*(1-smoothstep(.1,.48,p.y)));
    float stone=step(.19,i.color.g)*(1-plant)*(1-smoothstep(2.72,3.15,p.y));
    albedo=lerp(albedo,float3(.291,.323,.211)*(.72+.55*grit),moss*stone*.61);
    // Ochre soil under slate, with mineral streaks instead of a green wash.
    float wash=stains(float2(q.x*1.15,p.y*5.2+shade*1.4));
    albedo*=1+stone*(.21*(wash-.5)+.12*(damp-.5));
    float dry=smoothstep(12.8,22,p.z);
    float3 straw=float3(1.11,.99,.82)*dot(albedo,float3(.27,.61,.12));
    albedo=lerp(albedo,straw,plant*(.13+.47*dry));
    float3 l=normalize(UnityWorldSpaceLightDir(p));
    float canopy=smoothstep(.14,.86,stains(p.xz*1.1+p.y*.27+float2(.032*_Time.y,0)));
    float3 indirect=lerp(float3(.43,.51,.55),float3(.74,.81,.86),n.y*.5+.5);
    float3 c=albedo*(indirect+_LightColor0.rgb*(.15+.66*saturate(dot(n,l)))*(.48+.52*canopy));
    c*=.71+.29*smoothstep(.01,.66,p.y);
    c+=float3(.112,.122,.043)*i.color.a*canopy;
    // Open sky above the bank lights the thin, back-facing edges of the leaves.
    float grove=1-smoothstep(13.25,16.05,p.z);
    float greenLeaf=smoothstep(.014,.062,i.color.g-i.color.r)*plant*grove;
    float rim=1-saturate(abs(dot(n,normalize(_WorldSpaceCameraPos.xyz-p))));
    float skylight=smoothstep(1.14,4.25,p.y);
    c+=greenLeaf*(.21+.79*skylight)*(.31+.69*canopy)*
       (float3(.096,.123,.064)+rim*rim*float3(.138,.153,.054));
    float bark=(1-plant)*grove*(1-smoothstep(.22,.32,i.color.g))*(1-abs(n.y));
    c*=1+bark*(.56*(damp-.5)+.23*(wash-.5));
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
