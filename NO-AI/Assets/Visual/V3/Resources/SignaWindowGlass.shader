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
            // Two distances behind the pane. A lateral step changes the
            // alignment of the lit canopy, the dust and the timber rebates.
            float4 windowLight(float3 p,float2 wood,float3 view,float3 facing)
            {
                float cosine=dot(view,facing);
                float inside=smoothstep(.08,.63,cosine);
                float side=abs(facing.x);
                float sky=smoothstep(-.033,.149,view.y);
                float edge=saturate(1-cosine*cosine);
                float3 farPoint=p+view*1.37;
                float3 nearPoint=p+view*.334;
                float2 pattern=float2(farPoint.x-.91*farPoint.y,farPoint.y);
                float canopy=soilNoise(pattern*float2(3.117,2.31)+.17*farPoint.z);
                float streak=sin(86*wood.x+2*sin(wood.y*4.7)+sin(17*wood.x));
                float dust=soilNoise(wood*float2(103,169));
                float rough=.004*streak+.017*(dust-.5);
                float overlap=(1-side)*smoothstep(3.052,3.106,p.z)
                    *smoothstep(1.504,1.554,p.x)*(1-smoothstep(3.018,3.08,p.x));
                float shaft=nearPoint.x-.924*nearPoint.y+.163*(nearPoint.z-3.37);
                float a=shaft-.191;
                float b=shaft+.136;
                float c=shaft-.581;
                float glimmer=.163*exp(-a*a*49)+.077*exp(-b*b*97)+.074*exp(-c*c*153);
                float high=smoothstep(.91,2.25,p.y);
                float pool=exp(-1.17*(p.x-2.06)*(p.x-2.06));
                float distanceVeil=.099*smoothstep(.713,1.59,p.y)*(1-smoothstep(.94,1.72,p.x));
                float scatter=.037+.194*sky+.064*high+.044*edge+rough;
                float glow=(glimmer*(.47+.53*canopy)+.112*sky*pool)*high;
                scatter+=distanceVeil+glow;
                float3 tint=lerp(float3(.409,.603,.601),float3(.814,.899,.913),.28+.66*high);
                tint+=float3(.58,.388,.193)*glow;
                tint+=float3(.156,.095,.029)*high*pool;
                // The side casement has a darker bank at its foot, then a
                // cool gap at eye level through the birches.
                float haze=smoothstep(1.046,2.205,p.y);
                float dapple=soilNoise(farPoint.zy*float2(2.97,3.65));
                float sideLight=.051+.189*haze+.073*haze*dapple+.03*edge+rough;
                float3 sideTint=lerp(float3(.209,.298,.239),float3(.821,.899,.917),haze);
                sideTint+=float3(.127,.077,.011)*dapple*haze;
                tint=lerp(tint,sideTint,side);
                float alpha=lerp(scatter,sideLight,side)*(1-.884*overlap);
                alpha=lerp(.033,alpha,inside);
                return float4(tint.x,tint.y,tint.z,saturate(alpha));
            }
            float4 frag(WindowVertex i):SV_Target
            {
                float4 surface;
                if(i.batchTint.a>.1)
                    surface=wornSoil(i.ws,i.batchTint.rgb);
                else
                    surface=windowLight(i.ws,i.wood,normalize(i.ws-_WorldSpaceCameraPos),i.facing);
                #ifndef UNITY_COLORSPACE_GAMMA
                    surface.rgb=GammaToLinearSpace(surface.rgb);
                #endif
                return surface;
            }
            ENDCG
        }
    }
    Fallback Off
}
