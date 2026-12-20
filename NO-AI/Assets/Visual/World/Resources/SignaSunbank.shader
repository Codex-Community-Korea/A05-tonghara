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
    float3 spray:TEXCOORD2;
    UNITY_FOG_COORDS(1)
   };
   Vary vert(float4 vertex:POSITION,float4 color:COLOR)
   {
    Vary o;
    float3 p=mul(unity_ObjectToWorld,vertex).xyz;
    float lift=smoothstep(.35,3.6,p.y);
    float ripple=sin(3.8*p.z+_Time.y*3.1+p.y*.76);
    float breeze=sin(dot(p.xz,float2(.92,.56))+_Time.y*1.56+lift*.35)
                +(.19+.16*lift)*ripple;
    float seed=floor(color.a*255+.5);
    o.spray=0;
    if(seed>=244 && seed<=247){
      float tip=step(246,seed);
      o.spray=float3(frac(seed*.5)*4-1,tip,1);
      color.a=.125+.59*tip;
    }
    // Device parts are rigid. 248 is the amber lens and 249 the casing.
    if(seed==248 || seed==249){
      o.spray.z=seed==248?-2:-1;
      color.a=0;
    }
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
   float fleck(float2 uv){
     float2 sway=float2(.048,.021)*sin(_Time.y*1.56+uv.x*.92+uv.y*.56);
     float2 a=uv+sway;
     float broad=stains(a*1.17+float2(.42,2.1));
     float frond=stains(a*float2(6.7,4.3)+broad);
     float fringe=stains(a*19.0);
     float shape=.55*broad+.30*frond+.15*fringe;
     float feather=.061+min(.13,fwidth(shape));
     return smoothstep(.553-feather,.553+feather,shape);
   }
   // Paired leaflets with a tapered base and a short midrib. The pattern
   // is defined in branch coordinates so wind never slides it across a leaf.
   float leaflet(float2 uv,out float vein){
    float t=uv.y*6.0+.32*step(0,uv.x);
    float row=floor(t);
    float x=abs(uv.x)/(.84-.043*row+.10*sin(row*3.5));
    float y=frac(t)-.15-.43*x-.12*x*x;
    float halfWidth=.332*max(0,1-abs(2*x-1)*abs(2*x-1));
    float blade=min(halfWidth-abs(y),1-x);
    float rib=.018-.012*uv.y-abs(uv.x);
    vein=1-smoothstep(.012,.055,abs(y));
    return max(rib,min(blade,5.99-row));
   }
   half4 frag(Vary i):SV_Target {
    float3 p=i.worldPos;
    if(i.spray.z<-.5){
      float3 faceNormal=normalize(cross(ddy(p),ddx(p)));
      float wear=stains(float2(p.x+p.z,p.y)*148);
      float light=.78+.24*abs(faceNormal.y)+.15*wear;
      float3 radio=i.color.rgb*light;
      float blink=smoothstep(.30,.85,sin(_Time.y*3.73));
      if(i.spray.z< -1.5)radio=lerp(float3(.49,.143,.026),float3(1.52,.61,.094),blink);
      else radio+=float3(.34,.095,.011)*blink*(1-smoothstep(.009,.061,distance(p,float3(-7.2704,.691,13.4641))));
      #ifndef UNITY_COLORSPACE_GAMMA
      radio=GammaToLinearSpace(radio);
      #endif
      UNITY_APPLY_FOG(i.fogCoord,radio);
      return half4(radio,1);
    }
    // A pierced canopy needs no sediment or stone evaluation. Use a light
    // transmission term instead of painting opaque sheets in the bright sky.
    if(i.spray.z>.5){
      float veinMask;
      float mask=leaflet(i.spray.xy,veinMask);
      clip(mask-.00001);
      float3 ray=p-_WorldSpaceCameraPos.xyz;
      float dist=length(ray);
      float closeFade=smoothstep(.43,1.31,dist);
      clip(closeFade-.001-.998*frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837)))));
      float2 uv=p.xz+float2(.56,-.26)*p.y;
      float soft=stains(uv*1.17+float2(.42,2.1));
      float micro=stains(uv*float2(6.7,4.3)+soft);
      float through=smoothstep(.31,.77,soft*.69+.31*micro);
      float edge=1-smoothstep(.008,.081,mask);
      float skyWeight=smoothstep(2.35,4.65,p.y);
      float3 leaf=i.color.rgb*(.65+.32*micro+.12*skyWeight);
      leaf*=float3(.58,.71,.81)+through*float3(.76,.61,.29);
      leaf+=float3(.13,.134,.056)*through*(.14+.32*edge+.18*veinMask);
      float air=smoothstep(3.1,12,dist);
      leaf=lerp(leaf,float3(.59,.68,.665),.38*air);
      #ifndef UNITY_COLORSPACE_GAMMA
      leaf=GammaToLinearSpace(leaf);
      #endif
      UNITY_APPLY_FOG(i.fogCoord,leaf);
      return half4(leaf,1);
    }
    float3 n=normalize(cross(ddy(p),ddx(p)));
    float2 q=float2(p.z+p.x,p.y+.41*p.x-.24*p.z);
    // Blend away from edge-on projection on oblique stone planes and crowns.
    float overhead=smoothstep(.41,.87,abs(n.y));
    float facing=smoothstep(.07,.48,abs(n.x-n.z));
    float2 bankUV=lerp(float2(p.z-p.x,p.y+.16*p.x),q,facing);
    q=lerp(q,lerp(bankUV,p.xz,overhead),1-smoothstep(14.7,16.2,p.z));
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
    // Jagged sediment lines: compress the striations vertically and break
    // them up with runoff. No repeated blocks or rectangular mortar joints.
    float rock=stone*smoothstep(.255,.357,i.color.g)*(1-smoothstep(15.2,16.6,p.z));
    float2 cut=float2(p.x+p.z,p.y-.071*p.z+.064*p.x);
    float erosion=stains(cut*float2(2.1,3.9))+.2*stains(cut*14.6);
    float bed=cut.y*2.75+.93*erosion+.29*shade;
    float fold=abs(frac(bed)-.5);
    float crack=(1-smoothstep(.008,.038+min(.09,fwidth(bed)),fold))*smoothstep(.26,.61,damp);
    float fissure=1-smoothstep(.009,.042,abs(frac(cut.x*.95+.29*wash+.18*erosion)-.5));
    float3 slate=lerp(float3(.204,.212,.191),float3(.395,.402,.376),saturate(erosion*.63+wash*.29+.22*(grit-.5)));
    slate*=.89+.21*grit-.41*crack-.27*fissure*shade;
    float lichen=smoothstep(.61,.79,.5*shade+.21*grit+.31*wash+.19*abs(n.y));
    slate=lerp(slate,float3(.278,.316,.147)*(.62+.62*grit),lichen);
    albedo=lerp(albedo,slate,rock*.89);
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
    if(p.x< -9.6 && bark>.02){
     float2 timber=float2((p.x+p.z)*31+shade*2.76,p.y*2.95);
     float groove=stains(timber)+.23*stains(timber*2.67);
     c*=1+bark*(.26*(groove-.57)-.19*(1-smoothstep(.18,.33,groove)));
    }
    float leafSun=fleck(p.xz+float2(.56,-.26)*p.y);
    float under=grove*(1-smoothstep(3.1,5.7,p.y));
    c*=lerp(float3(1,1,1),float3(.78,.87,.92)+float3(.62,.49,.31)*leafSun,under);
    // Break the triangular underside into patches of cool and sunlit leaf colour.
    float fineLeaf=greenLeaf*smoothstep(1.65,2.48,p.y);
    float vein=smoothstep(.36,.74,.53*wash+.29*shade+.18*grit);
    c*=1+fineLeaf*(vein-.5)*.43;
    // Cool shade on the undersides. Keep direct light on the small leaf tips.
    float underside=fineLeaf*(1-smoothstep(.46,.78,i.color.a));
    c*=lerp(float3(1,1,1),float3(.63,.68,.76),underside);
    float transmitted=greenLeaf*(.21+.79*leafSun)*(.25+.75*rim)*(1-.55*underside);
    c+=float3(.265,.282,.086)*transmitted;
    c+=float3(.087,.062,.022)*leafSun*rock;
    // Haze belongs only to distant bank and branches, never to the street.
    float rooted=greenLeaf*(1-smoothstep(.018,.29,p.y));
    c*=1-.38*rooted;
    float aerial=grove*smoothstep(4.25,12,distance(p,_WorldSpaceCameraPos.xyz));
    c=lerp(c,float3(.56,.65,.65),aerial*.275);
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
