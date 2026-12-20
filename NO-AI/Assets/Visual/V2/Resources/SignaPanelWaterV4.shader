Shader "Signa/PanelWaterV4"
{
    Properties
    {
        [HideInInspector] _Takeoff ("Launch", Vector) = (12,6,31,6)
        [HideInInspector] _Touchdown ("Relay", Vector) = (22,4.5,43,7)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry+7" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            float4 _Takeoff, _Touchdown;
            struct Vertex { float4 pos:POSITION; };
            struct Pixel
            {
                float4 clipPosition:SV_POSITION;
                float3 ws:TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.clipPosition=UnityObjectToClipPos(v.pos);
                o.ws=mul(unity_ObjectToWorld,v.pos).xyz;
                UNITY_TRANSFER_FOG(o,o.clipPosition);
                return o;
            }
            float pits(float2 uv)
            {
                float3 x=frac(uv.xyx*float3(.113,.157,.197));
                x+=dot(x,x.yzx+19.13);
                return frac((x.y+x.x)*x.z);
            }
            float rain(float2 uv)
            {
                float2 p=floor(uv), f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(pits(p),pits(p+float2(1,0)),f.x),
                            lerp(pits(p+float2(0,1)),pits(p+1),f.x),f.y);
            }
            // Mirror a reflected ray into the closest side plane in the direction
            // of travel. RoofBlocks.Corner is rotated 90 degrees on Relay.
            float guard(float2 p,float3 r,float span,bool relay)
            {
                float2 q=relay?p.yx:p;
                float2 v=relay?r.zx:r.xz;
                float scale=span/(relay?6:5);
                float t=(span*.5-.06*scale-q.x*sign(v.x))/max(.018,abs(v.x));
                float along=abs(q.y+t*v.y)/scale;
                float h=t*r.y;
                float height=relay?.61:.77;
                float run=relay?1.06:1.37;
                float s=span*.5/scale-.34-along;
                float edge=max(-s,s-run);
                float post=abs(s-run*.5);
                post=min(post,abs(post-run*.5));
                float bars=min(abs(h-height)-.033,abs(h-height*.47)-.019);
                float outline=min(bars,post-.029);
                float rail=(1-smoothstep(-.019,.052,max(max(outline,h-height-.033),edge-.031)));
                // The east service screen rises 0.805 to 1.755 above Relay.
                if(relay)
                {
                    float reach=(6.9-p.y)/max(.016,r.z);
                    float2 hit=abs(float2(p.x+reach*r.x-.9,reach*r.y-1.28))-float2(2.85,.475);
                    rail=max(rail,1-smoothstep(-.058,.09,max(hit.x,hit.y)));
                }
                return rail;
            }
            // The bulb is 546 mm above the deck. Its metal plinth blocks sky
            // between the hot part of the reflection and the actual lamp.
            float2 lens(float2 source,float2 p,float3 r,float ripple)
            {
                float2 d=source-p;
                float ahead=dot(d,r.xz);
                float tangent=dot(d,float2(r.z,-r.x))+.063*ripple;
                float h=ahead*r.y-.546*dot(r.xz,r.xz);
                float falloff=smoothstep(0,.18,ahead)*(1-smoothstep(1.25,3.3,length(d)));
                float glow=exp2(-87*tangent*tangent-9.2*h*h);
                float foot=(1-smoothstep(.078,.16,abs(tangent)))*(1-smoothstep(-.19,-.035,h));
                return float2(glow,foot)*falloff;
            }
            half4 frag(Pixel i):SV_Target
            {
                float4 deck=abs(i.ws.y-_Takeoff.y)<.06?_Takeoff:_Touchdown;
                bool relay=deck.y==_Touchdown.y;
                float2 p=i.ws.xz-deck.xz;
                float3 eye=_WorldSpaceCameraPos-i.ws;
                float3 r=normalize(eye)*float3(-1,1,-1);
                float2 pix=fwidth(p);
                float detail=1-smoothstep(.013,.065,max(pix.x,pix.y));
                float2 uv=i.ws.xz;
                float basin=rain(uv*float2(.71,1.13)+float2(0,4));
                float flow=rain(uv*float2(2.8,1.84)+.17*basin);
                float mottled=rain(uv*6.4);
                float ripple=(rain(uv*float2(15.1,67.8))-.5)*detail;
                float wet=.57*basin+.26*flow+.17*mottled+.092*ripple;
                float width=min(.153,.093+.4*fwidth(wet));
                float coverage=smoothstep(.548-width,.548+width,wet);
                float2 border=.5*deck.w-abs(p);
                float2 seam=abs(frac(p*4/deck.w+.5)-.5);
                float panel=smoothstep(.18,.49,min(border.x,border.y));
                panel*=smoothstep(.014,.056,min(seam.x,seam.y));
                panel*=1-smoothstep(13,23,length(eye));
                float2 a=(relay?float2(-.42167,.34):float2(.316,.406))*deck.w;
                float2 b=relay?a*float2(1,-1):a*float2(-1,1);
                // Wind-scuffed film. Reuse the existing scene probe, no camera pass.
                r=normalize(r+float3(.025*(flow-.5),.065*ripple,.048*(mottled-.5)));
                float2 lamps=lens(a,p,r,ripple)+lens(b,p,r,ripple);
                float block=max(guard(p,r,deck.w,relay),lamps.y);
                float rough=saturate(.7-.54*coverage+.35*mottled);
                half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,.78+2.5*rough);
                float3 environment=min(DecodeHDR(probe,unity_SpecCube0_HDR),1.31);
                float grazing=pow(1-saturate(r.y),3);
                float silver=1-smoothstep(.19,.82,r.y+.08*(flow-.5));
                float3 sky=environment*.51+float3(.55,.65,.73)*(.37+.54*silver);
                sky=lerp(sky,float3(.085,.117,.128),block*.91);
                float3 film=lerp(float3(.206,.232,.252),sky,
                    saturate(.17+grazing*1.45+.21*silver+.13*ripple));
                film+=float3(1,.547,.128)*lamps.x*(.78+ripple*.7);
                // Keep the narrow streaks at the launch lights even where most
                // of the broad patch has drained. Leave seams and the rim dry.
                float sheen=max(coverage,saturate((lamps.x+.45*lamps.y)*(.94+.51*ripple)));
                float strength=.32+.17*silver+.11*grazing+.13*lamps.x;
                UNITY_APPLY_FOG(i.fogCoord,film);
                return half4(film,saturate(strength)*panel*sheen);
            }
            ENDCG
        }
    }
}
