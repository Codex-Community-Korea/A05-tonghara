Shader "Signa/VistaV2"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            #include "SignaStrideV2.cginc"
            float _Unveil, _VistaPart;
            float4 _NorthSeam, _RelayFront;

            float approachDistance()
            {
                // The reflection probe at the crossing is in the city from frame one.
                // Do not bake the cabin's fog veil into a once-per-level reflection.
                float3 delta=_WorldSpaceCameraPos.xyz-_NorthSeam.xyz-float3(0,.74,-10.42);
                bool probe=dot(delta,delta)<.0064 && abs(abs(UNITY_MATRIX_P._m11)-1)<.01;
                return probe ? 19 : _Unveil;
            }
            // Matches VistaGeometry.Part. Never apply a street grade to another team's roofs.
            #define ARCADE 1
            #define PAVEMENT 2
            #define EXCHANGE 3
            #define RESIDENCE 4
            #define CROWD 5
            #define PIER 6
            #define GROVE 7
            #define GATE 8
            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 gait : TEXCOORD0;
            };
            struct Pixel
            {
                float4 pos : SV_POSITION;
                float3 ws : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 paint : COLOR;
                UNITY_FOG_COORDS(2)
                float visibility : TEXCOORD3;
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.ws = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.visibility = 1;
                // Only the procession mesh has UV0. Its shared 60 m cycle avoids overtaking.
                if (v.gait.y > .8)
                {
                    float bone=v.gait.z;
                    float h=v.gait.y;
                    NorthStep stepper=northStep(v.gait.x,h,bone);
                    float height=(o.ws.y-v.gait.w)/h;
                    float phase=stepper.cycle*6.28318531;
                    float legCycle=stepper.leg;
                    float lift=stepper.lift;
                    o.ws.z+=stepper.z-v.gait.x;
                    if (abs(bone)<2.5)
                    {
                        float ankle = saturate((.87-height)/.75);
                        float knee = saturate(1-abs(height-.428)*2.77);
                        if (abs(bone)==1)
                        {
                            o.ws.z += stepper.reach*ankle + .138*h*lift*knee;
                            o.ws.y += .121*h*lift*ankle;
                        }
                        else if (abs(bone)==2)
                        {
                            float arm=saturate((1.37-height)*1.72);
                            o.ws.z -= h*.205*arm*cos(6.28318531*legCycle-.37);
                            o.ws.y += .044*h*arm*arm*abs(cos(phase));
                        }
                        else
                        {
                            float hem=saturate((.87-height)*2.51);
                            o.ws.z += h*hem*(.043*sin(phase*2)-.031);
                        }
                        o.ws.y += h*.024*(1-ankle)*(.5-.5*cos(2*phase));
                        o.ws.x += .025*h*sin(phase)*saturate(height*1.34);
                    }
                    o.visibility=stepper.visibility;
                }
                // The distant ring must leave no pale silhouette between canopy leaves.
                if(_VistaPart>0 && _Unveil<16.45)
                {
                    float stage=approachDistance();
                    o.visibility*=(_VistaPart==GATE || _VistaPart==CROWD)
                        ? smoothstep(14.05,16.45,stage) : smoothstep(11.35,13.54,stage);
                }
                o.pos = UnityWorldToClipPos(o.ws);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.paint = v.color;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.11369,.13787));
                q += dot(q, q.yzx + 23.71);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                            lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }

            float4 _RingOrigin;
            float4 _RingBasis;
            half4 frag(Pixel i) : SV_Target
            {
                if (i.visibility <= 0) discard;
                if (i.visibility < 1)
                    clip(i.visibility - frac(dot(floor(i.pos.xy),float2(.7548777,.5698403))) - .001);
                float3 n = normalize(i.normal);
                float3 v = normalize(_WorldSpaceCameraPos.xyz-i.ws);
                float3 l = normalize(UnityWorldSpaceLightDir(i.ws));
                // Vertical rain marks break up the long metal faces.
                float2 uv = lerp(float2(i.ws.x+i.ws.z,i.ws.y),i.ws.xz,abs(n.y));
                float stain = noise(uv*float2(.71,.22));
                float runs = noise(uv*float2(14,.42));
                float fade = 1-smoothstep(.26,1.6,fwidth(uv.x)*14);
                float wet = saturate(stain + (runs-.5)*.36*fade);
                float grazing = pow(1-saturate(dot(n,v)),4);
                float sheen = pow(saturate(dot(reflect(-l,n),v)),32);
                float3 ambient = lerp(unity_AmbientEquator.rgb,
                    n.y>0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb,abs(n.y));
                float3 light = .22 + ambient*.87 + _LightColor0.rgb*saturate(dot(n,l))*.84;
                float3 alloy = i.paint.rgb*(.84+.22*wet)*light;
                alloy += (.12*grazing+.28*sheen)*(.17+wet)*float3(.77,.91,1);
                float lamp = i.paint.a;
                float3 road=i.ws-_NorthSeam.xyz;
                // Rebase only the masonry pattern. Air, reveal and the beacon
                // remain in the fixed coordinate system of the avenue.
                float3 facade=i.ws-_RelayFront.xyz;
                bool relayFront=_RelayFront.w>.5 && abs(facade.x)<6;
                float ax=abs(road.x);
                float facing=saturate(dot(n,v));
                float window=step(.002,lamp)*(1-step(.006,lamp));
                float vertical=1-saturate(abs(n.y));
                float wetWall=stain*.36+runs*.64;
                float dist=length(_WorldSpaceCameraPos.xyz-i.ws);

                if(window>.5)
                {
                    // Sky and distant masonry shift across the glass, interior blinds stay put.
                    float3 ray=reflect(-v,n);
                    float2 roomUV=uv*float2(.59,.27);
                    // Anchor both the blind pattern and room tint to each storey.
                    // On the hand-off tower the returns have a different bay pitch.
                    if(relayFront)
                    {
                        // Project the three planes of the 1.18 m chamfer separately.
                        float bay=abs(n.z)>.97 ? (facade.x+2.35)/1.124 :
                                  abs(n.x)>.97 ? (facade.z+.935)/.61 : 5.5;
                        roomUV=float2(bay,(-facade.y)/3.71);
                    }
                    float room=hash(floor(roomUV));
                    float ripple=(runs-.5)*.013*fade;
                    // Opposite parapets are reflected on a common plane. A ray
                    // moves continuously across adjacent windows even on a turn.
                    float travel=(_VistaPart==ARCADE?14.7:29.3)/max(.31,facing);
                    float3 mirror=road+ray*travel;
                    float sideDot=dot(mirror.xz,float2(.794,-.608));
                    float blockId=floor(sideDot*.099);
                    float rise=hash(float2(blockId,.814));
                    float roofY=4.5+20.1*rise;
                    float sky=smoothstep(roofY-1.27,roofY+1.26,mirror.y+ripple*travel);
                    float litSide=smoothstep(.14,.32,frac(sideDot*.099));
                    float bandY=abs(frac((mirror.y+.71*rise)*.301)-.5);
                    float paneLight=(1-smoothstep(.19,.322,bandY))*litSide;
                    float3 cityTint=float3(.064,.099,.134)+float3(.057,.078,.082)*paneLight;
                    float3 skyTint=lerp(float3(.289,.391,.441),float3(.552,.624,.638),
                                        saturate(1.17-ray.y-.68*rise));
                    float3 reflected=lerp(cityTint,skyTint,sky);
                    float interior=.43+.45*room+.12*stain;
                    float blinds=smoothstep(.28,.71,frac(uv.y*3.81+.02))*fade;
                    float inner=abs(frac(roomUV.y)-.5);
                    float lintel=smoothstep(.144,.39,inner);
                    float glint=smoothstep(.77,.924,room)*(.52+.48*sky);
                    float fresnel=.168+.46*grazing+.206*room;
                    alloy=lerp(float3(.039,.056,.077)*interior,reflected,fresnel);
                    alloy*=(.89+.17*wet)*(1-.38*lintel);
                    alloy+=glint*float3(.133,.18,.19)+.012*blinds;
                    lamp=0;
                }

                if(_RingBasis.w>.5)
                {
                    if(_VistaPart==ARCADE || _VistaPart==RESIDENCE || _VistaPart==EXCHANGE)
                    {
                        // Lintel drip marks, mineral staining, and less skylight under projections.
                        float rain=noise(uv*float2(3.64,.215));
                        // The larger aggregate stays visible where the fine
                        // vertical streaks have filtered out to avoid sparkle.
                        float aggregate=noise(uv*float2(1.57,2.23)+stain*2.46);
                        float runoff=smoothstep(.45,.736,wetWall*.49+.33*rain+.18*aggregate);
                        float fine=lerp(rain,runs,fade);
                        float marks=vertical*(1-window*.65);
                        alloy*=1-marks*(.23*runoff+.124*(1-rain)+.22*(1-fine));
                        float deposit=smoothstep(.52,.754,.48*aggregate+.52*stain);
                        float bloom=deposit*marks*(.053+.045*rain);
                        alloy+=bloom*float3(.86,.71,.587);
                        alloy*=1-marks*.257*runoff*(.53+.47*aggregate);
                        // Wet bevels and end grain pick up only the sun-facing edge.
                        float turn=saturate(dot(n,l)*1.32);
                        alloy+=marks*turn*(.012+.06*aggregate)*_LightColor0.rgb;
                        alloy*=1-.32*saturate(-n.y);
                        float ledge=saturate(n.y)*(.046+.043*wet);
                        alloy+=ledge*float3(.73,.84,.856);
                        if(_VistaPart==ARCADE)
                        {
                            float atBase=1-smoothstep(.12,1.02,road.y);
                            float eave=exp2(-1.64*abs(road.y-2.77));
                            float shadow=1-smoothstep(2.61,3.11,road.y);
                            float courtyard=road.x<0 ? .66:.79;
                            float mouth=1-smoothstep(7.07,8.91,ax);
                            alloy*=lerp(.9,courtyard,shadow)*(1-.48*atBase)*(1-.45*eave);
                            alloy*=1-.123*mouth;
                            // A cool return under the gallery, below the intensity
                            // of the occupied market on the opposite corner.
                            float canter=smoothstep(.04,.72,abs(n.x*n.z)*2);
                            float shadeBand=1-smoothstep(.18,.75,frac((road.y-.113)/3.38));
                            alloy*=.82+.104*canter-.23*shadeBand*vertical;
                            alloy+=window*(.024+.055*grazing+.033*canter)*float3(.64,.83,.96);
                            // The lowest mist wraps the actual ground-floor recess;
                            // the upper floors still read as a dark silhouette.
                            float damp=exp2(-1.23*abs(road.y-1.02+.24*stain));
                            float edgeAir=smoothstep(7.4,15.1,dist)*(1-smoothstep(23,43,dist));
                            alloy=lerp(alloy,float3(.505,.608,.625),
                                       damp*edgeAir*(.29+.23*aggregate));
                            alloy+=saturate(n.y)*.026*float3(.78,.84,.87);
                        }
                        else
                        {
                            float pitch=_VistaPart==EXCHANGE?3.71:3.23;
                            float drop=frac((road.y-.67)/pitch);
                            float shade=exp2(-8*(1-drop));
                            float fluting=exp2(-12*abs(frac(uv.x*.755)-.5));
                            float lift=smoothstep(-5,30,i.ws.y);
                            alloy*=lerp(.78,1.02,lift)*(1-.24*shade*vertical);
                            alloy+=.013*fluting*vertical*(1-runoff);
                            if(_VistaPart==RESIDENCE)
                            {
                                float closeWall=1-smoothstep(39,82,dist);
                                float drip=smoothstep(.32,.78,.41*fine+.59*rain);
                                float plaster=exp2(-7*frac((.60-road.y)/3.23));
                                alloy*=1-closeWall*(.178*vertical+.41*drip*plaster*marks);
                                alloy+=closeWall*marks*.058*deposit*(1-drip);
                            }
                            if(_VistaPart==EXCHANGE)
                            {
                                // Rain tracks begin on the actual sill and die out below it.
                                float wallTop=road.x<0?28.3:relayFront?39.2:23.6;
                                float fall=frac((wallTop-3.39-road.y)/3.71);
                                float drip=smoothstep(.44,.8,.47*rain+.53*fine);
                                float wetEdge=exp2(-fall*(3.4+7*(1-drip)));
                                float runMark=wetEdge*vertical*(1-.86*window);
                                alloy*=1-runMark*(.23+.58*drip);
                                alloy+=runMark*.078*fine*float3(.76,.81,.82);
                                // Window heads receive little skylight beneath the slabs.
                                float occlusion=exp2(-8.4*fall);
                                alloy*=1-.31*occlusion*vertical;
                                float opening=smoothstep(.72,.96,wetWall);
                                alloy+=window*opening*.057*float3(.69,.856,.935);
                                // The broad south elevation stays in shade. The west
                                // return picks up open sky, revealing the corner in motion.
                                float wall=relayFront?1:0;
                                float quiet=wall*(1-smoothstep(9,15,road.y));
                                float west=saturate(-n.x);
                                float masonry=.568+.104*deposit+.237*saturate(n.y);
                                alloy*=lerp(1,masonry+.214*window,wall);
                                alloy+=wall*west*(.058+.073*window)*float3(.52,.81,1);
                                float arris=abs(n.x*n.z)*2;
                                alloy+=wall*arris*(.039+.044*window)*float3(.604,.79,.89);
                                alloy+=wall*saturate(n.y)*.073*float3(.66,.79,.84);
                                // A quiet strip behind the second craft and receiver.
                                // Fixed to the masonry, independent of camera and time.
                                alloy=lerp(alloy,float3(.044,.063,.081),.218*quiet);
                                lamp*=1-.78*quiet;
                            }
                        }
                    }
                    if(_VistaPart==CROWD)
                    {
                        // A single cool line catches the turned shoulders. The back of the
                        // coat stays dark even where the axial sky is almost white.
                        float rise=smoothstep(.12,1.98,road.y);
                        float rim=pow(1-facing,2.7)*saturate(.26+n.z*.5+n.y*.61);
                        alloy=alloy*lerp(.464,.94,rise)+rim*float3(.149,.178,.184);
                        alloy*=.93+.108*wet;
                    }
                    if(_VistaPart==GROVE)
                    {
                        float root=smoothstep(.21,1.37,road.y);
                        alloy*=lerp(.47,.83,root)*(.84+.23*wet);
                        alloy+=.036*grazing*float3(.68,.72,.41)*smoothstep(.31,.69,stain);
                    }
                    if(_VistaPart==PIER)
                    {
                        float rain=smoothstep(.42,.81,wetWall);
                        float ribs=abs(frac((road.z-9.08)/9.04+.5)-.5);
                        float head=exp2(-1.15*abs(road.y+1.46));
                        float soffit=head*(1-smoothstep(.087,.36,ribs));
                        alloy*=.84-.163*rain*vertical-.27*saturate(-n.y)-.244*soffit;
                        alloy+=.046*rain*saturate(n.x)*float3(.64,.81,.89);
                        alloy+=saturate(n.y)*.039;
                    }
                    if (_VistaPart==PAVEMENT && road.z>=0 && n.y>.97 && road.y>=-.01 && road.y<.116)
                    {
                        // The wet asphalt is continuous with V7 across the gameplay seam.
                        // Disjoint pools catch the real ring, bollards and reflected sky.
                        float2 p=road.xz;
                        float2 coord=p*float2(.5,.306);
                        float2 d=abs(frac(coord+.5)-.5);
                        float px=clamp(fwidth(coord.x)+.16*fwidth(coord.y),.002,.068);
                        float jointLine=1-smoothstep(.001,.008+px,min(d.x,d.y));
                        float flow=noise(p*float2(.78,.493));
                        float grit=noise(p*float2(9.9,7.37))-.5;
                        float ripples=noise(p*float2(3.46,15.58))-.5;
                        float pool=smoothstep(.442,.649,.48*flow+.26*wet+.26*stain+.126*grit+.088*ripples);
                        float center=exp2(-.47*road.x*road.x);
                        float3 rock=lerp(float3(.103,.128,.148),float3(.225,.257,.259),wet);
                        rock*=.83+.26*flow+.191*grit;
                        rock*=1-pool*.31;
                        float3 ray=float3(-v.x,abs(v.y),-v.z);
                        float3 hub=normalize(_RingOrigin.xyz-i.ws);
                        float2 error=ray.xy-hub.xy+float2(.049*ripples+.018*grit,.085*ripples);
                        float2 offset=error*float2(19,5);
                        float shimmer=exp2(-dot(offset,offset))*saturate(ray.z*3);
                        float rim=exp2(-72*abs(dot(error,error)-.044))*saturate(ray.z*4);
                        float3 sky=float3(.447,.545,.584)*(.56+.36*center+.29*ripples);
                        float3 refl=sky*(.084+.412*grazing)+shimmer*float3(.57,.446,.26)+rim*float3(.094,.132,.14);
                        float post=abs(frac((p.y-2.33)/7.34+.5)-.5)*7.34;
                        float2 nearLamp=float2((ax-3.12+.12*ripples)*4.7,post*.94);
                        refl+=exp2(-dot(nearLamp,nearLamp))*float3(.674,.42,.145);
                        alloy=rock+refl*(.078+.91*pool)*(.82+.34*ripples);
                        float verge=smoothstep(2.3,3.84,ax);
                        float bed=1-smoothstep(.82,1.96,abs(ax-4.18));
                        alloy*=(1-.49*jointLine*.018/(.018+px))*(1-.28*verge-.19*bed);
                    }
                }
                float3 rgb = lerp(alloy,i.paint.rgb*(.85+.42*lamp),lamp);
                // Reduced skylight at street level; keep lamps and V1 fog independent.
                float depthShade = smoothstep(2,33,-i.ws.y);
                rgb *= 1-.36*depthShade*(1-lamp);
                #if defined(FOG_EXP) || defined(FOG_EXP2) || defined(FOG_LINEAR)
                    rgb = lerp(rgb,unity_FogColor.rgb,.84*depthShade);
                #endif
                float3 preFog = rgb;
                UNITY_APPLY_FOG(i.fogCoord,rgb);
                if (_RingBasis.w>.5)
                {
                    // A thin fog bank belongs to the street. Leave the first complete
                    // stride and the occupied deck untouched from every camera.
                    float street=smoothstep(3.55,24.5,road.z)*(1-smoothstep(45,76,road.z));
                    float bank=sin(road.x*.792+road.z*.303+_Time.y*.112)*.126;
                    float ground=exp2(-1.22*abs(road.y-.309+bank));
                    float family=(1-smoothstep(6,13,ax))*smoothstep(-.68,-.07,road.y);
                    float cold=street*ground*family*(1-.56*smoothstep(3.1,7.6,_WorldSpaceCameraPos.y));
                    rgb=lerp(rgb,float3(.672,.755,.771),.438*cold);
                    float abyss=smoothstep(1.13,19.7,-road.y)*smoothstep(4,27,dist);
                    float drift=.64+.23*stain+.117*sin(i.ws.z*.253+i.ws.x*.32+_Time.y*.066);
                    // Layer the void below the elevated walk independently of
                    // the broad sky haze. The heads of the piers keep their value.
                    float shelf=smoothstep(5.5,12,-road.y)*(1-smoothstep(18,33,-road.y));
                    float3 deep=lerp(float3(.446,.552,.617),float3(.677,.748,.776),shelf);
                    rgb=lerp(rgb,deep+.076*drift,abyss*(.44+.44*drift));
                    // Low reflected sky separates the descending receiver and
                    // far parapet from the windows. No light follows the player.
                    if(_RelayFront.w>.5)
                    {
                        float veil=smoothstep(-8,2,road.y)*(1-smoothstep(6,15,road.y));
                        float opening=smoothstep(7,19,dist)*(.73+.27*drift);
                        rgb=lerp(rgb,float3(.53,.65,.719),.19*veil*opening);
                    }
                    if(_VistaPart==PAVEMENT || _VistaPart==PIER)
                    {
                        // Keep the bearing dark. Cool, optically thicker air
                        // fills the spaces behind the eastern row of piers.
                        float depthBelow=smoothstep(.83,5.5,-road.y);
                        float gorge=smoothstep(4.7,17.2,dist)*smoothstep(4.5,8.8,road.z);
                        float haze=depthBelow*gorge;
                        float recessed=1-smoothstep(1,4.3,road.x);
                        float mist=lerp(.118,.934,recessed)*haze;
                        float3 air=lerp(float3(.473,.579,.65),float3(.742,.789,.81),drift);
                        rgb=lerp(rgb,air,mist);
                    }
                }
                // Bank and river share the pier draw. Bytes 8 and 12 select
                // wet strata and the reflecting channel inside this material only.
                if(_VistaPart==PIER && i.paint.a>.026 && i.paint.a<.052 && road.y<-.8)
                {
                    float seamNoise=noise(i.ws.xz*.36);
                    float stoneBed=abs(frac(.52*road.y+.51*seamNoise+.14*runs)-.5);
                    float split=1-smoothstep(.03,.13+fwidth(road.y),stoneBed);
                    float3 mineral=alloy*(.73+.38*seamNoise-.172*split);
                    mineral*=1-.25*exp2(-abs(road.y+1.17)*2);
                    float density=.16+.45*smoothstep(2,27,-road.y)+.22*smoothstep(13,51,dist);
                    if(i.paint.a>.039)
                    {
                        float wave=noise(i.ws.xz*float2(.114,1.85)+float2(.018,-.059)*_Time.y);
                        mineral=lerp(float3(.108,.205,.23),float3(.437,.571,.593),wave*.67+.26*grazing);
                        density=.64;
                    }
                    float3 riverAir=lerp(float3(.372,.48,.534),float3(.57,.675,.709),stain);
                    rgb=lerp(mineral,riverAir,density);
                    rgb=lerp(rgb,unity_FogColor.rgb,.52*smoothstep(55,115,dist));
                }
                // The annular hardware is a single world mesh. Only it receives
                // this local lens term. Other facades keep their own material.
                if (_RingBasis.w<.5 || _VistaPart==GATE)
                {
                    float3 delta = i.ws-_RingOrigin.xyz;
                    if (_RingBasis.w > .5)
                        delta = float3(dot(delta.xz,_RingBasis.xy*float2(1,-1)),delta.y,
                                       dot(delta.xz,_RingBasis.yx))*_RingBasis.z;
                    float r2 = dot(delta.xy,delta.xy);
                    float ringMask = (1-smoothstep(4,5,abs(delta.z)))*(1-smoothstep(645,720,r2));
                    // Retain a fine axial silhouette when the shared fog reaches its far limit.
                    rgb = lerp(rgb,preFog,.105*ringMask);
                    float lens = exp2(-r2*.71);
                    float halo = exp2(-r2*.057);
                    rgb += ringMask*(float3(.42,.35,.21)*lens + float3(.099,.081,.047)*halo+.044*lamp);
                    // Thin, cool guide strip at the inner race. The aperture has a single warm source.
                    if (_RingBasis.w > .5 && ringMask > 0)
                    {
                        float radius = sqrt(r2);
                        float rail=exp2(-abs(radius-16.64)*3.12);
                        float dry=1-smoothstep(1.1,6.0,abs(delta.y));
                        rgb += ringMask*float3(.51,.72,.74)*(.146*rail+.021*dry*lamp);
                    }
                }
                // Let the side elevations register through gaps first, then clear the
                // avenue and the distant ring. The final grading is unchanged from z=19.
                if (_RingBasis.w > .5 && _Unveil < 19)
                {
                    float distanceWeight = smoothstep(5.7,17.4,dist);
                    float stage=approachDistance();
                    float reveal = lerp(smoothstep(11.4,18.7,stage),smoothstep(14.1,19,stage),
                                        smoothstep(6,44,road.z));
                    float3 air = lerp(float3(.754,.828,.852),float3(.515,.627,.697),smoothstep(.03,.71,-v.y));
                    rgb = lerp(rgb,air,(1-reveal)*distanceWeight);
                }
                float warmLamp=smoothstep(.13,.62,lamp)*smoothstep(.025,.22,i.paint.r-i.paint.b);
                rgb=lerp(rgb,float3(1,.39,.065),warmLamp*(1-smoothstep(20,85,dist)));
                return half4(rgb,1);
            }
            ENDCG
        }
    }
}
