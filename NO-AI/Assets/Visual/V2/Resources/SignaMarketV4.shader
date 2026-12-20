Shader "Signa/MarketV4"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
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
            struct Vertex
            {
                float4 pos : POSITION;
                float3 normal : NORMAL;
                float4 paint : COLOR;
                float4 faceSize : TEXCOORD1;
            };
            struct Pixel
            {
                float4 clipPosition : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 normal : TEXCOORD1;
                half4 paint : COLOR;
                float4 faceSize : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            float3 marketUnit(float3 d)
            {
                return d*rsqrt(max(dot(d,d),1e-12));
            }
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.clipPosition=UnityObjectToClipPos(v.pos);
                o.ws=mul(unity_ObjectToWorld,v.pos).xyz;
                #ifdef UNITY_ASSUME_UNIFORM_SCALING
                o.normal=marketUnit(mul((float3x3)unity_ObjectToWorld,v.normal));
                #else
                o.normal=marketUnit(mul(v.normal,(float3x3)unity_WorldToObject));
                #endif
                o.paint=v.paint;
                o.faceSize=v.faceSize;
                UNITY_TRANSFER_FOG(o,o.clipPosition);
                return o;
            }

            float fleck(float2 c)
            {
                float3 p=frac(c.xyx*float3(.137,.151,.173));
                p+=dot(p.zxy,p+31.87);
                return frac((p.y+p.z)*p.x);
            }
            float mottling(float2 uv)
            {
                float2 a=floor(uv), f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(fleck(a),fleck(a+float2(1,0)),f.x),
                            lerp(fleck(a+float2(0,1)),fleck(a+1),f.x),f.y);
            }

            half4 frag(Pixel i) : SV_Target
            {
                float3 n=marketUnit(i.normal);
                float3 v=marketUnit(_WorldSpaceCameraPos-i.ws);
                float3 l=marketUnit(UnityWorldSpaceLightDir(i.ws));
                float code=floor(i.paint.a*255+.5);
                float lamp=code>7 ? i.paint.a : 0;
                float up=saturate(n.y);
                float2 uv=lerp(float2(i.ws.x+i.ws.z,i.ws.y),i.ws.xz,abs(n.y));
                float2 footprint=fwidth(uv);
                float fine=1-smoothstep(.009,.042,max(footprint.x,footprint.y));
                float grain=mottling(uv*float2(41,53));
                float spots=mottling(uv*float2(6.71,8.37)+1.4);
                float runs=mottling(uv*lerp(float2(16,.83),float2(2.4,18.1),up));
                float wide=mottling(uv*float2(1.36,.88)+.14*spots);
                float wear=(spots-.5)*.27+(runs-.5)*.26+(grain-.5)*.19*fine;
                // Signed distance on this face in metres. Broaden the edge
                // filter at distance and reduce its energy at the same time.
                float2 extent=i.faceSize.zw;
                float2 gap=max(extent-abs(i.faceSize.xy),0);
                float edgeDist=min(gap.x,gap.y);
                float thickness=min(extent.x,extent.y);
                float sampleWidth=max(.0015,.72*fwidth(edgeDist));
                float band=min(.009,.13*thickness);
                float bevel=(1-smoothstep(0,band+sampleWidth,edgeDist))*band/(band+sampleWidth);
                float jointShade=(1-smoothstep(.004,.053+sampleWidth,edgeDist))
                    *smoothstep(.044,.21,thickness);
                float3 pigment=i.paint.rgb;
                float glitter=0;
                float3 indirect=0;

                if(code==2) // cold-rolled plate, with an interrupted water film
                {
                    float pool=smoothstep(.37,.69,wide+.62*wear);
                    float wet=pool*up;
                    float3 reflected=reflect(-v,n);
                    reflected.xz+=float2(grain-.5,runs-.5)*(.043+.056*fine);
                    half4 cube=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,reflected,1.5+2.7*(1-wet));
                    half3 env=DecodeHDR(cube,unity_SpecCube0_HDR);
                    float edge=pow(1-saturate(dot(n,v)),3);
                    float3 cloudy=float3(.51,.64,.73)*(.32+.25*reflected.y);
                    indirect=(.084+.65*edge)*wet*(cloudy+.59*min(env,1.45));
                    pigment*=.89+.52*wear-.21*wet-.19*jointShade;
                    float scuff=smoothstep(.48,.73,grain+.43*(runs-.5))*fine*up;
                    indirect+=float3(.087,.102,.117)*scuff*(.26+.74*wet);
                    glitter=wet*(.09+.17*edge);
                }
                else if(code==3) // shutter enamel and sign returns
                {
                    float corrosion=smoothstep(.68,.82,.37*wide+.32*spots+.14*grain+.17*runs+.05*jointShade);
                    float footing=1-smoothstep(.04,.59,i.ws.y);
                    float underEave=smoothstep(2.28,2.64,i.ws.y)*(1-smoothstep(2.72,3.13,i.ws.y));
                    pigment=lerp(pigment*(.82+.45*wear),float3(.51,.304,.165),corrosion*.71*fine);
                    pigment*=1-.29*footing-.23*underEave-.17*jointShade;
                    float2 d=float2(frac((i.ws.z-24.67)/2.63)-.5,i.ws.y-2.51);
                    float spill=exp2(-10*d.x*d.x-2.5*d.y*d.y)*saturate(-n.x);
                    indirect=float3(.119,.069,.024)*spill*(.55+.7*runs);
                }
                else if(code==5) // shallow expanded-steel tread, no extra triangles per hole
                {
                    float2 xy=float2(i.ws.x+i.ws.z,i.ws.x-i.ws.z);
                    float2 cell=abs(frac(xy*18.5)-.5);
                    float aa=max(footprint.x,footprint.y);
                    float detail=1-smoothstep(.009,.042,aa);
                    float slots=(1-smoothstep(.13,.29,max(cell.x,cell.y)))*detail*up;
                    float polish=smoothstep(.50,.83,wide+.14*spots)*up;
                    // A recessed pan below the toe and rain-dark steel along
                    // the side rails. Use real face space for both stair axes.
                    float2 q=extent.x<extent.y?gap:gap.yx;
                    float lipShade=(1-smoothstep(.004,.050,q.x))*smoothstep(.06,.12,thickness);
                    float cheek=(1-smoothstep(.02,.33,q.y))*up;
                    pigment*=.94+.42*wear-.49*slots+.124*polish-.16*lipShade-.19*cheek;
                    glitter=.15*polish;
                    indirect=float3(.052,.067,.08)*polish*pow(1-saturate(dot(n,v)),2);
                }
                else if(code==6) // deep webs and compression seats, not painted cues
                {
                    float streak=smoothstep(.45,.84,.44*wide+.43*runs+.13*grain);
                    float scaleWear=.21*streak+.13*jointShade;
                    pigment*=.76+.27*up+.38*wear-scaleWear;
                    pigment+=float3(.066,.024,.008)*streak*streak;
                    indirect+=float3(.078,.094,.115)*up*(.43+.57*spots);
                }
                else if(code==4) // worn safety paint, no animation or glow
                {
                    float breach=smoothstep(.61,.785,spots*.54+grain*.37+wide*.09)*fine;
                    pigment=lerp(pigment*(.932+.3*wear),float3(.22,.248,.25),breach*.89);
                }
                else
                {
                    pigment*=.926+.32*wear+.088*(wide-.5);
                }

                float3 ambient=lerp(unity_AmbientEquator.rgb,
                    n.y>0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb,abs(n.y));
                float3 light=.208+.82*ambient+.79*_LightColor0.rgb*saturate(dot(n,l));
                float spec=pow(saturate(dot(reflect(-l,n),v)),40);
                float rim=pow(1-saturate(dot(n,v)),4);
                float3 result=pigment*light+indirect+float3(.80,.88,.96)*
                    ((.027+.034*wide)*rim+(.048+glitter)*spec);
                // Leave the original signal colours, amber tabs, practice ink
                // and all emitting codes untouched. Only age structural metal.
                float neutral=1-smoothstep(.060,.155,abs(i.paint.r-i.paint.b));
                float metalMask=(code==4 || lamp>0)?0:neutral;
                float faceLight=saturate(.58+.41*n.y-.20*n.x+.1*spots);
                float footDirt=(1-smoothstep(.015,.32,i.ws.y))*(1-up)*step(-.1,i.ws.y);
                result*=1-metalMask*(.19*footDirt+.15*jointShade+.11*saturate(-n.y));
                result+=metalMask*bevel*float3(.135,.156,.17)*faceLight*(.44+.84*spots);
                result=lerp(result,i.paint.rgb*(.85+.42*lamp),lamp);
                float depth=smoothstep(2,33,-i.ws.y);
                result*=1-.36*depth*(1-lamp);
                #if defined(FOG_EXP) || defined(FOG_EXP2) || defined(FOG_LINEAR)
                    result=lerp(result,unity_FogColor.rgb,.84*depth);
                #endif
                UNITY_APPLY_FOG(i.fogCoord,result);
                return half4(result,1);
            }
            ENDCG
        }
    }
    Fallback "Signa/VistaV2"
}
