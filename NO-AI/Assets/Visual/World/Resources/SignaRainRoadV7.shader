Shader "Signa/RainRoadV7"
{
    Properties
    {
        [HideInInspector] _Junction ("Street origin", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        float4 _Junction;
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
            float wet = smoothstep(.553,.678,pool);
            float3 dry = lerp(float3(.143,.172,.186),float3(.267,.284,.293),wear);
            dry += .073*(flow-.5)+.074*chips+.149*grit;
            dry *= (1-.26*repair)*(1-.42*tar)*(1-.21*wet);
            float top = smoothstep(.486,.499,mul(unity_WorldToObject,float4(i.worldPos,1)).y);
            o.Albedo = lerp(float3(.087,.111,.129),dry,top);

            // Grazing skylight stays inside wet pockets. Keep the real shadow pass.
            float fresnel = pow(1-saturate(v.y),3);
            float sky = (.64+.36*flow)*wet*(.027+.23*fresnel);
            o.Emission = float3(.72,.87,.95)*sky*top;
            o.Smoothness = .105+top*(.39*wet+.063*tar+.055*repair);
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
