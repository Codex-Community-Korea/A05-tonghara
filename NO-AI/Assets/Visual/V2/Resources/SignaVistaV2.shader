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
                    float t = _Time.y * .76;
                    float z = frac((v.gait.x+t)/60)*60;
                    float bone = v.gait.z;
                    float height = (o.ws.y-v.gait.w)/v.gait.y;
                    float phase = t*4.8 + v.gait.x*2.17 + v.gait.y*9;
                    float swing = sin(phase);
                    float stepZ = swing*sign(bone);
                    float lift = max(0,cos(phase)*sign(bone));
                    o.ws.z += z-v.gait.x;
                    if (abs(bone)<2.5)
                    {
                        float leg = saturate((.87-height)*1.36);
                        float arm = saturate((1.37-height)*1.93);
                        o.ws.z += v.gait.y*stepZ*(abs(bone)<1.5 ? .202*leg : -.144*arm);
                        float knee = max(0,1-abs(height-.44)*2.53);
                        if (abs(bone)==1) o.ws.z += .093*lift*knee;
                        o.ws.y += v.gait.y*(.024*abs(swing)*(1-leg)+.081*lift*leg);
                        o.ws.x += .022*cos(phase)*saturate(height*1.3);
                    }
                    o.visibility = smoothstep(0,1.55,z)*(1-smoothstep(48,60,z));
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
                // A grazing glint on the western rim reads through the entrance gap.
                if (_RingBasis.w > .5 && ringMask > 0)
                {
                    float radius = sqrt(r2);
                    float west = smoothstep(12,23,-delta.x);
                    float edge = exp2(-abs(radius-23.95)*6);
                    float rail = exp2(-abs(radius-16.64)*2.6);
                    float arcLight = exp2(-abs(radius-23.95)*.78-abs(delta.y+5)*.26);
                    rgb += west*ringMask*(edge*.61+rail*.35+arcLight*.22)*float3(1,.90,.67);
                }
                return half4(rgb,1);
            }
            ENDCG
        }
    }
}
