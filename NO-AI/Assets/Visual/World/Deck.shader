Shader "Signa/Deck"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        struct Input { float3 worldPos; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 local = mul(unity_WorldToObject, float4(i.worldPos,1)).xyz;
            float2 p = local.xz;
            float2 edge = .5 - abs(p);
            float rim = min(edge.x,edge.y);
            float2 grid = abs(frac(p*4+.5)-.5);
            float seam = min(grid.x,grid.y);
            float aa = max(fwidth(seam),.001);
            float joint = 1-smoothstep(.002,.005+aa,seam);
            float3 plate = float3(.34,.43,.49) * (1-.34*joint);
            float top = step(.499,local.y);
            float3 base = lerp(float3(.12,.19,.24),plate,top*step(.025,rim));
            float stripe = step(.032,rim)*step(rim,.046);
            float corner = step(max(edge.x,edge.y),.17);
            float dash = step(abs(p.x),.075)*step(edge.y,.05)*step(abs(edge.y-.075),.009);
            float mark = saturate(stripe*(.24+.76*corner)+dash)*top;
            float lamp = (1-top)*step(.16,local.y)*step(local.y,.32)*step(abs(p.x),.37);
            o.Albedo = lerp(base,float3(.86,.92,.93),mark);
            o.Emission = float3(.65,.91,1)*(.32*mark+.85*lamp);
            o.Smoothness = .21;
        }
        ENDCG
    }
}
