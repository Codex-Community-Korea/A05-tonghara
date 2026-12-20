Shader "Signa/RainRoadV7"
{
    Properties
    {
        [HideInInspector] _StreetCube ("Street", Cube) = "" {}
        [HideInInspector] _Captured ("Capture ready", Float) = 0
        [HideInInspector] _Contact ("Foot contact", Vector) = (0,0,0,0)
        [HideInInspector] _Junction ("Street origin", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        samplerCUBE _StreetCube;
        float _Captured;
        float4 _Junction, _Contact;
        struct Input { float3 worldPos; };

        float roadHash(float2 p)
        {
            float3 q = frac(p.xyx * float3(.1031,.11369,.13787));
            q += dot(q,q.yzx+23.71);
            return frac((q.x+q.y)*q.z);
        }
        float gravel(float2 p)
        {
            float2 cell = floor(p);
            float2 f = frac(p);
            f = f*f*(3-2*f);
            return lerp(lerp(roadHash(cell),roadHash(cell+float2(1,0)),f.x),
                        lerp(roadHash(cell+float2(0,1)),roadHash(cell+1),f.x),f.y);
        }
        float cut(float2 p, float2 extent)
        {
            float2 d = abs(p)-extent;
            return max(d.x,d.y);
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // Junction-relative metres, continuous across the three abutting road pieces.
            float2 p = i.worldPos.xz-_Junction.xz;
            float3 v = normalize(_WorldSpaceCameraPos.xyz-i.worldPos);
            float2 footprint = fwidth(p);
            float px = max(.001,max(footprint.x,footprint.y));
            float fine = 1-smoothstep(.013,.067,px);
            float grit = (gravel(p*49)-.5)*fine;
            float chips = (gravel(p*11)-.5)*(1-smoothstep(.05,.19,px));
            float broken = gravel(p*3.63);
            float flow = gravel(p*float2(.77,1.18)+.13*broken);
            float wear = gravel(p*.36+3.2);

            // Unequal saw-cut repairs and a narrow sealed utility trench.
            float2 q = p + .064*(broken-.5)+.025*chips;
            float d = min(cut(q-float2(-1.58,-1.84),float2(.82,.58)),
                          cut(q-float2(3.62,-.66),float2(1.52,.58)));
            d = min(d,cut(q-float2(.83,5.34),float2(.61,1.07)));
            d = min(d,cut(q-float2(9.12,.15),float2(.265,2.93)));
            float repair = 1-smoothstep(-px,px,d);
            float tar = (1-smoothstep(.012,.034+px,abs(d)))*.04/(.04+px);

            // Old wheel paths carry moisture. They fade out inside the junction.
            float track = abs(abs(p.y-.1)-1.38);
            float wheels = (1-smoothstep(.075,.37,track))*smoothstep(1.8,4.8,abs(p.x));
            float pool = .47*flow+.30*wear+.23*broken+.085*chips+.08*wheels-.092*repair;
            float wet = smoothstep(.475,.703,pool);
            float3 dry = lerp(float3(.143,.172,.186),float3(.267,.284,.293),wear);
            dry += .043*(flow-.5)+.039*chips+.082*grit;
            dry *= (1-.26*repair)*(1-.42*tar)*(1-.13*wet);
            float top = smoothstep(.486,.499,mul(unity_WorldToObject,float4(i.worldPos,1)).y);
            // The visible strip around a sealed cut picks up light on one lip.
            float lip = (1-smoothstep(.012,.032+px,abs(d-.046)))*.03/(.03+px);
            float2 offset = (i.worldPos.xz-_Contact.xz)*float2(2.85,3.9);
            float feet = exp2(-dot(offset,offset)*1.38) * _Contact.w
                       * (1-smoothstep(.07,.28,abs(i.worldPos.y-_Contact.y)));
            float verge = smoothstep(2.36,3.04,abs(p.y))*(1-smoothstep(3.04,3.32,abs(p.y)));
            verge *= smoothstep(3.0,3.35,abs(p.x))*(1-smoothstep(7.1,10.1,p.x));
            float ao = (1-.48*feet)*(1-.12*verge);
            o.Albedo = lerp(float3(.087,.111,.129),dry*(1+.16*lip)*ao,top);

            // Broad reflections of the actual street with a coarse local box
            // correction. Ripples perturb only the reflected ray, not the road.
            float ripple = gravel(p*float2(3.4,18))-.5;
            float3 ray = float3(-v.x,abs(v.y),-v.z);
            float3 delta = i.worldPos-_Junction.xyz;
            float3 span = float3(15,12,17);
            float3 bounds = (span-sign(ray)*delta)/max(abs(ray),.0001);
            float t = max(.5,min(bounds.x,min(bounds.y,bounds.z)));
            float3 reflected = normalize(delta+ray*t-float3(0,.74,0));
            reflected.xz += float2(.045*chips+.03*ripple,.035*grit);
            reflected.y += .022*(flow-.5)+.032*ripple;
            float3 sky = lerp(float3(.21,.31,.36),float3(.61,.72,.78),saturate(ray.y+.21));
            float3 captured = texCUBElod(_StreetCube,float4(reflected,1.35+.85*(1-wet))).rgb;
            float3 light = lerp(sky,captured,.91*_Captured);
            float grazing = pow(1-saturate(v.y),3);
            float reflection = (.038+.126*grazing)*(.26+.74*wet)*(.85+.15*flow);
            o.Emission = light*reflection*top*ao;
            o.Smoothness = .082+top*(.173*wet+.035*tar+.027*repair);
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
