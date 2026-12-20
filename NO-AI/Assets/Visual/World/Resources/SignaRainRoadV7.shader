Shader "Signa/RainRoadV7"
{
    Properties
    {
        [HideInInspector] _Zebra ("Crossing", Vector) = (0,0,0,0)
        [HideInInspector] _Lane ("Lane", Vector) = (0,0,0,0)
        [HideInInspector] _Spacing ("Paint spacing", Vector) = (0,0,0,0)
        [HideInInspector] _Beacon ("Hub", Vector) = (0,0,0,0)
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
        float4 _Junction, _Contact, _Zebra, _Lane, _Spacing, _Beacon;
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
        float paintDistance(float2 p,float4 row,float spacing,float last)
        {
            float2 delta = p-row.xy;
            delta.x -= spacing*clamp(floor(delta.x/max(.001,spacing)+.5),0,last);
            return cut(delta,row.zw);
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

            // Large irregular paving cuts with chipped lips. Resolve into a
            // single value as the camera pulls back from the intersection.
            float2 q = p + .046*(broken-.5)+.022*chips;
            float2 seam = abs(frac((q+float2(1.24,.81))/float2(2.64,3.56)+.5)-.5)
                          *float2(2.64,3.56);
            float seamDistance = min(seam.x,seam.y);
            float joint = (1-smoothstep(.005,.014+px,seamDistance))*.018/(.018+px);
            float d = min(cut(q-float2(-1.58,-1.84),float2(.82,.58)),
                          cut(q-float2(3.62,-.66),float2(1.52,.58)));
            d = min(d,cut(q-float2(.83,5.34),float2(.61,1.07)));
            d = min(d,cut(q-float2(9.12,.15),float2(.265,2.93)));
            float repair = 1-smoothstep(-px,px,d);
            float tar = (1-smoothstep(.012,.034+px,abs(d)))*.04/(.04+px);
            float ripple = gravel(p*float2(3.4,18))-.5;
            float track = abs(abs(p.y-.1)-1.38);
            float wheels = (1-smoothstep(.075,.37,track))*smoothstep(1.8,4.8,abs(p.x));
            float centre = 1-smoothstep(.47,2.35,abs(p.x));
            float pool = .49*flow+.23*wear+.28*broken+.11*chips+.08*wheels-.060*repair;
            pool += .073*centre+.041*ripple;
            float wet = smoothstep(.513,.663,pool)*(1-.42*joint);
            float3 dry = lerp(float3(.112,.143,.158),float3(.226,.266,.283),wear);
            dry += .047*(flow-.5)+.052*chips+.082*grit;
            dry *= (1-.21*repair)*(1-.42*tar)*(1-.29*wet);
            float top = smoothstep(.486,.499,mul(unity_WorldToObject,float4(i.worldPos,1)).y);

            // Use the measured primitive footprint. Gaps in the old paint expose
            // the exact asphalt beneath, including aggregate, repairs and water.
            float paint = 0;
            if (_Spacing.z>.5 && p.y>-.3 && p.y<2.7)
            {
                float cross = paintDistance(p,_Zebra,_Spacing.x,4);
                float dash = paintDistance(p,_Lane,_Spacing.y,9);
                float bite = .026*(broken-.5)+.054*chips+.023*grit;
                float border = min(cross,dash) + bite;
                float edgeWear = smoothstep(-.09,0,border);
                float flakes = .54*broken+.33*flow+.13*wear+.38*chips+.40*grit;
                float coverage = smoothstep(.247,.386,flakes-.116*edgeWear);
                paint = (1-smoothstep(-px,px,border))*coverage;
            }
            float3 chalk = lerp(float3(.47,.49,.47),float3(.68,.689,.641),broken);
            dry = lerp(dry,chalk*(1-.22*wet+.13*grit),paint)*(1-.57*joint);

            float lip = (1-smoothstep(.012,.032+px,abs(d-.046)))*.03/(.03+px);
            float2 offset = (i.worldPos.xz-_Contact.xz)*float2(2.85,3.9);
            float feet = exp2(-dot(offset,offset)*1.38) * _Contact.w
                       * (1-smoothstep(.07,.28,abs(i.worldPos.y-_Contact.y)));
            float verge = smoothstep(1.65,3.18,abs(q.x)+.41*(flow-.5));
            float flank = smoothstep(.14,3.32,q.y)*verge;
            float ao = (1-.49*feet)*(1-.34*flank)*(1-.075*wheels);
            o.Albedo = lerp(float3(.087,.111,.129),dry*(1+.16*lip)*ao,top);

            // One existing low-resolution street probe. Break the image into
            // narrow horizontal streaks without a second camera or mirror pass.
            float3 ray = float3(-v.x,abs(v.y),-v.z);
            float3 delta = i.worldPos-_Junction.xyz;
            // The market frontage is much closer than the north opening.
            float3 span = float3(8.7,12,12.5);
            float3 bounds = (span-sign(ray)*delta)/max(abs(ray),.0001);
            float t = max(.5,min(bounds.x,min(bounds.y,bounds.z)));
            float3 reflected = normalize(delta+ray*t-float3(0,.36,0));
            reflected.xz += float2(.021*chips+.027*ripple,.017*grit);
            reflected.y += .016*(flow-.5)+.037*ripple;
            float3 sky = lerp(float3(.21,.31,.36),float3(.61,.72,.78),saturate(ray.y+.21));
            float3 captured = texCUBElod(_StreetCube,float4(reflected,.18+1.74*(1-wet))).rgb;
            float3 scene = saturate((captured-.31)*1.49+.265);
            // Only lift warm reflections actually present in the market capture.
            float amber = saturate(3*(captured.r-captured.b));
            scene *= 1+float3(.32,.18,.04)*amber;
            float3 light = lerp(sky,scene,.966*_Captured);
            float grazing = pow(1-saturate(v.y),3);
            float reflection = (.114+.441*grazing)*(.045+.955*wet)*(.94+.27*ripple+.24*grit);

            // Radiance from the same world-space beacon as the real ring.
            // At the horizon a broad vertical lobe fragments across shallow water.
            float3 toHub = _Beacon.xyz-i.worldPos;
            float inv = rcp(max(1,toHub.z));
            float2 error = ray.xy-ray.z*toHub.xy*inv;
            error += float2(.043*ripple+.029*chips,.08*ripple+.022*grit);
            float2 e = error*float2(32,5.8);
            float glimmer = exp2(-dot(e,e)) * saturate(ray.z*3) * _Beacon.w;
            float2 rimUV = error*float2(1,1.05);
            float rim = saturate(1-68*abs(dot(rimUV,rimUV)-.044));
            float ring = rim*saturate(ray.z*3)*_Beacon.w;
            float shattered = saturate(.56+1.44*ripple+.76*chips+.49*grit);
            float3 beacon = float3(.385,.342,.254)*glimmer + float3(.063,.085,.104)*ring;
            float reveal = smoothstep(-4.95,-2.55,_Contact.z-_Junction.z);
            float3 glints = beacon*shattered*wet*(1-.54*paint)*reveal;
            reflection *= (1-.42*paint)*(1-.31*joint);
            o.Emission = (light*reflection+glints)*top*ao;
            o.Smoothness = .074+top*(.163*wet+.035*tar+.027*repair);
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
