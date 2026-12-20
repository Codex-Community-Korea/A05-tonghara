Shader "Signa/Deck"
{
    Properties {
        [HideInInspector] _Contact ("Foot contact", Vector) = (0,0,0,0)
        [HideInInspector] _RelayTop ("Relay height", Float) = -100
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        float4 _Contact;
        float _RelayTop;
        struct Input { float3 worldPos; };

        float stoneHash(float2 p)
        {
            float3 q = frac(p.xyx*float3(.1031,.11369,.13787));
            q += dot(q,q.yzx+23.71);
            return frac((q.x+q.y)*q.z);
        }
        float aggregate(float2 p)
        {
            float2 a = floor(p), b = frac(p);
            b = b*b*(3-2*b);
            return lerp(lerp(stoneHash(a),stoneHash(a+float2(1,0)),b.x),
                        lerp(stoneHash(a+float2(0,1)),stoneHash(a+1),b.x),b.y);
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 local = mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
            float2 p = local.xz;
            float2 edge = .5-abs(p);
            float rim = min(edge.x,edge.y);
            float2 grid = abs(frac(p*4+.5)-.5);
            float seam = min(grid.x,grid.y);
            float aa = max(fwidth(seam),.001);
            float joint = (1-smoothstep(.002,.006+aa,seam))*.009/(.009+aa);
            float bevel = (1-smoothstep(.006,.016+aa,seam))*(1-joint);
            float2 w = i.worldPos.xz;
            float panel = stoneHash(floor(p*4)+13);
            float2 mineral = float2(.8*w.x-.6*w.y,.6*w.x+.8*w.y)*26;
            float2 pixel = fwidth(mineral);
            float grain = (aggregate(mineral)-.5)*(1-smoothstep(.28,1.21,max(pixel.x,pixel.y)));
            float basin = .67*aggregate(w*float2(.91,.68))+.33*aggregate(w*3.7);
            // V4 owns water and reflected lights. This base is rough, stained concrete.
            float stain = smoothstep(.29,.73,basin+.16*grain);
            float landing = 1-step(.08,abs(i.worldPos.y-_RelayTop));
            float3 stone = lerp(float3(.425,.455,.463),float3(.54,.545,.51),panel);
            stone *= (1+.32*grain-.24*stain-.66*joint+.085*bevel);
            stone *= lerp(.89,.76,landing);
            float top = step(.499,local.y);
            float face = top*step(.025,rim);
            float3 body = lerp(float3(.12,.17,.20),stone,face);
            float stripe = step(.032,rim)*step(rim,.046);
            float corner = step(max(edge.x,edge.y),.17);
            float mark = stripe*(.19+.81*corner)*top;
            float lamp = (1-top)*step(.16,local.y)*step(local.y,.32)*step(abs(p.x),.37);
            float2 delta = (w-_Contact.xz)*float2(2.85,3.9);
            float shadow = exp2(-1.38*dot(delta,delta))*_Contact.w*top
                         * (1-smoothstep(.07,.28,abs(i.worldPos.y-_Contact.y)));
            float ridge = (1-smoothstep(.002,.006+aa,abs(rim-.026)))*.01/(.01+aa);
            body *= 1-.57*shadow;
            o.Albedo = lerp(body,float3(.76,.79,.77),mark);
            o.Emission = float3(.65,.91,1)*(.19*mark+.75*lamp)
                       + float3(.061,.077,.083)*ridge*top;
            o.Smoothness = .115+face*(.207*stain+.042*bevel-.07*grain)*(1-joint);
        }
        ENDCG
    }
}
