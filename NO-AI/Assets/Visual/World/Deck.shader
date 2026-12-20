Shader "Signa/Deck"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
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
            float grain = aggregate(w*float2(4,29));
            grain = (grain-.5)*(1-smoothstep(.3,1.4,fwidth(w.y)*29));
            float basin = .67*aggregate(w*float2(.91,.68))+.33*aggregate(w*3.7);
            float wet = smoothstep(.615,.724,basin+.043*grain) * smoothstep(.02,.07,rim);
            float3 stone = lerp(float3(.425,.455,.463),float3(.54,.545,.51),panel);
            stone *= (1+.075*grain-.18*wet-.68*joint+.065*bevel);
            float top = step(.499,local.y);
            float face = top*step(.025,rim);
            float3 body = lerp(float3(.12,.17,.20),stone,face);
            float stripe = step(.032,rim)*step(rim,.046);
            float corner = step(max(edge.x,edge.y),.17);
            float mark = stripe*(.19+.81*corner)*top;
            float lamp = (1-top)*step(.16,local.y)*step(local.y,.32)*step(abs(p.x),.37);
            float3 v = normalize(_WorldSpaceCameraPos.xyz-i.worldPos);
            float glint = pow(1-saturate(v.y),3)*wet*face;
            o.Albedo = lerp(body,float3(.76,.79,.77),mark);
            o.Emission = float3(.65,.91,1)*(.19*mark+.75*lamp)
                       + float3(.21,.25,.28)*glint;
            o.Smoothness = .13+.49*wet*face*(1-joint);
        }
        ENDCG
    }
}
