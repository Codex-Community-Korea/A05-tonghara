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
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include "UnityCG.cginc"
            float _Clock, _Wave, _Locked, _Receive, _SashTravel;
            float4 _ForestShift;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 color:TEXCOORD0;
                float3 world:TEXCOORD1;
                float kind:TEXCOORD2;
                float3 objectPoint:TEXCOORD4;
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
                if(k==24 || k==25 || k==40 || k==41){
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
                o.world=k==20?vertex.xyz:(fitted && k<41.5?source.xyz:p);
                o.objectPoint=vertex.xyz;
                o.color=color.rgb;
                o.kind=k;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            // Small-scale weathering in object space remains on the wood and
            // the moving metal, including during the lock's vertical travel.
            float patinaHash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yxz+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float patina(float2 p)
            {
                float2 a=floor(p),t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(patinaHash(a),patinaHash(a+float2(1,0)),t.x),
                            lerp(patinaHash(a+float2(0,1)),patinaHash(a+1),t.x),t.y);
            }
            float leafShadow(float2 v)
            {
                float2 q=v*float2(1.8,2.45)+float2(.048*sin(_Clock*.84+v.y),.035*cos(_Clock*.53+v.x));
                float s=patina(q)+.43*patina(q*3.9)+.215*patina(q*8.75);
                return smoothstep(.619,1.03,s);
            }
            float timberGrain(float2 uv)
            {
                float warp=patina(uv*float2(3.1,8.3));
                float x=uv.y+.018*warp+.00165*sin(uv.x*13+uv.y*41);
                float fine=patina(float2(uv.x*13,x*288));
                float pores=patina(float2(uv.x*127,x*491));
                float ridge=sin(263*x+2.8*warp+sin(x*53));
                return .018*ridge+.103*(fine-.5)+.065*(pores-.5)+.049*(warp-.5);
            }
            // Trace back to the two physical rails. _SashTravel is measured
            // from the actual frame, so the shadow follows both opening leaves.
            float paneLight(float3 p)
            {
                float distanceZ=max(0,3.02-p.z);
                float2 hit=p.xy+distanceZ*float2(-.414,.841);
                float x=hit.x-_SashTravel;
                float w=hit.x+.59837*_SashTravel;
                float spread=.008+.022*distanceZ;
                float fixedPane=1-smoothstep(.025,.032+spread,abs(hit.x-2.144));
                float right=min(abs(x-.187)-.027,abs(x-1.486)-.023);
                float left=min(abs(x+.395)-.052,abs(w+.614)-.054);
                float rails=smoothstep(-spread,spread,min(right,left))*(1-fixedPane);
                float bar=smoothstep(.019,.042+spread,abs(hit.y-2.201));
                float westHole=smoothstep(-1.495,-1.414,w)*(1-smoothstep(-.685,-.635,w));
                float west=step(-.409,w)+westHole*smoothstep(.53,.615,hit.y);
                float lower=smoothstep(.671,.756,hit.y);
                float aperture=step(-1.523,hit.x)*(1-smoothstep(3.001,3.14,hit.x));
                float walk=smoothstep(-.415,-.367,w)*(1-smoothstep(-.449,-.384,x));
                float trans=max(walk,max(west*step(.5,hit.y)*lower,westHole*smoothstep(.53,.602,hit.y)));
                float leaves=leafShadow(hit+float2(.12,0));
                return saturate(aperture*trans*rails*bar*(1-smoothstep(2.306,2.42,hit.y))*(.17+.83*leaves));
            }
            float occlusionBox(float2 x,float2 size,float soft)
            {
                return 1-smoothstep(0,soft,length(max(abs(x)-size,0)));
            }
            float deskShadow(float2 p)
            {
                float2 radio=p-float2(1.695,2.5);
                float2 r=float2(dot(radio,float2(.966,-.259)),dot(radio,float2(.259,.966)));
                float contact=occlusionBox(r,float2(.127,.071),.058);
                float2 book=p-float2(2.042,2.393);
                contact+=occlusionBox(float2(dot(book,float2(.981,-.194)),dot(book,float2(.194,.981))),
                                      float2(.201,.146),.047);
                float2 a=p-float2(2.462,2.37),b=p-float2(2.913,2.635);
                contact+=1-smoothstep(.14,.243,length(a));
                contact+=1-smoothstep(.174,.284,length(b));
                return saturate(contact);
            }
            float castShadow(float2 p)
            {
                float2 r=p-float2(1.695,2.50),b=p-float2(2.04,2.393);
                float2 u=p-float2(2.462,2.37),v=p-float2(2.913,2.635);
                float rCast=occlusionBox(float2(r.x+.414*r.y,r.y+.272),float2(.145,.298),.054);
                float bCast=occlusionBox(float2(b.x+.414*b.y,b.y+.141),float2(.215,.217),.049);
                float uCast=occlusionBox(float2(u.x+.414*u.y,u.y+.215),float2(.199,.267),.114);
                float vCast=occlusionBox(float2(v.x+.414*v.y,v.y+.262),float2(.243,.343),.127);
                return saturate(rCast+bCast+uCast+vCast);
            }
            // The worn lane bends gently away from the right-hand desk.
            // It follows the boards, independent of camera angle.
            float wearAcross(float3 p)
            {
                float t=saturate((p.z-.58)/3.52);
                float x=p.x-.157+.317*t+.045*sin(p.z*4.91);
                float scars=patina(float2(p.x*21,p.z*5.84));
                return (1-smoothstep(.182,.54,abs(x)+.156*(scars-.51)))
                    *smoothstep(.17,1.16,p.z)*(.55+.45*scars);
            }
            float3 stepWood(float3 p,float3 pigment,float3 n)
            {
                float wear=wearAcross(p);
                float branchLight=leafShadow(p.xz+float2(.18,.26));
                float sunPatch=exp(-2.16*abs(p.x+.19))*(.34+.66*branchLight);
                float bevel=saturate(n.y);
                float3 wood=pigment*float3(.674,.696,.717)+timberGrain(p.xz);
                wood+=float3(.317,.235,.139)*bevel*(sunPatch+.366*wear);
                float rough=patina(float2(p.x*34,p.z*84));
                return wood*(.931+.103*rough)+float3(.11,.092,.057)*rough*wear;
            }
            float3 floorWood(float3 p,float3 pigment)
            {
                float seam=abs(frac(p.x/.47)-.5);
                float2 uv=p.zx;
                float nearWall=smoothstep(2.33,3.02,p.z);
                float shade=max(nearWall,smoothstep(2.87,3.54,abs(p.x)));
                float leg=occlusionBox(p.xz-float2(1.605,2.235),float2(.079,.078),.143);
                leg+=occlusionBox(p.xz-float2(3.428,2.235),float2(.079,.078),.135);
                float desk=occlusionBox(p.xz-float2(2.59,2.46),float2(.941,.456),.209);
                float shafts=paneLight(p)*(1-.92*desk);
                float3 oak=pigment*float3(.776,.795,.834)+timberGrain(uv)*.84;
                oak*=1-.29*smoothstep(.424,.499,seam);
                oak*=1-.38*shade-.18*desk;
                float wear=wearAcross(p);
                float opening=smoothstep(.08,1.86,_SashTravel);
                float mote=patina(float2(p.x*5.87,p.z*6.14)+float2(.044*sin(_Clock),0));
                float side=smoothstep(.78,1.84,p.z)*(1-smoothstep(3.21,3.96,p.z));
                float shifted=abs(p.x+.321*(p.z-1.56));
                float pool=(1-smoothstep(.05,.83,shifted))*side*opening;
                float skirt=1-.31*smoothstep(.62,1.91,p.x);
                oak+=float3(.438,.323,.19)*shafts*(.666+.54*mote)*skirt;
                oak+=float3(.157,.106,.048)*wear*(.46+.54*opening);
                oak+=float3(.207,.149,.082)*pool*(.276+.724*mote);
                return oak*(1-.58*saturate(leg))+float3(.019,.022,.023);
            }
            float3 lockSurface(float3 p,float3 q,float3 pigment,float k,float3 n)
            {
                float2 uv=q.xy+q.zz*float2(.217,.65);
                float grit=patina(uv*644);
                float cloud=patina(uv*51);
                float wear=patina(uv*187);
                float2 side=abs(q.xy);
                float mottling=.035*(grit-.5)+.039*(wear-.5)+.028*(cloud-.5);
                float sun=leafShadow(p.zy*2.07+float2(0,1.73));
                float top=saturate((q.x+.25)*1.68+q.y*2.92);
                if(k>33.5 && k<36.5){
                    // Fine dust and a narrow reflection live only in the
                    // recessed display, leaving the lit strokes unobscured.
                    if(k<34.5){
                        float2 g=(q.xy-float2(0,.033))/.015+float2(11,2.5);
                        float2 d=float2(frac((g.x+1)*.25)*4-2,g.y-2.5);
                        float band=exp(-dot(d*float2(.53,.365),d*float2(.53,.365))*.48);
                        float widthGate=1-smoothstep(.161,.194,side.x);
                        float glow=band*widthGate*(1-smoothstep(.063,.099,abs(q.y-.033)));
                        glow+=.55*widthGate*(1-smoothstep(.015,.053,abs(q.y+.058)));
                        float rim=max(smoothstep(.219,.238,side.x),smoothstep(.086,.103,side.y));
                        float reflection=smoothstep(.186,.291,q.x+q.y*.85+cloud*.023);
                        float dust=smoothstep(.797,.957,grit)*(.13+.67*wear);
                        float3 glass=pigment*(.79+.27*cloud)+.44*mottling;
                        glass+=float3(.101,.066,.032)*glow+float3(.12,.092,.062)*reflection;
                        return glass*(1-.49*rim)+dust*float3(.093,.082,.071);
                    }
                    if(k<35.5){
                        float2 tile=abs(frac((q.xy-float2(0,.033))/.015+float2(.5,0))-.5);
                        float border=smoothstep(.31,.486,max(tile.x,tile.y));
                        return pigment*(1.013-.083*border+.023*mottling)+float3(0,.005,.055);
                    }
                    return pigment*(.94+.059*top);
                }
                float light=saturate(dot(n,normalize(float3(.56,.71,-.18))));
                float scrape=smoothstep(.685,.895,wear*.7+grit*.3);
                if(k>32.5 && k<33.5){
                    float chips=saturate((.0156-abs(side.x-.279))*562);
                    chips*=saturate((.1005-side.y)*556);
                    float rough=smoothstep(.41,.73,wear+.31*grit)*(1-.94*chips);
                    float3 paint=lerp(pigment,float3(.158,.149,.13),rough);
                    return paint*(.74+.26*top+.18*sun)+.51*mottling;
                }
                float edge=1-smoothstep(.0003,.0024,min(abs(side.x-.32),abs(side.y-.13)));
                float corrosion=smoothstep(.794,.942,.6*cloud+.4*wear);
                float3 baseColor=lerp(pigment,float3(.348,.193,.097),.44*corrosion);
                float3 steel=baseColor*(.629+.264*sun+.128*light)+mottling*.69;
                float polish=k>36.5?.71:.23;
                float3 warm=float3(.965,.782,.492);
                steel+=warm*(.087*sun*top+.046*scrape+polish*(.47*light+.17*top)*(.34+.66*sun));
                return steel+edge*warm*(.034+.138*wear);
            }
            float3 morning(float3 p,float3 q,float3 pigment,float k,float3 n)
            {
                if(k<20.5){
                    float3 led=(p-float3(-.053,.361,-.097))*float3(17,21,22);
                    float3 screen=(p-float3(0,.259,-.101))*float3(8,22,24);
                    float3 rubber=pigment*float3(.76,.77,.78);
                    rubber+=float3(.046,.047,.047)*smoothstep(.27,.412,p.y);
                    float top=saturate(dot(n,normalize(float3(-.5,.83,-.1))));
                    rubber+=float3(.209,.179,.123)*top*top*smoothstep(.037,.414,p.y);
                    rubber+=.023*(patina(p.xy*331)-.5);
                    rubber*=.56+.44*smoothstep(.002,.051,p.y);
                    rubber+=_Receive*float3(.92,.362,.073)*(.77*exp(-dot(led,led))+.28*exp(-dot(screen,screen)));
                    return rubber;
                }
                float sun=saturate(.54+.29*sin(4.51*p.x+sin(3.3*p.z)+_Clock*.32)+.21*sin(2.95*p.z-p.x));
                if(k>42.5) return stepWood(p,pigment,n);
                if(k>41.5) return floorWood(p,pigment);
                if(k>39.5){
                    // A cooler ground and a warm, transmitting edge in the
                    // gap between window and bank, still visible after lock.
                    float top=smoothstep(.49,1.79,p.y);
                    float haze=smoothstep(.49,1.43,q.z);
                    float mottled=patina(p.zy*float2(3.3,2.1));
                    float3 c=pigment*lerp(float3(.375,.46,.396),float3(.916,1,.841),top);
                    c+=float3(.174,.136,.044)*top*top*(.31+.69*mottled);
                    return lerp(c,float3(.415,.511,.491),haze*.32);
                }
                if(k>38.5){
                    float top=smoothstep(.971,1.694,p.y);
                    float through=saturate(1-abs(dot(n,normalize(float3(.223,.437,.872)))));
                    float warm=saturate(.21+.36*top+.36*through+.22*sun);
                    float3 c=pigment*lerp(float3(.57,.742,.684),float3(1.17,1.145,.933),warm);
                    return c+float3(.206,.164,.041)*top*warm;
                }
                if(k>37.5){
                    float t=(q.y-.718)/lerp(.342,.423,step(2.68,q.x));
                    float grazing=saturate(dot(n,normalize(float3(-.897,.305,.31))));
                    float2 uv=q.xy+q.z*float2(.52,.12);
                    float clay=patina(uv*74)*.49+patina(uv*274)*.51;
                    float scale=1-.38*exp(-abs(t-.82)*17)-.21*(1-smoothstep(.06,.27,t));
                    float highlight=.16+.84*smoothstep(.24,.76,grazing);
                    float flecks=smoothstep(.63,.783,clay);
                    float3 c=pigment*float3(.705,.751,.798)*scale;
                    c+=float3(.413,.29,.157)*highlight*scale*(.66+.63*clay);
                    c+=float3(.058,.049,.036)*flecks+.083*(clay-.5);
                    return c+float3(.063,.052,.027)*smoothstep(.952,1,t);
                }
                if(k<21.5 || (k>27.5 && k<29.5)){
                    float across=max(step(2.142,q.y)*step(q.y,2.309),step(2.36,q.y));
                    across=max(across,step(.575,q.y)*step(q.y,.788));
                    float2 uv=lerp(float2(q.y,q.x+q.z*.31),float2(q.x,q.y+q.z*.41),across);
                    float grain=timberGrain(uv);
                    float lineFalloff=smoothstep(.001,.038,abs(q.y-.708))*smoothstep(.003,.058,abs(q.y-2.186));
                    float joint=min(abs(q.x-2.144),min(abs(q.x-.187),abs(q.x-1.486)));
                    float corner=(1-lineFalloff)*(1-smoothstep(.025,.166,joint));
                    float side=saturate(-.77*n.x+.83*n.y+.118*n.z);
                    float exterior=smoothstep(3.24,3.9,p.z);
                    float reflectSky=smoothstep(.46,1.38,p.y)*exp(-3*abs(p.z-3));
                    float glancing=side*(.17+.83*sun);
                    float sunward=smoothstep(1.63,2.291,p.y)*(1-smoothstep(2.4,2.59,p.y));
                    float sideBounce=reflectSky*sunward*(.32+.68*sun);
                    float3 oak=pigment*lerp(float3(.737,.764,.793),float3(.924,.918,.869),exterior);
                    oak+=grain*.736+float3(.031,.038,.036)*reflectSky;
                    oak+=float3(.261,.195,.114)*glancing;
                    oak+=float3(.095,.078,.054)*sideBounce;
                    oak*=1-.48*corner-.21*(1-smoothstep(.02,.33,p.y));
                    if(k>28.5)oak=pigment*(.76+.24*sun)+grain*.41;
                    return oak;
                }
                if(k<22.5){
                    float direct=paneLight(p)*(1-.93*castShadow(p.xz));
                    float occlusion=deskShadow(p.xz);
                    float top=smoothstep(.688,.717,p.y);
                    float3 stained=pigment*float3(.733,.703,.704)+timberGrain(q.xz);
                    float seam=abs(frac((q.z-2.047)/.286)-.5);
                    float glint=smoothstep(.461,.499,seam)*top;
                    float sunPatch=smoothstep(2.16,2.43,p.x)*(1-smoothstep(3.3,3.61,p.x));
                    float sideGlow=sunPatch*(.18+.78*leafShadow(p.xz+float2(-.19,.58)));
                    float3 rays=float3(.621,.476,.303)*direct*(.69+.31*top);
                    rays+=float3(.319,.208,.115)*sideGlow*top;
                    float3 bounce=float3(.038,.041,.046)+float3(.136,.112,.077)*glint;
                    return (stained+rays+bounce)*(1-.666*occlusion);
                }
                if(k<23.5){
                    float top=smoothstep(.718,1.109,p.y);
                    float3 c=pigment*lerp(float3(.756,.781,.816),float3(.918,.982,.924),top);
                    float sky=saturate(n.y)*paneLight(p);
                    c+=.022*(patina(q.xy*258)-.5);
                    return c+float3(.448,.351,.233)*sky;
                }
                if(k<25.5){
                    float tip=smoothstep(.885,1.86,p.y);
                    float breeze=patina(p.xz*float2(3.16,4.71)+float2(.06*_Clock,0));
                    float light=.45+.55*breeze;
                    float3 c=pigment*lerp(float3(.37,.449,.389),float3(1.19,1.178,.92),tip*light);
                    c+=float3(.231,.219,.078)*tip*tip*light;
                    if(k>24.5 && pigment.r>.69)c+=float3(.22,.203,.147)*tip;
                    return c;
                }
                float height=smoothstep(1.46,2.87,p.y);
                float haze=.068+.17*height+.205*smoothstep(4.69,6.33,p.x);
                if(k>30.5) haze+=.129;
                if(k>26.5 && k<27.5){
                    float bark=timberGrain(float2(q.y,q.x+.31*q.z));
                    return pigment*(.72+.33*sun)+bark*.79+float3(.057,.061,.041)*height;
                }
                float3 leaf=pigment*float3(.826,.945,.793)+float3(.12,.138,.062)*sun;
                return lerp(leaf,float3(.71,.806,.828),haze);
            }
            float4 frag(v2f i):SV_Target
            {
                UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);
                float3 p=i.world, c=i.color;
                float3 crossN=cross(ddx(p),ddy(p));
                float3 normalWS=crossN*rsqrt(max(dot(crossN,crossN),1e-24));
                float3 toEye=i.kind>19.5 && i.kind<20.5 ? float3(0,.19,-1) : _WorldSpaceCameraPos-p;
                if(dot(normalWS,toEye)<0) normalWS=-normalWS;
                if(i.kind>19.5){
                    if(i.kind>20.5) clip(length(p-_WorldSpaceCameraPos)-.24);
                    if(i.kind>31.5 && i.kind<37.5) c=lockSurface(p,i.objectPoint,c,i.kind,normalWS);
                    else {
                        c=morning(p,i.objectPoint,c,i.kind,normalWS);
                        if(_Locked>.5){
                            float mixAmount=i.kind>39.5 && i.kind<41.5?.17:.57;
                            c=lerp(c,dot(c,float3(.23,.66,.11))*float3(.65,.817,.892),mixAmount);
                        }
                    }
                    c=max(c,0);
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
