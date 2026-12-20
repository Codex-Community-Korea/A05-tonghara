Shader "Hidden/Signa/Refuge"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Clock, _Wave, _Locked, _Receive;
            float4 _ForestShift;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 color:TEXCOORD0;
                float3 world:TEXCOORD1;
                float kind:TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            v2f vert(float4 vertex:POSITION,float4 color:COLOR,float4 source:TEXCOORD1)
            {
                v2f o;

                float k=floor(color.a*255+.5);
                if(k>=5 && k<=15){
                    float envelope=.38+.62*abs((k-10)*.2);
                    float strength=.17+envelope*(.42+.41*abs(sin(_Clock*6.2+k*.22)))*(.8+.2*cos(k*2.3+_Clock*8));
                    vertex.y=.259+(vertex.y-.259)*strength;
                }
                float3 p=mul(unity_ObjectToWorld,vertex).xyz;
                // UV1 holds the authored positions of the fitted cabin and verge.
                bool fitted=_ForestShift.w>.5 && source.w>1.5;
                float height=fitted?source.y:p.y;
                float sway=sin(1.67*_Clock+p.z*1.75+p.x+sin(_Clock*.7+p.x*2.6));
                if(k==1){
                    p.x+=.036*sway*saturate((height-2)*2.4);
                    p.z+=.016*cos(_Clock*1.34+p.x*2.1);
                }
                if(k==3){
                    // Correlated bending keeps the petals and tips attached.
                    float flex=smoothstep(.17,1.95,p.y);
                    p.xz+=flex*float2(.044*sway,.036*sin(1.29*_Clock+p.x+p.z*2));
                }
                if(k==17){
                    float h=saturate((height-2.03)*.76);
                    p.x+=h*h*(.07*sway+.038*sin(2.7*_Clock+p.x*6+p.z));
                    p.z+=.035*h*sin(2.04*_Clock+p.x*3);
                }
                if(k==18 || k==19){
                    float bend=saturate((p.x+1.8)*.28);
                    p.y+=bend*(.026*sin(p.x+_Clock*1.51)+.019*sway);
                    if(k==18)p.x+=.025*sway;
                }
                if(k==24 || k==25){
                    float flex=smoothstep(.71,2.08,p.y);
                    float gust=sin(1.82*_Clock+.97*p.x+p.z)+.4*sin(2.81*_Clock+p.x*3.22);
                    p.xz+=flex*float2(.04*gust,.024*sway);
                }
                if(k==26 || k==30 || k==31){
                    float branch=saturate((p.y-1.15)*.83);
                    p.xz+=branch*float2(.026*sway,.014*sin(1.22*_Clock+1.75*p.z));
                    p.y+=branch*.016*sin(2.23*p.x+_Clock*1.63);
                }
                if(k==4) p.xy+=.135*float2(sin(p.x*5+_Clock),cos(p.z*5+_Clock));
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.world=k==20?vertex.xyz:(fitted?source.xyz:p);
                o.color=color.rgb;
                o.kind=k;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            // The transceiver retains its own local coordinates. The other
            // batches use the real shelf, branch and flower positions.
            float3 morning(float3 p,float3 pigment,float k)
            {
                if(k<20.5){
                    float3 led=(p-float3(-.053,.361,-.097))*float3(17,21,22);
                    float3 screen=(p-float3(0,.259,-.101))*float3(8,22,24);
                    float3 c=pigment*float3(.69,.72,.76);
                    c+=float3(.036,.046,.047)*smoothstep(.27,.412,p.y);
                    c+=_Receive*float3(.92,.362,.073)*(.77*exp(-dot(led,led))+.28*exp(-dot(screen,screen)));
                    return c;
                }
                float sun=saturate(.56+.29*sin(4.51*p.x+sin(3.3*p.z)+_Clock*.32)+.21*sin(2.95*p.z-p.x));
                if(k<21.5){
                    float axis=lerp(p.x,p.y,step(2.154,p.y)*step(p.y,2.278));
                    float grain=sin(227*axis+2.1*sin(p.y*4.52)+3*sin(23*axis));
                    float rim=.27*smoothstep(.675,.74,p.y)*sun;
                    float bleed=exp(-7*abs(p.z-3.02))*smoothstep(.65,1.2,p.y);
                    float3 frame=pigment*(float3(.58,.614,.663)+rim)+grain*.009;
                    return frame+bleed*float3(.058,.067,.062)*(.47+.53*sun);
                }
                if(k<22.5){
                    float3 c=pigment*float3(1,.975,.875);
                    float r=sin(223*p.z+4*sin(2.6*p.x)+3*sin(38*p.z));
                    float contact=1-smoothstep(.076,.243,length((p.xz-float2(1.695,2.5))*float2(1,1.52)));
                    contact+=1-smoothstep(.056,.214,length((p.xz-float2(2.056,2.416))*float2(.84,1.27)));
                    contact+=1-smoothstep(.081,.295,length(p.xz-float2(2.462,2.37)));
                    contact+=1-smoothstep(.116,.36,length(p.xz-float2(2.913,2.635)));
                    float2 local=p.xz-float2(1.695,2.50);
                    float2 footprint=abs(float2(dot(local,float2(.966,-.259)),dot(local,float2(.259,.966))));
                    float baseShade=1-smoothstep(.004,.054,length(max(footprint-float2(.136,.082),0)));
                    float penumbra=1-smoothstep(.088,.218,abs(local.x-.32*local.y));
                    penumbra*=smoothstep(-.413,-.094,local.y)*(1-smoothstep(-.055,.091,local.y));
                    float mullion=1-smoothstep(.034,.089,abs(p.x+.246*(3-p.z)-2.144));
                    float sky=.954+.14*sun-.164*mullion;
                    c*=sky*(1-.63*saturate(.68*contact+.57*baseShade+.5*penumbra));
                    return c+.013*r+.013;
                }
                if(k<23.5){
                    float upper=smoothstep(.718,1.47,p.y);
                    float3 c=pigment*lerp(float3(.74,.77,.78),float3(.98,1.06,.91),upper);
                    float back=saturate((pigment.g-pigment.r)*5.6);
                    float soil=1-smoothstep(.715,.806,p.y);
                    c*=1-.34*soil;
                    return c+float3(.085,.113,.057)*upper*sun*(1+.56*back);
                }
                if(k<25.5){
                    float rim=smoothstep(.83,1.88,p.y);
                    float3 c=pigment*lerp(float3(.37,.53,.41),float3(.99,1.075,.92),rim);
                    c+=float3(.076,.091,.063)*rim*sun;
                    return c;
                }
                if(k>27.5 && k<29.5){
                    float knot=sin(p.y*5.12+sin(p.x*12.3));
                    float u=p.x+.008*knot+.004*sin(23*p.y+p.x);
                    float fibre=sin(u*206+1.33*sin(u*34))+.39*sin(u*429);
                    float outside=smoothstep(3.18,3.91,p.z);
                    float bounce=saturate(.35+.51*sun+.18*p.y);
                    float3 oak=pigment*lerp(float3(.55,.626,.69),float3(.946,.94,.861),outside);
                    float3 cut=pigment*(.79+.24*sun);
                    return lerp(oak+.011*fibre,cut,step(28.5,k))+bounce*float3(.023,.031,.035);
                }
                float height=smoothstep(1.46,2.87,p.y);
                float haze=.10+.19*height+.24*smoothstep(4.69,6.33,p.x);
                if(k>30.5) haze+=.136;
                if(k>26.5 && k<27.5) haze*=.46;
                float3 leaf=pigment*float3(.89,.97,.91)+float3(.075,.096,.066)*sun;
                return lerp(leaf,float3(.752,.836,.843),haze);
            }
            float4 frag(v2f i):SV_Target
            {
                float3 p=i.world, c=i.color;
                if(i.kind>19.5){
                    if(i.kind>20.5) clip(length(p-_WorldSpaceCameraPos)-.24);
                    c=morning(p,c,i.kind);
                    if(_Locked>.5) c=lerp(c,dot(c,float3(.23,.66,.11))*float3(.55,.78,.92),.68);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        c=GammaToLinearSpace(c);
                    #endif
                    float4 painted=float4(c,1);
                    UNITY_APPLY_FOG(i.fogCoord,painted);
                    return painted;
                }
                float3 eye=_WorldSpaceCameraPos-_ForestShift.xyz;
                // The R2 interior beam and R4 gable can cross the camera boom.
                // Fade just the overhead boards, retaining jambs and collision geometry.
                if (p.y>4.49 && p.z>-19.47 && p.z<-18.27 && abs(p.x)<1.94)
                {
                    float nearBeam = 1-smoothstep(2.05,2.65,abs(eye.z+18.95));
                    float highEye = smoothstep(3.98,4.34,eye.y);
                    float trim = 1-smoothstep(1.48,1.94,abs(p.x));
                    float noise = frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837))));
                    clip(1.0-nearBeam*highEye*trim-(.001+.999*noise));
                }
                if(i.kind>17.5){
                    // Only dissolve twigs within the camera boom, never the far canopy.
                    float canopy=length(eye-float3(.57,4.22,-17.22));
                    float clearance=min(length(p-eye),canopy);
                    float coverage=smoothstep(2.56,3.32,clearance);
                    float bank=smoothstep(1.26,2.05,-p.x);
                    coverage=max(coverage,bank*smoothstep(.72,1.45,length(p-eye)));
                    float grain=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837))));
                    clip(coverage-(.001+.999*grain));
                }
                float garden=1-smoothstep(-15,-8.8,p.z);
                float shade=sin(p.z*4.5-p.x*3.3+sin(p.z*3.8+p.x*4.3+_Clock*.43));
                float sun=smoothstep(-.25,.27,shade+sin(1.65*p.x+p.z*3.5));
                float pool=smoothstep(-22,-19,p.z)*(1-smoothstep(-15,-9,p.z));
                float warmth=pool*(.28+.72*sun);
                float ground=1-smoothstep(2.05,2.4,p.y);
                float edge=smoothstep(1.04,1.65,abs(p.x));
                c*=1-ground*edge*.26;
                c*=lerp(float3(.87,.96,1),float3(1,.98,.89),garden);
                c+=c*float3(.36,.28,.12)*warmth;
                float inside=1-smoothstep(-19.85,-18.81,p.z);
                c*=lerp(float3(1,1,1),float3(.73,.83,.87),inside*.88);
                // Cool occluded wood, grazing light along the sill and a broken
                // reflection of the opening over the boards closest to the door.
                if(p.z < -17.45){
                    float room=1-smoothstep(-19.47,-18.37,p.z);
                    float sill=step(2.803,p.y)*step(p.y,2.849)*step(.889,abs(p.x))*step(-20.09,p.z);
                    float dy=p.y-2;
                    float floorMask=1-smoothstep(.032,.135,dy);
                    float beam=(1-smoothstep(.67,1.27,abs(p.x+.27*(p.z+19))))*floorMask;
                    float shaft=beam*smoothstep(-22.12,-19.29,p.z);
                    // Saw lines bend around knots. The rail grain runs across the floor grain.
                    float u=lerp(p.x,p.z+20,sill);
                    float v=lerp(p.z+20,p.x,sill);
                    float2 knot=frac(float2(u*4,v*1.38))-.5;
                    float ring=dot(knot,knot*float2(1.9,1));
                    float warp=exp(-ring*17);
                    float phase=207*u+2.8*sin(32*u+v*2.5)+4*warp+.76*sin(9*v+u*16);
                    float timber=sin(phase)+.44*sin(phase*2.76)+warp*(sin(ring*210)-1.65);
                    float seams=abs(frac((p.x+2)*4)-.5)*2;
                    float board=1-.28*smoothstep(.88,1,seams);
                    float strip=1-smoothstep(.018,.05,abs(p.x-.93-.22*(p.z+20)));
                    float light=smoothstep(-21.67,-19.41,p.z)*(.38+.62*sun)*(1-.81*strip);
                    float3 shadeColor=c*float3(.49,.52,.56)+float3(.012,.024,.029);
                    // Project the bright opening and its mullions diagonally across the floor.
                    float sx=p.x+.31*(-19.22-p.z);
                    float lattice=smoothstep(.014,.089,abs(sx-.11))*smoothstep(.015,.093,abs(sx-.799));
                    float beyond=smoothstep(-.43,-.17,sx)*(1-smoothstep(1.56,1.91,sx));
                    float poolLight=beyond*lattice*smoothstep(-21.44,-20.1,p.z)*(1-smoothstep(-19.72,-19.45,p.z));
                    shadeColor+=float3(.106,.106,.085)*shaft*(.44+.41*sun);
                    shadeColor+=float3(.136,.149,.125)*poolLight*floorMask*(.51+.49*sun);
                    shadeColor+=floorMask*(timber*.012+float3(.139,.096,.042)*light);
                    shadeColor*=lerp(1,board*(.61+.39*shaft),floorMask);
                    float contact=exp(-length((p.xz-float2(.974,-19.87))*float2(7,12)));
                    contact+=exp(-length((p.xz-float2(1.656,-19.85))*float2(6,9)));
                    contact+=exp(-length((p.xz-float2(1.23,-19.82))*float2(7,9)));
                    float3 honey=c*float3(.98,.91,.76)*(1-.78*saturate(contact));
                    honey*=.83+.17*sun;
                    honey+=timber*.023+.009*sin(390*p.z+sin(23*p.x));
                    shadeColor=lerp(shadeColor,honey,sill);
                    c=lerp(c,shadeColor,room);
                    if(i.kind>16.5 && i.kind<17.5){
                        float rim=smoothstep(2.35,3.64,p.y);
                        c=i.color*float3(.96,1,.92)+rim*float3(.088,.095,.034);
                    }
                }
                if(i.kind>17.5){
                    float light=saturate((p.y-3.91)*1.24+.23*sun);
                    c=lerp(i.color*.72,i.color*float3(1.04,1.11,1.05),light);
                    c+=float3(.058,.11,.124)*smoothstep(-17,-15.7,p.z);
                }
                if(p.z>-17.45 && p.z<-9.2 && abs(p.x)<4.98 && c.g>c.r*1.03 && c.g>c.b*1.12){
                    float muted=dot(c,float3(.25,.61,.14));
                    c=lerp(c,muted*float3(.72,.88,.85),.44);
                }
                if(abs(i.kind-3)<.4){
                    float edgeLight=smoothstep(.81,1.94,p.y);
                    c=i.color*lerp(float3(.43,.58,.56),float3(1.22,1.2,.96),edgeLight);
                    c+=float3(.12,.117,.035)*edgeLight*(.25+.75*sun);
                    c=lerp(c,float3(.62,.76,.73),.41*smoothstep(5,8,p.x));
                }
                float wave=_Wave*46-(26-p.z);
                if(p.z<0){
                    c+=float3(1,.49,.12)*exp(-wave*wave*.35);
                    float gray=dot(c,float3(.23,.66,.11));
                    c=lerp(c,gray*float3(.55,.78,.92),.78*max(_Locked,smoothstep(0,1,wave)));
                }
                if(abs(i.kind-2)<.4)c=i.color*(.82+.44*pow(abs(cos(_Clock*3.927)),6));
                if(_Locked>.5 && p.x>5.17 && abs(p.y-3.8)<.18 && abs(p.z+15)<.35)c=i.color;
                if(i.kind>=5 && i.kind<15.5)c=lerp(float3(.79,.90,.92),float3(1.13,.515,.106),_Receive);
                if(i.kind>15.5 && i.kind<16.5)c=lerp(float3(.8,.93,.95),float3(1.19,.701,.215),_Receive);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                float4 result=float4(c,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
