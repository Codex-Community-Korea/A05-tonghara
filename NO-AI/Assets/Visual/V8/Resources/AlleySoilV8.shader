Shader "Signa/V8/AlleySoil" {
 Properties { [HideInInspector] _WestGlade ("West glade", Float) = 0 }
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
   float _WestGlade;
   struct data { float4 pos:SV_POSITION; float3 tint:COLOR; UNITY_FOG_COORDS(0) float3 world:TEXCOORD1; float3 normal:TEXCOORD2; float3 eye:TEXCOORD3; float3 actual:TEXCOORD4; };
   data vert(appdata_full i) {
     data o;
     o.pos=UnityObjectToClipPos(i.vertex);
     float3 p=mul(unity_ObjectToWorld,i.vertex).xyz;
     // Remapped forest mesh keeps the authored mud/asphalt coordinates in UV1.
     o.world=(i.texcoord1.z < -4 || i.texcoord1.y < -11) ? i.texcoord1.xyz : p;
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
   // Project the same moving canopy across loam and rock. The broad limb
   // shadows stay in place while only their fine fringe shifts in the wind.
   float fleck(float2 uv){
     float2 sway=float2(.048,.021)*sin(_Time.y*1.56+uv.x*.92+uv.y*.56);
     float2 a=uv+sway;
     float broad=noise2(a*1.17+float2(.42,2.1));
     float frond=noise2(a*float2(6.7,4.3)+broad);
     float fringe=noise2(a*19.0);
     float shape=.55*broad+.30*frond+.15*fringe;
     float feather=.061+min(.13,fwidth(shape));
     return smoothstep(.553-feather,.553+feather,shape);
   }
   fixed4 frag(data i):SV_Target {
     float3 p=i.world, n=i.normal;
     float3 c=i.tint*(float3(.55,.63,.68)+.44*saturate(dot(n,float3(.4,.75,-.55)))+.08*n.y);
     if(p.y < -11) {
       float2 uv=i.actual.xz;
       float canopy=noise2(uv*1.23+float2(.026*_Time.y,0));
       float grain=noise2(uv*62);
       float lichen=noise2(uv*4.1)+.36*noise2(uv*12.3);
       float wear=1-smoothstep(.18,.98,p.x+.3*(lichen-.67));
       float3 loam=lerp(float3(.244,.289,.182),float3(.548,.452,.331),wear);
       float3 dirt=lerp(loam,i.tint,.31);
       float shade=.64+.26*canopy+.37*fleck(uv);
       float roots=1-smoothstep(.34,.85,abs(uv.x+5.43-.21*(uv.y-10.5)));
       shade*=1-.43*roots*(1-smoothstep(.9,1.48,abs(uv.y-10.5)));
       c=dirt*shade*(.78+.25*grain+.16*lichen);
       c+=float3(.08,.085,.053)*smoothstep(.86,1.13,lichen)*wear;
       float2 stump=uv-float2(-8.598,10.70);
       float footwell=length((uv-float2(-7.5,10.7))*float2(1.08,.77));
       float breadcrumb=length((uv-float2(-5.47,8.08))*float2(.47,1.3));
       float glow=1-smoothstep(.08,1.02,min(footwell,breadcrumb)+.16*(lichen-.61));
       c+=float3(.127,.096,.039)*glow*(.43+.57*canopy);
       c*=.52+.48*smoothstep(.12,.48,length(stump));
       c+=float3(.044,.013,.002)*smoothstep(.30,.85,sin(_Time.y*3.73))*(1-smoothstep(.15,.54,length(stump-float2(.26,-.1))));
     }
     else if(abs(p.y-2.027)<.002 && n.y>.9) {
       float2 q=i.actual.xz;
       float warp=noise2(q*1.65)+.38*noise2(q*7.6)-.69;
       float grit=noise2(q*42);
       float road=smoothstep(-12,-7.6,p.z+warp*2.4+abs(p.x)*.35);
       if(_WestGlade>.5){
         float drift=abs(q.x+3.42+.12*sin(q.y*3.6));
         float scuff=noise2(q*float2(6.3,1.7))+.31*grit;
         float endLine=16.06+1.14*saturate(drift)+warp*.73+.52*(scuff-.65);
         clip(min(17.81,endLine)-q.y);
         road=smoothstep(13.58,16.95,q.y+warp*1.41-drift*.62);
         float3 earth=lerp(float3(.29,.252,.185),float3(.492,.407,.306),saturate(1.19-drift+.23*warp));
         c=lerp(c,earth*(.71+.29*scuff+.18*grit),smoothstep(8.9,13.7,q.y));
       }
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
       // Wear continues across the join onto the main track.
       float turn=min(abs(q.y-8),abs(q.y-13));
       float branch=(1-smoothstep(.21,.97,turn+warp*.22))*(1-smoothstep(-4.55,-3.07,q.x));
       c=lerp(c,float3(.49,.403,.303)*(.8+grit*.21+warp*.15),_WestGlade*branch);
       // Broken shade tapers away before the open street.
       float veil=_WestGlade*(1-smoothstep(12.3,15.63,q.y));
       float sun=fleck(q);
       float2 flow=q*float2(2.14,1.42)+.23*warp;
       float scratch=noise2(q*float2(32,19)+warp);
       float gritFine=noise2(q*87.0);
       float rut=abs(abs(q.x+3+.12*sin(q.y*1.63))-.77);
       float pools=noise2(flow)+.27*noise2(flow*3.8)+.12*scratch-.24*rut;
       float water=smoothstep(.918,.965,pools);
       float damp=smoothstep(.74,.945,pools);
       float shoulder=abs(q.x+3+.16*sin(q.y));
       float track=smoothstep(6.72,8.52,q.y)*(1-smoothstep(14.21,15.78,q.y));
       float3 clay=lerp(float3(.255,.241,.204),float3(.433,.346,.256),smoothstep(.16,.8,scratch*.47+.55*warp+.36));
       clay*=.86+.23*gritFine+.12*warp;
       float3 dirt=lerp(c,clay,track*.76);
       dirt*=1-.24*damp;
       float fringe=shoulder+.31*warp+.18*(scratch-.5);
       float contact=smoothstep(.85,1.52,fringe);
       float undergrowth=contact*track*(1-.75*branch);
       float litter=smoothstep(.39,.76,.62*scratch+.38*gritFine+.21*warp);
       dirt=lerp(dirt,float3(.22,.228,.136)*(.71+.37*gritFine),undergrowth*(.24+.61*litter));
       dirt*=1-.35*contact*track;
       float3 earthLit=dirt*(float3(.75,.83,.89)+sun*float3(.74,.63,.42));
       earthLit+=float3(.081,.072,.05)*sun*(.5+.5*gritFine);
       float fresnel=pow(1-saturate(v.y),3);
       float ripple=noise2(q*float2(12,41)+.026*sin(_Time.y*1.2));
       float3 sky=lerp(float3(.28,.354,.37),float3(.71,.804,.838),saturate(fresnel+sun*.39+ripple*.26));
       earthLit=lerp(earthLit,sky,water*track*(1-.68*undergrowth)*(.24+.53*fresnel)*(.76+.24*ripple));
       earthLit+=float3(.17,.147,.114)*water*sun*smoothstep(.54,.75,ripple);
       c=lerp(c,earthLit,veil);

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
