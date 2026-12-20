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
                if(k==1 || k==45){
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
            // Fibres run along the length of each cut board. In the occasional
            // knot the grain parts to either side of the dark heartwood.
            float cedarFibre(float2 st)
            {
                float2 cell=floor(st*float2(1.39,3.48));
                float2 delta=frac(st*float2(1.39,3.48))-.5;
                float seed=patinaHash(cell);
                delta+=float2(.33*(seed-.5),.32*(frac(17.3*seed)-.5));
                float radial=length(delta*float2(.88,1.26));
                float fall=1-smoothstep(.018,.232,radial);
                float knot=smoothstep(.49,.83,seed)*fall;
                float2 uv=st+float2(0,.122*delta.y*knot);
                float fibres=timberGrain(uv);
                float ring=sin(237*radial+3.41*seed);
                float furrow=patina(uv*float2(2.81,44.12));
                float split=smoothstep(.807,.942,furrow);
                return .793*fibres+(.057*ring-.077)*knot+.089*(furrow-.5)-.083*split;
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
            // Parallel rays from the window. A pot casts a tapered ellipse
            // around its projected axis, not the square of its bounding box.
            float potShade(float2 d,float h,float r)
            {
                float span=h/.841;
                float z=min(span,max(0,(.414*d.x-d.y)*.85368));
                float radius=r*(.96+.39*z/span);
                float soft=.012+.047*z;
                float edge=length(d-float2(.414,-1)*z)-radius;
                return 1-smoothstep(-soft,soft,edge);
            }
            float castShadow(float2 p)
            {
                float2 r=p-float2(1.695,2.50),b=p-float2(2.04,2.393);
                float2 u=p-float2(2.462,2.37),v=p-float2(2.913,2.635);
                float soft=.013+.039*saturate(-r.y);
                float rCast=occlusionBox(float2(r.x+.414*r.y,r.y+.285),float2(.151,.333),soft);
                float bCast=occlusionBox(float2(b.x+.414*b.y,b.y+.098),float2(.224,.218),.021);
                float uCast=potShade(u,.342,.1686);
                float vCast=potShade(v,.423,.2085);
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
                float2 legRay=float2(p.x+.414*(p.z-2.235),p.z-1.838);
                float longLeg=occlusionBox(float2(legRay.x-1.605,legRay.y),float2(.067,.423),.043);
                longLeg+=occlusionBox(float2(legRay.x-3.428,legRay.y),float2(.067,.423),.043);
                float2 topHit=p.xz+float2(-.414,1)*max(0,.718-p.y)/.841;
                float apron=occlusionBox(topHit-float2(2.54,2.476),float2(1.009,.428),.054);
                float rootBed=1-smoothstep(.102,.344,length((p.xz-float2(2.881,2.52))*float2(.83,1)));
                rootBed=max(rootBed,1-smoothstep(.132,.471,length(p.xz-float2(3.196,1.03))));
                float shafts=paneLight(p)*(1-.94*saturate(desk+apron+longLeg));
                float3 oak=pigment*float3(.776,.795,.834)+timberGrain(uv)*.84;
                oak*=1-.29*smoothstep(.424,.499,seam);
                oak*=1-.43*shade-.27*desk;
                oak*=1-.15*apron-.088*saturate(longLeg);
                float wear=wearAcross(p);
                float opening=smoothstep(.08,1.86,_SashTravel);
                float mote=patina(float2(p.x*5.87,p.z*6.14)+float2(.044*sin(_Clock),0));
                float side=smoothstep(.78,1.84,p.z)*(1-smoothstep(3.21,3.96,p.z));
                float shifted=abs(p.x+.321*(p.z-1.56));
                float pool=(1-smoothstep(.05,.83,shifted))*side*opening;
                float skirt=1-.31*smoothstep(.62,1.91,p.x);
                oak+=float3(.547,.405,.241)*shafts*(.426+.857*mote)*skirt;
                oak+=float3(.157,.106,.048)*wear*(.46+.54*opening);
                oak+=float3(.207,.149,.082)*pool*(.276+.724*mote);
                return oak*(1-.58*saturate(leg))*(1-.62*rootBed)+float3(.013,.016,.018);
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
                if(k>46.5){
                    float bounce=smoothstep(.006,.089,p.y);
                    return pigment*(.427+.37*bounce)+.081*(patina(p.xz*107)-.49);
                }
                if(k>45.5){
                    float across=step(.739,abs(q.y))*(1-step(1.69,abs(q.x)));
                    float2 uv=lerp(float2(q.y,q.x+q.z*.377),float2(q.x,q.y+q.z*.212),across);
                    float grain=cedarFibre(uv);
                    float rim=saturate(dot(n,normalize(float3(.172,.583,.793))));
                    float corner=1-smoothstep(.02,.31,abs(p.z-3));
                    float under=1-smoothstep(.006,.226,p.y);
                    float3 wood=pigment*float3(.584,.598,.617)+.672*grain;
                    wood+=float3(.183,.145,.079)*rim*sun;
                    return wood*(1-.336*corner-.28*under);
                }
                if(k>44.5){
                    float tip=smoothstep(.036,.566,p.y);
                    float spot=leafShadow(p.xz+float2(.154,-.49));
                    float edge=saturate(.31+.69*dot(n,normalize(float3(-.514,.823,.467))));
                    float side=smoothstep(2.52,3.68,p.x);
                    float3 fresh=pigment*lerp(float3(.219,.277,.261),float3(.709,.748,.529),tip);
                    float shaft=smoothstep(.061,.76,p.y)*(.27+.73*spot)*(.37+.63*edge);
                    fresh+=float3(.372,.301,.093)*shaft*(.41+.59*side);
                    return fresh*(.65+.35*edge)+float3(.022,.033,.026)*tip;
                }
                if(k>42.5) return stepWood(p,pigment,n);
                if(k>41.5) return floorWood(p,pigment);
                if(k>39.5){
                    // The shade deepens down among the stems. Adjacent blades
                    // intercept different amounts of scattered light across a fold.
                    float top=smoothstep(.749,1.706,p.y);
                    float back=smoothstep(.49,1.24,q.z);
                    float broad=patina(float2(2.17*p.z-.949*p.y,2.16*p.y+.53*p.x));
                    float thin=patina(p.zy*float2(12.87,4.52));
                    float beam=smoothstep(.451,.826,broad+.24*thin);
                    float turn=saturate(dot(n,normalize(float3(-.42,.63,-.642))));
                    float3 baseGrass=pigment*lerp(float3(.24,.316,.304),float3(.738,.798,.621),top);
                    float3 gold=float3(.274,.204,.047)*top*(.128+.872*beam)*(.54+.46*turn);
                    float3 grass=baseGrass+gold;
                    if(k>40.5 && pigment.b>.487)grass=pigment*(.817+.146*beam);
                    return lerp(grass,float3(.409,.546,.526),(.044+.187*top)*back);
                }
                if(k>38.5){
                    float top=smoothstep(.955,1.724,p.y);
                    float facing=dot(n,normalize(float3(-.431,.737,.841)));
                    float through=saturate(-facing);
                    float warm=saturate(.12+.42*top+.27*sun+.35*through);
                    float light=smoothstep(.086,.677,facing);
                    float dark=smoothstep(.53,.929,patina(p.xy*float2(6.41,8.27)+p.z*.81));
                    float3 c=pigment*lerp(float3(.311,.395,.346),float3(.94,.979,.727),warm);
                    c+=pigment*(.204*light+.146*through)*sun;
                    c+=float3(.219,.166,.039)*top*(.63*through+.37*sun);
                    // Pale sepals retain a cool shade beneath the cupped flower.
                    float pale=smoothstep(.45,.695,pigment.b);
                    c=lerp(c,pigment*(.737+.278*top)+float3(.059,.046,.022)*sun,pale);
                    float pollen=smoothstep(.671,.89,pigment.r)*(1-smoothstep(.19,.41,pigment.b));
                    c=lerp(c,pigment*float3(1.068,.953,.79),pollen);
                    return c*(1-.187*dark);
                }
                if(k>37.5){
                    float second=step(2.669,q.x);
                    float h=lerp(.342,.423,second);
                    float2 centre=lerp(float2(2.462,2.37),float2(2.913,2.635),second);
                    // The little pot beyond the right jamb has local vertices.
                    if(q.x<1){centre=float2(-.096,3.366);h=.205;}
                    float t=(q.y-(q.x<1?.704:.718))/h;
                    float2 circle=(q.xz-centre)/h;
                    float2 outwards=circle/max(.01,length(circle));
                    float graze=saturate(dot(outwards,float2(-.934,.357)));
                    float2 uv=q.xy+q.z*float2(.52,.12);
                    float weather=patina(uv*12.42);
                    float clay=patina(uv*93)*.53+patina(uv*267)*.47;
                    float pores=smoothstep(.731,.89,clay);
                    float lip=1-.49*exp(-abs(t-.823)*17);
                    float foot=.53+.47*smoothstep(.02,.29,t);
                    float worn=smoothstep(.733,.932,weather+.19*(clay-.5));
                    float skim=smoothstep(.096,.65,graze+.104*(weather-.5));
                    float rim=smoothstep(.952,1,t);
                    float crown=saturate(n.y)*rim;
                    float arc=sin(283*t+2.163*weather);
                    float3 baseClay=lerp(pigment,float3(.498,.337,.193),worn*.45);
                    float3 c=baseClay*float3(.691,.697,.744);
                    c+=float3(.541,.364,.172)*(skim*(.596+.643*clay)+.37*crown);
                    c+=.114*(clay-.5)+.069*(weather-.5)+.01*arc;
                    c+=float3(.096,.076,.035)*worn-.137*pores;
                    return (c+float3(.111,.079,.053)*rim)*lip*foot;
                }
                if(k<21.5 || (k>27.5 && k<29.5)){
                    float across=max(step(2.142,q.y)*step(q.y,2.309),step(2.36,q.y)*step(q.y,2.576));
                    across=max(across,step(.575,q.y)*step(q.y,.788));
                    float2 uv=lerp(float2(q.y,q.x+q.z*.31),float2(q.x,q.y+q.z*.41),across);
                    float grain=cedarFibre(uv);
                    float lineFalloff=smoothstep(.001,.038,abs(q.y-.708))*smoothstep(.003,.058,abs(q.y-2.186));
                    float joint=min(abs(q.x-2.144),min(abs(q.x-.187),abs(q.x-1.486)));
                    float corner=(1-lineFalloff)*(1-smoothstep(.025,.166,joint));
                    float side=saturate(-.774*n.x+.821*n.y+.109*n.z);
                    float exterior=smoothstep(3.24,3.9,p.z);
                    float reflectSky=smoothstep(.46,1.38,p.y)*exp(-3*abs(p.z-3));
                    float glancing=side*(.18+.82*sun);
                    float sunward=smoothstep(1.63,2.291,p.y)*(1-smoothstep(2.4,2.59,p.y));
                    float sideBounce=reflectSky*sunward*(.32+.68*sun);
                    float3 oak=pigment*lerp(float3(.694,.67,.689),float3(.946,.904,.864),exterior);
                    float inside=1-exterior;
                    float edgeLight=smoothstep(.17,.736,side);
                    oak+=grain*.814+float3(.024,.032,.034)*reflectSky;
                    oak+=float3(.376,.266,.14)*glancing;
                    oak+=float3(.183,.142,.075)*sideBounce*(.104+.896*edgeLight);
                    // The underside of a rail and the header rebate both trap
                    // the skylight. Keep their direct-lit side faces separate.
                    float rebate=exp(-18*abs(q.y-2.407))+exp(-27*abs(q.y-.568));
                    float floorJoin=1-smoothstep(.017,.196,p.y);
                    float overhead=smoothstep(2.51,2.58,p.y);
                    float beneath=1-smoothstep(.31,.617,p.y);
                    float lowDesk=smoothstep(1.52,1.66,p.x)*(1-smoothstep(.588,.674,p.y));
                    float key=paneLight(p)*smoothstep(1.84,2.41,p.z)*(1-smoothstep(2.53,2.91,p.z));
                    oak+=float3(.284,.205,.117)*key*(.25+.75*side);
                    oak*=1-.469*corner-.201*floorJoin;
                    oak*=1-inside*(.326*rebate+.338*overhead+.132*beneath+.202*lowDesk);
                    if(k>28.5)oak=pigment*(.76+.24*sun)+grain*.41;
                    return oak;
                }
                if(k<22.5){
                    float shadow=castShadow(p.xz);
                    float direct=paneLight(p);
                    float occlusion=deskShadow(p.xz);
                    float top=smoothstep(.688,.717,p.y);
                    float3 stained=pigment*float3(.594,.61,.646)+cedarFibre(q.xz);
                    float seam=abs(frac((q.z-2.047)/.286)-.5);
                    float glint=smoothstep(.445,.498,seam)*top;
                    float sunPatch=smoothstep(2.16,2.43,p.x)*(1-smoothstep(3.3,3.61,p.x));
                    float sideGlow=sunPatch*leafShadow(p.xz+float2(-.19,.58));
                    float3 rays=float3(.669,.477,.272)*direct*(.47+.53*top);
                    rays+=float3(.225,.141,.073)*sideGlow*top;
                    float3 bounce=float3(.027,.031,.035)+float3(.157,.126,.074)*glint*(.47+.53*direct);
                    float3 wood=stained*(1-.151*shadow)+rays*(1-.974*shadow)+bounce;
                    return wood*(1-.716*occlusion);
                }
                if(k<23.5){
                    float top=smoothstep(.718,1.109,p.y);
                    float3 c=pigment*lerp(float3(.631,.658,.68),float3(.941,.973,.929),top);
                    float sky=saturate(n.y)*paneLight(p);
                    c+=.028*(patina(q.xy*258)-.5);
                    float stock=step(.176,pigment.r)*step(pigment.r,.572);
                    float pale=step(.548,pigment.r)*step(.334,pigment.b);
                    float paper=sin(1963*q.y+.5*sin(q.x*23.7));
                    c+=pale*.037*paper;
                    c+=float3(.086,.075,.071)*stock*saturate(n.y);
                    return c+float3(.496,.395,.278)*sky;
                }
                if(k<25.5){
                    float tip=smoothstep(.827,1.808,p.y);
                    float breeze=patina(p.xz*float2(3.16,4.71)+float2(.06*_Clock,0));
                    float thin=abs(dot(n,normalize(float3(-.315,.572,.837))));
                    float light=saturate(.364+.487*breeze+.293*thin);
                    float3 c=pigment*lerp(float3(.285,.369,.326),float3(1.209,1.213,.946),tip*light);
                    c+=float3(.231,.209,.081)*tip*tip*light;
                    float back=smoothstep(4.06,5.55,p.z);
                    c=lerp(c,float3(.327,.464,.386),.20*back);
                    if(k>24.5 && pigment.b>.478)
                        c=lerp(c,pigment*(.863+.183*tip),.786);
                    return c;
                }
                float height=smoothstep(1.46,2.87,p.y);
                float distanceAir=smoothstep(4.95,6.31,p.x);
                float haze=.029+.118*height+.149*distanceAir;
                if(k>30.5) haze+=.128;
                if(k>26.5 && k<27.5){
                    float bark=timberGrain(float2(q.y,q.x+.31*q.z));
                    float rim=saturate(dot(n,normalize(float3(-.682,.618,.434))));
                    float3 c=pigment*(.583+.251*sun)+bark*.573;
                    float barkLight=leafShadow(p.zy+float2(.41,.583));
                    c+=float3(.346,.257,.112)*height*rim*(.37+.63*barkLight);
                    return lerp(c,float3(.387,.486,.501),.237*smoothstep(5.2,8.01,p.x));
                }
                float through=saturate(.52+.48*dot(n,normalize(float3(-.613,.374,.698))));
                float3 leaf=pigment*float3(.732,.841,.816)+float3(.216,.196,.084)*sun*through;
                float scattering=patina(p.zy*float2(3.57,3.15)+.938*p.x);
                leaf*=.762+.362*scattering;
                leaf+=float3(.249,.209,.081)*height*smoothstep(.327,.854,scattering)*through;
                leaf+=float3(.046,.064,.047)*height;
                haze+=smoothstep(4.886,5.678,p.z)*.104;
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
