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

            float _Unveil;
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
                    float t = _Time.y * .88;
                    float z = frac((v.gait.x+t)/60)*60;
                    float bone = v.gait.z;
                    float h = v.gait.y;
                    float height = (o.ws.y-v.gait.w)/h;
                    float seed = v.gait.x*1.372 + h*9.12;
                    float stride = 1.155*h;
                    float cycle = frac(t/stride+seed);
                    float legCycle = frac(cycle+(bone<0 ? .5 : 0));
                    float swing = saturate((legCycle-.56)/.44);
                    float lift = sin(swing*3.14159265);
                    float phase = cycle*6.28318531;
                    // The heel is planted for 56% of each step. Keep the world-space
                    // velocity of the sole at zero until toe-off, then lead with the knee.
                    o.ws.z += z-v.gait.x;
                    if (abs(bone)<2.5)
                    {
                        float ankle = saturate((.87-height)/.75);
                        float knee = saturate(1-abs(height-.428)*2.77);
                        float reach = .28-min(legCycle,.56)+.56*smoothstep(0,1,swing);
                        if (abs(bone)==1)
                        {
                            o.ws.z += stride*reach*ankle + .138*h*lift*knee;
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
                    o.visibility=smoothstep(0,.48,z)*(1-smoothstep(47,60,z));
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
            float4 _NorthSeam;
            half4 frag(Pixel i) : SV_Target
            {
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
                // UV-independent, world-locked glazing. The low alpha code is used
                // exclusively on the new office panes, not for transparency.
                if (lamp>.002 && lamp<.006)
                {
                    float sky = saturate(.53+reflect(-v,n).y*.85);
                    float blinds = smoothstep(.22,.7,frac(i.ws.y*3.8))*.046;
                    float room=hash(floor(uv*float2(.42,.27)));
                    alloy = lerp(float3(.045,.086,.113),float3(.27,.365,.405),sky*.6+grazing*.25);
                    alloy *= .68+.36*room+blinds;
                    lamp=0;
                }
                // The slab seams and wet reflection continue from the playable road
                // along the bridge. Keep them off the kerbs, shoes and structural steel.
                float3 road=i.ws-_NorthSeam.xyz;
                if (_RingBasis.w>.5 && road.z>=0 && abs(road.x)<3.03 && abs(road.y)<.0018 && n.y>.97)
                {
                    float2 coord=road.xz*float2(.5,.306);
                    float2 gaps=abs(frac(coord+.5)-.5);
                    float jointLine=1-smoothstep(.002,.011,min(gaps.x,gaps.y));
                    float cloud=noise(road.xz*float2(1.23,.59))*.66+wet*.34;
                    float pool=smoothstep(.46,.75,cloud);
                    float skyPath=exp2(-.77*road.x*road.x);
                    float sheenPath=(.096+.147*pool)*grazing*(.64+.71*skyPath);
                    alloy=float3(.186,.225,.245)*(.72+.42*cloud)+float3(.79,.9,.94)*sheenPath;
                    alloy*=1-.27*jointLine*fade;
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
                // Limit the lens to the metal itself. Leave sky exposure to CityLight.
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
                // Let the side elevations register through gaps first, then clear the
                // avenue and the distant ring. The final grading is unchanged from z=19.
                if (_RingBasis.w > .5 && _Unveil < 19)
                {
                    float distanceWeight = smoothstep(7,25,length(_WorldSpaceCameraPos-i.ws));
                    float reveal = lerp(smoothstep(7.8,18.5,_Unveil),smoothstep(14,19,_Unveil),
                                        smoothstep(6,44,road.z));
                    float3 air = lerp(float3(.754,.828,.852),float3(.515,.627,.697),smoothstep(.03,.71,-v.y));
                    rgb = lerp(rgb,air,(1-reveal)*distanceWeight);
                }
                return half4(rgb,1);
            }
            ENDCG
        }
    }
}
