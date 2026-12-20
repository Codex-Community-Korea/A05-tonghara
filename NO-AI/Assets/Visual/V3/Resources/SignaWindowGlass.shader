Shader "Hidden/Signa/WindowGlass"
{
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct WindowVertex {
                float4 pos : SV_POSITION;
                float3 ws : TEXCOORD0;
                float2 wood : TEXCOORD1;
                float3 facing : TEXCOORD2;
                float4 batchTint : TEXCOORD3;
            };
            WindowVertex vert(float4 vertex:POSITION,float4 pigment:COLOR)
            {
                WindowVertex o;
                o.pos=UnityObjectToClipPos(vertex);
                o.ws=mul(unity_ObjectToWorld,vertex).xyz;
                o.wood=vertex.xy;
                o.batchTint=pigment;
                o.facing=UnityObjectToWorldDir(float3(0,0,1));
                return o;
            }
            float soilSeed(float2 v)
            {
                float3 h=frac(v.xyx*float3(.1021,.101,.0983));
                h+=dot(h,h.yzx+27.71);
                return frac((h.x+h.y)*h.z);
            }
            float soilNoise(float2 v)
            {
                float2 a=floor(v),d=frac(v);
                d=d*d*(3-2*d);
                return lerp(lerp(soilSeed(a),soilSeed(a+float2(1,0)),d.x),
                            lerp(soilSeed(a+float2(0,1)),soilSeed(a+1),d.x),d.y);
            }
            // Only the low earth strip supplies a non-zero material tag.
            // Dirt and broken pools of sunlight taper off on all four sides.
            float4 wornSoil(float3 p,float3 earth)
            {
                float t=saturate((p.z-4.126)/1.535);
                float u=p.x+.142+.165*t+1.052*t*t*t;
                float debris=soilNoise(p.xz*float2(24,37));
                float clods=soilNoise(p.xz*float2(6.45,8.07));
                float wear=1-smoothstep(.134,.549,abs(u)+.157*(clods-.5)+.073*(debris-.5));
                float ends=smoothstep(0,.127,t)*(1-smoothstep(.788,1,t));
                float through=soilNoise(float2(p.x*2.74+.94,p.z*2.55));
                float gleam=smoothstep(.37,.77,through*.63+clods*.28+debris*.09);
                float3 sand=earth*(.615+.16*debris+.145*gleam);
                sand+=float3(.15,.124,.046)*gleam;
                float strength=wear*ends*(.257+.32*gleam+.179*debris);
                return float4(sand,strength);
            }
            float4 frag(WindowVertex i):SV_Target
            {
                if(i.batchTint.a>.1){
                    float4 dry=wornSoil(i.ws,i.batchTint.rgb);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        dry.rgb=GammaToLinearSpace(dry.rgb);
                    #endif
                    return dry;
                }
                float3 view=normalize(i.ws-_WorldSpaceCameraPos);
                float dotView=dot(view,i.facing);
                float interior=smoothstep(.08,.63,dotView);
                float side=abs(i.facing.x);
                float sky=smoothstep(-.024,.156,view.y);
                float glow=exp(-dot(view.xy-float2(.357,.14),view.xy-float2(.357,.14))*11);
                float streak=sin(86*i.wood.x+2*sin(i.wood.y*4.7)+sin(17*i.wood.x));
                float3 light=lerp(float3(.67,.805,.866),float3(.944,.98,.986),glow);
                float edge=saturate(1-dotView*dotView);
                float overlap=(1-side)*smoothstep(3.052,3.106,i.ws.z)
                    *smoothstep(1.504,1.554,i.ws.x)*(1-smoothstep(3.018,3.08,i.ws.x));
                float scatter=.044+.338*sky+.051*glow+.003*streak+.041*edge;
                scatter=lerp(scatter,.071+.217*sky+.024*edge,side);
                // Grazing scatter through the canopy. The angle is shared
                // with the sill projection and remains in world coordinates.
                float shaft=i.ws.x-.492*i.ws.y+.184*(i.ws.z-3);
                float d=abs(shaft-.816);
                float veil=.075*exp(-d*d*18)+.059*exp(-abs(shaft-.54)*21);
                veil*=smoothstep(.683,2.299,i.ws.y)*(1-side);
                float glowLine=exp(-abs(shaft-.274)*13.1)*.043;
                veil+=glowLine*(1-side)*smoothstep(1.16,1.98,i.ws.y);
                scatter=(scatter+veil)*(1-.84*overlap);
                light+=veil*float3(.46,.317,.129);
                float alpha=lerp(.035,scatter,interior);
                #ifndef UNITY_COLORSPACE_GAMMA
                    light=GammaToLinearSpace(light);
                #endif
                return float4(light,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
