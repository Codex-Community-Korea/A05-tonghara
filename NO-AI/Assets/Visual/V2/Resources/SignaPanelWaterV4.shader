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
            // Reflection of the two real amber threshold lamps in a horizontal water
            // film. Trace the reflected view to lens height, with a rough elongated lobe.
            float lens(float2 source,float2 p,float3 r,float striation)
            {
                float2 d=source-p;
                float2 across=float2(r.z,-r.x);
                float lateral=dot(d,across)+.055*striation;
                float along=dot(d,r.xz)*r.y-.546*dot(r.xz,r.xz);
                return exp2(-83*lateral*lateral-7.1*along*along)*
                    smoothstep(.0,.21,dot(r.xz,d))*(1-smoothstep(1.0,3.2,length(d)));
            }
            half4 frag(Pixel i):SV_Target
            {
                float4 deck=abs(i.ws.y-_Takeoff.y)<.06?_Takeoff:_Touchdown;
                float2 p=i.ws.xz-deck.xz;
                float3 eye=_WorldSpaceCameraPos-i.ws;
                float3 r=normalize(eye)*float3(-1,1,-1);
                float2 pix=fwidth(p);
                float detail=1-smoothstep(.013,.065,max(pix.x,pix.y));
                float2 uv=i.ws.xz;
                float basin=rain(uv*float2(1.07,1.21));
                float mottled=rain(uv*5.92);
                float scratches=(rain(uv*float2(18.1,79.8))-.5)*detail;
                float wear=rain(uv*float2(55,37))-.5;
                float wet=.63*basin+.37*mottled+.24*wear*detail+.17*scratches;
                float width=min(.13,.04+.45*fwidth(wet));
                float coverage=smoothstep(.567-width,.567+width,wet);
                float2 border=.5*deck.w-abs(p);
                float2 seam=abs(frac(p*4/deck.w+.5)-.5);
                coverage*=smoothstep(.18,.49,min(border.x,border.y));
                coverage*=smoothstep(.014,.056,min(seam.x,seam.y));
                coverage*=1-smoothstep(13,23,length(eye));
                float2 a=float2(.316,.406)*deck.w;
                float2 b=float2(-.316,.406)*deck.w;
                if(deck.y==_Touchdown.y)
                {
                    a=float2(-.42167,.34)*deck.w;
                    b=float2(-.42167,-.34)*deck.w;
                }
                float glow=lens(a,p,r,scratches)+lens(b,p,r,scratches);
                r.xz+=float2(scratches,wear*detail)*.052;
                half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,1.4+.89*mottled);
                float3 environment=min(DecodeHDR(probe,unity_SpecCube0_HDR),1.54);
                float fresnel=.044+.956*pow(1-saturate(r.y),5);
                float3 sky=environment*.71+float3(.48,.59,.69)*(.59+.35*r.y);
                float3 film=lerp(float3(.153,.191,.221),sky,saturate(.13+fresnel*2.9+.12*scratches));
                float strength=saturate(.35+.33*fresnel+glow*.26);
                film+=float3(1.0,.566,.14)*glow*(.68+scratches*.47);
                UNITY_APPLY_FOG(i.fogCoord,film);
                return half4(film,strength*coverage);
            }
            ENDCG
        }
    }
}
